// The backgrounds that come with Deskside, still and moving. Each is a small formula that says which colour a spot has, so there are no image files.
using System;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using System.Linq;

namespace Deskside
{
    // A colour, 0 to 1 each. Brighter is allowed until it's shown.
    struct V
    {
        public float R, G, B;
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public V(double r, double g, double b) { R = (float)r; G = (float)g; B = (float)b; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public V(int rgb) { R = (rgb >> 16 & 255) * (1 / 255f); G = (rgb >> 8 & 255) * (1 / 255f); B = (rgb & 255) * (1 / 255f); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static V operator +(V a, V b) { a.R += b.R; a.G += b.G; a.B += b.B; return a; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static V operator *(V a, V b) { a.R *= b.R; a.G *= b.G; a.B *= b.B; return a; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static V operator *(V a, float k) { a.R *= k; a.G *= k; a.B *= k; return a; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static V operator *(V a, double k) { return a * (float)k; }
    }

    // x runs from 0 to 1.78 for a wide picture, y from 0 at the top to 1, t is in seconds.
    delegate V Shade(float x, float y, float t);

    // One background. A moving one says how many pictures a second it needs and how wide to draw them; the slow ones are blended in between, which looks as smooth for much less work.
    class Place { public string Name; public Func<Shade> Make; public Func<int, int, Action<byte[], float>> Stage; public int Pace, Across; public bool Moves { get { return Pace > 0; } } public bool Blends { get { return Pace < 15; } } }

    static partial class Places
    {
        const float Wide = 16 / 9f, Tau = 6.2831853f;
        public static readonly Place[] Still = {
            New("Window light", WindowLight), New("Brick loft", Brick), New("Library", Library), New("Wood and light", Slats), New("Hex lights", Hexagons), New("City at night", City),
            New("Mountain lake", Lake), New("Misty forest", Mist), New("Desert dunes", Dunes), New("Quiet beach", Beach), New("Ringed planet", Planet), New("Blue hour", () => Blend(0x10204A, 0x3D5FC4, 0xB18CE6, 0x18B5C9)), New("Peach", () => Blend(0xF7B58C, 0xF28C8C, 0xF9DCC0, 0xD98BB4)),
            Painted("Pumpkin patch"), Painted("Autumn woods"), Painted("Harvest table"), Painted("Cosy Christmas"), Painted("Candy cane lane"), Painted("Midnight clock"), Painted("Rose wall"), Painted("Rainbow hills"), Painted("Easter meadow"),
            Painted("Tropical beach"), New("Rustic flag", RusticFlag), Painted("Day of the Dead"),
            New("Studio grey", () => Studio(0x4A4C50, 0xC9CBCE)), New("Studio cream", () => Studio(0x9C8468, 0xF6EADB)), New("Studio navy", () => Studio(0x0C1730, 0x3E6196)), New("Studio sage", () => Studio(0x4C5C4C, 0xBCCBB2)), New("Painted canvas", () => Studio(0x2E2620, 0xA08B72, 1f)), New("Graphite", Graphite),
            New("Lilac haze", () => Blend(0xD9C8F5, 0xA7B8F2, 0xF3D3E6, 0xB79AE8)), New("Sunrise", () => Blend(0x5B4B9A, 0xE8718D, 0xFFC27A, 0xF08A6C)), New("Fresh mint", () => Blend(0xCFF3E1, 0x8FDCC8, 0xE9F7D8, 0x6CC5C0)), New("Midnight", () => Blend(0x0A0D1C, 0x18234A, 0x0B1024, 0x2C1D4E)), New("Rose gold", () => Blend(0xF4D9CF, 0xD9A08F, 0xF9E9DC, 0xC98277)),
            New("Linen", Linen), New("White marble", () => Marble(0xF3F2F0, 0xD5D6D9, 0x8D8F96, 0.75f)), New("Black marble", () => Marble(0x0D0E11, 0x24262C, 0xD2A85C, 0.95f)), New("Concrete", Concrete), New("Terrazzo", Terrazzo), New("Paper arches", Arches), New("Triangles", Triangles), New("Paper hills", () => PaperHills(new[] { 0xF9D9B8, 0xFFB98A, 0xE8927C, 0xC76B78, 0x8E4F7A, 0x573A6E, 0x2C2650 }, 0)),
            New("Wooden shelves", Shelves), New("Living room", LivingRoom), New("Bright office", Office), New("Coffee shop", Cafe), New("Paper screens", Shoji), New("Gallery", Gallery), New("Neon studio", NeonStudio), New("Leaf wall", LeafWall),
            New("Green hills", GreenHills), New("Lavender field", Lavender), New("Snowy peaks", Peaks), New("Milky Way", MilkyWay), New("Blue mountains", BlueMountains), New("Bamboo path", Bamboo), New("Sunset skyline", Skyline), New("Rooftop evening", Rooftop), New("Earthrise", Earthrise) };
        public static readonly Place[] Moving = {
            New("Northern lights", Aurora, 10, 480), New("Rainy window", Rain, 20, 640), New("Fireplace", Fire, 20, 640), New("Snowy forest", Snow, 20, 640), New("Christmas tree", Tree, 12, 640), New("Above the clouds", Clouds, 8, 640), New("Sunset sea", Sea, 14, 640),
            New("Under the sea", Reef, 20, 640), New("Nebula", Nebula, 5, 640), New("Light speed", Stars, 30, 640), New("Neon drive", Drive, 30, 640), New("Blue silk", () => Silk(0x050A24, 0x1B4BD8, 0x7FD6FF), 8, 480), New("Rose silk", () => Silk(0x22061C, 0xC2306E, 0xFFC09A), 8, 480), New("Lava lamp", Lava, 12, 480),
            Painted("Haunted house", 20), Painted("Spooky forest", 20), Painted("Autumn leaves", 24), Painted("Santa's village", 24), Painted("New Year fireworks", 24), Painted("Golden sparkle", 20), Painted("Lantern festival", 20), Painted("Floating hearts", 24), Painted("Lucky clovers", 24),
            Painted("Blossom branch", 24), Painted("Palm sunset", 20), New("Swimming pool", Pool, 20, 640), Painted("Fireworks on the lake", 24), New("Stars and stripes", Flag, 20, 640), Painted("Birthday balloons", 24), Painted("Diwali night", 20), Painted("Hanukkah lights", 20), Painted("Carnival lights", 20), New("Rainbow silk", RainbowSilk, 8, 480),
            New("Sunset flow", () => Flow(0x3B1D6E, 0xE0457B, 0xFF9A56, 0x7A2E9E, 0xFFE0A3), 8, 320), New("Ocean flow", () => Flow(0x06264F, 0x0E7FB8, 0x25C9C1, 0x173F92, 0xC9FFF1), 8, 320), New("Pastel flow", () => Flow(0xBFD4FF, 0xF7C6E3, 0xFFE3C2, 0xCBB8FA, 0xFFFFFF), 8, 320), New("Dark flow", () => Flow(0x07080F, 0x17264F, 0x0B0C16, 0x3A1B5C, 0x3F7FC4), 8, 320),
            New("Light lines", () => LightLines(0x28C8FF, 0xA24BFF), 15, 960), New("Golden bokeh", () => Bokeh(0x140B08, 0x6B3A16, new[] { 0xFFB347, 0xFFD98A, 0xFF8A3C, 0xFFF0C9 }, 46), 12, 480), New("Party bokeh", () => Bokeh(0x0A0A1E, 0x3B1A5C, new[] { 0xFF4FA3, 0x4FB8FF, 0x9B6BFF, 0x4FF0C8, 0xFFC45A }, 46), 12, 480),
            New("Ink in water", () => Ink(0xF1F4F8, 0x5AA7E8, 0x7B5BD6, 0xF27BB1, false), 8, 640), New("Liquid gold", () => Ink(0x07070A, 0x1A1410, 0xB8792A, 0xFFE3A0, true), 8, 640), New("Light tunnel", Tunnel, 20, 640), new Place { Name = "Hex pulse", Stage = HexPulse, Pace = 15, Across = 960  }, new Place { Name = "Network", Stage = On(Deep, Network), Pace = 20, Across = 960  }, new Place { Name = "Dot wave", Stage = On(Dusk, DotWave), Pace = 20, Across = 960  }, New("Code rain", CodeRain, 15, 960), New("Music bars", MusicBars, 24, 960), New("Bubbles", Bubbles, 20, 640), New("Paper waves", () => PaperHills(new[] { 0xCDEBF2, 0x9FD8E3, 0x5FB7CC, 0x3A8DB4, 0x2A6696, 0x1F4675, 0x152C52 }, 0.45f), 15, 640),
            New("Earth from orbit", Orbit, 6, 960), New("Spiral galaxy", Galaxy, 8, 640), New("Black hole", BlackHole, 15, 640), New("Star trails", StarTrails, 8, 960),
            New("Moonlit sea", MoonSea, 14, 640), New("Shoreline", Shoreline, 15, 640), New("Rain on a pond", Pond, 20, 640), New("Waterfall", Falls, 24, 640), New("Jellyfish", Jellyfish, 20, 640),
            New("Blue sky", BlueSky, 8, 640), New("Fireflies", Fireflies, 20, 640), New("Golden field", GoldenField, 10, 640), New("Train ride", Train, 24, 640), New("Night traffic", Traffic, 24, 640), New("Breezy curtains", Curtains, 15, 640), New("Candles", Candles, 20, 640) };

        // The categories for all year. The ones for seasons and holidays are in Occasions.
        public static readonly KeyValuePair<string, string[]>[] Sets = {
            Set("Colours", "Blue hour", "Peach", "Lilac haze", "Sunrise", "Fresh mint", "Rose gold", "Midnight", "Graphite", "Studio grey", "Studio cream", "Studio navy", "Studio sage", "Painted canvas"),
            Set("Patterns", "Hex lights", "Wood and light", "Paper hills", "Paper arches", "Triangles", "White marble", "Black marble", "Terrazzo", "Linen", "Concrete", "Leaf wall"),
            Set("Rooms", "Window light", "Library", "Brick loft", "Living room", "Bright office", "Wooden shelves", "Coffee shop", "Gallery", "Paper screens", "Neon studio"),
            Set("Views", "Mountain lake", "Misty forest", "Quiet beach", "Desert dunes", "Green hills", "Lavender field", "Snowy peaks", "Blue mountains", "Bamboo path", "City at night", "Sunset skyline", "Rooftop evening", "Milky Way", "Ringed planet", "Earthrise"),
            Set("Animated colours", "Blue silk", "Rose silk", "Sunset flow", "Ocean flow", "Pastel flow", "Dark flow", "Liquid gold", "Ink in water", "Light lines", "Golden bokeh", "Party bokeh", "Bubbles", "Paper waves", "Lava lamp"),
            Set("Animated nature", "Northern lights", "Snowy forest", "Above the clouds", "Blue sky", "Waterfall", "Sunset sea", "Moonlit sea", "Shoreline", "Golden field", "Fireflies", "Rain on a pond", "Under the sea", "Jellyfish"),
            Set("Animated cosy", "Fireplace", "Rainy window", "Candles", "Breezy curtains", "Train ride", "Night traffic"),
            Set("Animated tech", "Neon drive", "Light tunnel", "Dot wave", "Network", "Hex pulse", "Code rain", "Music bars"),
            Set("Animated space", "Light speed", "Spiral galaxy", "Black hole", "Earth from orbit", "Nebula", "Star trails") };
        static KeyValuePair<string, string[]> Set(string name, params string[] each) { return new KeyValuePair<string, string[]>(name, each); }
        static Place New(string name, Func<Shade> make, int pace = 0, int across = 0) { return new Place { Name = name, Make = make, Pace = pace, Across = across }; }

        // Painted as a picture first, with things moving in front of it.
        static Place Painted(string name, int pace = 0) { return new Place { Name = name, Stage = (w, h) => EffectEngine.Scene(name, w, h), Pace = pace, Across = 960 }; }

        // ---- tools

        [MethodImpl(MethodImplOptions.AggressiveInlining)] static V Mix(V a, V b, float k) { k = k < 0 ? 0 : k > 1 ? 1 : k; a.R += (b.R - a.R) * k; a.G += (b.G - a.G) * k; a.B += (b.B - a.B) * k; return a; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static V Mix(int a, int b, float k) { k = (k < 0 ? 0 : k > 1 ? 1 : k) * (1 / 255f); float l = 1 / 255f - k; V v; v.R = (a >> 16 & 255) * l + (b >> 16 & 255) * k; v.G = (a >> 8 & 255) * l + (b >> 8 & 255) * k; v.B = (a & 255) * l + (b & 255) * k; return v; }
        // From 0 to 1 as x goes from a to b, easing in and out. a may be the larger one.
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Ease(float a, float b, float x) { x = (x - a) / (b - a); x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Sin(float x)
        {
            x = x * 0.15915494f + 0.5f; int whole = (int)x; if (x < whole) whole--; x -= whole + 0.5f; if (x > 0.25f) x = 0.5f - x; else if (x < -0.25f) x = -0.5f - x;
            float z = x * x; return x * (6.2831853f + z * (-41.341702f + z * (81.605249f + z * (-76.70586f + z * 42.058694f))));
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Exp(float x) { return x < -12 ? 0 : Quick.Exp(x); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Abs(float x) { return x < 0 ? -x : x; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Root(float x) { return (float)Math.Sqrt(x); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static int Floor(float x) { int i = (int)x; return x < i ? i - 1 : i; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Part(float x) { return x - Floor(x); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Rnd(int x, int y, int k = 0) { unchecked { uint n = (uint)(x * 374761393 + y * 668265263 + k * 1274126177); n = (n ^ n >> 13) * 1274126177; n ^= n >> 16; return (n & 0xFFFFFF) / 16777216f; } }

        // Cloudy noise on a tile that repeats without a seam: worked out once, then only looked up. One tile is 1 wide.
        const int Tile = 512; static readonly float[] cloud = MakeCloud();
        static float[] MakeCloud()
        {
            var all = new float[Tile * Tile]; float low = 9, high = -9;
            for (int y = 0; y < Tile; y++) for (int x = 0; x < Tile; x++)
            {
                float sum = 0, size = 1;
                for (int step = 128, o = 0; step >= 2; step /= 2, o++, size *= 0.52f)
                {
                    int cx = x / step, cy = y / step, many = Tile / step; float u = Ease(0, 1, x % step / (float)step), v = Ease(0, 1, y % step / (float)step);
                    float a = Rnd(cx, cy, o), b = Rnd((cx + 1) % many, cy, o), c = Rnd(cx, (cy + 1) % many, o), d = Rnd((cx + 1) % many, (cy + 1) % many, o);
                    sum += size * (a + (b - a) * u + (c - a + (a - b - c + d) * u) * v);
                }
                all[y * Tile + x] = sum; low = Math.Min(low, sum); high = Math.Max(high, sum);
            }
            for (int i = 0; i < all.Length; i++) all[i] = (all[i] - low) / (high - low);
            return all;
        }
        // The same numbers in one place in memory that never moves, which is quicker to read from.
        static readonly unsafe float* mist = (float*)System.Runtime.InteropServices.GCHandle.Alloc(cloud, System.Runtime.InteropServices.GCHandleType.Pinned).AddrOfPinnedObject();
        static unsafe float Fog(float x, float y)
        {
            x *= Tile; y *= Tile; int ix = Floor(x), iy = Floor(y); float u = x - ix, v = y - iy; ix &= Tile - 1; int jx = ix + 1 & Tile - 1; float* r = mist + (iy & Tile - 1) * Tile, s = mist + (iy + 1 & Tile - 1) * Tile;
            float a = r[ix], c = s[ix]; a += (r[jx] - a) * u; c += (s[jx] - c) * u; return a + (c - a) * v;
        }
        static float Star(float x, float y, float many, float share)
        {
            x *= many; y *= many; int cx = Floor(x), cy = Floor(y); float h = Rnd(cx, cy, 7); if (h > share) return 0;
            float dx = x - cx - 0.25f - Rnd(cx, cy, 8) * 0.5f, dy = y - cy - 0.25f - Rnd(cx, cy, 9) * 0.5f; return Exp(-(dx * dx + dy * dy) * 60) * (0.25f + h / share);
        }
        // A picture of a formula, for looking up again and again.
        static Shade Bake(int w, int h, Shade from)
        {
            var all = new V[w * h]; Rows.For(0, h, y => { for (int x = 0; x < w; x++) all[y * w + x] = from((x + 0.5f) * Wide / w, (y + 0.5f) / h, 0); });
            return (x, y, t) =>
            {
                float u = x * w / Wide - 0.5f, v = y * h - 0.5f; u = u < 0 ? 0 : u > w - 1.001f ? w - 1.001f : u; v = v < 0 ? 0 : v > h - 1.001f ? h - 1.001f : v; int i = (int)u, j = (int)v; u -= i; v -= j; i += j * w;
                return Mix(Mix(all[i], all[i + 1], u), Mix(all[i + w], all[i + w + 1], u), v);
            };
        }
        // The same, out of focus.
        static Shade Soft(int w, int h, int reach, Shade from)
        {
            var sharp = Bake(w, h, from); float step = Wide / w;
            for (int pass = 0; pass < 2; pass++)
            {
                var a = sharp; float r = reach; var across = Bake(w, h, (x, y, t) => { V s = new V(); float n = 0; for (int k = -reach; k <= reach; k++) { float g = Exp(-3f * k * k / (r * r)); s += a(x + k * step, y, 0) * g; n += g; } return s * (1 / n); });
                sharp = Bake(w, h, (x, y, t) => { V s = new V(); float n = 0; for (int k = -reach; k <= reach; k++) { float g = Exp(-3f * k * k / (r * r)); s += across(x, y + k * step, 0) * g; n += g; } return s * (1 / n); });
            }
            return sharp;
        }
        // Numbers that change from picture to picture but not from spot to spot, worked out once for each.
        static Func<float, float[]> Once(Func<float, float[]> make) { Tuple<float, float[]> last = null; return t => { var l = last; if (l == null || l.Item1 != t) last = l = Tuple.Create(t, make(t)); return l.Item2; }; }

        // Lights out of focus: x, y, size, colour and how bright for each.
        class Lamp { public float X, Y, Size, Bright, Beat; public V Colour; }
        static Lamp[][] Near(List<Lamp> all) { var near = new Lamp[18 * 11][]; for (int i = 0; i < near.Length; i++) { float x = i % 18 * 0.1f, y = i / 18 * 0.1f; near[i] = all.Where(l => l.X + l.Size > x && l.X - l.Size < x + 0.1f && l.Y + l.Size > y && l.Y - l.Size < y + 0.1f).ToArray(); } return near; }
        static V Lamps(Lamp[][] near, float x, float y, float t)
        {
            V sum = new V(); int cx = (int)(x * 10), cy = (int)(y * 10); if (x < 0 || y < 0 || cx > 17 || cy > 10) return sum; var all = near[cy * 18 + cx];
            foreach (var l in all)
            {
                float dx = x - l.X, dy = y - l.Y; if (dx > l.Size || dx < -l.Size || dy > l.Size || dy < -l.Size) continue; float d = Root(dx * dx + dy * dy) / l.Size; if (d > 1) continue;
                sum += l.Colour * (Ease(1, 0.86f, d) * (0.62f + 0.38f * d * d) * l.Bright * (l.Beat == 0 ? 1 : 0.72f + 0.28f * Sin(t * l.Beat + l.X * 40)));
            }
            return sum;
        }
        static float Ridge(float x, float at, float rough) { return Fog(x * rough, at) * 0.7f + Fog(x * rough * 3.1f, at + 0.37f) * 0.3f; }
        // How deep inside a row of pine trees a spot is: 0 outside, 1 inside.
        static float Pines(float x, float y, float ground, float size, int k)
        {
            float best = 0;
            for (int j = -1; j <= 1; j++)
            {
                int c = Floor(x / (size * 0.42f)) + j; float mid = (c + 0.5f + (Rnd(c, k, 1) - 0.5f) * 0.7f) * size * 0.42f, tall = size * (0.62f + 0.5f * Rnd(c, k, 2)), up = (ground - y) / tall; if (up > 1 || up < -0.6f) continue;
                float branch = Part(up * 9 + Rnd(c, k, 3)), wide = tall * 0.21f * (1 - up) * (0.62f + 0.38f * (1 - branch)) + tall * 0.006f; wide += (Fog(x * 9, y * 9) - 0.5f) * tall * 0.05f * (1 - up);
                best = Math.Max(best, Ease(0.0035f, -0.0035f, Abs(x - mid) - (up < 0 ? tall * 0.03f : wide)));
            }
            return best;
        }

        // ---- still

        static Shade WindowLight()
        {
            return (x, y, t) =>
            {
                float grain = Fog(x * 1.3f, y * 1.3f), fine = Fog(x * 5 + 0.3f, y * 5); V wall = Mix(0xB3A595, 0xCDBFAE, 0.35f + 0.5f * grain + 0.22f * (fine - 0.5f)) * (0.74 + 0.16 * (1 - y));
                // Sunlight through a window with six panes, falling at an angle, with the shadow of a plant in it.
                float u = x - 0.98f - (y - 0.5f) * 0.42f, v = y - 0.46f - u * 0.16f, blur = 0.006f + 0.02f * Ease(-0.4f, 0.5f, v), pu = Abs(Abs(u) - 0.17f), pv = Abs(Part(v / 0.27f + 0.5f) - 0.5f) * 0.27f;
                float pane = Ease(0.158f + blur, 0.158f - blur, pu) * Ease(0.125f + blur, 0.125f - blur, pv) * Ease(0.4f + blur, 0.4f - blur, Abs(v)), leaf = 0;
                for (int i = 0; i < 9; i++)
                {
                    float a = -2.75f + i * 0.29f, c = (float)Math.Cos(a), s = Sin(a), dx = u - 0.2f, dy = v - 0.44f, along = dx * c + dy * s, off = -dx * s + dy * c, reach = 0.4f + 0.12f * Rnd(i, 3); off += along * along * 0.55f * (i < 4 ? -1 : 1);
                    float q = along / reach; if (q > 0 && q < 1) leaf = Math.Max(leaf, Ease(0.012f, -0.008f, Abs(off) - 0.034f * Sin(q * 3.14f) * (1 - 0.4f * q)));
                }
                float sun = pane * (1 - 0.72f * leaf); return wall * (1 - 0.06f * pane) + new V(0.42, 0.29, 0.15) * sun * (0.75 + 0.35 * grain);
            };
        }

        static Shade Brick()
        {
            return (x, y, t) =>
            {
                float high = 0.052f, wide = 0.165f; int row = Floor(y / high); float across = x / wide + (row & 1) * 0.5f; int col = Floor(across); float bx = (across - col) * wide, by = y - row * high, wob = (Fog(x * 3, y * 3) - 0.5f) * 0.007f;
                float edge = Math.Min(Math.Min(bx, wide - bx), Math.Min(by, high - by)) + wob, face = Ease(0.0025f, 0.0065f, edge), h = Rnd(row, col, 4);
                V brick = Mix(Mix(0x7A4636, 0xA5644A, h), new V(h > 0.86f ? 0x3B2520 : 0xA9694C), h > 0.86f ? 0.7f : 0.35f * Fog(x * 2.2f, y * 2.2f)) * (0.72 + 0.5 * Fog(x * 6, y * 6 + 0.2f));
                V wall = Mix(new V(0x57504A) * (0.6 + 0.5 * Fog(x * 7, y * 7)), brick, face); wall *= 1 + 0.3f * (Ease(0.012f, 0.002f, by - 0.003f) - Ease(0.012f, 0.002f, high - by)) * face;
                // Three lamps along the top.
                float light = 0.34f; for (int i = 0; i < 3; i++) { float dx = x - 0.3f - i * 0.59f, dy = y + 0.05f, spread = 0.05f + dy * 0.36f; light += 1.25f * Exp(-dx * dx / (spread * spread)) * Exp(-dy * 2.1f) * Ease(0, 0.1f, dy); }
                return wall * new V(1.14, 0.98, 0.8) * light * 1.25f;
            };
        }

        static Shade Library()
        {
            // Books of every size, standing on six shelves.
            var tones = new[] { 0x7A2E2A, 0x24465E, 0x2F5D4A, 0xB98A45, 0x4A3560, 0xC9B999, 0x8C4A2B, 0x1F2D44, 0xA33B3B, 0x5E6B4E, 0xD6C7A8, 0x30303A }; const int shelves = 5; float shelf = 1f / shelves;
            var edges = new List<float>[shelves]; for (int s = 0; s < shelves; s++) { edges[s] = new List<float>(); for (float at = 0; at < 1.85f; at += 0.013f + 0.026f * Rnd(edges[s].Count, s, 5)) edges[s].Add(at); }
            return Soft(640, 360, 3, (x, y, t) =>
            {
                int s = Math.Min(shelves - 1, (int)(y / shelf)); float up = 1 - (y - s * shelf) / shelf; V wood = Mix(0x3A2113, 0x5D3820, Fog(x * 0.4f, y * 5)); float post = Abs(Part(x / 0.594f + 0.5f) - 0.5f) * 0.594f;
                float lamp = 0.5f + 0.9f * Exp(-((x - 1.45f) * (x - 1.45f) + (y - 0.3f) * (y - 0.3f)) * 3) + 0.5f * Exp(-((x - 0.25f) * (x - 0.25f) + (y - 0.6f) * (y - 0.6f)) * 4); V warm = new V(1.12, 0.92, 0.7) * lamp;
                if (up < 0.075f || post < 0.011f) return wood * warm * (up < 0.075f && up > 0.06f ? 1.3 : 0.95);
                int lo = 0, hi = edges[s].Count - 1; while (lo < hi) { int m = (lo + hi + 1) / 2; if (edges[s][m] <= x) lo = m; else hi = m - 1; }
                float from = edges[s][lo], to = lo + 1 < edges[s].Count ? edges[s][lo + 1] : from + 0.03f, in1 = (x - from) / (to - from), tall = 0.56f + 0.32f * Rnd(lo, s, 6); int group = Floor(from / 0.16f); bool gap = Rnd(group, s, 9) > 0.86f;
                float shade = 0.35f + 0.65f * Ease(1, 0.8f, up); if (gap || up - 0.075f > tall) return new V(0x1B100A) * warm * (0.75 + 0.5 * (1 - up));
                V book = new V(tones[(int)(Rnd(lo, s, 7) * tones.Length)]) * (0.62 + 0.5 * Sin(in1 * 3.14f)) * (0.85 + 0.3 * Fog(x * 4, y * 4)); float band = (up - 0.075f) / tall; if (Rnd(lo, s, 8) > 0.45f && (Abs(band - 0.8f) < 0.018f || Abs(band - 0.2f) < 0.018f)) book = new V(0xD8B25E) * 0.8;
                return book * warm * shade;
            });
        }

        static Shade Slats()
        {
            return (x, y, t) =>
            {
                float u = x / 0.052f; int k = Floor(u); u -= k; float round = Abs(u - 0.42f) / 0.36f; bool gap = round > 1; float grain = Fog(k * 0.173f + u * 0.02f, y * 0.35f + k * 0.31f), line = Fog(k * 0.31f + u * 0.16f, y * 0.1f);
                V wood = Mix(0x6B4226, 0xB07A48, 0.15f + 0.6f * grain + 0.4f * (line - 0.4f)) * (0.72 + 0.4 * Root(Math.Max(0, 1 - round * round))) * (0.9 + 0.22 * Rnd(k, 1)); if (gap) wood = new V(0x0C0806);
                // Light strips behind both edges, and a soft one from above.
                float left = Exp(-x * 2.5f), right = Exp(-(Wide - x) * 2.5f), top = Exp(-y * 2.2f); V glow = new V(1.15, 0.35, 0.95) * left + new V(0.2, 0.62, 1.45) * right + new V(0.72, 0.68, 0.66) * (0.5f + 0.75f * top);
                return wood * glow * 1.3 + (new V(0.5, 0.04, 0.25) * left * left + new V(0.02, 0.16, 0.55) * right * right) * 0.5;
            };
        }

        static Shade Hexagons()
        {
            var tones = new[] { 0x7A3CFF, 0x2F7BFF, 0x19D3E6, 0xFF3C9E, 0xFF7A3C }; const float size = 0.118f;
            Func<float, float, int[]> cell = (x, y) => { double q = (0.57735 * x - y / 3.0) / size, r = 2 / 3.0 * y / size, s = -q - r; int a = (int)Math.Round(q), b = (int)Math.Round(r), c = (int)Math.Round(s); double da = Math.Abs(a - q), db = Math.Abs(b - r), dc = Math.Abs(c - s); if (da > db && da > dc) a = -b - c; else if (db > dc) b = -a - c; return new[] { a, b }; };
            Func<int, int, bool> lit = (a, b) => { float x = size * 1.732f * (a + b / 2f), y = size * 1.5f * b; return Rnd(a, b, 3) > 0.42f && (x > 1.02f || x < 0.5f) && y < 0.86f && y > 0.06f; };
            var glow = Soft(160, 90, 11, (x, y, t) => { var c = cell(x, y); return lit(c[0], c[1]) ? new V(tones[(int)(Rnd(c[0], c[1], 5) * 5)]) : new V(); });
            return (x, y, t) =>
            {
                var c = cell(x, y); float dx = Abs(x - size * 1.732f * (c[0] + c[1] / 2f)), dy = Abs(y - size * 1.5f * c[1]), d = Math.Max(dx, dx * 0.5f + dy * 0.866f) / (size * 0.866f);
                V wall = new V(0x14151B) * (0.8 + 0.4 * Fog(x * 2, y * 2)) + glow(x, y, 0) * 0.75; if (!lit(c[0], c[1])) return wall;
                V tone = new V(tones[(int)(Rnd(c[0], c[1], 5) * 5)]); V face = Mix(tone, new V(1, 1, 1), 0.34f * (1 - d)) * (0.8 + 0.28 * (1 - d)) + new V(0.1, 0.1, 0.1) * Ease(0.8f, 0.9f, d); return Mix(wall, face, Ease(0.955f, 0.935f, d));
            };
        }

        static Shade City()
        {
            Shade town = (x, y, t) =>
            {
                V sky = Mix(0x0B1030, 0x5B3A6E, Ease(0.05f, 0.72f, y)); sky = Mix(sky, new V(0xE58A5E), Ease(0.45f, 0.78f, y) * 0.55f);
                for (int layer = 0; layer < 3; layer++)
                {
                    float wide = 0.13f - layer * 0.012f; int k = Floor(x / wide + layer * 0.37f); float u = Part(x / wide + layer * 0.37f), roof = 0.24f + layer * 0.12f + 0.3f * Rnd(k, layer, 1), side = 0.04f + 0.1f * Rnd(k, layer, 2); if (Rnd(k, layer, 9) > 0.7f && u > 0.3f && u < 0.7f) roof -= 0.05f; if (y < roof || u < side) continue;
                    V body = Mix(Mix(0x4A3F66, 0x232A48, layer / 2f), new V(0xB06A62), (2 - layer) * 0.14f * y); float cx = u * wide / 0.0125f, cy = (y - roof) / 0.02f; int ix = Floor(cx), iy = Floor(cy);
                    if (Abs(cx - ix - 0.5f) < 0.3f && Abs(cy - iy - 0.5f) < 0.3f && iy > 0 && Rnd(ix + k * 40, iy, layer + 20) > 0.5f + 0.1f * layer) body = Mix(0xFFC777, 0xBFD9FF, Rnd(ix + k * 40, iy, 31) > 0.72f ? 1 : 0) * (0.65 + 0.75 * Rnd(ix, iy + k, 5)); sky = body;
                }
                return sky;
            };
            var soft = Soft(960, 540, 3, town); var glow = Soft(240, 135, 9, (x, y, t) => { V c = town(x, y, 0); return c * Math.Max(0, c.R - 0.5f); });
            return (x, y, t) => { if (y < 0.8f) return soft(x, y, 0) + glow(x, y, 0) * 0.8; float d = y - 0.8f, wave = (Fog(x * 0.7f, y * 7) - 0.5f) * 0.05f; return (soft(x + wave, 0.8f - d * 1.6f, 0) + glow(x + wave, 0.8f - d, 0) * 0.8) * (0.62 - d) + new V(0.01, 0.015, 0.05); };
        }

        static V Ranges(float x, float y, V far, V near, V sky, float ground)
        {
            V c = sky; for (int i = 0; i < 4; i++) { float top = ground - 0.36f + i * 0.085f - (Ridge(x, 0.11f + i * 0.23f, 0.24f + i * 0.1f) - 0.5f) * (0.5f - i * 0.09f); if (y < top) continue; V rock = Mix(far, near, i / 3f), low = Mix(rock, far, Ease(top, ground + 0.04f, y) * 0.75f); c = Mix(c, low, Ease(top, top + 0.003f, y)); }
            return c;
        }
        static Shade Lake()
        {
            Shade above = (x, y, t) =>
            {
                float d = Root((x - 1.22f) * (x - 1.22f) + (y - 0.36f) * (y - 0.36f)); V sky = Mix(Mix(0x2B4A7E, 0xF4A878, Ease(0, 0.5f, y)), new V(0xFFE1B0), 0.9f * Exp(-d * 4.5f)); sky = Mix(sky, new V(0xFFD3B8), 0.6f * Ease(0.52f, 0.85f, Fog(x * 0.35f, y * 1.5f)) * Ease(0.5f, 0.1f, y));
                sky += new V(1, 0.85, 0.6) * Ease(0.036f, 0.03f, d); return Ranges(x, y, new V(0xC9907F), new V(0x1C2B45), sky, 0.66f);
            };
            return (x, y, t) =>
            {
                if (y < 0.66f) return above(x, y, 0); float d = y - 0.66f, wave = (Fog(x * 0.5f, 0.2f + y * 5) - 0.5f) * (0.01f + d * 0.11f); V back = above(x + wave, 0.66f - d * 1.25f - Abs(wave) * 0.4f, 0) * new V(0.72, 0.78, 0.88);
                back = Mix(back, new V(0x10233A), d * 1.1f); return Mix(back, new V(0xF6C9A4), 0.4f * Exp(-d * 60));
            };
        }

        static Shade Mist()
        {
            return (x, y, t) =>
            {
                float d = (x - 1.25f) * (x - 1.25f) + (y - 0.12f) * (y - 0.12f); V c = Mix(0x7FA08C, 0xEAF0D2, Exp(-d * 2.2f));
                for (int layer = 0; layer < 5; layer++)
                {
                    float gap = 0.12f + layer * 0.07f, near = layer / 4f, best = 0; for (int j = -1; j <= 1; j++) { int k = Floor(x / gap) + j; float mid = (k + 0.5f + (Rnd(k, layer, 1) - 0.5f) * 0.8f) * gap + (y - 0.5f) * (Rnd(k, layer, 2) - 0.5f) * 0.05f, r = (0.008f + layer * 0.0085f) * (0.7f + 0.6f * Rnd(k, layer, 3)) * (1 + 0.5f * Ease(0.75f, 1, y)); best = Math.Max(best, Ease(r + 0.0025f, r - 0.0025f, Abs(x - mid) + (Fog(x * 4, y * 2) - 0.5f) * 0.008f)); }
                    V trunk = Mix(new V(0x86A08E), new V(0x17231C), Root(near)); trunk *= 0.85 + 0.3 * Fog(x * 6, y * 0.8f); c = Mix(c, trunk, best);
                    float leaves = Ease(0.5f, 0.62f, Fog(x * (1.5f - near * 0.5f) + layer * 0.3f, y * 1.4f + layer * 0.17f) + 0.32f * (0.32f - y)); c = Mix(c, Mix(new V(0x8FB08C), new V(0x1D3322), near), leaves * (0.35f + 0.5f * near));
                    float floor = 0.8f + layer * 0.035f + (Fog(x * 0.8f, layer * 0.2f) - 0.5f) * 0.09f; c = Mix(c, Mix(new V(0x7C9A78), new V(0x1B2C1C), near) * (0.75 + 0.6 * Fog(x * 5, y * 5)), Ease(floor, floor + 0.03f, y));
                    c = Mix(c, new V(0xD5E3C8), (1 - near) * 0.26f * (0.6f + 0.6f * Fog(x * 0.5f, y * 0.9f + layer * 0.2f)));
                }
                // Shafts of light from the upper right.
                float a = (float)Math.Atan2(y + 0.35f, x - 1.6f), ray = Ease(0.45f, 0.8f, Fog(a * 0.55f, 0.4f)) * Ease(1.05f, 0.1f, y); return c + new V(0.34, 0.32, 0.18) * ray;
            };
        }

        static Shade Dunes()
        {
            return (x, y, t) =>
            {
                float d = Root((x - 0.42f) * (x - 0.42f) + (y - 0.3f) * (y - 0.3f)); V c = Mix(0x4E6FA8, 0xF9C99A, Ease(0, 0.5f, y)); c = Mix(c, new V(0xFFF0CF), Exp(-d * 6) * 0.9f) + new V(1, 0.9, 0.7) * Ease(0.05f, 0.044f, d);
                for (int i = 0; i < 4; i++)
                {
                    Func<float, float> line = u => 0.47f + i * 0.125f + 0.055f * Sin(u * (2.4f - i * 0.25f) + i * 2.1f) + 0.03f * Sin(u * 5.3f + i * 1.3f) ; float top = line(x); if (y < top - 0.002f) continue;
                    float slope = (line(x + 0.01f) - top) * 100, depth = y - top, lit = Ease(-0.12f, 0.16f, slope + (Fog(x * 0.25f, y * 0.5f) - 0.5f) * 0.16f - depth * 0.3f), ripple = 0.045f * Sin((y * 1.5f + 0.07f * Sin(x * 7) + Fog(x * 0.6f, y) * 0.12f) * (260 - i * 45)) * Ease(0, 0.06f, depth);
                    V sand = Mix(Mix(0x8A4B3C, 0xF0AE6C, lit), new V(0xF6C69A), 0.5f - i * 0.16f) * (0.97 + ripple + 0.1 * (Fog(x * 6, y * 9) - 0.5)); c = Mix(c, sand * (1 - 0.1 * i), Ease(top - 0.002f, top + 0.0015f, y));
                }
                return c;
            };
        }

        static Shade Beach()
        {
            return (x, y, t) =>
            {
                float cloudy = Ease(0.5f, 0.82f, Fog(x * 0.3f + 0.1f, y * 1.1f + 0.3f)) * Ease(0.48f, 0.15f, y); V sky = Mix(0x4FA6E0, 0xDDF1F7, Ease(0, 0.5f, y)); sky = Mix(sky, new V(1, 1, 1), cloudy * 0.85f); float hill = 0.47f - 0.09f * Ease(0.55f, 0.05f, Abs(x - 1.72f)) * (0.7f + 0.6f * Fog(x * 0.9f, 0.3f)); if (y > hill && y < 0.5f) sky = Mix(0x5C8C86, 0x8DB9B4, Fog(x * 3, y * 3));
                if (y < 0.47f) return sky; float shore = 0.745f + 0.035f * Sin(x * 2.3f + 0.6f) + 0.012f * Sin(x * 6.1f) + (Fog(x * 0.7f, 0.6f) - 0.5f) * 0.03f, deep = Ease(shore, 0.47f, y), glint = Ease(0.62f, 0.8f, Fog(x * 0.8f, 1 / (y - 0.4f) * 0.35f)); V sea = Mix(Mix(0x9BE3D6, 0x2FB3C2, Ease(0, 0.45f, deep)), new V(0x1D6FA5), Ease(0.4f, 1, deep)); sea = Mix(sea, new V(1, 1, 1), glint * 0.3f);
                foreach (float off in new[] { 0.045f, 0.105f }) { float f = y - shore + off + (Fog(x * 0.9f, off * 9) - 0.5f) * 0.03f; sea = Mix(sea, new V(1, 1, 1), Ease(0.013f, 0, Abs(f)) * Ease(0.38f, 0.6f, Fog(x * 3, y * 5))); }
                float dry = y - shore; V sand = Mix(0xB99B72, 0xF0DDB8, Ease(0.005f, 0.07f, dry)) * (0.93 + 0.14 * Fog(x * 7, y * 7) + 0.08 * (Fog(x * 0.8f, y * 2) - 0.5)); V c = Mix(sea, sand, Ease(-0.004f, 0.006f, dry)); return Mix(c, new V(1, 1, 1), 0.85f * Ease(0.012f, 0.002f, Abs(dry + (Fog(x * 4, 0.2f) - 0.5f) * 0.02f)));
            };
        }

        static Shade Planet()
        {
            return (x, y, t) =>
            {
                float n = Fog(x * 0.35f, y * 0.35f), m = Fog(x * 0.6f + n * 0.4f, y * 0.6f + 0.4f); V c = Mix(new V(0x04050F), new V(0x2A1A55), Ease(0.35f, 0.9f, n) * 0.9f) + new V(0x0E4A6E) * Ease(0.5f, 0.95f, m) * 0.7; c += new V(0.9, 0.95, 1) * (Star(x, y, 34, 0.3f) * 0.8f + Star(x + 3, y, 80, 0.3f) * 0.5f);
                const float px = 1.28f, py = 0.42f, r = 0.25f; float dx = x - px, dy = y - py, d = Root(dx * dx + dy * dy), cs = 0.936f, sn = -0.352f, u = dx * cs + dy * sn, v = (-dx * sn + dy * cs) / 0.24f, ring = Root(u * u + v * v) / r;
                float band = ring > 1.28f && ring < 2.15f ? Ease(1.28f, 1.34f, ring) * Ease(2.15f, 2.08f, ring) * (0.35f + 0.65f * Fog(ring * 1.6f, 0.3f)) * (Abs(ring - 1.78f) < 0.035f ? 0.12f : 1) : 0; bool front = v > 0; V dust = Mix(0xD9B98C, 0x9FB2D8, Ease(1.4f, 2.1f, ring));
                float dark = u > 0 && u * u * 0.1f + v * v * 0.0576f < r * r * 0.9f && !front ? 0.12f : 1; if (!front) c = Mix(c, dust * dark, band * 0.85f); c += new V(0.35, 0.5, 1) * 0.3 * Exp(-Math.Max(0, d - r) * 26) * Ease(0.3f, -0.3f, dx + dy);
                if (d < r + 0.002f) { float nz = Root(Math.Max(0, 1 - d * d / (r * r))), light = Math.Max(0, -dx / r * 0.62f - dy / r * 0.42f + nz * 0.55f), lat = (-dx * sn + dy * cs) / r; V ground = Mix(Mix(0x8E5A48, 0xF0C79A, Fog(lat * 0.45f + (Fog(u * 1.5f, lat) - 0.5f) * 0.05f, 0.2f)), new V(0xC98AA0), Fog(lat * 0.9f, 0.7f) * 0.5f); ground = ground * (light * 1.25f + 0.015f) + new V(0.3, 0.45, 0.9) * (float)Math.Pow(1 - nz, 3) * light; c = Mix(c, ground, Ease(r + 0.002f, r - 0.002f, d)); }
                if (front) c = Mix(c, dust, band * 0.9f); return c;
            };
        }

        static Shade Blend(int a, int b, int c, int d)
        {
            V va = new V(a), vb = new V(b), vc = new V(c), vd = new V(d);
            return (x, y, t) => { float u = x / Wide + (Fog(x * 0.12f, y * 0.12f) - 0.5f) * 0.5f, v = y + (Fog(x * 0.12f + 0.5f, y * 0.12f) - 0.5f) * 0.5f; V m = Mix(Mix(va, vb, Ease(0, 1, u)), Mix(vd, vc, Ease(0.1f, 1, u)), Ease(0.1f, 1, v)); float g = (Rnd((int)(x * 1500), (int)(y * 1500)) - 0.5f) * 0.012f; return m + new V(g, g, g); };
        }

        // ---- moving

        static Shade Aurora()
        {
            Func<float, float, int, float> top = (x, y, i) => 0.77f + i * 0.09f - (Ridge(x, 0.4f + i * 0.2f, 0.3f + i * 0.14f) - 0.5f) * (0.34f - i * 0.14f);
            var sky = Bake(960, 540, (x, y, t) => Mix(0x040818, 0x123048, Ease(0, 0.8f, y)) + new V(0.8, 0.9, 1) * (Star(x, y, 30, 0.35f) + Star(x + 5, y, 62, 0.35f) * 0.45f) * Ease(0.75f, 0.3f, y));
            var hills = Bake(960, 540, (x, y, t) => { V c = new V(); for (int i = 0; i < 2; i++) { float up = top(x, y, i); if (y > up) c = i == 0 ? Mix(0x1A3347, 0x0B1A28, Ease(0, 0.12f, y - up)) + new V(0.03, 0.16, 0.12) * Exp(-(y - up) * 22) : new V(0x050B12); } return c; });
            var line = new float[1200]; for (int i = 0; i < line.Length; i++) line[i] = Math.Min(top(i / 600f, 0, 0), top(i / 600f, 0, 1));
            return (x, y, t) =>
            {
                float edge = line[Math.Max(0, Math.Min(1199, (int)(x * 600)))]; if (y > edge + 0.004f) return hills(x, y, 0); V c = sky(x, y, 0);
                for (int i = 0; i < 3; i++)
                {
                    float fold = 0.45f + i * 0.09f + 0.34f * (Fog(x * 0.13f + t * 0.0045f + i * 0.31f, 0.1f + i * 0.27f + t * 0.002f) - 0.5f) + 0.025f * Sin(x * 5 + t * 0.5f + i * 2), up = fold - y; float glow = up > 0 ? Exp(-up * (4.6f + i)) : Exp(up * 46); if (glow < 0.01f) continue;
                    float rays = 0.25f + 1.25f * Ease(0.25f, 0.85f, Fog(x * 0.9f + t * 0.012f + i * 0.4f, t * 0.011f + i * 0.5f)), part = 0.35f + 0.9f * Fog(x * 0.22f - t * 0.006f, 0.6f + i * 0.2f); c += Mix(new V(0.16, 1, 0.6), new V(0.5, 0.22, 1), up * 3.1f) * (glow * rays * part * (0.85f - i * 0.17f));
                }
                return y > edge ? Mix(c, hills(x, y + 0.004f, 0), (y - edge) / 0.004f) : c;
            };
        }

        static Shade Rain()
        {
            // The street outside, out of focus, seen through a wet window.
            var tones = new[] { 0xFFB35C, 0xFF7A4D, 0xFFD9A0, 0x6FB7FF, 0xFF4D6A, 0x54E0C7, 0xFFC46B, 0xB08CFF }; var lamps = new List<Lamp>();
            for (int i = 0; i < 74; i++) { float far = Rnd(i, 1); lamps.Add(new Lamp { X = Rnd(i, 2) * 1.9f - 0.06f, Y = 0.3f + 0.36f * Rnd(i, 3) + 0.22f * far * far, Size = 0.022f + 0.058f * far, Bright = 0.62f - 0.34f * far, Colour = new V(tones[(int)(Rnd(i, 4) * tones.Length)]) }); }
            var near = Near(lamps); var street = Soft(480, 270, 2, (x, y, t) => Mix(Mix(0x0A1226, 0x24324F, Ease(0, 0.55f, y)), new V(0x0C0F1A), Ease(0.6f, 1, y)) + new V(0.35, 0.2, 0.1) * 0.5 * Exp(-(y - 0.55f) * (y - 0.55f) * 16) + Lamps(near, x, y, 0));
            // Where each running drop is now: its height, its lane and its size.
            var runs = Once(t => { var all = new float[22 * 3]; for (int j = 0; j < 22; j++) { float run = t * (0.045f + 0.075f * Rnd(j, 1, 2)) + Rnd(j, 2, 2) * 1.5f; int turn = Floor(run / 1.5f); float go = run - turn * 1.5f; all[j * 3] = go - 0.12f + 0.035f * Sin(go * 21 + j); all[j * 3 + 1] = (j - 2 + 0.2f + 0.6f * Rnd(j, turn, 5)) * 0.105f; all[j * 3 + 2] = 0.013f + 0.008f * Rnd(j, turn, 6); } return all; });
            return (x, y, t) =>
            {
                float bx = 0, by = 0, wet = 0, clear = 0;
                // Small drops that sit still and slowly come and go.
                for (int layer = 0; layer < 2; layer++)
                {
                    float cell = layer == 0 ? 0.034f : 0.058f, gy = y / cell + (Fog(x * 0.9f, layer * 0.4f) - 0.5f) * 5, gx = x / cell + Floor(gy) * 0.37f; int cx = Floor(gx), cy = Floor(gy); float life = Part(t * 0.03f + Rnd(cx, cy, 3 + layer)), r = (0.11f + 0.24f * Rnd(cx, cy, 5 + layer)) * Ease(0, 0.08f, life) * Ease(1, 0.8f, life); if (Rnd(cx, cy, 11 + layer) > 0.34f) continue;
                    float dx = gx - cx - 0.35f - 0.3f * Rnd(cx, cy, 6 + layer), dy = gy - cy - 0.35f - 0.3f * Rnd(cx, cy, 7 + layer), d = (dx * dx + dy * dy * 0.75f) / (r * r + 0.0001f); if (d < 1) { bx = dx / r; by = dy / r; wet = Ease(1, 0.7f, d); }
                }
                // Drops that run down and leave a clear track.
                var now = runs(t); int col = Floor(x / 0.105f) + 2; for (int j = col - 1; j <= col + 1; j++)
                {
                    if (j < 0 || j > 21) continue; float dx = x - now[j * 3 + 1], dy = y - now[j * 3], r = now[j * 3 + 2]; if (dx > 0.045f || dx < -0.045f || dy > r || dy < -0.42f) continue; dx -= 0.012f * Sin(y * 17 + j * 3) + 0.006f * Sin(y * 43 + j);
                    float d = (dx * dx + dy * dy * (dy < 0 ? 0.32f : 1)) / (r * r); if (d < 1) { bx = dx / r; by = dy / r * 0.8f; wet = Ease(1, 0.75f, d); } else if (dy < 0 && dy > -0.42f && Abs(dx) < r * 0.62f) clear = Math.Max(clear, Ease(r * 0.62f, r * 0.2f, Abs(dx)) * Ease(-0.42f, -0.05f, dy));
                }
                V c = street(x, y, 0) * (0.8f + 0.12f * clear) + new V(0.045, 0.055, 0.075) * (1 - clear); if (wet <= 0) return c;
                // A drop shows the street upside down.
                V inside = street(x - bx * 0.16f, 0.5f - by * 0.27f, 0) * 1.15 + new V(0.6, 0.7, 0.85) * 0.5 * Ease(0.35f, 0, (bx + 0.35f) * (bx + 0.35f) + (by + 0.45f) * (by + 0.45f)); return Mix(c, inside * (0.72 - 0.28 * by), wet);
            };
        }

        static Shade Fire()
        {
            const float mid = 1.36f, half = 0.24f; Func<float, float, float> hole = (x, y) => { float dx = Math.Max(0, Abs(x - mid) - half + 0.05f), dy = Math.Max(0, 0.53f - y); return Root(dx * dx + dy * dy); };
            var candles = new List<Lamp>(); for (int i = 0; i < 13; i++) candles.Add(new Lamp { X = 0.98f + 0.062f * i, Y = 0.285f + 0.022f * Sin(i * 1.9f), Size = 0.017f + 0.009f * Rnd(i, 1), Bright = 0.85f, Beat = 1.2f + 2 * Rnd(i, 2), Colour = new V(1, 0.66, 0.3) });
            var near = Near(candles); var room = Bake(960, 540, (x, y, t) =>
            {
                float d = hole(x, y); if (d < 0.05f && y < 0.9f) return new V(0x120806) * (0.6 + 0.8 * Fog(x * 3, y * 3)); V wall = Mix(0x3A2E33, 0x4C3B3C, Fog(x * 0.7f, y * 0.7f)) * (0.8 + 0.2 * Ease(0.9f, 0.2f, y));
                // A panelled wall, a stone surround, the mantel and the floor.
                float pu = Abs(Part(x / 0.42f) - 0.5f) * 0.42f, pv = Math.Min(Abs(y - 0.08f), Abs(y - 0.7f)); if (x < 0.95f && y < 0.74f) wall *= 1 + 0.35f * Ease(0.006f, 0, Abs(pu - 0.175f)) * (y > 0.08f && y < 0.7f ? 1 : 0) + 0.35f * Ease(0.006f, 0, pv) * (pu < 0.175f ? 1 : 0);
                bool stone = Abs(x - mid) < 0.375f && y > 0.36f && y < 0.9f; if (stone) { int row = Floor((y - 0.36f) / 0.068f); float u = x / 0.15f + (row & 1) * 0.5f; int k = Floor(u); float e = Math.Min(Math.Min(u - k, 1 - u + k) * 0.15f, Math.Min(Part((y - 0.36f) / 0.068f), 1 - Part((y - 0.36f) / 0.068f)) * 0.068f); wall = Mix(new V(0x2A2220), Mix(0x7D6A5E, 0xA08E7E, Rnd(row, k)) * (0.7 + 0.55 * Fog(x * 4, y * 4)), Ease(0.001f, 0.007f, e)); }
                if (Abs(x - mid) < 0.43f && y > 0.315f && y < 0.365f) wall = Mix(0x4A2A17, 0x8A5530, Fog(x * 0.7f, y * 7)) * (y < 0.325f ? 1.5 : 1); if (y > 0.9f) wall = Mix(0x2E1A10, 0x5A3520, Fog(x * 0.5f / (y - 0.6f), y * 3)) * 0.9; else if (y > 0.865f && !stone) wall = new V(0x5B4A48); return wall;
            });
            return (x, y, t) =>
            {
                float beat = 0.86f + 0.22f * (Fog(t * 0.09f, 0.3f) - 0.5f) + 0.12f * (Fog(t * 0.5f, 0.7f) - 0.5f), d = hole(x, y), dx = x - mid, dy = y - 0.8f; V c = room(x, y, 0) * new V(1.05, 0.62, 0.34) * (0.42f + 2.3f * beat * Exp(-Root(dx * dx + dy * dy) * 2.7f)) + room(x, y, 0) * new V(0.15, 0.17, 0.26);
                if (d < 0.052f && y < 0.9f)
                {
                    float up = (0.885f - y) / 0.36f, u = dx / half, lick = Fog(x * 1.15f + 0.1f * Sin(t * 1.3f + y * 9), y * 0.62f + t * 0.36f) * 0.62f + Fog(x * 2.7f, y * 1.3f + t * 0.62f) * 0.38f, shape = lick * 1.62f - up * 0.98f - u * u * 0.62f + 0.12f, heat = Ease(0.12f, 0.85f, shape);
                    V flame = new V(1.5, 0.36, 0.05) * heat + new V(0.9, 0.75, 0.2) * heat * heat + new V(0.3, 0.45, 0.4) * (float)Math.Pow(heat, 5); c = c * (1 - 0.7f * heat) + flame * Ease(0.052f, 0.035f, d) + new V(0.32, 0.08, 0.01) * beat * Exp(-up * 2);
                    for (int i = 0; i < 3; i++) { float ly = 0.868f - 0.02f * (i == 1 ? 2.1f : 0) + (dx - (i - 1) * 0.08f) * (i - 1) * 0.16f, r = 0.022f, off = (y - ly) / r; if (Abs(off) < 1 && Abs(dx - (i - 1) * 0.05f) < 0.15f) c = Mix(0x1C0D07, 0x57301A, Fog(x * 3, y * 9)) * (0.6 + 0.4 * off) + new V(1.2, 0.3, 0.04) * Ease(0.52f, 0.78f, Fog(x * 5 + i, y * 7 + t * 0.02f)) * beat; }
                }
                return c + Lamps(near, x, y, t);
            };
        }

        // How far the wind has each row of flakes to the side, for four layers.
        static readonly Func<float, float[]> sway = Once(t => { var all = new float[4 * 513]; for (int layer = 0; layer < 4; layer++) for (int i = 0; i <= 512; i++) all[layer * 513 + i] = 0.02f * Sin(t * 0.5f + i / 512f * 4 + layer) + t * 0.008f * (layer - 1); return all; });
        static V Flakes(V c, float x, float y, float t, float bright)
        {
            var side = sway(t); int row = Math.Max(0, Math.Min(512, (int)(y * 512)));
            for (int layer = 0; layer < 4; layer++)
            {
                float cell = 0.045f + layer * 0.032f, gx = (x + side[layer * 513 + row]) / cell, gy = (y - t * (0.045f + layer * 0.026f)) / cell + layer * 3.3f; int cx = Floor(gx), cy = Floor(gy); if (Rnd(cx, cy, layer) > 0.62f) continue;
                float dx = gx - cx - 0.25f - 0.5f * Rnd(cx, cy, layer + 5), dy = gy - cy - 0.25f - 0.5f * Rnd(cx, cy, layer + 9), r = 0.07f + 0.05f * Rnd(cx, cy, layer + 13), d = (dx * dx + dy * dy) / (r * r); if (d < 1) c = Mix(c, new V(1, 1, 1), (1 - d) * bright * (0.95f - layer * 0.13f));
            }
            return c;
        }
        static Shade Snow()
        {
            var still = Bake(960, 540, (x, y, t) =>
            {
                float d = (x - 0.5f) * (x - 0.5f) + (y - 0.34f) * (y - 0.34f); V c = Mix(Mix(0x5D7FA8, 0xDCD8E6, Ease(0, 0.6f, y)), new V(0xFFE9D2), Exp(-d * 9) * 0.9f);
                for (int i = 0; i < 4; i++) { float ground = 0.6f + i * 0.095f + (Fog(x * 0.3f, i * 0.27f) - 0.5f) * 0.07f, near = i / 3f; V wood = Mix(new V(0xA9B8CF), new V(0x1D3042), near), snow = Mix(new V(0xDDE3F0), new V(0xF4F6FC), near); float frost = Ease(0.42f, 0.7f, Fog(x * 5, y * 7)) * (0.75f - 0.3f * near); c = Mix(c, Mix(wood, snow, frost), Pines(x, y, ground, 0.24f + i * 0.13f, i + 40)); c = Mix(c, snow * (0.82 + 0.22 * Fog(x * 0.8f, y * 2.5f)), Ease(ground - 0.004f, ground + 0.012f, y)); c = Mix(c, new V(0xE3E6F1), (1 - near) * 0.3f * Ease(0.3f, 0.7f, y)); }
                return c;
            });
            return (x, y, t) => Flakes(still(x, y, 0), x, y, t, 0.9f);
        }

        static Shade Tree()
        {
            var bulbs = new[] { 0xFF4A3D, 0xFFC24A, 0x4ADE80, 0x5AA9FF, 0xFFE3B0, 0xFF6FB0 }; var lamps = new List<Lamp>(); const float mid = 1.4f, top = 0.13f, foot = 0.87f;
            for (int i = 0; i < 74; i++) { float down = Root(Rnd(i, 1)), y = top + 0.07f + (foot - top - 0.12f) * down, x = mid + (Rnd(i, 2) * 2 - 1) * 0.27f * (y - top) / (foot - top); lamps.Add(new Lamp { X = x, Y = y, Size = 0.013f + 0.012f * Rnd(i, 3), Bright = 0.95f, Beat = 0.8f + 2.4f * Rnd(i, 5), Colour = new V(bulbs[(int)(Rnd(i, 4) * bulbs.Length)]) }); }
            for (int i = 0; i < 30; i++) { float u = i / 29f; lamps.Add(new Lamp { X = u * 1.06f, Y = 0.07f + 0.075f * Abs(Sin(u * 9.42f)), Size = 0.015f + 0.006f * Rnd(i, 7), Bright = 0.8f, Beat = 0.7f + 1.5f * Rnd(i, 8), Colour = new V(1, 0.75, 0.42) }); }
            var near = Near(lamps); var room = Soft(640, 360, 3, (x, y, t) =>
            {
                float dx = x - mid, dy = y - 0.5f; V c = Mix(0x3B1F20, 0x5A3330, Fog(x * 0.5f, y * 0.5f)) * (0.55f + 0.9f * Exp(-(dx * dx + dy * dy) * 3)); if (y > 0.86f) c = Mix(0x2B170F, 0x5C3822, Fog(x * 0.4f, y * 5)) * (0.7f + 0.8f * Exp(-dx * dx * 4));
                // A window with the night outside.
                if (Abs(x - 0.42f) < 0.215f && Abs(y - 0.42f) < 0.25f) { bool bar = Abs(x - 0.42f) < 0.007f || Abs(y - 0.42f) < 0.007f || Abs(x - 0.42f) > 0.198f || Abs(y - 0.42f) > 0.233f; c = bar ? new V(0xA88B76) : Mix(Mix(0x0F1D3F, 0x3A5384, Ease(0.17f, 0.6f, y)), new V(0xC9D8F2), Ease(0.6f, 0.63f, y + 0.02f * Sin(x * 14))); }
                float up = (foot - y) / (foot - top), step = Part(up * 6), wide = 0.31f * (1 - up) * (0.8f + 0.28f * (1 - step)); if (up > 0 && up < 1 && Abs(dx) < wide + (Fog(x * 4, y * 4) - 0.5f) * 0.04f) c = Mix(0x0B2416, 0x2C6B3B, Fog(x * 4, y * 4)) * (0.55 + 0.6 * (1 - step) + 0.3 * (1 - Abs(dx) / (wide + 0.01f)));
                if (up <= 0 && up > -0.09f && Abs(dx) < 0.034f) c = new V(0x3C2415); for (int i = 0; i < 4; i++) { float bx = mid - 0.33f + i * 0.2f, s = 0.055f + 0.02f * Rnd(i, 9); if (Abs(x - bx) < s && y < 0.955f && y > 0.955f - s * 1.5f) c = Abs(x - bx) < 0.008f || Abs(y - 0.955f + s * 0.8f) < 0.008f ? new V(0xF4D58A) : new V(new[] { 0xB3262E, 0x1F6F4A, 0x2D4F9E, 0xC98B2B }[i]) * 0.9; }
                return c;
            });
            return (x, y, t) =>
            {
                V c = room(x, y, 0) + Lamps(near, x, y, t); float dx = x - mid, dy = y - top, d = Root(dx * dx + dy * dy); c += new V(1, 0.82, 0.4) * (Exp(-d * 34) * 1.6f + 0.55f * Exp(-Abs(dx) * 130) * Exp(-Abs(dy) * 17) + 0.55f * Exp(-Abs(dy) * 130) * Exp(-Abs(dx) * 17)) * (0.9f + 0.1f * Sin(t * 1.7f));
                if (Abs(x - 0.42f) < 0.195f && Abs(y - 0.42f) < 0.23f && Abs(x - 0.42f) > 0.01f && Abs(y - 0.42f) > 0.01f) c = Flakes(c, x, y, t, 0.75f); return c;
            };
        }

        static Shade Clouds()
        {
            return (x, y, t) =>
            {
                const float line = 0.4f; float dx = x - 1.18f, dy = y - 0.33f, d = Root(dx * dx + dy * dy); V sky = Mix(Mix(0x2F5CA8, 0xF7B98A, Ease(0, line, y)), new V(0xFFF1CF), Exp(-d * 5.5f)) + new V(1, 0.9, 0.7) * Ease(0.036f, 0.029f, d); if (y < line - 0.03f) return Mix(sky, new V(0xFFD9BC), 0.4f * Ease(0.55f, 0.85f, Fog(x * 0.35f + t * 0.0012f, y * 2)));
                float z = 0.115f / (y - line + 0.06f), u = (x - 0.9f) * z * 0.52f, v = z * 0.75f + t * 0.0055f, a = Fog(u + 0.3f, v) * 0.72f + Fog(u * 2.6f, v * 2.6f - t * 0.002f) * 0.28f, b = Fog(u + 0.3f + 0.02f, v + 0.035f) * 0.72f + Fog(u * 2.6f + 0.05f, v * 2.6f + 0.09f - t * 0.002f) * 0.28f, lit = Ease(-0.13f, 0.17f, a - b), thick = Ease(0.26f, 0.62f, a);
                V cloud = Mix(Mix(0x6E7FB0, 0xFFE4C6, lit), new V(1, 1, 1), 0.25f * thick * lit), gap = Mix(0x33558F, 0x8E9AC2, Ease(1, line, y)); V c = Mix(gap, cloud, 0.3f + 0.7f * thick); c = Mix(c, new V(0xFBD0A8), Exp(-(y - line + 0.03f) * 7) * 0.85f); return Mix(sky, c, Ease(line - 0.03f, line + 0.012f, y + (Fog(x * 0.8f + t * 0.002f, 0.4f) - 0.5f) * 0.04f)) + new V(0.28, 0.17, 0.06) * Exp(-d * 4);
            };
        }

        static Shade Sea()
        {
            return (x, y, t) =>
            {
                const float line = 0.52f, sx = 1.2f; float dx = x - sx, dy = y - 0.43f, d = Root(dx * dx + dy * dy);
                if (y < line) { V sky = Mix(Mix(0x2A2F6B, 0xE8657A, Ease(0, 0.36f, y)), new V(0xFFB35E), Ease(0.25f, line, y)); float bank = Ease(0.5f, 0.8f, Fog(x * 0.3f + t * 0.0015f, y * 1.7f + 0.2f)); sky = Mix(sky, Mix(0x7A3E78, 0xFFB08A, Ease(0.1f, 0.5f, y)), bank * 0.65f); return Mix(sky, new V(0xFFE9B0), Exp(-d * 6) * 0.85f) + new V(1, 0.85, 0.5) * Ease(0.066f, 0.06f, d); }
                float z = 0.09f / (y - line + 0.012f), a = Fog((x - 0.9f) * z * 0.45f + t * 0.006f, z * 1.5f + t * 0.02f), b = Fog((x - 0.9f) * z * 1.1f - t * 0.011f, z * 3.4f + t * 0.034f), wave = a * 0.6f + b * 0.4f, near = Ease(line, 1, y); V sea = Mix(0xC45F6E, 0x1B2550, Ease(0, 0.75f, near)); sea = Mix(sea * (0.72 + 0.55 * wave), new V(0xF2907C), 0.35f * Ease(0.55f, 0.75f, wave) * (1 - near));
                float path = Exp(-dx * dx / (0.004f + 0.075f * near)), spark = Ease(0.56f - 0.05f * path, 0.7f, wave + (b - 0.5f) * 0.35f); return sea + new V(1.35, 0.8, 0.36) * path * (spark * 1.25f + 0.2f * (1 - near)) + new V(0.5, 0.25, 0.1) * Exp(-(y - line) * 60) * Exp(-dx * dx * 3);
            };
        }

        static Shade Reef()
        {
            var kelp = new float[18]; for (int i = 0; i < 9; i++) { kelp[i * 2] = i % 2 == 0 ? 0.05f + i * 0.036f : Wide - 0.04f - i * 0.038f; kelp[i * 2 + 1] = 0.4f + 0.38f * Rnd(i, 5); }
            // Seven fish (place, size, tail, colour), then sixteen bubbles (place, size).
            var swim = Once(t =>
            {
                var all = new float[35 + 48];
                for (int i = 0; i < 7; i++) { float go = Part(t * (0.013f + 0.01f * Rnd(i, 1)) + Rnd(i, 2)) * 2.2f - 0.2f; all[i * 5] = i % 2 == 0 ? go : Wide - go; all[i * 5 + 1] = 0.24f + 0.42f * Rnd(i, 3) + 0.018f * Sin(t * 0.8f + i); all[i * 5 + 2] = 0.018f + 0.016f * Rnd(i, 4); all[i * 5 + 3] = 0.12f * Sin(t * 9 + i); all[i * 5 + 4] = Rnd(i, 6); }
                for (int i = 0; i < 16; i++) { float up = Part(t * (0.045f + 0.04f * Rnd(i, 11)) + Rnd(i, 12)); all[35 + i * 3] = 1.9f * Rnd(i, 14) + 0.012f * Sin(up * 30 + i); all[36 + i * 3] = 1.05f - up * 1.15f; all[37 + i * 3] = 0.004f + 0.008f * Rnd(i, 13); }
                return all;
            });
            return (x, y, t) =>
            {
                V c = Mix(Mix(0x3FC4D6, 0x0E5C93, Ease(0, 0.62f, y)), new V(0x05223F), Ease(0.45f, 1.05f, y)); float a = (x - 0.95f) / (y + 0.55f), ray = Ease(0.42f, 0.86f, Fog(a * 0.55f + t * 0.004f, 0.2f + t * 0.007f)) * 0.7f + Ease(0.45f, 0.85f, Fog(a * 1.2f - t * 0.007f, 0.7f + t * 0.005f)) * 0.45f; c += new V(0.36, 0.72, 0.68) * ray * Ease(0.95f, 0, y) * 0.75;
                float ripple = Ease(0.09f, 0, y); if (ripple > 0) c += new V(0.45, 0.6, 0.55) * ripple * Ease(0.4f, 0.8f, Fog(x * 0.8f + t * 0.014f, y * 3 - t * 0.01f));
                float sand = y < 0.8f ? 1 : 0.9f - 0.05f * Sin(x * 2 + 1) + (Fog(x * 0.5f, 0.3f) - 0.5f) * 0.08f; if (y > sand) c = Mix(0x1D5A6E, 0x4E9A9C, 0.25f + 0.55f * Fog(x * 1.8f, y * 5) + 0.35f * Ease(0.55f, 0.75f, Fog(x * 1.2f + t * 0.011f, y * 2.4f - t * 0.008f)));
                // Rocks and kelp at the sides, then a few fish and bubbles.
                float side = Math.Min(x, Wide - x); if (y > 0.5f) { float rock = 0.98f - 0.4f * Exp(-side * 5.5f) - (Fog(x * 1.3f, 0.8f) - 0.5f) * 0.15f; if (y > rock) c = Mix(Mix(0x0D3A52, 0x1C6470, Fog(x * 3, y * 3)), new V(0xD0607A), Ease(0.62f, 0.72f, Fog(x * 2.4f + 0.4f, y * 2.4f)) * 0.45f) * (0.7 + 0.5 * Fog(x * 7, y * 7)); }
                float bend = 0.95f - y; if (bend > 0 && side < 0.45f) for (int i = 0; i < 9; i++) { float u = bend / kelp[i * 2 + 1]; if (u > 1) continue; float away = x - kelp[i * 2]; if (Abs(away) > bend * bend * 0.13f + 0.02f) continue; away -= bend * bend * 0.13f * Sin(t * 0.7f + i * 1.3f + bend * 3.2f); if (Abs(away) < 0.018f && Abs(away) < 0.0135f * (1 - u * 0.8f) * (0.75f + 0.55f * Abs(Sin(bend * 38 + i)))) c = Mix(0x0A3B34, 0x3F9A5E, 0.25f + 0.6f * u); }
                var now = swim(t); for (int i = 0; i < 7; i++) { float v = y - now[i * 5 + 1]; if (v > 0.03f || v < -0.03f) continue; v /= now[i * 5 + 2]; float u = (x - now[i * 5]) / now[i * 5 + 2]; if (v > 0.8f || v < -0.8f || u > 1.8f || u < -1.8f) continue; if (i % 2 == 1) u = -u; float body = u * u + v * v * 5.2f, tail = -u - 0.8f; if (body < 1 || tail > 0 && tail < 0.6f && Abs(v + now[i * 5 + 3]) < tail * 0.75f) c = Mix(c, Mix(0xFFB347, 0xFF6F61, now[i * 5 + 4]) * (0.8 - 0.35 * v), 0.88f); }
                for (int k = 35; k < 83; k += 3) { float r = now[k + 2], dy = y - now[k + 1]; if (dy > 0.013f || dy < -0.013f) continue; float dx = x - now[k]; if (dx > r || dx < -r || dy > r || dy < -r) continue; dx /= r; dy /= r; float d = dx * dx + dy * dy; if (d < 1) c += new V(0.4, 0.6, 0.62) * (0.18f + 0.65f * d * d + 0.7f * Ease(0.2f, 0, (dx + 0.35f) * (dx + 0.35f) + (dy + 0.35f) * (dy + 0.35f))); }
                return c;
            };
        }

        static Shade Nebula()
        {
            return (x, y, t) =>
            {
                float s = t * 0.0022f, a = Fog(x * 0.28f + s, y * 0.28f), b = Fog(x * 0.4f - s, y * 0.4f + 0.5f), n = Fog(x * 0.3f + a * 0.42f + s * 0.6f, y * 0.3f + b * 0.42f), m = Fog(x * 0.55f + b * 0.3f + 0.2f, y * 0.55f + a * 0.3f - s), core = Ease(0.42f, 0.95f, n);
                V c = new V(0x03040D) + new V(0.42, 0.09, 0.55) * Ease(0.3f, 0.85f, n) * 0.8 + new V(0.07, 0.36, 0.72) * Ease(0.4f, 0.9f, m) * 0.85 + new V(1, 0.42, 0.42) * core * core * 0.9 + new V(0.15, 0.7, 0.72) * Ease(0.55f, 0.9f, b) * Ease(0.3f, 0.7f, a) * 0.35; c *= 0.55f + 0.75f * Ease(0.2f, 0.75f, Fog(x * 0.9f + a * 0.2f, y * 0.9f));
                float near = Star(x + s * 5, y, 13, 0.16f); return c + new V(1, 0.95, 0.9) * (Star(x + s * 1.5f, y, 48, 0.36f) * 0.6f + Star(x + 7 + s * 3, y, 26, 0.26f) * (0.75f + 0.25f * Sin(t * 1.6f + x * 60))) + new V(0.75, 0.88, 1) * near * 1.5;
            };
        }

        static Shade Stars()
        {
            return (x, y, t) =>
            {
                float dx = x - Wide / 2, dy = y - 0.5f, r = Root(dx * dx + dy * dy) + 0.0001f, a = (float)Math.Atan2(dy, dx) / Tau + 0.5f; V c = new V(0x02030A) + new V(0.05, 0.11, 0.3) * (1 - Ease(0, 0.95f, r)) * (0.5f + 0.9f * Fog(a * 2, r * 0.4f - t * 0.05f)) + new V(0.45, 0.6, 1) * 0.35 * Exp(-r * 15);
                for (int layer = 0; layer < 3; layer++)
                {
                    int many = 130 + layer * 70; float u = a * many; int k = Floor(u); float pace = 0.16f + 0.24f * Rnd(k, layer, 1), go = t * pace + Rnd(k, layer, 2); int lap = Floor(go); go -= lap; float head = 0.03f + go * go * 1.25f, len = 0.02f + go * go * 0.42f, along = (head - r) / len; if (along < 0 || along > 1) continue;
                    float off = Abs(u - k - 0.5f - (Rnd(k, lap, layer) - 0.5f) * 0.4f) * Tau * r / many, wide = 0.0011f + 0.0042f * go; float bright = Ease(wide, 0, off) * (1 - along) * Ease(0, 0.18f, go); c += Mix(0x8FC0FF, 0xFFF3E0, Rnd(k, lap, 5)) * (bright * 1.35f);
                }
                return c;
            };
        }

        static Shade Drive()
        {
            return (x, y, t) =>
            {
                const float line = 0.56f; float mid = Wide / 2, dx = x - mid;
                if (y < line)
                {
                    float dy = y - 0.36f, d = Root(dx * dx + dy * dy); V c = Mix(Mix(0x0B0524, 0x4A1068, Ease(0, 0.42f, y)), new V(0xF0367F), Ease(0.32f, line, y) * 0.75f) + new V(1, 0.85, 1) * Star(x, y, 32, 0.3f) * Ease(0.4f, 0.1f, y) + new V(0.9, 0.2, 0.5) * 0.4 * Exp(-Math.Max(0, d - 0.21f) * 7);
                    float cut = Part((y - 0.3f) * 21 - t * 0.12f), slit = Ease(0.28f, 0.56f, y) * 0.62f; if (d < 0.212f && (y < 0.3f || cut > slit)) c = Mix(c, Mix(0xFFE45E, 0xFF2E88, Ease(0.17f, 0.54f, y)), Ease(0.212f, 0.207f, d));
                    float peak = Abs(dx) < 0.24f ? 0 : Ease(0.24f, 0.62f, Abs(dx)) * (0.09f + 0.2f * Ridge(x, 0.52f, 0.5f)), top = line - peak; if (y > top) { float edge = Ease(0.005f, 0, y - top), wire = Math.Max(Ease(0.06f, 0, Abs(Part(x * 17 + (y - top) * 9) - 0.5f)), Ease(0.06f, 0, Abs(Part(x * 17 - (y - top) * 9) - 0.5f))); c = new V(0x12062E) + new V(0.1, 0.75, 1) * (edge * 0.9f + wire * 0.3f); } return c;
                }
                float z = 0.075f / (y - line + 0.004f), u = dx * z * 7.4f, v = z * 3.4f + t * 0.85f, w = 0.018f + 0.02f * z; float gu = Abs(Part(u + 0.5f) - 0.5f), gv = Abs(Part(v) - 0.5f); gv = 0.5f - gv; float beam = Math.Max(Ease(w * 2.2f, w * 0.4f, gu), Ease(w * 3, w * 0.5f, gv)), haze = Exp(-gu * 9) + Exp(-gv * 9), fade = Ease(line, line + 0.16f, y);
                return Mix(0x3A0A52, 0x08031C, Ease(line, 0.95f, y)) + new V(1, 0.22, 0.85) * (beam * (0.35f + 0.75f * fade) + haze * 0.1f * fade) + new V(1, 0.35, 0.6) * Exp(-(y - line) * 30) * 0.8 + new V(0.9, 0.3, 0.4) * 0.28 * Exp(-dx * dx * 22) * Exp(-(y - line) * 5);
            };
        }

        static Shade Silk(int deep, int main, int shine)
        {
            V d = new V(deep), m = new V(main), s = new V(shine);
            return (x, y, t) =>
            {
                float q = t * 0.11f, a = Sin(x * 1.5f + q + 1.7f * Sin(y * 1.9f - q * 0.7f)), b = Sin(y * 2.6f - x * 0.9f + q * 0.8f + 1.5f * a), c = Sin((x * 0.8f + y) * 3.4f + 2.1f * b + q * 0.6f), fold = 0.5f + 0.5f * c, line = (float)Math.Pow(Math.Max(0, 1 - Abs(c - 0.55f) * 1.5f), 6);
                return Mix(Mix(d, m, fold * fold * (0.65f + 0.35f * b)), s, 0.25f * Ease(0.6f, 1, fold)) + s * (line * 0.3f) + m * (0.12f * Ease(-0.4f, 1, a));
            };
        }

        static Shade Lava()
        {
            var blobs = Once(t => { var all = new float[44]; for (int i = 0; i < 11; i++) { float r = 0.075f + 0.075f * Rnd(i, 1); all[i * 4] = Wide * (0.04f + 0.92f * Rnd(i, 2)) + 0.07f * Sin(t * 0.13f + i * 2); all[i * 4 + 1] = 0.5f + 0.62f * Sin(t * (0.07f + 0.06f * Rnd(i, 3)) + i * 1.9f); all[i * 4 + 2] = r * r; all[i * 4 + 3] = Rnd(i, 4); } return all; });
            return (x, y, t) =>
            {
                float sum = 0, warm = 0; var now = blobs(t); for (int i = 0; i < 44; i += 4) { float dx = x - now[i], dy = (y - now[i + 1]) * 0.88f, f = now[i + 2] / (dx * dx + dy * dy + 0.0004f); sum += f; warm += f * now[i + 3]; }
                warm /= sum; V back = Mix(0x1B0B3A, 0x5B1660, y) + new V(0.35, 0.1, 0.3) * Ease(0.2f, 1, sum) * 0.7, blob = Mix(Mix(0xFF3D77, 0xFF9E3D, warm * 1.25f), new V(0xFFE08A), Ease(1.2f, 4, sum) * 0.75f) * (1.06 - 0.32 * y); return Mix(back, blob, Ease(0.96f, 1.04f, sum));
            };
        }

        // ---- drawing them

        // Fills a picture, all of it or a small one to be enlarged. Finer asks for four samples per pixel.
        public static unsafe void Draw(Shade from, byte[] to, int w, int h, float t, bool finer = false, Func<bool> stop = null)
        {
            float step = 1f / h, left = Wide / 2 - w * step / 2; if (w * step > Wide) { step = Wide / w; left = 0; } float top = 0.5f - h * step / 2;
            Rows.Calmly(h, y =>
            {
                if (stop != null && stop()) return;
                fixed (byte* p = to)
                {
                    byte* o = p + (long)y * w * 4;
                    for (int x = 0; x < w; x++, o += 4)
                    {
                        float px = left + (x + 0.5f) * step, py = top + (y + 0.5f) * step, q = step / 4; V c = finer ? (Cap(from(px - q, py - q, t)) + Cap(from(px + q, py - q, t)) + Cap(from(px - q, py + q, t)) + Cap(from(px + q, py + q, t))) * 0.25f : Cap(from(px, py, t));
                        // A touch of grain hides steps in smooth skies.
                        float grain = ((x * 7 + y * 13 & 15) - 7.5f) / 16f; o[0] = Byte(c.B * 255 + grain); o[1] = Byte(c.G * 255 + grain); o[2] = Byte(c.R * 255 + grain); o[3] = 255;
                    }
                }
            });
        }
        static byte Byte(float v) { return (byte)(v < 0 ? 0 : v > 254.5f ? 255 : (int)(v + 0.5f)); }
        // Bright spots roll off instead of clipping.
        static float Cap(float v) { return v < 0.8f ? v : 1 - 0.2f / (1 + (v - 0.8f) * 5); }
        static V Cap(V c) { c.R = Cap(c.R); c.G = Cap(c.G); c.B = Cap(c.B); return c; }
    }
}
