// More still backgrounds: plain ones, rooms and views. Like the others, each is a formula for the colour of a spot.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Deskside
{
    static partial class Places
    {
        // ---- tools

        // How far outside a box with round corners a spot is; less than nothing inside.
        static float Box(float x, float y, float mx, float my, float hw, float hh, float r) { float dx = Abs(x - mx) - hw + r, dy = Abs(y - my) - hh + r, ox = Math.Max(dx, 0), oy = Math.Max(dy, 0); return Root(ox * ox + oy * oy) + Math.Min(Math.Max(dx, dy), 0) - r; }
        static float Ball(float x, float y, float mx, float my, float r) { x -= mx; y -= my; return Root(x * x + y * y) - r; }
        static float Stroke(float x, float y, float ax, float ay, float bx, float by) { float ux = bx - ax, uy = by - ay, k = ((x - ax) * ux + (y - ay) * uy) / (ux * ux + uy * uy + 1e-9f); k = k < 0 ? 0 : k > 1 ? 1 : k; x -= ax + ux * k; y -= ay + uy * k; return Root(x * x + y * y); }
        // Fine unevenness that doesn't show the seams of its tile.
        static float Grain(float x, float y, float k) { return 0.5f * (Fog(x * k * 0.83f + y * k * 0.56f, y * k * 0.83f - x * k * 0.56f) + Fog(x * k * 1.27f - y * k * 0.41f + 0.37f, y * k * 1.27f + x * k * 0.41f)); }
        static float In(float d, float soft = 0.0015f) { return Ease(soft, -soft, d); }
        static float Bell(float x) { return Exp(-x * x); }

        // ---- plain

        // A sheet of paper in a photo studio, with one soft light on it.
        static Shade Studio(int dark, int light, float mottled = 0)
        {
            V d = new V(dark), l = new V(light);
            return (x, y, t) =>
            {
                float dx = x - 0.98f, dy = y - 0.4f, near = Exp(-(dx * dx * 1.5f + dy * dy * 2.2f)); V c = Mix(d, l, near * 0.98f);
                if (mottled > 0) { float a = Fog(x * 0.55f + 0.2f, y * 0.7f), b = Fog(x * 1.5f + a * 0.5f, y * 1.7f + 0.4f), brush = Fog(x * 2.2f + y * 1.4f, y * 5 - x * 2); c *= 1 + mottled * ((a - 0.5f) * 0.9f + (b - 0.5f) * 0.6f + (brush - 0.5f) * 0.22f); }
                return c * (1 - 0.1f * Ease(0.72f, 1.02f, y));
            };
        }

        static Shade Graphite()
        {
            return (x, y, t) =>
            {
                float s = x * 0.8f + y * 0.6f, brush = Fog(x * 0.12f, y * 14) - 0.5f; V c = Mix(0x15171B, 0x3B4048, 0.5f + 0.5f * Sin(s * 3.1f + 0.6f)) * (1 + 0.14f * brush);
                float edge = x * 0.86f + y * 0.5f - 1.16f; c *= edge > 0 ? 0.78f + 0.22f * Ease(0, 0.12f, edge) : 1; return c + new V(0.25, 0.3, 0.4) * (0.32f * Exp(-Abs(edge) * 260) + 0.1f * (edge < 0 ? Exp(edge * 12) : 0));
            };
        }

        static Shade Linen()
        {
            return (x, y, t) =>
            {
                const float thread = 0.0052f; float u = x / thread + (Fog(x * 0.4f, y * 1.5f) - 0.5f) * 1.6f, v = y / thread + (Fog(x * 1.5f, y * 0.4f + 0.5f) - 0.5f) * 1.6f; int i = Floor(u), j = Floor(v); bool over = (i + j & 1) == 0; float a = u - i - 0.5f, b = v - j - 0.5f;
                float round = over ? 1 - 2.3f * a * a - 0.7f * b * b : 1 - 2.3f * b * b - 0.7f * a * a, tone = over ? Rnd(i, j / 9, 1) : Rnd(i / 9, j, 2); float dx = x - 0.9f, dy = y - 0.35f, light = 0.72f + 0.36f * Exp(-(dx * dx + dy * dy) * 1.3f);
                return Mix(0xB9A98F, 0xE9DFCC, 0.3f + 0.5f * tone + 0.25f * (Fog(x * 0.8f, y * 0.8f) - 0.5f)) * (light * (0.62f + 0.42f * round));
            };
        }

        static Shade Marble(int stone, int cloudy, int vein, float strong)
        {
            V s = new V(stone), c2 = new V(cloudy), v = new V(vein);
            return (x, y, t) =>
            {
                float a = Fog(x * 0.35f, y * 0.35f), b = Fog(x * 0.35f + 0.4f, y * 0.35f + 0.7f), u = x * 0.5f + y * 0.32f + a * 0.55f, w = y * 0.42f - x * 0.18f + b * 0.55f; V c = Mix(s, c2, Ease(0.35f, 0.85f, Fog(u * 0.9f, w * 0.9f)) * 0.75f);
                float one = Abs(Fog(u * 0.55f, w * 0.55f) - 0.5f), two = Abs(Fog(u * 1.2f + 0.3f, w * 1.2f + 0.1f) - 0.52f), three = Abs(Fog(u * 0.42f + 0.62f, w * 0.5f + 0.2f) - 0.47f), wide = 0.3f + 1.2f * Fog(x * 1.1f, y * 1.1f + 0.3f);
                c = Mix(c, v, strong * (0.85f * Exp(-one * 210 / wide) + 0.22f * Exp(-one * 26)) * Ease(0.25f, 0.55f, b)); c = Mix(c, v, strong * 0.45f * Exp(-two * 190 / wide) * Ease(0.4f, 0.65f, a)); c = Mix(c, v, strong * 0.7f * Exp(-three * 300 / wide));
                return c * (0.9f + 0.14f * Exp(-((x - 0.7f) * (x - 0.7f) + (y - 0.3f) * (y - 0.3f)) * 1.5f));
            };
        }

        static Shade Concrete()
        {
            return (x, y, t) =>
            {
                float a = Fog(x * 0.6f, y * 0.6f), b = Grain(x, y, 2.6f), fine = Grain(x, y, 9), run = Fog(x * 3.5f, y * 0.22f); V c = Mix(0x83817E, 0xB7B4AF, 0.18f + 0.5f * a + 0.25f * b + 0.18f * run) * (0.94f + 0.12f * fine);
                float px = Part(x / 0.593f), py = Part(y / 0.5f), sx = Math.Min(px, 1 - px) * 0.593f, sy = Math.Min(py, 1 - py) * 0.5f, seam = Math.Min(sx, sy); c *= 1 - 0.5f * Ease(0.0032f, 0.0008f, seam); c *= 1 + 0.12f * Ease(0.007f, 0.004f, Math.Min(Math.Abs(px * 0.593f - 0.004f), 0.5f)) * (seam > 0.003f ? 1 : 0);
                // The round marks the moulds leave.
                float hx = Abs(px - 0.5f) * 0.593f - 0.19f, hy = Abs(py - 0.5f) * 0.5f - 0.15f, h = Root(hx * hx + hy * hy); c *= 1 - 0.55f * Ease(0.0105f, 0.0085f, h) * (0.65f + 0.35f * Ease(0.008f, -0.008f, hy)); if (h > 0.0105f && h < 0.013f) c *= 1.06f;
                for (int k = 0; k < 2; k++) { float cell = 0.034f + k * 0.021f; int i = Floor(x / cell), j = Floor(y / cell); if (Rnd(i, j, 50 + k) > 0.8f) { float dx = Part(x / cell) - 0.3f - 0.4f * Rnd(i, j, 52), dy = Part(y / cell) - 0.3f - 0.4f * Rnd(i, j, 53); c *= 1 - 0.4f * Ease(0.075f, 0.03f, Root(dx * dx + dy * dy)); } }
                // Daylight falling across it.
                float s = x - y * 0.55f; return c * new V(1.02, 1, 0.97) * (0.62f + 0.46f * Ease(0.15f, 0.75f, s) * Ease(1.75f, 1.05f, s) + 0.1f * (1 - y));
            };
        }

        static Shade Terrazzo()
        {
            var tones = new[] { 0xC96F4A, 0xE2A76F, 0x4F6F64, 0x2F4858, 0xD9B8A0, 0x8E5B4B, 0xF0D9B5, 0x7D94A0 };
            return (x, y, t) =>
            {
                V c = new V(0xEFE8DE) * (0.96f + 0.06f * Grain(x, y, 6));
                for (int layer = 0; layer < 3; layer++)
                {
                    float cell = new[] { 0.021f, 0.044f, 0.083f }[layer], gx = x / cell + layer * 0.37f, gy = y / cell + layer * 0.61f; int cx = Floor(gx), cy = Floor(gy);
                    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                    {
                        int k = cx + i, m = cy + j; float dx = gx - k - 0.5f - 0.45f * (Rnd(k, m, 61) - 0.5f), dy = gy - m - 0.5f - 0.45f * (Rnd(k, m, 62) - 0.5f); if (dx * dx + dy * dy > 0.56f || Rnd(k, m, 60 + layer) > 0.4f - 0.06f * layer) continue; float a = Tau * Rnd(k, m, 63), far = -9;
                        for (int e = 0; e < 5; e++) { float b = a + e * Tau / 5 + 0.7f * (Rnd(k, m, 70 + e) - 0.5f); far = Math.Max(far, dx * Sin(b + 1.5708f) + dy * Sin(b) - 0.2f - 0.22f * Rnd(k, m, 80 + e)); }
                        c = Mix(c, new V(tones[(int)(Rnd(k, m, 64) * 8)]) * (0.9f + 0.2f * Grain(x, y, 5)), Ease(0.03f, -0.03f, far));
                    }
                }
                float lx = x - 0.7f, ly = y - 0.3f; return c * (0.8f + 0.2f * Exp(-(lx * lx + ly * ly) * 1.1f));
            };
        }

        // Shapes cut from paper, each with a soft shadow on the one below.
        static Shade Arches()
        {
            var rings = new[] { 0xB5533C, 0xD98B5F, 0xEBC196, 0xF4E3CB, 0x7F8F78 };
            return (x, y, t) =>
            {
                float paper = 0.97f + 0.06f * Grain(x, y, 7), lx = x - 0.6f, ly = y - 0.2f; V c = Mix(0xE4D3BC, 0xF6ECDD, Exp(-(lx * lx + ly * ly) * 1.2f));
                float sun = Ball(x, y, 0.36f, 0.3f, 0.13f); c = Mix(c * (1 - 0.2f * Ease(0.03f, 0, Ball(x, y, 0.366f, 0.31f, 0.13f))), new V(0xE0A458), In(sun));
                for (int side = 0; side < 2; side++) for (int i = 0; i < 5; i++)
                {
                    float r = (side == 0 ? 0.36f : 0.23f) - i * (side == 0 ? 0.062f : 0.041f), mx = side == 0 ? 1.4f : 0.2f, my = side == 0 ? 0.62f : 0.86f; Func<float, float, float> arch = (u, v) => v < my ? Ball(u, v, mx, my, r) : Abs(u - mx) - r; float d = arch(x, y), s = arch(x - 0.004f, y - 0.01f);
                    c = Mix(c * (1 - 0.24f * Ease(0.022f, -0.004f, s)), new V(rings[side == 0 ? i : 4 - i]), In(d));
                }
                float hill = 0.93f + 0.03f * Sin(x * 2.6f + 1); c *= 1 - 0.25f * Ease(hill - 0.035f, hill, y); if (y > hill) c = new V(0x5E7263); return c * paper;
            };
        }

        static Shade Triangles()
        {
            return (x, y, t) =>
            {
                const float size = 0.15f; float gy = y / size, gx = x / size - gy * 0.5f; int i = Floor(gx), j = Floor(gy); float u = gx - i, v = gy - j; bool up = u + v > 1; float mx = (i + (up ? 0.67f : 0.33f) + (j + (up ? 0.67f : 0.33f)) * 0.5f) * size, my = (j + (up ? 0.67f : 0.33f)) * size, h = Rnd(i, j, up ? 91 : 90);
                V c = Mix(Mix(new V(0x0E2A47), new V(0x1F8A9E), Ease(0, 1.1f, mx * 0.75f + (h - 0.5f) * 0.3f)), Mix(new V(0x3B1C5A), new V(0xE0607E), Ease(0.5f, 1.8f, mx)), Ease(0.2f, 1.05f, my + (Fog(mx * 0.4f, my * 0.4f) - 0.5f) * 0.6f)); c *= 0.78f + 0.4f * h + (up ? 0.1f : 0) + 0.12f * (up ? u + v - 1.4f : 0.5f - u - v);
                float edge = Math.Min(Math.Min(up ? 1 - u : u, up ? 1 - v : v), Abs(u + v - 1) * 0.7f) * size; return c + new V(0.1, 0.12, 0.14) * Ease(0.0022f, 0.0004f, edge);
            };
        }

        // Hills cut from paper. They sway a little when time passes.
        static Shade PaperHills(int[] tones, float pace)
        {
            var all = tones.Select(c => new V(c)).ToArray(); int many = all.Length;
            Shade sky = (x, y, t) => { V c = all[0]; float sx = x - 1.3f, sy = y - 0.25f, sun = Root(sx * sx + sy * sy); c = Mix(c, all[1], 0.55f * Exp(-sun * 3)); return Mix(c * (1 - 0.12f * Ease(0.125f, 0.1f, sun)), new V(0xFFF3DC), In(sun - 0.095f)); }; if (pace > 0) sky = Bake(960, 540, sky);
            var lines = Across(many, (i, x, t) => 0.2f + 0.76f * i / many + 0.052f * Sin(x * (2.1f + 0.35f * i) + i * 2.3f + t * pace * (0.6f + 0.13f * i)) + 0.026f * Sin(x * (4.7f - 0.3f * i) + i * 1.1f - t * pace * 0.8f));
            return (x, y, t) =>
            {
                float part; int column = Column(x, out part) * many; var at = lines(t); int from = many - 1; while (from > 0 && y - Between(at, column + from, many, part) < 0.0012f) from--;   // the nearest that covers the rest
                V c = from == 0 ? sky(x, y, 0) : new V();
                for (int i = Math.Max(1, from); i < many; i++)
                {
                    float d = y - Between(at, column + i, many, part); if (d < -0.07f) continue;
                    if (d < 0.0012f) c *= 1 - 0.34f * Exp(d * 46) * Ease(-0.07f, -0.05f, d); if (d > -0.0012f) c = Mix(c, all[i] * (1.05f - 0.22f * Ease(0, 0.3f, d)) + new V(0.06, 0.06, 0.06) * Exp(-d * 320), Ease(-0.0012f, 0.0012f, d));
                }
                return c * (0.975f + 0.05f * Grain(x, y, 6));
            };
        }

        // ---- rooms

        static V Wood(float x, float y, int dark, int light) { float g = Fog(x * 0.32f, y * 5.5f), f = Fog(x * 0.9f + 0.3f, y * 19); return Mix(dark, light, 0.12f + 0.6f * g + 0.32f * f); }
        // A plant with long leaves coming from one place. Gives how much a spot is covered, and lightens each leaf's middle.
        static V Plant(V c, float x, float y, float px, float py, float size, int k, int many, int dark, int light)
        {
            if (Abs(x - px) > size * 1.15f || y > py + size * 0.2f || y < py - size * 1.2f) return c;
            for (int i = 0; i < many; i++)
            {
                float a = -1.57f + (i / (many - 1f) - 0.5f) * 2.7f + 0.2f * (Rnd(i, k, 1) - 0.5f), cs = Sin(a + 1.5708f), sn = Sin(a), reach = size * (0.72f + 0.4f * Rnd(i, k, 2)), dx = x - px, dy = y - py, along = (dx * cs + dy * sn) / reach; if (along < 0 || along > 1) continue;
                float off = -dx * sn + dy * cs; off -= along * along * reach * 0.42f * (cs > 0 ? 1 : -1) * (0.4f + Abs(cs)); float wide = size * 0.085f * Sin(Root(along) * 3.1416f) * (0.8f + 0.5f * Rnd(i, k, 3)) + size * 0.006f, d = Abs(off) - wide; if (d > 0.003f) continue;
                V leaf = Mix(dark, light, 0.2f + 0.55f * Rnd(i, k, 4) + 0.3f * along) * (off > 0 ? 0.82f : 1.05f) + new V(0.09, 0.11, 0.05) * Ease(size * 0.012f, 0, Abs(off)); c = Mix(c, leaf, In(d));
            }
            return c;
        }

        static Shade Shelves()
        {
            var books = new[] { 0xD9CBB8, 0xB98D6B, 0x5F7470, 0xE9E1D5, 0x35495A, 0xC46F55, 0xA7B0A1, 0xF1EAE0 }; const float wide = 0.445f, high = 0.31f;
            return Soft(960, 540, 3, (x, y, t) =>
            {
                float lx = x - 0.9f, ly = y + 0.05f; V light = new V(1.03, 0.99, 0.93) * (0.74f + 0.4f * Exp(-(lx * lx * 0.8f + ly * ly) * 1.1f)); float gx = (x + 0.045f) / wide, gy = (y + 0.075f) / high; int i = Floor(gx), j = Floor(gy); float u = (gx - i - 0.5f) * wide, v = (1 - gy + j) * high;
                float side = wide / 2 - Abs(u); V back = Mix(0xCFC4B5, 0xE6DDD0, 0.4f + 0.4f * Fog(x, y)) * (0.72f + 0.28f * Ease(0, 0.06f, side)) * (0.7f + 0.3f * Ease(high, high - 0.1f, v)); if (side < 0.011f || v < 0.022f) return (v < 0.022f && side > 0.011f && v < 0.018f ? Wood(x, y, 0xB48A5F, 0xD9B489) : Wood(y, x, 0xBE9468, 0xE0BD93)) * light;
                float up = v - 0.022f; back *= 1 - 0.28f * Exp(-up * 40); int kind = new[] { 0, 2, 1, 5, 3, 4, 3, 5, 0, 2, 1, 0, 1, 4, 5, 3, 0, 2, 2, 1, 4 }[Math.Min(3, Math.Max(0, j)) * 5 + Math.Min(4, Math.Max(0, i))]; float r = Rnd(i, j, 100); V c = back;
                if (kind == 0 || kind == 3)
                {
                    float from = -wide / 2 + 0.03f, w = 0.026f; int b = Floor((u - from) / w); if (b >= 0 && b < 7 + (int)(r * 3)) { float tall = 0.16f + 0.06f * Rnd(b, i, j + 101), in1 = Part((u - from) / w); if (up < tall) c = new V(books[(int)(Rnd(b, i * 7 + j, 102) * 8)]) * (0.66f + 0.4f * Sin(in1 * 3.14f)) * (Abs(up - tall * 0.78f) < 0.004f ? 1.25f : 1); }
                    float bx = u - 0.11f; c = Mix(c, Mix(0xB65F43, 0xE79A74, 0.5f - bx * 9 + up * 2) , In(Ball(bx, up, 0, 0.045f, 0.045f)));
                }
                else if (kind == 1) { c = Plant(c, u, -up, 0, -0.07f, 0.17f, i + j * 5, 11, 0x23472F, 0x6FA06A); float pot = Math.Max(Abs(u) - 0.046f + up * -0.12f, up - 0.078f); c = Mix(c, Mix(0xCFC8BE, 0xFAF6EF, 0.6f - u * 8), In(pot)); }
                else if (kind == 2)
                {
                    c = Mix(c, new V(0x2F2A27), In(Box(u, up, -0.05f, 0.095f, 0.078f, 0.094f, 0.002f))); c = Mix(c, new V(0xF3EEE6), In(Box(u, up, -0.05f, 0.095f, 0.071f, 0.087f, 0.001f))); float hill = 0.07f + 0.02f * Sin(u * 40); if (Box(u, up, -0.05f, 0.095f, 0.05f, 0.063f, 0) < 0) c = up < hill ? new V(0x56736B) : Ball(u, up, -0.035f, 0.115f, 0.017f) < 0 ? new V(0xD98A58) : new V(0xE7D3B8);
                    float vase = Abs(u - 0.115f) - 0.012f - 0.024f * Bell((up - 0.045f) * 26); c = Mix(c, Mix(0x2F4B57, 0x7FA0A8, 0.5f - (u - 0.115f) * 12), In(Math.Max(vase, up - 0.115f)));
                }
                else if (kind == 4) { for (int b = 0; b < 4; b++) { float w = 0.085f - b * 0.008f, by = 0.013f + b * 0.025f; if (Abs(up - by) < 0.0118f && Abs(u + 0.04f + b * 0.004f) < w) c = new V(books[(b * 3 + i + 8) % 8]) * (0.75f + 0.3f * Ease(-0.012f, 0.01f, up - by)); } float globe = Ball(u, up, 0.11f, 0.075f, 0.05f); c = Mix(c, Mix(0xD9A24A, 0xFFE2A6, 0.5f + (up - 0.075f) * 9), In(globe)); if (Abs(u - 0.11f) < 0.004f && up < 0.03f || Abs(u - 0.11f) < 0.03f && up < 0.007f) c = new V(0x6B5233); }
                else { float glow = Exp(-Ball(u, up, 0, 0.11f, 0) * 9); c += new V(0.2, 0.12, 0.02) * glow; c = Mix(c, new V(0xFFF6E2) * 1.25f, In(Ball(u, up, 0, 0.11f, 0.052f))); if (Abs(u) < 0.022f && up < 0.06f) c = new V(0x3A332E); }
                return c * light;
            });
        }

        static Shade LivingRoom()
        {
            return Soft(960, 540, 4, (x, y, t) =>
            {
                float wx = x - 0.12f, wy = y - 0.35f, day = Exp(-(wx * wx * 1.6f + wy * wy * 1.1f)), lampx = x - 1.52f, lampy = y - 0.3f, glow = Exp(-(lampx * lampx * 5 + lampy * lampy * 4)); V light = new V(0.5, 0.5, 0.54) + new V(0.6, 0.57, 0.52) * day + new V(0.75, 0.48, 0.24) * glow;
                V c = Mix(0xB9B3A6, 0xC9C3B7, Fog(x * 0.6f, y * 0.6f)); float floor = 0.8f; if (y > floor) { float z = 0.2f / (y - 0.55f), u = (x - 0.9f) * z; c = Mix(0x8A6242, 0xB98A60, 0.2f + 0.5f * Fog(z * 0.7f, u * 2.4f) + 0.3f * Rnd(Floor(u * 9), 0, 5)); float rug = Box(x, y, 0.92f, 0.95f, 0.62f, 0.09f, 0.03f); c = Mix(c, Mix(0xD8CDBB, 0xEFE7DA, Fog(x * 4, y * 9)), In(rug)); }
                else { if (y > floor - 0.03f) c = new V(0xE6E1D8); c *= 1 - 0.25f * Ease(floor - 0.12f, floor, y); }
                // Three pictures over the sofa.
                for (int i = 0; i < 3; i++)
                {
                    float px = 0.68f + i * 0.245f, d = Box(x, y, px, 0.25f, 0.098f, 0.13f, 0.002f); c *= 1 - 0.22f * Ease(0.03f, 0, Box(x, y, px + 0.008f, 0.262f, 0.098f, 0.13f, 0.002f)); c = Mix(c, new V(0x8B6846), In(d)); c = Mix(c, new V(0xF4F0E8), In(d + 0.007f)); if (d > -0.028f) continue; float u = x - px, v = y - 0.25f; V art = new V(0xE9DCC6);
                    if (i == 0) { if (Ball(u, v, 0.01f, -0.03f, 0.036f) < 0) art = new V(0xC8674A); if (v > 0.03f + 0.02f * Sin(u * 30)) art = new V(0x5B7568); } else if (i == 1) { float arch = v < 0 ? Ball(u, v, 0, 0, 0) : Abs(u); int ring = (int)(arch / 0.016f); art = ring > 3 ? art : new V(new[] { 0x2F4858, 0xD9A066, 0x2F4858, 0xC8674A }[ring]); } else { art = v > 0.05f ? new V(0x2F4858) : v > 0.01f + 0.02f * Sin(u * 24 + 1) ? new V(0x7D9A94) : art; if (Ball(u, v, -0.02f, -0.045f, 0.02f) < 0) art = new V(0xE0A458); } c = art;
                }
                // The sofa: back, seat, arms, legs, cushions and a throw.
                V cloth = new V(0x5F7470); float weave = 0.92f + 0.16f * Grain(x, y, 7); c *= 1 - 0.45f * Bell((y - 0.845f) * 26) * Ease(0.62f, 0.5f, Abs(x - 0.92f));
                foreach (float lx in new[] { 0.47f, 1.37f }) if (Abs(x - lx) < 0.009f && y > 0.77f && y < 0.84f) c = new V(0x4A3423);
                float back = Box(x, y, 0.92f, 0.6f, 0.44f, 0.13f, 0.045f), seat = Box(x, y, 0.92f, 0.74f, 0.47f, 0.055f, 0.022f), split = Abs(Abs(x - 0.92f) - 0.0f); c = Mix(c, cloth * (weave * (1.02f - 0.5f * Ease(0.52f, 0.7f, y)) * (1 - 0.3f * Exp(-split * 130))), In(back)); c = Mix(c, cloth * (weave * (1.18f - 0.45f * Ease(0.7f, 0.79f, y)) * (1 - 0.3f * Exp(-split * 130))), In(seat));
                foreach (int s in new[] { -1, 1 }) { float ax = 0.92f + s * 0.465f; c = Mix(c, cloth * (weave * (1.12f - 0.42f * Ease(0.58f, 0.8f, y)) * (0.9f + 0.25f * Bell((x - ax) * 22))), In(Box(x, y, ax, 0.69f, 0.058f, 0.108f, 0.038f))); }
                Func<float, float, float, int, V> pad = (px, py, turn, tone) => { float u = (x - px) + (y - py) * turn, v = (y - py) - (x - px) * turn, d = Box(u, v, 0, 0, 0.074f, 0.07f, 0.02f) + 0.012f * (Abs(u) + Abs(v)) * 0; return Mix(c, new V(tone) * (weave * (1.08f - 0.35f * Ease(-0.02f, 0.07f, v))), In(d, 0.002f)); }; c = pad(0.58f, 0.63f, 0.18f, 0xC98A5B); c = pad(0.69f, 0.65f, -0.12f, 0xEDE3D2); c = pad(1.26f, 0.64f, -0.2f, 0xE3C7A2);
                // A floor lamp, and a plant by the window.
                if (Abs(x - 1.52f) < 0.0045f && y > 0.36f && y < 0.86f) c = new V(0x2A2624); if (Ball(x, (y - 0.862f) * 4 + 0, 1.52f, 0, 0.07f) < 0) c = new V(0x2A2624); float shade = Math.Max(Abs(x - 1.52f) - 0.065f - (y - 0.24f) * 0.26f, Abs(y - 0.3f) - 0.075f); V lit = c * light; if (shade < 0.002f) lit = Mix(lit, new V(1.15, 0.88, 0.58) * (0.86f + 0.3f * Bell((y - 0.31f) * 12)), In(shade));
                V plant = Plant(lit, x, y, 0.2f, 0.67f, 0.33f, 3, 13, 0x1E3D2B, 0x6D9C68); float pot = Math.Max(Abs(x - 0.2f) - 0.07f + (y - 0.66f) * 0.12f, Abs(y - 0.76f) - 0.1f); return Mix(plant, Mix(0xB9B1A5, 0xF3EDE4, 0.72f - (x - 0.2f) * 5) * 0.95f, In(pot));
            });
        }

        // A long office with windows down the left and lines of light in the ceiling, well out of focus.
        static Shade Office()
        {
            return Soft(640, 360, 6, (x, y, t) =>
            {
                const float vx = 1.06f, vy = 0.47f; float dx = x - vx, dy = y - vy, left = -dx / 1.06f, right = dx / 0.72f, up = -dy / 0.47f, down = dy / 0.53f, far = Math.Max(Math.Max(left, right), Math.Max(up, down)), z = 1 / Math.Max(far, 0.13f); V c;
                if (far < 0.13f) c = Mix(0xDCE6EC, 0xBFD0DA, y * 2) * 1.05f;
                else if (far == up) { float u = dx * z, line = Math.Min(Abs(u + 0.35f), Abs(u - 0.28f)); c = new V(0xD5D9DB) * (0.72f + 0.2f / z); if (line < 0.045f && Part(z * 0.9f) < 0.78f) c = new V(1.35, 1.33, 1.26); }
                else if (far == left) { float v = dy * z; bool bar = Part(z * 1.15f) < 0.09f || Abs(v + 0.13f) < 0.012f || v > 0.42f; V sky = Mix(Mix(0x9CC8EE, 0xF3F8FB, Ease(-0.45f, 0.1f, v)), new V(0x7E97A4), Ease(0.1f, 0.13f, v + 0.12f * Rnd(Floor(z * 6), 4))); c = bar ? new V(0x6A7075) : sky * 1.18f; }
                else if (far == right) { float v = dy * z; c = Mix(0xE9E7E2, 0xC9CBCB, Ease(-0.4f, 0.5f, v)) * (0.78f + 0.12f * Part(z * 0.6f)); if (Part(z * 0.6f) > 0.3f && Part(z * 0.6f) < 0.72f && v > -0.28f && v < 0.12f) c = new V(new[] { 0x2F6F8F, 0xE08E45, 0x4F8A6B }[Floor(z * 0.6f) % 3]) * 0.95f; }
                else { float u = dx * z; c = Mix(0x8F9AA0, 0xB5BDC0, Fog(u, z * 0.5f)); c += new V(0.42, 0.46, 0.5) * Ease(-0.1f, -0.9f, u) * 0.6f; }
                // Desks with screens, nearer ones larger.
                for (int i = 5; i >= 0; i--) for (int s = 0; s < 2; s++)
                {
                    float k = 0.17f * (float)Math.Pow(1.5, 5 - i), mx = vx + (s == 0 ? -0.36f : 0.36f) * k * 1.5f, my = vy + 0.33f * k; if (k > 0.95f) continue; if (Box(x, y, mx, my, 0.2f * k, 0.016f * k, 0) < 0) c = new V(0xE4CDAE); else if (Abs(Abs(x - mx) - 0.18f * k) < 0.008f * k && y > my && y < my + 0.24f * k) c = new V(0x4C5256);
                    if (Box(x, y, mx - 0.04f * k, my - 0.09f * k, 0.085f * k, 0.055f * k, 0) < 0) c = new V(0x2B3238); if (Box(x, y, mx + 0.12f * k, my + 0.07f * k, 0.055f * k, 0.1f * k, 0.03f * k) < 0) c = new V(s == 0 ? 0x3D6A7D : 0xD27C4A);
                }
                c = Plant(c, x, y, 1.56f, 0.74f, 0.4f, 8, 13, 0x1F4A30, 0x77AB6E); if (Abs(x - 1.56f) < 0.085f && y > 0.72f) c = new V(0xE8E6E1) * (1.05f - (x - 1.47f) * 1.5f); return c;
            });
        }

        static Shade Cafe()
        {
            var lamps = new List<Lamp>(); for (int i = 0; i < 9; i++) lamps.Add(new Lamp { X = 0.1f + i * 0.2f, Y = 0.2f + 0.075f * (i & 1), Size = 0.05f + 0.016f * Rnd(i, 1), Bright = 1.1f, Colour = new V(1, 0.7, 0.36) });
            for (int i = 0; i < 26; i++) lamps.Add(new Lamp { X = Rnd(i, 3) * Wide, Y = 0.31f + 0.06f * Rnd(i, 4), Size = 0.007f + 0.009f * Rnd(i, 5), Bright = 0.3f + 0.35f * Rnd(i, 6), Colour = Mix(0xFFA04D, 0xFFE2B8, Rnd(i, 7)) }); var near = Near(lamps);
            var room = Soft(640, 360, 5, (x, y, t) =>
            {
                float warm = 0; for (int i = 0; i < 9; i++) { float dx = x - 0.1f - i * 0.2f, dy = y - 0.2f - 0.075f * (i & 1); warm += Exp(-(dx * dx + dy * dy) * 16); } V light = new V(0.36, 0.31, 0.3) + new V(0.9, 0.6, 0.36) * Math.Min(0.95f, warm); V c = Mix(0x4C3A32, 0x6E5444, Fog(x * 2, y * 2));
                if (y > 0.3f && y < 0.63f) { float row = (y - 0.3f) / 0.11f; int j = Floor(row); float v = 1 - row + j, u = x / 0.036f; int i = Floor(u); float tall = 0.42f + 0.4f * Rnd(i, j, 11), wide = v < tall * 0.62f ? 0.36f : 0.14f; c = new V(0x2A1D17); if (v < 0.1f) c = Wood(x, y, 0x6B4426, 0xA0703F); else if (v < tall && Abs(u - i - 0.5f) < wide && Rnd(i, j, 13) > 0.12f) c = new V(new[] { 0x3F6B4B, 0x8C4A24, 0xD8C6A2, 0x2D4A57, 0xB9772F, 0x7A2F2A }[(int)(Rnd(i, j, 12) * 6)]) * 1.1f; }
                if (y > 0.7f) { c = y < 0.735f ? Wood(x, y, 0xA06B3C, 0xD6A066) * 1.1f : Mix(0x26363A, 0x35494D, Fog(x, y)) * (Part(x / 0.15f) < 0.05f ? 0.6f : 1); } foreach (float mx in new[] { 0.28f, 0.72f, 1.3f }) { if (Abs(x - mx) < 0.07f && Abs(y - 0.815f) < 0.014f) c = new V(0xC98F55); if (Abs(x - mx) < 0.0065f && y > 0.82f) c = new V(0x15100D); }
                if (Box(x, y, 1.02f, 0.63f, 0.13f, 0.075f, 0.012f) < 0) c = Mix(0x9AA3A8, 0xE8ECEE, Ease(0.7f, 0.56f, y)) * (Part((x - 1.02f) / 0.09f + 0.5f) < 0.08f ? 0.5f : 0.9f); for (int i = 0; i < 9; i++) if (Abs(x - 0.1f - i * 0.2f) < 0.002f && y < 0.2f) c = new V(0x0E0B0A); return c * light;
            });
            return (x, y, t) => room(x, y, 0) + Lamps(near, x, y, 0) * 0.68f;
        }

        static Shade Shoji()
        {
            return (x, y, t) =>
            {
                if (y > 0.9f) { float z = 0.1f / (y - 0.8f), u = (x - 0.89f) * z; V mat = Mix(0xA99B62, 0xD0C489, 0.3f + 0.4f * Fog(u * 0.4f, z * 6) + 0.25f * Fog(u * 14, z)); mat = Mix(mat, new V(0x4A5638), 0.8f * Ease(0.012f, 0.005f, Abs(Part(u * 1.6f + 0.5f) - 0.5f))); return mat * (0.62f + 0.3f * Exp(-(x - 0.9f) * (x - 0.9f)) + 0.25f * Ease(0.99f, 0.9f, y)); }
                const float door = 0.445f; float dx = x / door, u2 = (dx - Floor(dx)) * door; float edge = Math.Min(u2, door - u2); V wood = Wood(y, x, 0x5C3B22, 0x8F6239) * 0.75f; if (edge < 0.017f || y < 0.05f || y > 0.865f) return wood * (edge < 0.0014f ? 0.4f : y > 0.89f ? 0.7f : 1);
                float a = u2 - 0.017f, cw = (door - 0.034f) / 3, ch = 0.815f / 6, bu = Part(a / cw), bv = Part((y - 0.05f) / ch), bar = Math.Min(Math.Min(bu, 1 - bu) * cw, Math.Min(bv, 1 - bv) * ch); float gx = x - 1.02f, gy = y - 0.4f, sun = Exp(-(gx * gx * 0.9f + gy * gy * 1.4f)); V paper = Mix(0xCBB490, 0xFFF4DD, 0.15f + sun * 0.95f) * (0.95f + 0.1f * Grain(x, y, 7));
                // Bamboo outside, as shadows on the paper.
                float shade = 0; for (int i = 0; i < 5; i++) { float bx = 0.3f + i * 0.29f + 0.05f * Rnd(i, 1) + (y - 0.5f) * 0.09f * (Rnd(i, 2) - 0.3f), soft = 0.004f + 0.006f * Rnd(i, 3), w = 0.008f + 0.007f * Rnd(i, 4); shade = Math.Max(shade, Ease(w + soft, w - soft, Abs(x - bx)) * (Part(y / 0.19f + Rnd(i, 5)) < 0.03f ? 0.5f : 1) * 0.75f); }
                for (int i = 0; i < 30; i++) { float px = 0.25f + 1.35f * Rnd(i, 21), py = 0.08f + 0.62f * Rnd(i, 22), ex = x - px, ey = y - py; if (ex > 0.14f || ex < -0.14f || ey > 0.14f || ey < -0.02f) continue; float ang = 0.5f + 1.5f * Rnd(i, 23), cs = Sin(ang + 1.57f), sn = Sin(ang), along = (ex * cs + ey * sn) / 0.125f; if (along < 0 || along > 1) continue; float off = Abs(-ex * sn + ey * cs) - 0.0085f * Sin(Root(along) * 3.14f); shade = Math.Max(shade, Ease(0.006f, -0.004f, off) * 0.62f); }
                paper *= 1 - 0.5f * shade; paper *= 1 - 0.18f * Exp(-bar * 130); return bar < 0.0042f ? wood * (0.75f + 0.25f * Ease(0.0042f, 0.002f, bar)) : paper;
            };
        }

        static Shade Gallery()
        {
            return (x, y, t) =>
            {
                const float floor = 0.84f; float light = 0.5f; for (int i = 0; i < 3; i++) { float dx = x - 0.3f - i * 0.59f, dy = Math.Max(y, 0) + 0.12f, spread = 0.09f + dy * 0.36f; light += 0.62f * Exp(-dx * dx / (spread * spread)) * Exp(-dy * 0.55f); }
                if (y > floor) { float z = 0.16f / (y - 0.7f), u = (x - 0.89f) * z; int plank = Floor(z * 5); V wood = Wood(u * 1.2f + plank * 0.37f, z * 0.6f, 0x9A724C, 0xD2A878) * (0.85f + 0.25f * Rnd(plank, Floor(u * 1.1f + plank * 0.37f), 3)); float gap = Part(z * 5); if (gap < 0.05f) wood *= 0.6f; return wood * (0.55f + 0.4f * light) + new V(0.12, 0.11, 0.1) * light * Exp(-(y - floor) * 16); }
                V c = Mix(0xDAD6D0, 0xEFECE7, 0.4f + 0.4f * Fog(x * 1.2f, y * 1.2f)) * light; if (y > floor - 0.035f) c = new V(0xF4F2EE) * (light * (y < floor - 0.032f ? 1.1f : 0.92f));
                for (int i = 0; i < 3; i++)
                {
                    float mx = 0.3f + i * 0.59f, hw = i == 1 ? 0.19f : 0.145f, hh = i == 1 ? 0.235f : 0.2f, d = Box(x, y, mx, 0.4f, hw, hh, 0.001f); c *= 1 - 0.33f * Ease(0.04f, -0.01f, Box(x, y, mx + 0.004f, 0.42f, hw, hh, 0.01f)); if (d > 0.0015f) continue; float u = (x - mx) / hh, v = (y - 0.4f) / hh; V art;
                    if (d > -0.009f) art = new V(0x24211F) * (0.8f + 0.6f * Ease(-0.004f, 0, d)); else if (d > -0.034f) art = new V(0xF6F3EC) * (d > -0.012f ? 0.85f : 1);
                    else if (i == 0) { float a = Fog(u * 0.3f + 0.2f, v * 0.3f), b = Fog(u * 0.45f + a * 0.6f, v * 0.45f + 0.3f); art = Mix(Mix(0x17324A, 0x3E8DA0, Ease(0.25f, 0.6f, b)), new V(0xF2E3C8), Ease(0.55f, 0.72f, b)); art = Mix(art, new V(0xD98A3D), Exp(-Abs(b - 0.54f) * 60)); }
                    else if (i == 1) { art = new V(0xEBDCC3); float q = Ball(u, v, 0.2f, -0.2f, 0.33f); art = Mix(art, new V(0xD5573B), In(q, 0.006f)); art = Mix(art, new V(0x23395B), In(Box(u, v, -0.2f, 0.3f, 0.3f, 0.26f, 0), 0.006f) * 0.95f); art = Mix(art, new V(0xE8B54A), In(Ball(u, v, -0.28f, -0.32f, 0.13f), 0.006f)); if (Abs(u * 0.6f + v - 0.12f) < 0.012f) art = new V(0x1A1A1A); art *= 0.95f + 0.1f * Fog(u * 3, v * 3); }
                    else { float line = v - 0.1f - 0.12f * Sin(u * 3 + 1), far = v + 0.12f - 0.08f * Sin(u * 5); art = Mix(0xF6D9B8, 0xE59A86, Ease(-1, 0.1f, v)); if (far > 0) art = new V(0x9A6C86); if (line > 0) art = Mix(0x4C4570, 0x2A2547, line * 2); art = Mix(art, new V(0xFFF2D8), In(Ball(u, v, -0.15f, -0.4f, 0.13f), 0.006f)); }
                    c = Mix(c, art * (0.42f + 0.58f * light), In(d));
                }
                return c * new V(1.02, 1, 0.97);
            };
        }

        static Shade NeonStudio()
        {
            return (x, y, t) =>
            {
                const float cell = 0.111f; float gx = x / cell, gy = y / cell; int i = Floor(gx), j = Floor(gy); float u = gx - i - 0.5f, v = gy - j - 0.5f; bool across = (i / 2 + j / 2 & 1) == 0; float w = across ? v : u, ridge = Part((w + 0.5f) * 3) - 0.5f, slope = ridge < 0 ? -1 : 1, high = 1 - 2 * Abs(ridge), nx = across ? 0 : slope * 0.75f, ny = across ? slope * 0.75f : 0;
                float fine = 0.85f + 0.3f * Grain(x, y, 11); V foam = new V(0.115, 0.115, 0.135) * fine, c = foam * 0.25f;
                Action<float, float, float, float, V> tube = null; V lamp = new V();
                tube = (ax, ay, bx, by, tone) => { float d = Stroke(x, y, ax, ay, bx, by), mx = (ax + bx) / 2 - x, my = (ay + by) / 2 - y, l = Root(mx * mx + my * my) + 0.001f; float face = Math.Max(0, 0.42f + nx * mx / l + ny * my / l); c += foam * tone * (face * 6.4f * Exp(-d * 3.6f) * (0.35f + 0.65f * high)); lamp += tone * (0.62f * Exp(-d * 42)) + Mix(tone, new V(1, 1, 1), 0.72f) * (1.25f * Ease(0.0095f, 0.006f, d)); };
                tube(0.13f, 0.14f, 0.13f, 0.86f, new V(1, 0.16, 0.62)); tube(1.65f, 0.14f, 1.65f, 0.86f, new V(0.12, 0.62, 1)); tube(0.62f, 0.1f, 1.16f, 0.1f, new V(0.55, 0.28, 1)); float seam = Math.Min(0.5f - Abs(u), 0.5f - Abs(v)); c *= 0.35f + 0.65f * Ease(0, 0.035f, seam); return c + lamp;
            };
        }

        // Leaves in five layers, the front ones lighter.
        static Shade LeafWall()
        {
            return Soft(960, 540, 1, (x, y, t) =>
            {
                V c = new V(0x07140D); float lx = x - 0.85f, ly = y - 0.15f, light = 0.45f + 0.75f * Exp(-(lx * lx + ly * ly) * 1.2f);
                for (int layer = 0; layer < 5; layer++)
                {
                    float cell = 0.085f + 0.01f * layer, gx = x / cell + layer * 0.43f, gy = y / cell + layer * 0.29f; int cx = Floor(gx), cy = Floor(gy);
                    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                    {
                        int k = cx + i, m = cy + j; if (Rnd(k, m, 120 + layer) > 0.8f) continue; float a = 0.5f + 2.1f * Rnd(k, m, 121 + layer), cs = Sin(a + 1.5708f), sn = Sin(a), dx = gx - k - 0.25f - 0.5f * Rnd(k, m, 123), dy = gy - m - 0.1f - 0.4f * Rnd(k, m, 124), size = 0.95f + 0.45f * Rnd(k, m, 125), along = (dx * cs + dy * sn) / size + 0.25f; if (along < 0 || along > 1) continue;
                        float off = (-dx * sn + dy * cs) / size, bend = 0.1f * Sin(along * 3.1f) * (Rnd(k, m, 126) - 0.5f); off -= bend; float wide = 0.27f * (float)Math.Pow(Math.Max(0, Sin((float)Math.Pow(along, 0.72) * 3.1416f)), 0.85), d = Abs(off) - wide; if (d > 0.02f) continue;
                        float vein = Ease(0.014f, 0, Abs(off)) + 0.35f * Ease(0.13f, 0.02f, Abs(Part(along * 7 - Abs(off) * 5) - 0.5f)); V leaf = Mix(Mix(0x123A20, 0x2E7138, Rnd(k, m, 127)), new V(0x8DBB57), 0.12f * layer * (0.4f + Rnd(k, m, 128)) + 0.14f * vein) * ((0.42f + 0.16f * layer) * (off > 0 ? 0.8f : 1.12f)); c = Mix(c * (1 - 0.3f * Ease(0.1f, 0, d)), leaf, Ease(0.02f, -0.02f, d));
                    }
                }
                return c * new V(1.06, 1.04, 0.9) * light * 1.35f;
            });
        }

        // ---- views

        static Shade GreenHills()
        {
            return (x, y, t) =>
            {
                float sx = x - 0.45f, sy = y - 0.2f, d = Root(sx * sx + sy * sy); V sky = Mix(Mix(0x6FA9DC, 0xF7E6C8, Ease(0, 0.46f, y)), new V(0xFFF4D6), Exp(-d * 4)); sky = Mix(sky, new V(1, 1, 1), 0.7f * Ease(0.5f, 0.78f, Fog(x * 0.4f, y * 1.6f)) * Ease(0.4f, 0.12f, y)); V c = sky;
                for (int i = 0; i < 6; i++)
                {
                    float near = i / 5f, top = 0.39f + 0.018f * i + 0.085f * near * near * 3.2f + (0.045f + 0.03f * near) * Sin(x * (3.3f - 0.32f * i) + i * 2.4f) + 0.012f * Sin(x * 7.1f + i), depth = y - top;
                    // Trees along the top of some hills.
                    if (i > 0 && i < 5) { float gap = 0.022f + 0.016f * i; int k = Floor(x / gap); if (Rnd(k, i, 140) > 0.6f) { float mx = (k + 0.5f) * gap, tall = (0.018f + 0.014f * i) * (0.7f + 0.6f * Rnd(k, i, 141)), foot = top + 0.004f; float r = Rnd(k, i, 142) > 0.55f ? Math.Min(gap * 0.4f, tall * 0.2f) : Math.Min(gap * 0.46f, tall * 0.5f), ey = (y - foot + tall * 0.55f) / (tall * 0.55f), ex = (x - mx) / r, e = Root(ex * ex + ey * ey) + (Grain(x, y, 9) - 0.5f) * 0.5f; c = Mix(c, Mix(Mix(new V(0x7E9E7C), new V(0x1E3D1E), near), new V(0xA8B66A), 0.35f * Ease(0.4f, -0.8f, ex + ey)), Ease(1.05f, 0.9f, e)); } }
                    if (depth < 0) continue; float slope = Sin(x * (3.3f - 0.32f * i) + i * 2.4f + 1.57f), lit = 0.5f - 0.32f * slope + 0.4f * (Fog(x * 0.7f, y * 1.4f + i * 0.2f) - 0.5f), rows = i == 3 || i == 5 ? 0.05f * Sin((x * (22 - i) + depth * (60 - i * 6)) * 3.1f) * Ease(0, 0.04f, depth) : 0;
                    V grass = Mix(Mix(new V(0x9DB48C), new V(0x2F5A22), near), Mix(new V(0xE4DFA5), new V(0x9CB83F), near), lit + rows) * (0.9f + 0.2f * Grain(x, y * 2.2f, 3 + 1.6f * i)); grass = Mix(grass, new V(0xF3E7C9), (1 - near) * 0.42f * Ease(0.09f, 0, depth) + (1 - near) * 0.15f); c = Mix(c, grass, Ease(0, 0.002f, depth));
                }
                return c + new V(0.16, 0.12, 0.05) * Exp(-d * 2.2f);
            };
        }

        static Shade Lavender()
        {
            return (x, y, t) =>
            {
                const float line = 0.45f, vx = 1.12f; float sx = x - vx, sy = y - 0.4f, d = Root(sx * sx + sy * sy); V sky = Mix(Mix(0x4A5FA5, 0xF59E86, Ease(0, 0.4f, y)), new V(0xFFDFA0), Exp(-d * 4.2f)); sky = Mix(sky, Mix(0xC97BA0, 0xFFD0A8, Ease(0.05f, 0.4f, y)), 0.65f * Ease(0.5f, 0.78f, Fog(x * 0.3f + 0.4f, y * 1.9f))); sky += new V(1, 0.85, 0.55) * Ease(0.04f, 0.034f, d);
                float far = line - 0.045f * Ridge(x, 0.3f, 0.5f) - 0.012f; if (y > far && y < line) sky = Mix(0x8D6E9C, 0x5E4F7E, Ease(far, line, y)); float tree = 0.012f + 0.02f * Fog(x * 3, 0.4f) * Ease(0.35f, 0.6f, Fog(x * 0.8f, 0.7f)); if (y > line - tree && y < line + 0.003f) sky = new V(0x3D3A55); if (y < line) return sky;
                float dy = y - line, z = 0.12f / (dy + 0.012f), u = sx * z * 2.1f + 0.5f; int k = Floor(u); float r = Abs(u - k - 0.5f) * 2, near = Ease(0, 0.5f, dy), tuft = Fog(k * 0.37f + 0.2f, z * 0.8f), fine = 0.55f * Grain(x, y * 1.4f, 5 / (0.35f + dy)) + 0.45f * Grain(x, y, 13), bush = Ease(0.98f, 0.62f, r + (tuft - 0.5f) * 0.22f + (fine - 0.5f) * 0.3f);
                V soil = Mix(0x5B4A4C, 0x7F6A50, fine) * (0.55f + 0.3f * r), flower = Mix(Mix(0x4B2F7F, 0x9C6FD0, 0.15f + 0.55f * fine + 0.4f * (1 - r)), new V(0xE9B8E0), 0.6f * Ease(0.55f, 0.72f, fine) * near + 0.18f * (1 - near)); V c = Mix(soil, flower, bush); c = Mix(c, new V(0xE59AA8), 0.55f * Exp(-dy * 11)); return c + new V(0.5, 0.26, 0.1) * Exp(-d * 3.1f) * 0.75f;
            };
        }

        static Shade Peaks()
        {
            // The height of the range is looked up twice to see which way each face points.
            Func<float, float, float> high = (x, y) => Fog(x * 0.33f + 0.21f, y * 0.33f + 0.13f) * 0.62f + Fog(x * 0.9f, y * 0.9f + 0.4f) * 0.25f + Fog(x * 2.4f, y * 2.4f) * 0.13f;
            return (x, y, t) =>
            {
                V c = Mix(0x2C62A8, 0xC9E0F0, Ease(0, 0.55f, y)); c = Mix(c, new V(1, 1, 1), 0.75f * Ease(0.55f, 0.82f, Fog(x * 0.35f + 0.55f, y * 1.3f)) * Ease(0.55f, 0.2f, y));
                for (int i = 0; i < 2; i++)
                {
                    float tent = i == 0 ? 0.34f * Math.Max(0, 1 - Abs(x - 1.24f) * 1.45f) + 0.2f * Math.Max(0, 1 - Abs(x - 0.4f) * 2.1f) : 0.13f * Math.Max(0, 1 - Abs(x - 0.18f) * 1.7f) + 0.1f * Math.Max(0, 1 - Abs(x - 1.72f) * 2.4f), ridge = Fog(x * 0.8f + i * 0.4f, 0.3f + i * 0.4f) * 0.09f + Fog(x * 3, 0.6f) * 0.035f, top = 0.6f + i * 0.12f - tent - ridge, depth = y - top; if (depth < 0) continue;
                    float u = x + depth * 0.25f * Sin(x * 9), a = high(u, y * 0.7f), b = high(u + 0.012f, y * 0.7f - 0.007f), lit = Ease(-0.02f, 0.022f, b - a + 0.004f), rocky = Ease(0.5f, 0.6f, 0.47f + (high(x * 2.1f + 0.3f, y * 1.3f) - 0.55f) * 1.15f + depth * (i == 0 ? 0.3f : 0.6f) - 0.3f * Exp(-depth * 9)); V snow = Mix(0x6E8FBC, 0xFFF6EA, lit), rock = Mix(0x2C3A50, 0x7D7F88, lit) * (0.8f + 0.4f * Grain(x, y, 6)); V face = Mix(snow, rock, rocky); face = Mix(face, new V(0xBCD2E6), (i == 0 ? 0.55f : 0.35f) * Ease(0.5f, 0.78f, y)); c = Mix(c, face, Ease(0, 0.0025f, depth));
                }
                for (int i = 0; i < 3; i++) { float ground = 0.84f + i * 0.075f + (Fog(x * 0.35f, 0.2f + i * 0.3f) - 0.5f) * 0.09f, near = i / 2f; V wood = Mix(new V(0x5D7C8E), new V(0x10231F), near); c = Mix(c, wood * (0.85f + 0.3f * Fog(x * 8, y * 8)), Pines(x, y, ground, 0.1f + i * 0.075f, i + 60)); c = Mix(c, wood * 0.95f, Ease(ground - 0.004f, ground + 0.004f, y)); c = Mix(c, new V(0xC4D8E6), (1 - near) * 0.24f * Ease(0.65f, 0.85f, y)); }
                return c;
            };
        }

        static Shade MilkyWay()
        {
            return (x, y, t) =>
            {
                float u = (x - 1.02f) * 0.8f + (y - 0.35f) * 0.6f, v = -(x - 1.02f) * 0.6f + (y - 0.35f) * 0.8f, wob = (Fog(v * 0.5f, 0.3f) - 0.5f) * 0.12f, band = Exp(-(u + wob) * (u + wob) * 24), cloudy = Fog(x * 0.6f, y * 0.6f), dust = Ease(0.3f, 0.8f, Fog(u * 1.1f + 0.6f, v * 0.42f + 0.1f) * 0.6f + Fog(x * 1.7f, y * 1.7f) * 0.4f) * Exp(-(u + wob) * (u + wob) * 130);
                V c = Mix(0x050A1C, 0x16294A, Ease(0, 0.8f, y)) + new V(0.95, 0.42, 0.2) * 0.42f * Exp(-Math.Max(0, 0.86f - y) * 7); c += Mix(new V(0.2, 0.24, 0.5), new V(0.75, 0.5, 0.48), Exp(-v * v * 5)) * (band * (0.35f + 0.75f * cloudy) * (1 - 0.8f * dust)); float many = 0.2f + 0.26f * band;
                c += new V(0.85, 0.92, 1) * (Star(x, y, 38, 0.24f) * 0.9f + Star(x * 0.6f - y * 0.8f + 3, y * 0.6f + x * 0.8f, 82, many) * 0.65f + Star(x * 0.8f + y * 0.6f + 7, y * 0.8f - x * 0.6f, 131, many) * 0.5f) * Ease(0.86f, 0.5f, y); c += new V(1, 0.9, 0.75) * Star(x + 11, y, 21, 0.045f) * 1.2f * Ease(0.7f, 0.5f, y);
                for (int i = 0; i < 3; i++) { float top = 0.74f + i * 0.075f - (Ridge(x, 0.2f + i * 0.3f, 0.3f + 0.12f * i) - 0.5f) * (0.34f - i * 0.09f), depth = y - top; if (depth > 0) c = Mix(Mix(0x2A3654, 0x05070D, i / 2f), Mix(0x3C3E58, 0x0A0D16, i / 2f), 0.5f * Fog(x * 3, y * 3)) + new V(0.3, 0.15, 0.1) * 0.35f * Exp(-depth * 60) * (1 - i / 2f); }
                // A tent with a light in it.
                float tx = (x - 0.42f) / 0.062f, ty = (0.915f - y) / 0.062f; if (ty > 0 && ty < 1 && Abs(tx) < 1 - ty * 0.92f) { float glow = Exp(-(tx * tx * 1.3f + (ty - 0.3f) * (ty - 0.3f) * 3)); c = Mix(0xB9571E, 0xFFD98A, glow) * (Abs(tx + 0.12f) < 0.025f ? 0.6f : 1); } float gx = x - 0.42f, gy = y - 0.9f; return c + new V(0.7, 0.36, 0.1) * 0.5f * Exp(-Root(gx * gx + gy * gy * 2.2f) * 13);
            };
        }

        static Shade BlueMountains()
        {
            return (x, y, t) =>
            {
                float sx = x - 0.5f, sy = y - 0.24f, d = Root(sx * sx + sy * sy); V c = Mix(Mix(0x8FB4D9, 0xFBE9DC, Ease(0, 0.42f, y)), new V(0xFFF7EA), Exp(-d * 4)) + new V(0.6, 0.5, 0.4) * Ease(0.045f, 0.038f, d);
                for (int i = 0; i < 8; i++) { float near = i / 7f, top = 0.33f + i * 0.082f - (Ridge(x, 0.05f + i * 0.137f, 0.22f + i * 0.05f) - 0.5f) * (0.3f - i * 0.018f), depth = y - top; if (i > 4) depth += 0.018f * Fog(x * (18 - i), 0.3f) * Ease(0.3f, 0.6f, Fog(x * 2, i * 0.2f)); if (depth < 0) continue; V rock = Mix(Mix(0xB9CBE0, 0x5C86AE, near * 1.6f), new V(0x0F2A40), near * near); c = Mix(c, Mix(rock, Mix(new V(0xF3EAE6), new V(0x9FBBD2), near), 0.62f * Ease(0, 0.17f, depth) * (1 - 0.65f * near)), Ease(0, 0.0025f, depth)); }
                return c;
            };
        }

        static Shade Bamboo()
        {
            return (x, y, t) =>
            {
                float lx = x - 0.9f, ly = y - 0.34f; V c = Mix(0x3F6B3A, 0xEDF3B8, Exp(-(lx * lx * 2.2f + ly * ly * 2.4f))); c *= 0.85f + 0.3f * Fog(x * 0.8f, y * 0.5f); float path = 0.8f; if (y > path) { float w = 0.1f + (y - path) * 1.9f; c = Mix(Mix(0x35502A, 0x6D8A44, Fog(x * 4, y * 7)), Mix(0x9A8A62, 0xD8C99A, Fog(x * 4, y * 9)), Ease(w, w - 0.05f, Abs(x - 0.9f))); }
                for (int layer = 0; layer < 5; layer++)
                {
                    float near = layer / 4f, gap = 0.05f + 0.034f * layer, open = 0.12f + 0.13f * layer, soft = 0.0018f + (layer == 4 ? 0.003f : 0);
                    for (int j = -1; j <= 1; j++)
                    {
                        int k = Floor(x / gap) + j; float mid = (k + 0.5f + (Rnd(k, layer, 150) - 0.5f) * 0.7f) * gap; if (Abs(mid - 0.9f) < open) continue; mid += (0.5f - y) * 0.05f * (Rnd(k, layer, 151) - 0.5f); float r = (0.0075f + 0.0072f * layer) * (0.75f + 0.5f * Rnd(k, layer, 152)), d = x - mid; if (Abs(d) > r + soft || y > path + 0.03f + 0.05f * layer) continue;
                        float part = Part(y / (0.13f + 0.035f * layer) + Rnd(k, layer, 153)), round = Root(Math.Max(0, 1 - d * d / (r * r))); V cane = Mix(Mix(0xA9C36B, 0x4E7F32, near), new V(0x24451D), 0.55f * Rnd(k, layer, 154) * near) * (0.42f + 0.66f * round) + new V(0.24, 0.27, 0.1) * Bell((d / r + 0.35f) * 4) * 0.55f; if (part < 0.045f) cane = part < 0.02f ? cane * 0.55f : Mix(cane, new V(0xDCE6B4), 0.45f); c = Mix(c, Mix(cane, new V(0xD9E6A4), (1 - near) * 0.45f), Ease(r + soft, r - soft, Abs(d)));
                    }
                    // Leaves overhead.
                    float cell = 0.055f + 0.018f * layer, gx = x / cell, gy = y / cell; int cx = Floor(gx), cy = Floor(gy); for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int k = cx + i, m = cy + j; float dx = gx - k - 0.5f, dy = gy - m - 0.3f; if (dx * dx + dy * dy > 0.58f) continue; float hx = (k + 0.5f) * cell, hy = (m + 0.5f) * cell; if (Rnd(k, m, 160 + layer) > 1.05f - hy * 2.1f + 0.5f * Abs(hx - 0.9f)) continue; float a = 0.4f + 2.3f * Rnd(k, m, 161), cs = Sin(a + 1.57f), sn = Sin(a), along = (dx * cs + dy * sn) / 1.05f + 0.3f; if (along < 0 || along > 1) continue; float off = Abs(-dx * sn + dy * cs) - 0.105f * Sin((float)Math.Pow(along, 0.6) * 3.1416f); c = Mix(c, Mix(Mix(0xC5DA7C, 0x3C6B26, near), new V(0xE6EE9C), 0.35f * Rnd(k, m, 162)), Ease(0.03f, -0.03f, off) * 0.92f); }
                }
                float ray = Ease(0.45f, 0.8f, Fog((float)Math.Atan2(y + 0.3f, x - 1.3f) * 0.6f, 0.2f)) * Ease(1, 0.1f, y); return c + new V(0.24, 0.24, 0.1) * ray;
            };
        }

        static Shade Skyline()
        {
            Shade above = (x, y, t) =>
            {
                float sx = x - 0.62f, sy = y - 0.5f, d = Root(sx * sx + sy * sy); V c = Mix(Mix(0x3A3F86, 0xF58A6C, Ease(0, 0.5f, y)), new V(0xFFCF7E), Exp(-d * 3.4f)); c = Mix(c, Mix(0xB05A8C, 0xFFC08C, Ease(0.05f, 0.5f, y)), 0.7f * Ease(0.48f, 0.76f, Fog(x * 0.35f, y * 2.1f))); c += new V(1, 0.86, 0.5) * Ease(0.075f, 0.069f, d);
                for (int layer = 0; layer < 3; layer++)
                {
                    float wide = 0.075f + layer * 0.028f, g = x / wide + layer * 0.41f; int k = Floor(g); float u = g - k, tallness = Bell(((k + 0.5f - layer * 0.41f) * wide - 1.25f + layer * 0.2f) * 1.7f), top = 0.63f - (0.08f + 0.3f * Rnd(k, layer, 170)) * (0.35f + 0.9f * tallness) + layer * 0.045f; int kind = (int)(Rnd(k, layer, 171) * 4); float in0 = Abs(u - 0.5f);
                    if (kind == 1) top += in0 < 0.28f ? 0 : 0.035f; else if (kind == 2) top += in0 < 0.14f ? 0 : in0 < 0.32f ? 0.02f : 0.045f; else if (kind == 3 && in0 < 0.02f) top -= 0.055f; if (y < top || in0 > 0.47f) continue; V body = Mix(Mix(0xC0708A, 0x4C2F5E, layer / 2f), new V(0xFFAF7A), (0.5f - 0.2f * layer) * Exp(-d * 2.6f)); body *= u < 0.5f ? 1.06f : 0.92f;
                    float wx = u * wide / 0.0092f, wy = (y - top) / 0.0135f; int ix = Floor(wx), iy = Floor(wy); if (layer > 0 && Abs(wx - ix - 0.5f) < 0.28f && Abs(wy - iy - 0.5f) < 0.3f && iy > 0 && Rnd(ix + k * 31, iy, 172 + layer) > 0.74f) body = Mix(body, new V(0xFFD98E), 0.75f); c = body;
                }
                return c;
            };
            return (x, y, t) =>
            {
                const float line = 0.7f; if (y < line) return above(x, y, 0); float d = y - line, wave = (Fog(x * 0.6f, 0.2f + y * 8) - 0.5f) * (0.012f + d * 0.16f), sx = x - 0.62f; V c = above(x + wave, line - d * 1.25f - Abs(wave) * 0.5f, 0) * new V(0.78, 0.68, 0.8); c = Mix(c, new V(0x2A2356), d * 1.7f);
                return c + new V(0.9, 0.5, 0.2) * (0.6f * Exp(-sx * sx * 60 / (1 + d * 14)) * Ease(0.42f, 0.7f, Fog(x * 1.5f, y * 16))) + new V(0.35, 0.2, 0.15) * Exp(-d * 90);
            };
        }

        static Shade Rooftop()
        {
            var lamps = new List<Lamp>(); for (int s = 0; s < 3; s++) for (int i = 0; i < 15; i++) { float u = i / 14f; lamps.Add(new Lamp { X = -0.02f + u * 1.82f, Y = 0.07f + s * 0.055f + (0.13f + 0.03f * s) * (1 - (2 * u - 1) * (2 * u - 1)) + 0.05f * u * (s - 1), Size = 0.019f + 0.006f * s, Bright = 1.15f, Colour = new V(1, 0.76, 0.42) }); }
            for (int i = 0; i < 130; i++) lamps.Add(new Lamp { X = Rnd(i, 1, 5) * Wide, Y = 0.5f + 0.24f * Rnd(i, 2, 5) * Rnd(i, 6, 5), Size = 0.009f + 0.02f * Rnd(i, 3, 5), Bright = 0.2f + 0.4f * Rnd(i, 4, 5), Colour = Mix(Mix(0xFFB05A, 0xFFE7C2, Rnd(i, 5, 5)), new V(Rnd(i, 8, 5) > 0.6f ? 0x7FB8FF : 0xFF6A5A), Rnd(i, 7, 5) > 0.72f ? 0.85f : 0) }); var near = Near(lamps);
            var room = Soft(640, 360, 4, (x, y, t) =>
            {
                V c = Mix(Mix(0x141B45, 0x8C4F86, Ease(0, 0.42f, y)), new V(0xF59A6E), Ease(0.3f, 0.6f, y) * 0.85f); for (int layer = 0; layer < 2; layer++) { float g = x / (0.11f + 0.04f * layer) + 0.3f * layer; int k = Floor(g); if (y > 0.5f + 0.06f * layer - 0.2f * Rnd(k, layer, 180) * (1 - 0.3f * layer) && Part(g) > 0.05f) c = Mix(0x4A3560, 0x1F1C3A, layer); }
                if (y > 0.77f) { c = Wood(x, y, 0x2B1C17, 0x51382B) * 0.9f; if (y < 0.79f) c *= 1.7f; } else if (y > 0.63f && Part(x / 0.07f) < 0.1f || y > 0.625f && y < 0.64f) c = new V(0x120F16);
                foreach (float mx in new[] { 0.12f, 1.66f }) { c = Plant(c, x, y, mx, 0.68f, 0.27f, (int)(mx * 9), 13, 0x0E1F19, 0x3E6A4B); if (Abs(x - mx) < 0.075f && y > 0.67f && y < 0.86f) c = new V(0x3A3038); } if (y < 0.36f) for (int s = 0; s < 3; s++) { float u = (x + 0.02f) / 1.82f, wire = 0.055f + s * 0.055f + (0.13f + 0.03f * s) * (1 - (2 * u - 1) * (2 * u - 1)) + 0.05f * u * (s - 1); if (Abs(y - wire) < 0.003f) c = new V(0x0D0B12); } return c;
            });
            return (x, y, t) => { V c = room(x, y, 0); float warm = Exp(-(y - 0.2f) * (y - 0.2f) * 22) * 0.13f; return c + new V(1, 0.6, 0.3) * warm + Lamps(near, x, y, 0) * 0.85f; };
        }

        static Shade Earthrise()
        {
            return (x, y, t) =>
            {
                V c = new V(0.012, 0.014, 0.025) + new V(0.9, 0.95, 1) * (Star(x, y, 36, 0.24f) * 0.7f + Star(x + 4, y, 85, 0.26f) * 0.42f); const float mx = 1.2f, my = 0.36f, r = 0.2f; float dx = x - mx, dy = y - my, d = Root(dx * dx + dy * dy); c += new V(0.25, 0.5, 1) * 0.5f * Exp(-Math.Max(0, d - r) * 38) * Ease(0.25f, -0.2f, dx + dy);
                if (d < r + 0.002f)
                {
                    float nx = dx / r, ny = dy / r, nz = Root(Math.Max(0, 1 - nx * nx - ny * ny)), k = 1 / (0.55f + nz * 0.6f), u = nx * k * 0.33f + 0.35f, v = ny * k * 0.33f + 0.2f, land = Ease(0.53f, 0.57f, Fog(u, v) * 0.75f + Fog(u * 3, v * 3) * 0.25f), cloudy = Ease(0.48f, 0.75f, Fog(u * 1.4f + 0.3f + 0.2f * Fog(u * 2, v * 2), v * 2.4f)), light = Math.Max(0, -nx * 0.62f - ny * 0.42f + nz * 0.62f);
                    V ground = Mix(Mix(0x0B2F6B, 0x1E6FB5, nz), Mix(0x4E6B35, 0xA58F5C, Fog(u * 4, v * 4)), land); ground = Mix(ground, new V(1, 1, 1), cloudy * 0.9f); ground = Mix(ground, new V(0.95, 0.98, 1), Ease(0.82f, 0.93f, Abs(ny))); ground = ground * (light * 1.35f + 0.01f) + new V(0.25, 0.5, 1) * ((float)Math.Pow(1 - nz, 2.4) * light * 1.1f); c = Mix(c, ground, Ease(r + 0.0015f, r - 0.0015f, d));
                }
                float top = 0.76f + 0.05f * (x - 0.89f) * (x - 0.89f) - (Ridge(x, 0.44f, 0.4f) - 0.5f) * 0.09f, depth = y - top; if (depth < 0) return c; float z = 0.2f / (depth + 0.13f), gx = (x - 0.89f) * z, gy = z * 1.4f; V dust = Mix(0x4C4A49, 0x9C9893, 0.2f + 0.7f * Fog(gx * 1.4f, gy * 1.4f)) * (0.85f + 0.3f * Fog(x * 9, y * 14));
                for (int layer = 0; layer < 3; layer++) { float cell = 0.62f / (1 + layer * 1.3f), px = gx / cell + layer * 0.3f, py = gy / cell; int i = Floor(px), j = Floor(py); if (Rnd(i, j, 190 + layer) > 0.62f) continue; float rr = 0.13f + 0.2f * Rnd(i, j, 191 + layer), ex = (px - i - 0.5f) / rr, ey = (py - j - 0.5f) / rr, e = Root(ex * ex + ey * ey); if (e < 1.35f) { float inside = Ease(1, 0.75f, e); dust *= 1 + inside * (0.62f * ex - 0.12f) + 0.38f * Bell((e - 1.06f) * 7) * (0.5f - ex); } }
                return Mix(c, dust * (0.72f + 0.25f * Ease(0, 0.2f, depth)) + new V(0.06, 0.09, 0.16) * Exp(-(x - mx) * (x - mx) * 3), Ease(0, 0.002f, depth));
            };
        }
    }
}
