// Finds faces from the front, turned and side on, with a small model (YuNet, see src/face) run by the part of Windows made for that.
// From the eyes, nose and mouth it works out which way the head points. It can't tell whose face it is.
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
    // A face in pixels of the picture it was found in: its box, how sure, and five points: the eyes, the nose, the corners of the mouth, left to right as seen.
    class FoundFace { public double Left, Top, Width, Height, Sure; public double[] X = new double[5], Y = new double[5]; }

    class FaceModel : IDisposable
    {
        public const int Side = 640;   // the model looks at a square picture this big
        const int Near = 416;          // and this big when it's known where the face is, which takes under half the work
        readonly Net whole, near;
        class Net : IDisposable
        {
            public readonly int Side; public readonly LearningModel Model; public readonly LearningModelSession Session; public readonly float[] Input; public readonly long[] Shape;
            [MethodImpl(MethodImplOptions.NoInlining)]
            public Net(string name, int side)
            {
                Side = side; Input = new float[3 * side * side]; Shape = new long[] { 1, 3, side, side };
                byte[] bytes; using (var from = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) using (var to = new MemoryStream()) { from.CopyTo(to); bytes = to.ToArray(); }
                var store = new InMemoryRandomAccessStream(); var writer = new DataWriter(store); writer.WriteBytes(bytes); FaceFinder.Wait(writer.StoreAsync()); writer.DetachStream(); store.Seek(0);
                Model = LearningModel.LoadFromStream(RandomAccessStreamReference.CreateFromStream(store)); Session = Models.Start(Model, side == FaceModel.Side ? 2 : 1);
            }
            public void Dispose() { Session.Dispose(); Model.Dispose(); }
        }

        // Kept out of line, so older versions of Windows only fail here, where it's caught.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public FaceModel() { whole = new Net("yunet.onnx", Side); near = new Net("yunet-near.onnx", Near); }

        // Looks at one square part of the picture: its middle, how wide, and how far it's turned to set a leaning head upright. It may reach past the edges.
        public unsafe List<FoundFace> Look(byte[] px, int w, int h, double midX, double midY, double size, double least, double lean = 0, bool known = false)
        {
            var net = known ? near : whole; int Side = net.Side; var input = net.Input; var model = net.Model; var session = net.Session; var shape = net.Shape;
            double step = size / Side, c0 = Math.Cos(lean) * step, s0 = Math.Sin(lean) * step; int plane = Side * Side, mean = Math.Min(4, Math.Max(1, (int)Math.Round(step))); Array.Clear(input, 0, input.Length);
            fixed (byte* from = px) fixed (float* to = input)
            {
                float share = 1f / (mean * mean); int stride = w * 4; double shift = 0.5 - mean / 2.0;
                for (int y = 0; y < Side; y++)
                {
                    float* o = to + y * Side; double v0 = y + 0.5 - Side / 2.0, ax = midX - v0 * s0 - Side / 2.0 * c0 + c0 / 2 + shift, ay = midY + v0 * c0 - Side / 2.0 * s0 + s0 / 2 + shift;
                    for (int x = 0; x < Side; x++, o++, ax += c0, ay += s0)
                    {
                        int ix = (int)Math.Floor(ax), iy = (int)Math.Floor(ay); if (ix < 0 || iy < 0 || ix + mean > w || iy + mean > h) continue; byte* p = from + (long)iy * stride + ix * 4;
                        if (mean == 1) { o[0] = p[0]; o[plane] = p[1]; o[plane * 2] = p[2]; continue; }
                        int b = 0, g = 0, r = 0; for (int v = 0; v < mean; v++) for (int u = 0, i = v * stride; u < mean; u++, i += 4) { b += p[i]; g += p[i + 1]; r += p[i + 2]; }
                        o[0] = b * share; o[plane] = g * share; o[plane * 2] = r * share;
                    }
                }
            }
            var found = new List<FoundFace>();
            using (var binding = new Bound(session))
            {
                using (var tensor = TensorFloat.CreateFromArray(shape, input))
                {
                    binding.It.Bind(model.InputFeatures[0].Name, tensor);
                    var result = session.Evaluate(binding.It, ""); var outputs = result.Outputs;
                    foreach (int stride in new[] { 8, 16, 32 })
                    {
                        int n = Side / stride; float[] face = Values(outputs, "cls_" + stride, n * n), here = Values(outputs, "obj_" + stride, n * n), box = null, points = null;
                        for (int i = 0; i < n * n; i++)
                        {
                            double sure = Math.Sqrt(Math.Max(0, Math.Min(1, face[i])) * Math.Max(0, Math.Min(1, here[i]))); if (sure < least) continue;
                            if (box == null) { box = Values(outputs, "bbox_" + stride, n * n * 4); points = Values(outputs, "kps_" + stride, n * n * 10); }
                            int c = i % n, r = i / n; double wide = Math.Exp(box[i * 4 + 2]) * stride, high = Math.Exp(box[i * 4 + 3]) * stride;
                            var f = new FoundFace { Sure = sure, Width = wide * step, Height = high * step };
                            double bx = (c + box[i * 4]) * stride - Side / 2.0, by = (r + box[i * 4 + 1]) * stride - Side / 2.0; f.Left = midX + bx * c0 - by * s0 - f.Width / 2; f.Top = midY + bx * s0 + by * c0 - f.Height / 2;
                            for (int k = 0; k < 5; k++) { double qx = (points[i * 10 + k * 2] + c) * stride - Side / 2.0, qy = (points[i * 10 + k * 2 + 1] + r) * stride - Side / 2.0; f.X[k] = midX + qx * c0 - qy * s0; f.Y[k] = midY + qx * s0 + qy * c0; }
                            found.Add(f);
                        }
                    }
                }
            }
            return Single(found);
        }

        // Keeps binding and its memory together, so nothing waits for the garbage collector.
        class Bound : IDisposable { public readonly LearningModelBinding It; public Bound(LearningModelSession s) { It = new LearningModelBinding(s); } public void Dispose() { It.Clear(); } }

        static float[] Values(IReadOnlyDictionary<string, object> outputs, string name, int count)
        {
            var all = new float[count]; var list = ((TensorFloat)outputs[name]).GetAsVectorView(); var many = list as IList<float>;
            if (many != null) many.CopyTo(all, 0); else { int i = 0; foreach (float v in list) all[i++] = v; }
            return all;
        }

        // The model marks the same face several times; the surest one stays.
        public static List<FoundFace> Single(List<FoundFace> found)
        {
            var kept = new List<FoundFace>();
            foreach (var f in found.OrderByDescending(f => f.Sure)) if (!kept.Any(k => Overlap(k, f) > 0.3)) kept.Add(f);
            return kept;
        }
        static double Overlap(FoundFace a, FoundFace b)
        {
            double x = Math.Min(a.Left + a.Width, b.Left + b.Width) - Math.Max(a.Left, b.Left), y = Math.Min(a.Top + a.Height, b.Top + b.Height) - Math.Max(a.Top, b.Top); if (x <= 0 || y <= 0) return 0;
            return x * y / (a.Width * a.Height + b.Width * b.Height - x * y);
        }

        public void Dispose() { whole.Dispose(); near.Dispose(); }
    }
}
