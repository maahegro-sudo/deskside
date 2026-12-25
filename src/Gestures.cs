// Notices when someone makes a hand gesture on purpose, so an effect can play from their hand.
// Everything happens in memory on this PC. Nothing is saved.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Deskside
{
    enum Gesture { None, ThumbsUp, ThumbsDown, Peace, RockOn, Okay, OpenHand, PointUp, CallMe, LoveYou }

    static class Gestures
    {
        public class Kind { public Gesture Is; public string Key, Name, Effect; public double Hold; }
        // What each is called, what it plays unless changed, and how long to hold it. The ones people also make while talking take longer.
        public static readonly Kind[] All = {
            new Kind { Is = Gesture.ThumbsUp, Key = "thumbsup", Name = "Thumbs up", Effect = "Likes", Hold = 0.3 },
            new Kind { Is = Gesture.ThumbsDown, Key = "thumbsdown", Name = "Thumbs down", Effect = "Rain cloud", Hold = 0.35 },
            new Kind { Is = Gesture.Peace, Key = "peace", Name = "Peace sign", Effect = "Peace and love", Hold = 0.3 },
            new Kind { Is = Gesture.RockOn, Key = "rockon", Name = "Rock on", Effect = "Rock flames", Hold = 0.3 },
            new Kind { Is = Gesture.Okay, Key = "okay", Name = "OK sign", Effect = "Perfect", Hold = 0.35 },
            new Kind { Is = Gesture.OpenHand, Key = "openhand", Name = "High five", Effect = "High five", Hold = 0.6 },
            new Kind { Is = Gesture.PointUp, Key = "pointup", Name = "Point up", Effect = "Magic sparks", Hold = 0.6 },
            new Kind { Is = Gesture.CallMe, Key = "callme", Name = "Call me", Effect = "Ringing phone", Hold = 0.3 },
            new Kind { Is = Gesture.LoveYou, Key = "loveyou", Name = "I love you sign", Effect = "Big love", Hold = 0.35 },
        };
        public static Kind Of(Gesture g) { return All.First(k => k.Is == g); }

        static double Far(FoundHand h, int a, int b) { double x = h.X[a] - h.X[b], y = h.Y[a] - h.Y[b]; return Math.Sqrt(x * x + y * y); }
        static double Deep(FoundHand h, int a, int b) { double x = h.WorldX[a] - h.WorldX[b], y = h.WorldY[a] - h.WorldY[b], z = h.WorldZ[a] - h.WorldZ[b]; return Math.Sqrt(x * x + y * y + z * z); }
        // How straight a finger is: 1 when its tip is as far from its base as it can be.
        static double Straight(FoundHand h, int first) { return Deep(h, first, first + 3) / Math.Max(1e-6, Deep(h, first, first + 1) + Deep(h, first + 1, first + 2) + Deep(h, first + 2, first + 3)); }
        // Out: straight, and its tip further from the wrist than its middle joint. In: folded back towards the palm.
        static bool Out(FoundHand h, int first) { return Straight(h, first) > 0.9 && Deep(h, first + 3, 0) > Deep(h, first + 1, 0) * 1.12; }
        static bool In(FoundHand h, int first) { return Deep(h, first + 3, 0) < Deep(h, first + 1, 0) * 1.02 || Straight(h, first) < 0.62; }
        // The angle from one joint to another on screen: 0 is up, clockwise.
        static double Way(FoundHand h, int from, int to) { return Math.Atan2(h.X[to] - h.X[from], h.Y[from] - h.Y[to]); }
        static double Apart(double a, double b) { return Math.Abs(Math.Atan2(Math.Sin(a - b), Math.Cos(a - b))); }
        public static double Size(FoundHand h) { return Math.Max(Math.Max(Far(h, 0, 9), Far(h, 0, 5)), Far(h, 5, 17) * 1.2); }

        public static Gesture Read(FoundHand h)
        {
            double palm = Math.Max(1e-6, Deep(h, 0, 9)); bool index = Out(h, 5), middle = Out(h, 9), ring = Out(h, 13), little = Out(h, 17), noIndex = In(h, 5), noMiddle = In(h, 9), noRing = In(h, 13), noLittle = In(h, 17);
            double thumbAway = Math.Min(Deep(h, 4, 5), Deep(h, 4, 9)) / palm, thumbLine = Deep(h, 2, 4) / Math.Max(1e-6, Deep(h, 2, 3) + Deep(h, 3, 4)); bool thumb = thumbLine > 0.88 && thumbAway > 0.45;
            double upright = Way(h, 0, 9), pointing = Way(h, 2, 4);
            // A fist with only the thumb out, held sideways the way people do.
            if (thumb && noIndex && noMiddle && noRing && noLittle)
            {
                double size = Size(h); double[] rest = { h.Y[6], h.Y[10], h.Y[14], h.Y[18], h.Y[5] };
                if (Apart(pointing, 0) < 0.95 && h.Y[4] < rest.Min() - size * (Apart(upright, 0) > 0.35 ? 0.12 : 0.3)) return Gesture.ThumbsUp;
                if (Apart(pointing, Math.PI) < 1.15 && h.Y[4] > rest.Max() + size * (Apart(upright, Math.PI) > 0.35 ? 0.12 : 0.3)) return Gesture.ThumbsDown;
                return Gesture.None;
            }
            // Thumb and index make a ring, the others stand up.
            if (Deep(h, 4, 8) < palm * 0.55 && !index && middle && ring && little && Deep(h, 4, 12) > palm * 0.6 && Apart(upright, 0) < 1) return Gesture.Okay;
            if (index && middle && noRing && noLittle && !(thumb && thumbAway > 0.75))
            {
                double between = Deep(h, 8, 12) / Math.Max(1e-6, Deep(h, 5, 8)); if (between > 0.3 && Apart(Way(h, 9, 12), 0) < 0.8) return Gesture.Peace;
            }
            if (index && little && noMiddle && noRing && Apart(Way(h, 5, 8), 0) < 0.9) return thumb && thumbAway > 0.72 ? Gesture.LoveYou : Gesture.RockOn;   // the same with the thumb out
            if (thumb && little && noIndex && noMiddle && noRing && Deep(h, 4, 20) > palm * 1.7) return Gesture.CallMe;
            if (index && noMiddle && noRing && noLittle && Apart(Way(h, 5, 8), 0) < 0.45 && !(thumb && thumbAway > 0.8)) return Gesture.PointUp;
            if (index && middle && ring && little && thumb && Apart(upright, 0) < 0.6)
            {
                // Fingers spread and the palm or back of the hand facing the camera.
                double wide = Deep(h, 8, 20) / palm; if (wide > 0.95 && Far(h, 5, 17) > Far(h, 0, 9) * 0.5) return Gesture.OpenHand;
            }
            return Gesture.None;
        }

        internal static string Why(FoundHand h) { double palm = Deep(h, 0, 9); return string.Join(" ", new[] { 5, 9, 13, 17 }.Select(f => (Out(h, f) ? "out" : In(h, f) ? "in" : "half") + Straight(h, f).ToString("0.00") + "/" + (Deep(h, f + 3, 0) / Deep(h, f + 1, 0)).ToString("0.00"))) + "  thumb line " + (Deep(h, 2, 4) / (Deep(h, 2, 3) + Deep(h, 3, 4))).ToString("0.00") + " away " + (Math.Min(Deep(h, 4, 5), Deep(h, 4, 9)) / palm).ToString("0.00") + " ring " + (Deep(h, 4, 8) / palm).ToString("0.00") + " spread " + (Deep(h, 8, 20) / palm).ToString("0.00") + " vee " + (Deep(h, 8, 12) / Deep(h, 5, 8)).ToString("0.00") + " 4-20 " + (Deep(h, 4, 20) / palm).ToString("0.00") + " up " + Way(h, 0, 9).ToString("0.00") + " thumbway " + Way(h, 2, 4).ToString("0.00"); }

        // The spot an effect comes from.
        public static void Spot(FoundHand h, Gesture g, out double x, out double y)
        {
            int[] at = g == Gesture.ThumbsUp || g == Gesture.ThumbsDown ? new[] { 4 } : g == Gesture.PointUp ? new[] { 8 } : g == Gesture.Peace ? new[] { 8, 12 } : g == Gesture.Okay ? new[] { 4, 8, 6 } : g == Gesture.RockOn || g == Gesture.LoveYou ? new[] { 8, 20, 10 } : new[] { 5, 9, 13, 17, 0 };
            x = at.Average(i => h.X[i]); y = at.Average(i => h.Y[i]);
        }
    }

    class Made { public Gesture Is; public int Hand; }

    // Decides when a gesture is meant: the same one held for a moment by a hand that isn't rushing about. It then has to be let go, by both hands, before it counts again.
    class GestureSense
    {
        class Hand { public int Id; public double X, Y, Size, Seen, Speed, Since, Last = -9; public Gesture Now; public int Times; }
        class Showing { public double Last = -9, Played = -9; public bool Done; }
        readonly List<Hand> hands = new List<Hand>(); readonly Dictionary<Gesture, Showing> shows = new Dictionary<Gesture, Showing>(); int ids;
        const double Forget = 0.5, Release = 0.6, Rest = 1.5;

        // Where and what each hand is now, in shares of the picture. shape is its width over its height.
        public int See(double x, double y, double size, Gesture g, double t, double shape, List<Made> made)
        {
            Func<Hand, double> away = q => { double dx = (q.X - x) * shape, dy = q.Y - y; return Math.Sqrt(dx * dx + dy * dy) / Math.Max(q.Size, size); };
            var h = hands.Where(q => q.Seen < t && t - q.Seen < Forget && away(q) < 2.5).OrderBy(away).FirstOrDefault();
            if (h == null) { h = new Hand { Id = ++ids, X = x, Y = y, Size = size, Seen = t }; hands.Add(h); }
            else { double gap = Math.Max(0.01, t - h.Seen), speed = away(h) / gap; h.Speed += (speed - h.Speed) * Math.Min(1, gap * 10); h.X = x; h.Y = y; h.Size = size; h.Seen = t; }
            hands.RemoveAll(q => t - q.Seen > 2);
            // One unsure look in between doesn't start the count again.
            if (g != h.Now) { if (g == Gesture.None && t - h.Last < 0.2) return h.Id; h.Now = g; h.Since = t; h.Times = 0; }
            if (g == Gesture.None) return h.Id;
            Showing s; if (!shows.TryGetValue(g, out s)) shows[g] = s = new Showing(); if (t - s.Last > Release) s.Done = false; s.Last = t;
            h.Last = t; h.Times++; if (s.Done || h.Times < 3 || t - h.Since < Gestures.Of(g).Hold || h.Speed > 2.2 || t - s.Played < Rest) return h.Id;
            s.Done = true; s.Played = t; made.Add(new Made { Is = g, Hand = h.Id }); return h.Id;
        }
    }

    // Moves each hand smoothly between looks, and places it in the picture as it's zoomed and framed.
    class HandGlide
    {
        class At { public double X, Y, Size, VX, VY, SeenX, SeenY, Seen; }
        readonly Dictionary<int, At> all = new Dictionary<int, At>(); double before;

        public HandSpot[] Next(HandSpot[] spots, Framing f, double t)
        {
            double dt = Math.Max(0, Math.Min(0.2, t - before)); before = t; var now = new List<HandSpot>();
            foreach (var s in spots)
            {
                At a; if (t - s.Seen > 0.6) continue;
                if (!all.TryGetValue(s.Id, out a)) all[s.Id] = a = new At { X = s.X, Y = s.Y, Size = s.Size, SeenX = s.X, SeenY = s.Y, Seen = s.Seen };
                else if (s.Seen != a.Seen) { double gap = Math.Max(0.01, s.Seen - a.Seen), k = 1 - Math.Exp(-gap * 12); a.VX += ((s.X - a.SeenX) / gap - a.VX) * k; a.VY += ((s.Y - a.SeenY) / gap - a.VY) * k; a.SeenX = s.X; a.SeenY = s.Y; a.Seen = s.Seen; }
                double ahead = Math.Min(0.07, t - s.Seen), x = s.X + a.VX * ahead, y = s.Y + a.VY * ahead, off = Math.Sqrt((x - a.X) * (x - a.X) + (y - a.Y) * (y - a.Y)) / Math.Max(0.01, s.Size), go = 1 - Math.Exp(-dt * (8 + 40 * Math.Min(1, off * 2)));
                a.X += (x - a.X) * go; a.Y += (y - a.Y) * go; a.Size += (s.Size - a.Size) * (1 - Math.Exp(-dt * 8));
                now.Add(new HandSpot { Id = s.Id, Size = a.Size * f.Zoom, Seen = s.Seen, X = Math.Max(0.03, Math.Min(0.97, (a.X - f.X) * f.Zoom + 0.5)), Y = Math.Max(0.03, Math.Min(0.97, (a.Y - f.Y) * f.Zoom + 0.5)) });
            }
            foreach (int id in all.Keys.Where(k => t - all[k].Seen > 3).ToList()) all.Remove(id); return now.ToArray();
        }
    }

    // Looks for hands on its own thread, so the picture never waits for it.
    class HandFinder : IDisposable
    {
        readonly AutoResetEvent work = new AutoResetEvent(false); readonly Thread thread; byte[] seen; int width, height; double taken, last = -1; volatile bool busy, closed; volatile string problem;
        volatile HandSpot[] spots = new HandSpot[0]; readonly Queue<Made> made = new Queue<Made>();
        public HandSpot[] Latest { get { return spots; } }
        public string Problem { get { return problem; } }
        public Made Take() { lock (made) return made.Count > 0 ? made.Dequeue() : null; }

        public HandFinder() { thread = new Thread(Look) { IsBackground = true, Name = "Hand finder", Priority = ThreadPriority.BelowNormal }; thread.Start(); }

        // Called for every picture; takes a copy when it's ready for another. Without a hand in view it looks less often.
        public void Offer(byte[] px, int w, int h, double t)
        {
            if (busy || problem != null || t - last < (spots.Length > 0 ? 0.03 : 0.09)) return;
            int by = w > 1920 ? 2 : 1, W = w / by, H = h / by; if (seen == null || width != W || height != H) { seen = new byte[W * H * 4]; width = W; height = H; }
            if (by == 1) System.Buffer.BlockCopy(px, 0, seen, 0, seen.Length); else FaceFinder.Halve(px, w, seen, W, H);
            last = taken = t; busy = true; work.Set();
        }

        void Look()
        {
            try { Run(); }
            catch (Exception e) { problem = "Hand gestures aren't available on this PC. (" + e.Message.Trim() + ")"; spots = new HandSpot[0]; }
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        void Run()
        {
            using (var model = new HandModel())
            {
                var search = new Search(model);
                while (true) { work.WaitOne(); if (closed) return; var now = new List<Made>(); spots = search.Next(seen, width, height, taken, now); if (now.Count > 0) lock (made) foreach (var m in now) made.Enqueue(m); busy = false; }
            }
        }
        public void Dispose() { closed = true; work.Set(); }

        // Separate from the thread, so it can be tested on its own.
        public class Search
        {
            readonly HandModel model; readonly GestureSense sense = new GestureSense(); List<FoundHand> hands = new List<FoundHand>(); int part; double searched = -9;
            public List<FoundHand> Hands { get { return hands; } }
            public Search(HandModel model) { this.model = model; }

            public HandSpot[] Next(byte[] px, int w, int h, double t, List<Made> made)
            {
                // A known hand is looked for where it just was. Only now and then is the whole picture searched for others.
                var now = new List<FoundHand>(); foreach (var f in hands) { var j = model.Joints(px, w, h, HandModel.Next(f), 0.6); if (j != null) Add(now, j); }
                if (now.Count == 0 || now.Count == 1 && t - searched > 0.25)
                {
                    // All of it at once finds near hands; the left, middle and right on their own find smaller ones.
                    searched = t; double small = Math.Min(w, h); double[] middles = { w / 2.0, small / 2, w / 2.0, w - small / 2 };
                    for (int look = 0; look < 2 && now.Count < 2; look++)
                    {
                        int turn = part++ % 4; foreach (var p in model.Palms(px, w, h, middles[turn], h / 2.0, turn == 0 ? Math.Max(w, h) : small, 0.5)) { if (now.Count == 2) break; var j = model.Joints(px, w, h, p, 0.7); if (j != null) Add(now, j); }
                    }
                }
                hands = now; var spots = new List<HandSpot>(); double shape = w / (double)h;
                foreach (var f in now)
                {
                    double size = Gestures.Size(f) / h, x, y; var g = size < 0.045 ? Gesture.None : Gestures.Read(f); Gestures.Spot(f, Gesture.None, out x, out y); int id = sense.See(x / w, y / h, size, g, t, shape, made);
                    Gestures.Spot(f, g, out x, out y); spots.Add(new HandSpot { Id = id, X = x / w, Y = y / h, Size = size, Seen = t });
                }
                return spots.ToArray();
            }
            static void Add(List<FoundHand> all, FoundHand j)
            {
                // Two looks can end up on the same hand; hands that touch are still two.
                foreach (var o in all) { double d = 0; for (int i = 0; i < 21; i++) d += Math.Sqrt(Math.Pow(o.X[i] - j.X[i], 2) + Math.Pow(o.Y[i] - j.Y[i], 2)); if (d / 21 < Gestures.Size(o) * 0.35) return; } all.Add(j);
            }
        }
    }
}
