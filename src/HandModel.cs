// Finds hands and the 21 joints in each with two small models (see src/hand), run by the part of Windows made for that.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Windows.AI.MachineLearning;
using Windows.Storage.Streams;

namespace Deskside
{
    // A square part of the picture: its middle, how wide, and how far it's turned to set a leaning hand upright.
    class Patch { public double X, Y, Size, Lean, Sure; }

    // A hand in pixels of the picture. The joints run from the wrist, then four each for the thumb, index, middle, ring and little finger. Z is the depth, less being closer. The World ones don't depend on where the hand is.
    class FoundHand { public double[] X = new double[21], Y = new double[21], Z = new double[21]; public double[] WorldX = new double[21], WorldY = new double[21], WorldZ = new double[21]; public double Sure, Lean; }

    class HandModel : IDisposable
    {
        const int PalmSide = 192, HandSide = 224;
        readonly LearningModel palm, hand; readonly LearningModelSession palms, hands; readonly float[] palmIn = new float[PalmSide * PalmSide * 3], handIn = new float[HandSide * HandSide * 3]; readonly double[] anchorX = new double[2016], anchorY = new double[2016];

        // Kept out of line, so older versions of Windows only fail here, where it's caught.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public HandModel()
        {
            palm = Load("palm.onnx"); hand = Load("hand.onnx"); var cpu = new LearningModelDevice(LearningModelDeviceKind.Cpu); palms = new LearningModelSession(palm, cpu); hands = new LearningModelSession(hand, cpu);
            int k = 0; foreach (var grid in new[] { new[] { 24, 2 }, new[] { 12, 6 } }) for (int y = 0; y < grid[0]; y++) for (int x = 0; x < grid[0]; x++) for (int i = 0; i < grid[1]; i++, k++) { anchorX[k] = (x + 0.5) / grid[0]; anchorY[k] = (y + 0.5) / grid[0]; }
        }

        static LearningModel Load(string name)
        {
            byte[] bytes; using (var from = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) using (var to = new MemoryStream()) { from.CopyTo(to); bytes = to.ToArray(); }
            var store = new InMemoryRandomAccessStream(); var writer = new DataWriter(store); writer.WriteBytes(bytes); FaceFinder.Wait(writer.StoreAsync()); writer.DetachStream(); store.Seek(0);
            return LearningModel.LoadFromStream(RandomAccessStreamReference.CreateFromStream(store));
        }

        // Where hands may be in one square part of the picture, each as the patch the joints model wants to see.
        public List<Patch> Palms(byte[] px, int w, int h, double midX, double midY, double size, double least)
        {
            Cut(px, w, h, midX, midY, size, 0, PalmSide, palmIn); var found = new List<Patch>(); var boxes = new List<double[]>();
            var outputs = Run(palm, palms, palmIn, PalmSide); float[] score = outputs.First(o => o.Length == 2016), box = outputs.First(o => o.Length == 2016 * 18);
            foreach (int i in Enumerable.Range(0, 2016).Where(i => 1 / (1 + Math.Exp(-score[i])) >= least).OrderByDescending(i => score[i]))
            {
                int o = i * 18; double[] b = { anchorX[i] + (box[o] - box[o + 2] / 2) / PalmSide, anchorY[i] + (box[o + 1] - box[o + 3] / 2) / PalmSide, box[o + 2] / PalmSide, box[o + 3] / PalmSide };
                if (boxes.Any(q => Overlap(q, b) > 0.3)) continue; boxes.Add(b);
                double[] x = new double[7], y = new double[7]; for (int k = 0; k < 7; k++) { x[k] = midX + (anchorX[i] + box[o + 4 + k * 2] / PalmSide - 0.5) * size; y[k] = midY + (anchorY[i] + box[o + 5 + k * 2] / PalmSide - 0.5) * size; }
                var patch = Around(x, y, Math.Atan2(x[2] - x[0], y[0] - y[2]), 0.4, 3); patch.Sure = 1 / (1 + Math.Exp(-score[i])); found.Add(patch); if (found.Count == 4) break;
            }
            return found;
        }
        static double Overlap(double[] a, double[] b)
        {
            double x = Math.Min(a[0] + a[2], b[0] + b[2]) - Math.Max(a[0], b[0]), y = Math.Min(a[1] + a[3], b[1] + b[3]) - Math.Max(a[1], b[1]); return x <= 0 || y <= 0 ? 0 : x * y / (a[2] * a[3] + b[2] * b[3] - x * y);
        }

        // A square around some points in the hand's own upright direction, moved towards the fingers and made larger.
        static Patch Around(double[] x, double[] y, double lean, double up, double larger)
        {
            double c = Math.Cos(lean), s = Math.Sin(lean), l = 1e9, r = -1e9, t = 1e9, b = -1e9; for (int i = 0; i < x.Length; i++) { double u = x[i] * c + y[i] * s, v = y[i] * c - x[i] * s; l = Math.Min(l, u); r = Math.Max(r, u); t = Math.Min(t, v); b = Math.Max(b, v); }
            double mu = (l + r) / 2, mv = (t + b) / 2 - (b - t) * up; return new Patch { X = mu * c - mv * s, Y = mu * s + mv * c, Size = Math.Max(r - l, b - t) * larger, Lean = lean };
        }

        // Where the same hand will be in the next picture.
        static readonly int[] steady = { 0, 1, 2, 3, 5, 6, 9, 10, 13, 14, 17, 18 };
        public static Patch Next(FoundHand f) { double toX = f.X[5] * 0.25 + f.X[9] * 0.5 + f.X[13] * 0.25, toY = f.Y[5] * 0.25 + f.Y[9] * 0.5 + f.Y[13] * 0.25; return Around(steady.Select(i => f.X[i]).ToArray(), steady.Select(i => f.Y[i]).ToArray(), Math.Atan2(toX - f.X[0], f.Y[0] - toY), 0.1, 2); }

        // The joints of the hand in this patch, or null if there isn't one.
        public FoundHand Joints(byte[] px, int w, int h, Patch p, double least)
        {
            if (p.Size < 12) return null; Cut(px, w, h, p.X, p.Y, p.Size, p.Lean, HandSide, handIn); var outputs = Run(hand, hands, handIn, HandSide); double sure = outputs[1][0]; if (sure < least) return null;
            var f = new FoundHand { Sure = sure, Lean = p.Lean }; float[] at = outputs[0], world = outputs[3]; double step = p.Size / HandSide, c = Math.Cos(p.Lean), s = Math.Sin(p.Lean);
            for (int i = 0; i < 21; i++)
            {
                double u = (at[i * 3] - HandSide / 2.0) * step, v = (at[i * 3 + 1] - HandSide / 2.0) * step; f.X[i] = p.X + u * c - v * s; f.Y[i] = p.Y + u * s + v * c; f.Z[i] = at[i * 3 + 2] * step;
                f.WorldX[i] = world[i * 3]; f.WorldY[i] = world[i * 3 + 1]; f.WorldZ[i] = world[i * 3 + 2];
            }
            return f;
        }

        // Copies a square of the picture for a model: red, green, blue from 0 to 1. It may reach past the edges.
        static unsafe void Cut(byte[] px, int w, int h, double midX, double midY, double size, double lean, int side, float[] into)
        {
            double step = size / side, c = Math.Cos(lean) * step, s = Math.Sin(lean) * step; int near = Math.Min(6, Math.Max(1, (int)Math.Round(step))), stride = w * 4; double shift = 0.5 - near / 2.0; float share = 1f / (255 * near * near); Array.Clear(into, 0, into.Length);
            fixed (byte* from = px) fixed (float* to = into)
                for (int y = 0; y < side; y++)
                {
                    float* o = to + y * side * 3; double v = y + 0.5 - side / 2.0, u = 0.5 - side / 2.0, ax = midX + u * c - v * s + shift, ay = midY + u * s + v * c + shift;
                    for (int x = 0; x < side; x++, o += 3, ax += c, ay += s)
                    {
                        int ix = (int)Math.Floor(ax), iy = (int)Math.Floor(ay); if (ix < 0 || iy < 0 || ix + near > w || iy + near > h) continue; byte* p = from + (long)iy * stride + ix * 4; int b = 0, g = 0, r = 0;
                        for (int k = 0; k < near; k++) for (int n = 0, i = k * stride; n < near; n++, i += 4) { b += p[i]; g += p[i + 1]; r += p[i + 2]; }
                        o[0] = r * share; o[1] = g * share; o[2] = b * share;
                    }
                }
        }

        static List<float[]> Run(LearningModel model, LearningModelSession session, float[] input, int side)
        {
            var binding = new LearningModelBinding(session);
            using (var tensor = TensorFloat.CreateFromArray(new long[] { 1, side, side, 3 }, input))
            {
                binding.Bind(model.InputFeatures[0].Name, tensor); var outputs = session.Evaluate(binding, "").Outputs; var all = new List<float[]>();
                foreach (var f in model.OutputFeatures) { var list = ((TensorFloat)outputs[f.Name]).GetAsVectorView(); var a = new float[list.Count]; var many = list as IList<float>; if (many != null) many.CopyTo(a, 0); else { int i = 0; foreach (float v in list) a[i++] = v; } all.Add(a); }
                binding.Clear(); return all;
            }
        }

        public void Dispose() { palms.Dispose(); hands.Dispose(); palm.Dispose(); hand.Dispose(); }
    }
}
