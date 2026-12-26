// Checks backgrounds with drawn pictures only, so no picture of anyone is needed. Nothing is added to the user's own.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Deskside
{
    static class BackgroundTests
    {
        static int[] Dot(byte[] px, int w, int x, int y) { int i = (y * w + x) * 4; return new int[] { px[i], px[i + 1], px[i + 2] }; }
        static void Must(bool ok, string otherwise) { if (!ok) throw new Exception(otherwise); }

        // Someone very simple: a head, hair and shoulders.
        static byte[] Someone(int w, int h)
        {
            var px = new byte[w * h * 4];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                double u = (x - w / 2.0) / h, v = y / (double)h; Func<double, double, double, double, bool> oval = (cx, cy, rx, ry) => (u - cx) * (u - cx) / rx / rx + (v - cy) * (v - cy) / ry / ry < 1;
                int c = 0x8FA0A8; if (oval(0, 0.98, 0.4, 0.34) || Math.Abs(u) < 0.07 && v > 0.5 && v < 0.75) c = 0x2A3F66; if (Math.Abs(u) < 0.065 && v > 0.5 && v < 0.7) c = 0xB98A70; if (oval(0, 0.36, 0.165, 0.215)) c = 0x32261E; if (oval(0, 0.41, 0.13, 0.18)) c = 0xD6AA8E;
                if (oval(-0.05, 0.38, 0.022, 0.012) || oval(0.05, 0.38, 0.022, 0.012)) c = 0x2D1E19; if (oval(0, 0.5, 0.045, 0.012)) c = 0xA0504B; if (oval(0, 0.445, 0.014, 0.02)) c = 0xC08F76;
                int i = (y * w + x) * 4; px[i] = (byte)c; px[i + 1] = (byte)(c >> 8); px[i + 2] = (byte)(c >> 16); px[i + 3] = 255;
            }
            return px;
        }

        public static void Run(Action<string, Func<string>> check, StringBuilder log)
        {
            foreach (var each in Places.Still.Concat(Places.Moving))
            {
                var place = each;
                check("background: " + place.Name, delegate
                {
                    var a = new Pic(160, 90); var b = new Pic(160, 90); if (place.Stage != null) { var draw = place.Stage(160, 90); draw(a.Px, 3); draw(b.Px, 4.5f); } else { var shade = place.Make(); Places.Draw(shade, a.Px, 160, 90, 3); Places.Draw(shade, b.Px, 160, 90, 4.5f); } int kinds = 0; var seen = new bool[4096];
                    for (int i = 0; i < a.Px.Length; i += 4) { int k = a.Px[i] >> 4 | a.Px[i + 1] >> 4 << 4 | a.Px[i + 2] >> 4 << 8; if (!seen[k]) { seen[k] = true; kinds++; } }
                    bool moved = !a.Px.SequenceEqual(b.Px); Must(kinds > 8, "looks empty"); Must(moved == place.Moves, place.Moves ? "doesn't move" : "moves"); return null;
                });
            }
            check("background names are all different", delegate
            {
                var all = Backdrops.Simple.Concat(Places.Still.Concat(Places.Moving).Select(p => p.Name)).ToList(); Must(all.Distinct().Count() == all.Count, "some are the same"); Must(all.All(n => Backdrops.Known(n) == n), "some aren't known"); return null;
            });
            check("every background is in one category, moving ones apart", delegate
            {
                var year = Places.Sets.SelectMany(s => s.Value).ToList(); var moving = new HashSet<string>(Places.Moving.Select(p => p.Name)); foreach (var p in Places.Still.Concat(Places.Moving)) Must(year.Count(n => n == p.Name) + (Occasions.Has(p.Name) ? 1 : 0) == 1, p.Name + " is in no category or in more than one");
                foreach (var s in Places.Sets) foreach (string n in s.Value) { Must(Backdrops.Known(n) == n, n + " isn't known"); Must(moving.Contains(n) == s.Key.StartsWith("Animated"), n + " is in the wrong category"); } return null;
            });
            check("unknown and unsafe backgrounds are ignored", delegate
            {
                foreach (string k in new[] { null, "", "Nope", "mine:", "mine:gone.png", "mine:..\\Deskside.exe", "mine:C:\\Windows\\win.ini" }) Must(Backdrops.Known(k) == null, k + " was accepted"); return null;
            });
            check("person is kept and the room replaced", delegate
            {
                foreach (var size in new[] { new[] { 1280, 720 }, new[] { 640, 480 }, new[] { 720, 1280 }, new[] { 1920, 1080 } })
                {
                    int w = size[0], h = size[1]; var px = Someone(w, h); var was = (byte[])px.Clone(); using (var behind = new Behind())
                    {
                        behind.Apply(px, w, h, "Green screen", 1); for (int n = 0; n < 500 && Dot(px, w, w / 20, h / 4)[1] < 100; n++) { System.Threading.Thread.Sleep(20); px = (byte[])was.Clone(); behind.Apply(px, w, h, "Green screen", 1.1 + n / 30.0); }
                        Must(behind.Problem == null, behind.Problem); int[] room = Dot(px, w, w / 20, h / 4), face = Dot(px, w, w / 2, (int)(h * 0.42)), had = Dot(was, w, w / 2, (int)(h * 0.42));
                        Must(room[1] > 150 && room[2] < 40, w + "x" + h + ": the room still shows " + string.Join(",", room)); Must(Enumerable.Range(0, 3).All(c => Math.Abs(face[c] - had[c]) < 12), w + "x" + h + ": the face changed " + string.Join(",", face));
                    }
                }
                return null;
            });
            check("no background leaves the picture alone", delegate
            {
                var px = Someone(640, 360); var was = (byte[])px.Clone(); using (var behind = new Behind()) { behind.Apply(px, 640, 360, null, 1); behind.Apply(px, 640, 360, "Soft blur", 1.1); behind.Apply(was, 640, 360, null, 1.2); } Must(was.SequenceEqual(Someone(640, 360)), "it changed"); return null;
            });
            check("a file that can't be shown hides the room", delegate
            {
                var px = Someone(640, 360); using (var behind = new Behind())
                {
                    for (int n = 0; n < 500 && behind.Problem == null; n++) { px = Someone(640, 360); behind.Apply(px, 640, 360, "mine:gone.png", 1 + n / 30.0); System.Threading.Thread.Sleep(20); }
                    var room = Dot(px, 640, 30, 90); Must(behind.Problem != null, "it doesn't say so"); Must(room.Max() < 60, "the room shows " + string.Join(",", room)); return null;
                }
            });
        }
    }
}
