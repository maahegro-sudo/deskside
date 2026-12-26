// Camera filters: a set of named amounts, and the engine that applies them to each frame.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Deskside
{
    class FilterSetting
    {
        public string Key, Label, Group; public int Min, Max;
        public FilterSetting(string key, string label, string group, int min, int max) { Key = key; Label = label; Group = group; Min = min; Max = max; }
    }

    // A filter is only the amounts that differ from zero, so saved files stay small and readable.
    class Filter
    {
        public Dictionary<string, int> Amounts = new Dictionary<string, int>();

        public static readonly FilterSetting[] All = {
            new FilterSetting("light", "Light", "Light", -100, 100), new FilterSetting("contrast", "Contrast", "Light", -100, 100),
            new FilterSetting("highlights", "Bright areas", "Light", -100, 100), new FilterSetting("shadows", "Dark areas", "Light", -100, 100), new FilterSetting("fade", "Faded blacks", "Light", 0, 100),
            new FilterSetting("colour", "Colour strength", "Colour", -100, 100), new FilterSetting("vibrance", "Muted colours", "Colour", -100, 100), new FilterSetting("warmth", "Warmth", "Colour", -100, 100), new FilterSetting("tint", "Green to pink", "Colour", -100, 100),
            new FilterSetting("shadetone", "Tint dark areas", "Colour", 0, 100), new FilterSetting("shadehue", "Dark areas' colour", "Colour", 0, 360), new FilterSetting("lighttone", "Tint bright areas", "Colour", 0, 100), new FilterSetting("lighthue", "Bright areas' colour", "Colour", 0, 360),
            new FilterSetting("skin", "Smooth skin", "Detail", 0, 100), new FilterSetting("clarity", "Clarity", "Detail", -100, 100), new FilterSetting("sharpen", "Sharpen", "Detail", 0, 100), new FilterSetting("blur", "Blur", "Detail", 0, 100),
            new FilterSetting("wash", "Colour wash", "Style", 0, 100), new FilterSetting("hue", "Wash colour", "Style", 0, 360),
            new FilterSetting("glow", "Soft glow", "Style", 0, 100),
            new FilterSetting("vignette", "Dark edges", "Style", 0, 100), new FilterSetting("grain", "Film grain", "Style", 0, 100),
            new FilterSetting("poster", "Poster", "Style", 0, 100), new FilterSetting("pixel", "Pixels", "Style", 0, 100),
        };

        // The menus of ready-made filters. The first one starts with no filter at all.
        public static readonly KeyValuePair<string, KeyValuePair<string, Filter>[]>[] Sets = {
            Set("Everyday", Make("None"),
                Make("Natural boost", "vibrance", 28, "contrast", 8, "shadows", 14, "highlights", -12, "clarity", 14, "sharpen", 18), Make("Bright and airy", "light", 14, "shadows", 34, "highlights", -14, "contrast", -8, "vibrance", 16, "skin", 22, "fade", 8),
                Make("Clear day", "warmth", -8, "contrast", 14, "clarity", 28, "vibrance", 26, "sharpen", 24, "highlights", -18), Make("Golden hour", "warmth", 34, "light", 5, "lighttone", 30, "lighthue", 42, "shadetone", 14, "shadehue", 18, "glow", 22, "vibrance", 14),
                Make("Fresh morning", "warmth", -12, "light", 10, "shadows", 18, "vibrance", 22, "lighttone", 14, "lighthue", 195, "skin", 15), Make("Cosy", "warmth", 26, "shadows", 10, "contrast", 8, "shadetone", 22, "shadehue", 22, "vignette", 22, "skin", 14),
                Make("Rich", "contrast", 20, "vibrance", 34, "shadows", -10, "clarity", 20, "vignette", 14, "sharpen", 14), Make("Calm", "light", 9, "contrast", -8, "colour", -22, "fade", 14, "highlights", -8, "lighttone", 14, "lighthue", 40, "skin", 18),
                Make("Lamplight", "warmth", 45, "light", 8, "glow", 25, "vignette", 25), Make("North window", "warmth", -35, "light", 12, "contrast", 10, "colour", -15),
                Make("Punchy", "contrast", 30, "colour", 45), Make("Old holiday", "fade", 45, "warmth", 30, "colour", -25, "grain", 18, "vignette", 30)),
            Set("Portrait",
                Make("Soft skin", "skin", 65, "light", 5, "shadows", 12, "vibrance", 10, "clarity", -8), Make("Studio light", "skin", 34, "shadows", 16, "highlights", -16, "contrast", 14, "light", 6, "sharpen", 26, "vignette", 20),
                Make("Peach glow", "skin", 48, "warmth", 14, "lighttone", 28, "lighthue", 22, "glow", 26, "shadows", 14), Make("Porcelain", "skin", 70, "light", 16, "colour", -18, "warmth", -10, "highlights", 12, "shadows", 16),
                Make("Sun-kissed", "skin", 30, "warmth", 30, "vibrance", 20, "contrast", 10, "lighttone", 24, "lighthue", 36, "glow", 16), Make("Rosy", "skin", 40, "tint", 20, "light", 6, "lighttone", 20, "lighthue", 345, "vibrance", 10),
                Make("Headshot", "skin", 24, "clarity", 16, "sharpen", 34, "contrast", 12, "colour", -8, "shadows", 10, "vignette", 26), Make("Gentle matte", "skin", 36, "fade", 22, "light", 8, "warmth", 8, "colour", -10, "shadetone", 14, "shadehue", 28)),
            Set("Film",
                Make("Summer roll", "warmth", 18, "fade", 14, "vibrance", 22, "shadetone", 26, "shadehue", 190, "lighttone", 26, "lighthue", 40, "grain", 14), Make("Faded print", "fade", 50, "contrast", -8, "colour", -24, "lighttone", 34, "lighthue", 48, "shadetone", 24, "shadehue", 210, "grain", 18),
                Make("Slide film", "contrast", 26, "vibrance", 42, "shadows", -14, "shadetone", 12, "shadehue", 235, "clarity", 12, "grain", 8), Make("Pushed film", "contrast", 38, "light", 6, "colour", -16, "grain", 42, "fade", 16, "shadetone", 18, "shadehue", 150),
                Make("Expired roll", "fade", 28, "tint", 22, "warmth", 14, "shadetone", 44, "shadehue", 285, "lighttone", 26, "lighthue", 62, "grain", 26, "vignette", 26), Make("Instant photo", "fade", 34, "light", 8, "contrast", 10, "colour", -14, "lighttone", 34, "lighthue", 50, "shadetone", 32, "shadehue", 200, "glow", 18, "vignette", 26),
                Make("Home movie", "warmth", 36, "fade", 26, "glow", 28, "blur", 5, "grain", 34, "vignette", 50, "colour", -10), Make("Cross process", "contrast", 30, "vibrance", 26, "shadetone", 48, "shadehue", 215, "lighttone", 48, "lighthue", 70)),
            Set("Cinema",
                Make("Teal and orange", "contrast", 16, "vibrance", 16, "shadetone", 52, "shadehue", 190, "lighttone", 42, "lighthue", 30, "vignette", 20, "clarity", 10), Make("Blockbuster", "contrast", 26, "colour", -12, "shadetone", 44, "shadehue", 205, "lighttone", 26, "lighthue", 38, "clarity", 24, "vignette", 34, "sharpen", 18),
                Make("Moonlight", "light", -12, "warmth", -34, "colour", -34, "shadetone", 48, "shadehue", 222, "contrast", 14, "glow", 16, "vignette", 36), Make("Desert epic", "warmth", 34, "contrast", 18, "colour", -10, "lighttone", 44, "lighthue", 38, "shadetone", 24, "shadehue", 12, "clarity", 18, "vignette", 24),
                Make("Space drama", "contrast", 24, "warmth", -20, "colour", -22, "shadetone", 40, "shadehue", 235, "lighttone", 22, "lighthue", 185, "clarity", 20, "vignette", 40), Make("Quiet drama", "contrast", 8, "fade", 20, "colour", -34, "shadetone", 28, "shadehue", 170, "lighttone", 16, "lighthue", 42, "vignette", 26),
                Make("Fairy tale", "glow", 44, "vibrance", 24, "lighttone", 32, "lighthue", 48, "shadetone", 28, "shadehue", 265, "skin", 20, "vignette", 18), Make("Old mystery", "colour", -52, "contrast", 24, "shadetone", 34, "shadehue", 95, "lighttone", 24, "lighthue", 50, "grain", 18, "vignette", 50)),
            Set("Black and white",
                Make("Classic mono", "colour", -100, "contrast", 18, "clarity", 14), Make("Newsprint", "colour", -100, "contrast", 35, "grain", 30), Make("Soft silver", "colour", -100, "contrast", 10, "light", 8, "highlights", 12, "shadows", 12, "skin", 34, "glow", 26, "fade", 8),
                Make("Charcoal", "colour", -100, "contrast", 48, "shadows", -20, "clarity", 40, "vignette", 34, "sharpen", 24), Make("Noir", "colour", -100, "contrast", 58, "light", -10, "highlights", 14, "vignette", 62, "grain", 16),
                Make("Sepia", "colour", -100, "shadetone", 44, "shadehue", 26, "lighttone", 46, "lighthue", 40, "fade", 14, "vignette", 20), Make("Blueprint", "colour", -100, "contrast", 14, "shadetone", 78, "shadehue", 214, "lighttone", 20, "lighthue", 200), Make("Warm mono", "colour", -100, "contrast", 14, "fade", 18, "shadetone", 24, "shadehue", 18, "lighttone", 18, "lighthue", 44, "grain", 10)),
            Set("Nature",
                Make("Spring bloom", "light", 8, "vibrance", 34, "tint", 8, "lighttone", 20, "lighthue", 340, "shadetone", 18, "shadehue", 130, "glow", 16, "shadows", 12), Make("Tropical", "vibrance", 48, "contrast", 14, "warmth", 10, "shadetone", 32, "shadehue", 178, "lighttone", 22, "lighthue", 48, "clarity", 10),
                Make("Autumn", "warmth", 34, "contrast", 12, "shadetone", 34, "shadehue", 14, "lighttone", 28, "lighthue", 36, "vibrance", 14, "vignette", 22), Make("Forest", "tint", -16, "contrast", 14, "shadetone", 42, "shadehue", 142, "lighttone", 18, "lighthue", 58, "colour", -6, "vignette", 26),
                Make("Ocean", "warmth", -22, "vibrance", 24, "shadetone", 44, "shadehue", 200, "lighttone", 16, "lighthue", 175, "clarity", 14, "contrast", 8), Make("Alpine", "warmth", -20, "light", 10, "clarity", 34, "contrast", 16, "colour", -10, "lighttone", 18, "lighthue", 205, "sharpen", 24),
                Make("Lavender", "tint", 12, "shadetone", 42, "shadehue", 262, "lighttone", 26, "lighthue", 300, "glow", 24, "light", 6, "contrast", -6), Make("Desert dusk", "warmth", 22, "shadetone", 40, "shadehue", 330, "lighttone", 40, "lighthue", 28, "contrast", 10, "vignette", 18)),
            Set("Night and neon",
                Make("Night signal", "wash", 85, "hue", 165, "contrast", 30, "vignette", 45), Make("Neon city", "contrast", 26, "vibrance", 36, "shadetone", 72, "shadehue", 262, "lighttone", 40, "lighthue", 325, "glow", 34, "vignette", 34),
                Make("Synth sunset", "contrast", 20, "shadetone", 82, "shadehue", 275, "lighttone", 68, "lighthue", 24, "glow", 28, "vibrance", 20), Make("Cyber blue", "contrast", 24, "warmth", -28, "shadetone", 72, "shadehue", 222, "lighttone", 52, "lighthue", 182, "clarity", 20, "vignette", 30),
                Make("Red room", "wash", 78, "hue", 356, "contrast", 34, "light", -6, "vignette", 50), Make("Purple haze", "shadetone", 74, "shadehue", 278, "lighttone", 44, "lighthue", 305, "glow", 46, "fade", 14, "contrast", 8), Make("Ultraviolet", "contrast", 28, "vibrance", 30, "warmth", -20, "shadetone", 90, "shadehue", 266, "lighttone", 62, "lighthue", 196, "glow", 20, "vignette", 30), Make("Midnight", "light", -20, "warmth", -30, "colour", -24, "shadetone", 60, "shadehue", 228, "contrast", 22, "vignette", 54)),
            Set("Creative",
                Make("Daydream", "glow", 70, "light", 10, "tint", 15, "contrast", -12), Make("Screenprint", "poster", 75, "colour", 55, "contrast", 25), Make("Arcade", "pixel", 40, "poster", 35, "colour", 40),
                Make("Pop art", "poster", 60, "colour", 90, "contrast", 40, "clarity", 40, "shadetone", 40, "shadehue", 285), Make("Two-tone pink", "colour", -100, "contrast", 30, "shadetone", 100, "shadehue", 250, "lighttone", 100, "lighthue", 330), Make("Two-tone mint", "colour", -100, "contrast", 30, "shadetone", 100, "shadehue", 225, "lighttone", 100, "lighthue", 160),
                Make("Graphic ink", "colour", -40, "contrast", 45, "clarity", 100, "sharpen", 90, "poster", 40), Make("Hazy dream", "glow", 60, "fade", 30, "blur", 8, "lighttone", 40, "lighthue", 320, "shadetone", 40, "shadehue", 210, "skin", 30)),
            Set("Halloween",
                Make("Jack-o'-lantern", "warmth", 70, "contrast", 30, "light", -16, "shadetone", 45, "shadehue", 18, "vignette", 62, "glow", 22),
                Make("Haunted", "colour", -62, "tint", -26, "contrast", 30, "light", -16, "vignette", 66, "grain", 22),
                Make("Witching hour", "shadetone", 62, "shadehue", 275, "lighttone", 34, "lighthue", 100, "contrast", 24, "vignette", 48, "light", -6),
                Make("Vampire night", "colour", -48, "wash", 22, "hue", 8, "contrast", 38, "light", -14, "vignette", 62, "clarity", 18),
                Make("Toxic slime", "tint", -78, "contrast", 26, "vibrance", 34, "glow", 30, "vignette", 42),
                Make("Midnight movie", "colour", -100, "contrast", 48, "grain", 36, "vignette", 68, "light", -6)),
            Set("Autumn",
                Make("Golden leaves", "warmth", 48, "vibrance", 34, "lighttone", 30, "lighthue", 42, "contrast", 12, "glow", 14),
                Make("Pumpkin spice", "wash", 34, "hue", 334, "warmth", 30, "contrast", 14, "glow", 18, "fade", 10),
                Make("Harvest table", "warmth", 40, "shadows", 18, "colour", 14, "vignette", 36, "contrast", 16),
                Make("Cosy flannel", "warmth", 30, "fade", 26, "shadetone", 26, "shadehue", 12, "grain", 12, "vignette", 26),
                Make("Foggy October", "colour", -34, "fade", 34, "light", 6, "glow", 30, "tint", -8),
                Make("Cranberry", "wash", 24, "hue", 15, "vibrance", 26, "contrast", 16, "vignette", 30)),
            Set("Christmas",
                Make("Christmas morning", "warmth", 28, "light", 12, "glow", 45, "colour", 18), Make("Candlelight", "warmth", 75, "light", -14, "contrast", 14, "glow", 40, "vignette", 60),
                Make("Mulled wine", "wash", 38, "hue", 350, "warmth", 25, "contrast", 16, "vignette", 40), Make("Evergreen", "tint", -45, "contrast", 18, "colour", 22, "warmth", -8, "vignette", 30),
                Make("Gingerbread", "wash", 45, "hue", 28, "warmth", 20, "contrast", 12, "glow", 20), Make("Frosty", "warmth", -60, "light", 16, "colour", -30, "glow", 45, "contrast", 8),
                Make("Silver bells", "colour", -88, "light", 10, "contrast", 26, "warmth", -14, "glow", 38), Make("Christmas card", "fade", 30, "warmth", 22, "colour", 28, "grain", 12, "vignette", 35),
                Make("North Pole", "warmth", -44, "light", 12, "vibrance", 24, "shadetone", 24, "shadehue", 214, "clarity", 14), Make("Sugar plum", "wash", 20, "hue", 56, "glow", 34, "light", 8, "vibrance", 20)),
            Set("New Year",
                Make("Midnight gold", "shadetone", 46, "shadehue", 230, "lighttone", 52, "lighthue", 44, "contrast", 24, "glow", 30, "vignette", 36),
                Make("Champagne", "warmth", 26, "light", 12, "glow", 42, "fade", 12, "lighttone", 26, "lighthue", 46),
                Make("Silver sparkle", "colour", -72, "light", 10, "contrast", 22, "glow", 36, "clarity", 14),
                Make("Party lights", "vibrance", 56, "contrast", 20, "shadetone", 36, "shadehue", 290, "glow", 24),
                Make("Fresh start", "light", 14, "highlights", -14, "vibrance", 24, "clarity", 16, "contrast", 8),
                Make("Lucky red", "warmth", 32, "lighttone", 22, "lighthue", 44, "shadetone", 44, "shadehue", 356, "vibrance", 30, "contrast", 18)),
            Set("Valentine's",
                Make("Rose tint", "wash", 26, "hue", 20, "light", 10, "glow", 26, "skin", 20),
                Make("Sweetheart", "tint", 24, "warmth", 16, "light", 12, "glow", 44, "skin", 26, "fade", 10),
                Make("Red velvet", "shadetone", 52, "shadehue", 350, "warmth", 20, "contrast", 22, "vignette", 42),
                Make("Love letter", "fade", 32, "warmth", 34, "wash", 16, "hue", 18, "grain", 16, "vignette", 24),
                Make("Candy hearts", "vibrance", 40, "light", 12, "lighttone", 30, "lighthue", 325, "glow", 20),
                Make("Candlelit dinner", "warmth", 66, "light", -10, "glow", 36, "vignette", 54, "skin", 16)),
            Set("St Patrick's",
                Make("Emerald", "tint", -40, "vibrance", 30, "contrast", 18, "shadetone", 30, "shadehue", 150),
                Make("Pot of gold", "lighttone", 54, "lighthue", 46, "warmth", 30, "contrast", 18, "glow", 26),
                Make("Irish mist", "colour", -28, "tint", -18, "fade", 30, "glow", 32, "light", 8),
                Make("Lucky clover", "wash", 22, "hue", 232, "vibrance", 24, "light", 6, "contrast", 12),
                Make("Rainbow's end", "vibrance", 62, "light", 8, "clarity", 14, "contrast", 12),
                Make("Cosy pub", "warmth", 54, "light", -8, "shadetone", 26, "shadehue", 120, "vignette", 44, "glow", 18)),
            Set("Easter",
                Make("Spring morning", "light", 14, "vibrance", 28, "warmth", 14, "glow", 22, "highlights", -10),
                Make("Pastel egg", "fade", 30, "light", 14, "colour", -10, "lighttone", 26, "lighthue", 320, "glow", 24),
                Make("Cherry blossom", "tint", 30, "light", 14, "glow", 36, "skin", 18, "fade", 8),
                Make("Buttercup", "warmth", 36, "light", 12, "lighttone", 28, "lighthue", 54, "vibrance", 20),
                Make("April shower", "warmth", -28, "colour", -14, "fade", 18, "clarity", 16, "light", 4),
                Make("Fresh meadow", "tint", -22, "vibrance", 36, "light", 10, "contrast", 8)),
            Set("Summer",
                Make("Endless summer", "warmth", 42, "vibrance", 36, "light", 10, "glow", 20, "contrast", 10),
                Make("Pool day", "warmth", -24, "vibrance", 40, "light", 12, "lighttone", 24, "lighthue", 186, "contrast", 12),
                Make("Tropical punch", "vibrance", 66, "shadetone", 30, "shadehue", 320, "lighttone", 26, "lighthue", 40, "contrast", 14),
                Make("Heatwave", "warmth", 72, "light", 12, "fade", 22, "glow", 34, "highlights", 12),
                Make("Beach polaroid", "fade", 36, "warmth", 26, "light", 10, "grain", 14, "vignette", 22, "vibrance", 16),
                Make("Campfire", "warmth", 78, "light", -16, "contrast", 22, "glow", 26, "vignette", 58)),
            Set("4th of July",
                Make("Red, white and blue", "vibrance", 48, "shadetone", 38, "shadehue", 222, "lighttone", 20, "lighthue", 8, "contrast", 24, "clarity", 12),
                Make("Fireworks night", "shadetone", 56, "shadehue", 228, "vibrance", 44, "contrast", 28, "light", -10, "glow", 30, "vignette", 40),
                Make("Backyard barbecue", "warmth", 36, "vibrance", 26, "contrast", 14, "clarity", 14, "light", 6),
                Make("Old glory", "fade", 30, "colour", -22, "warmth", 22, "contrast", 18, "grain", 20, "vignette", 34),
                Make("Sparkler", "glow", 48, "warmth", 30, "contrast", 20, "light", -6, "vignette", 36),
                Make("Blue ribbon", "warmth", -22, "shadetone", 30, "shadehue", 220, "contrast", 16, "vibrance", 22, "light", 6)),
            Set("Festivals",
                Make("Birthday bright", "vibrance", 52, "light", 14, "glow", 18, "contrast", 8),
                Make("Festival of lights", "warmth", 58, "glow", 44, "lighttone", 36, "lighthue", 40, "contrast", 18, "vignette", 40),
                Make("Menorah blue", "warmth", -34, "shadetone", 40, "shadehue", 218, "lighttone", 34, "lighthue", 44, "glow", 22, "contrast", 12),
                Make("Carnival", "shadetone", 48, "shadehue", 280, "lighttone", 38, "lighthue", 50, "vibrance", 44, "contrast", 18),
                Make("Marigold", "warmth", 50, "vibrance", 40, "lighttone", 34, "lighthue", 34, "contrast", 16),
                Make("Holi colours", "vibrance", 78, "shadetone", 34, "shadehue", 300, "lighttone", 28, "lighthue", 180, "light", 8)),
        };
        public static IEnumerable<KeyValuePair<string, Filter>> Ready { get { return Sets.SelectMany(s => s.Value); } }
        static KeyValuePair<string, KeyValuePair<string, Filter>[]> Set(string name, params KeyValuePair<string, Filter>[] all) { return new KeyValuePair<string, KeyValuePair<string, Filter>[]>(name, all); }

        static KeyValuePair<string, Filter> Make(string name, params object[] pairs)
        {
            var f = new Filter();
            for (int i = 0; i < pairs.Length; i += 2) f.Amounts[(string)pairs[i]] = (int)pairs[i + 1];
            return new KeyValuePair<string, Filter>(name, f);
        }

        public int Get(string key) { int v; return Amounts.TryGetValue(key, out v) ? v : 0; }
        public Filter With(string key, int value)
        {
            var f = Copy();
            if (value == 0) f.Amounts.Remove(key); else f.Amounts[key] = value;
            return f;
        }
        public Filter Copy() { return new Filter { Amounts = new Dictionary<string, int>(Amounts) }; }
        public bool Same(Filter other) { return Amounts.Count == other.Amounts.Count && Amounts.All(p => other.Get(p.Key) == p.Value); }
    }

    // Works on 32-bit BGRA frames. One engine per preview; it reuses its buffers between frames.
    class FilterEngine
    {
        byte[] soft, spare; int[] vignette; int vignetteWidth, vignetteHeight, vignetteAmount; uint seed = 1;

        static int Clamp(double v) { return v < 0 ? 0 : v > 255 ? 255 : (int)(v + 0.5); }

        public unsafe void Apply(byte[] px, int width, int height, Filter f)
        {
            // Most pictures have no filter at all.
            bool any = false; foreach (int v in f.Amounts.Values) if (v != 0) { any = true; break; } if (!any) return;
            int count = width * height * 4;
            if (soft == null || soft.Length != count) { soft = new byte[count]; spare = new byte[count]; }
            int pixel = f.Get("pixel"), blur = f.Get("blur"), glow = f.Get("glow");
            if (pixel > 0) Pixelate(px, width, height, 2 + pixel * Math.Max(1, width / 26) / 100);
            if (blur > 0) { Soften(px, px, width, height, 1 + blur * width / 5000); }
            int skin = f.Get("skin"), clarity = f.Get("clarity") * 256 / 130, sharpen = f.Get("sharpen"); if (skin > 0) Skin(px, width, height, skin); if (sharpen > 0) Sharpen(px, width, height, sharpen);
            if (glow > 0 || clarity != 0) Soften(px, soft, width, height, Math.Max(2, width / 50));

            // Per-channel tone curves, worked out once per frame.
            double light = f.Get("light") * 0.7, contrast = f.Get("contrast") / 100.0, warm = f.Get("warmth") * 0.35, tint = f.Get("tint") * 0.3, fade = f.Get("fade") / 100.0;
            double slope = contrast >= 0 ? 1 + contrast * 1.2 : 1 + contrast * 0.7;
            int poster = f.Get("poster"); double steps = 12 - poster * 0.09;
            var tones = new int[3][];
            double[] shift = { -warm + tint * 0.5, -tint, warm + tint * 0.5 };
            for (int c = 0; c < 3; c++)
            {
                tones[c] = new int[256];
                for (int i = 0; i < 256; i++)
                {
                    double v = (i - 128) * slope + 128 + light;
                    v += shift[c] * (1 - Math.Abs(i - 128) / 200.0);
                    v = v * (1 - fade * 0.3) + 60 * fade;
                    tones[c][i] = Clamp(v);
                }
            }
            var steps256 = new int[256];
            for (int i = 0; i < 256; i++) steps256[i] = poster > 0 ? Clamp(Math.Round(i / 255.0 * steps) / steps * 255) : i;

            int sat = 256 + f.Get("colour") * (f.Get("colour") > 0 ? 3 : 256) / (f.Get("colour") > 0 ? 1 : 100);
            int vibrance = f.Get("vibrance") * 256 / 100; int[] lift = Lift(f.Get("highlights") / 100.0, f.Get("shadows") / 100.0);
            int[] ab = null, ag = null, ar = null; if (f.Get("shadetone") + f.Get("lighttone") > 0) Split(f, out ab, out ag, out ar);
            int wash = f.Get("wash") * 256 / 100, glowMix = glow * 200 / 100, grain = f.Get("grain") * 70 / 100, dark = f.Get("vignette");
            int[] wb = null, wg = null, wr = null;
            if (wash > 0) WashCurves(f.Get("hue"), out wb, out wg, out wr);
            if (dark > 0) Vignette(width, height, dark);
            uint frameSeed = seed = seed * 1664525 + 1013904223;

            Rows.Blocks(0, height, (from, until) =>
            {
                // Copies of their own, which are quicker to reach than shared ones.
                int w = width, glowBy = glowMix, clear = clarity, colour = sat, dull = vibrance, washed = wash, posters = poster, rough = grain; int[] raise = lift, sb = ab, sg = ag, sr = ar, cb = wb, cg = wg, cr = wr, flat = steps256, edge = dark > 0 ? vignette : null;
                fixed (byte* first = px, blurred = soft) fixed (int* tb = tones[0], tg = tones[1], tr = tones[2])
                for (int y = from; y < until; y++)
                {
                uint noise = frameSeed ^ (uint)(y + 1) * 2654435761; byte* p = first + (long)y * w * 4, s = blurred + (long)y * w * 4;
                for (int n = y * w, end = n + w; n < end; n++, p += 4, s += 4)
                {
                    int b = p[0], g = p[1], r = p[2];
                    if (glowBy > 0)
                    {
                        b += (255 - b) * s[0] / 255 * glowBy >> 9; g += (255 - g) * s[1] / 255 * glowBy >> 9; r += (255 - r) * s[2] / 255 * glowBy >> 9;
                    }
                    if (clear != 0)
                    {
                        // Differences from the surroundings, strongest in the middle tones, so nothing burns out.
                        int l = (b * 29 + g * 150 + r * 77) >> 8, d = l - ((s[0] * 29 + s[1] * 150 + s[2] * 77) >> 8), mid = 256 - Math.Abs(l - 128) * 3 / 2, by = (d > 70 ? 70 : d < -70 ? -70 : d) * clear * mid >> 16;
                        b += by; g += by; r += by; b = b < 0 ? 0 : b > 255 ? 255 : b; g = g < 0 ? 0 : g > 255 ? 255 : g; r = r < 0 ? 0 : r > 255 ? 255 : r;
                    }
                    if (raise != null) { int by = raise[(b * 29 + g * 150 + r * 77) >> 8]; b = b * by >> 10; g = g * by >> 10; r = r * by >> 10; b = b > 255 ? 255 : b; g = g > 255 ? 255 : g; r = r > 255 ? 255 : r; }
                    b = tb[b]; g = tg[g]; r = tr[r];
                    int grey = (b * 29 + g * 150 + r * 77) >> 8;
                    if (colour != 256) { b = grey + ((b - grey) * colour >> 8); g = grey + ((g - grey) * colour >> 8); r = grey + ((r - grey) * colour >> 8); }
                    if (dull != 0)
                    {
                        // Dull colours change most and skin least.
                        int hi = r > g ? r : g, lo = r > g ? g : r; if (b > hi) hi = b; if (b < lo) lo = b; int k = (255 - (hi - lo)) * dull >> 8; if (r > g && g >= b && dull > 0) k = k * 5 >> 3;
                        b = grey + ((b - grey) * (256 + k) >> 8); g = grey + ((g - grey) * (256 + k) >> 8); r = grey + ((r - grey) * (256 + k) >> 8);
                    }
                    if (sb != null) { b += sb[grey]; g += sg[grey]; r += sr[grey]; }
                    if (washed > 0) { b += (cb[grey] - b) * washed >> 8; g += (cg[grey] - g) * washed >> 8; r += (cr[grey] - r) * washed >> 8; }
                    if (posters > 0) { b = flat[b < 0 ? 0 : b > 255 ? 255 : b]; g = flat[g < 0 ? 0 : g > 255 ? 255 : g]; r = flat[r < 0 ? 0 : r > 255 ? 255 : r]; }
                    if (edge != null) { int k = edge[n]; b = b * k >> 8; g = g * k >> 8; r = r * k >> 8; }
                    if (rough > 0)
                    {
                        noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
                        int e = ((int)(noise & 255) - 128) * rough >> 8; b += e; g += e; r += e;
                    }
                    p[0] = (byte)(b < 0 ? 0 : b > 255 ? 255 : b); p[1] = (byte)(g < 0 ? 0 : g > 255 ? 255 : g); p[2] = (byte)(r < 0 ? 0 : r > 255 ? 255 : r); p[3] = 255;
                }
                }
            });
        }

        // How much brighter each level gets, in 1024ths, so colours keep their hue.
        static int[] Lift(double high, double low)
        {
            if (high == 0 && low == 0) return null; var by = new int[256];
            for (int i = 0; i < 256; i++)
            {
                double l = Math.Max(i, 1) / 255.0, dark = (1 - l) * (1 - l) * l * 4, bright = l * l * (1 - l) * 4 + l * l * l * l * 0.25, to = l + low * dark * 0.42 + high * bright * 0.36;
                by[i] = (int)(Math.Max(0, Math.Min(4, to / l)) * 1024);
            }
            return by;
        }

        // One colour for the dark parts and another for the bright ones, without changing how light they are.
        static void Split(Filter f, out int[] b, out int[] g, out int[] r)
        {
            b = new int[256]; g = new int[256]; r = new int[256]; int dark = f.Get("shadehue"), bright = f.Get("lighthue"); double low = f.Get("shadetone") / 100.0, high = f.Get("lighttone") / 100.0;
            double[] d = Pure(dark), l = Pure(bright);
            for (int i = 0; i < 256; i++)
            {
                double at = i / 255.0, k0 = low * 95 * Math.Pow(1 - at, 1.6) * Math.Min(1, 0.35 + at * 4), k1 = high * 95 * Math.Pow(at, 1.5) * Math.Min(1, (1 - at) * 3 + 0.3);
                r[i] = (int)Math.Round(d[0] * k0 + l[0] * k1); g[i] = (int)Math.Round(d[1] * k0 + l[1] * k1); b[i] = (int)Math.Round(d[2] * k0 + l[2] * k1);
            }
        }
        static double[] Pure(int hue) { double r = Hue(hue, 0.5, 1) / 255.0, g = Hue(hue + 240, 0.5, 1) / 255.0, b = Hue(hue + 120, 0.5, 1) / 255.0, l = r * 0.3 + g * 0.585 + b * 0.115; return new[] { r - l, g - l, b - l }; }

        // Evens out small differences where the colour is that of skin, and leaves edges, eyes and hair alone.
        byte[] smooth;
        unsafe void Skin(byte[] px, int w, int h, int amount)
        {
            int radius = Math.Max(2, w / 170), by = radius >= 6 ? 2 : 1, W = (w + by - 1) / by, H = (h + by - 1) / by, most = 14 + amount * 22 / 100;
            if (by == 1) { if (smooth == null || smooth.Length != px.Length) smooth = new byte[px.Length]; Blur(px, smooth, w, h, radius); } else Lessen(px, w, h, by, radius);
            // Every division but a rare one is done ahead: how much each likeness counts, and a multiplication that gives the same as dividing by "most".
            var counts = new int[257]; for (int i = 0; i < 257; i++) counts[i] = i * amount / 100; uint share = (1u << 18) / (uint)most + 1; var into = px; var calm = by == 1 ? smooth : little; int[] cell; uint[] shares; Places(w, by, W, out cell, out shares);
            // A dot can only be skin if one of the four small dots around it nearly is, in red and in blue. That rules out most of the room before any real work.
            if (maybe == null || maybe.Length != (W + 1) * (H + 1)) maybe = new byte[(W + 1) * (H + 1)]; var could = maybe;
            Rows.Blocks(0, H, (from, until) =>
            {
                fixed (byte* s = calm, m = could) for (int y = from; y < until; y++)
                {
                    uint* q = (uint*)s + (long)y * W; byte* o = m + (long)y * (W + 1);
                    for (int x = 0; x < W; x++) { uint v = q[x]; int b = (int)(v & 255), g = (int)(v >> 8 & 255), r = (int)(v >> 16 & 255), l = (b * 29 + g * 150 + r * 77) >> 8; o[x] = (byte)((r - l >= 4 ? 1 : 0) | (b - l <= -2 ? 2 : 0)); } o[W] = o[W - 1];
                }
            });
            Rows.Blocks(0, h, (from, until) =>
            {
                var line = new ulong[(W + 1) * 2]; var soft = new uint[w];
                fixed (byte* a = into, s = calm, m = could) fixed (int* count = counts, cells = cell) fixed (uint* part = shares, row = soft) fixed (ulong* mid = line)
                    for (int y = from; y < until; y++)
                    {
                        int Y = by == 1 ? y : Between((uint*)s, W, H, y, by, mid); byte* m0 = m + (long)Y * (W + 1), m1 = Y + 1 < H ? m0 + W + 1 : m0;
                        if (by == 1) SkinRow((uint*)a + (long)y * w, (uint*)s + (long)y * W, w, count, most, share); else if (Enlarge(mid, cells, part, m0, m1, row, w)) SkinRow((uint*)a + (long)y * w, row, w, count, most, share);
                    }
            });
        }
        // One row of the smoothed picture at full size, where it could be skin. The rest is left black. Says whether there was any.
        static unsafe bool Enlarge(ulong* mid, int* cells, uint* shares, byte* m0, byte* m1, uint* o, int w)
        {
            bool any = false;
            for (int x = 0; x < w; x++)
            {
                int at = cells[x]; if ((m0[at] | m0[at + 1] | m1[at] | m1[at + 1]) != 3) { o[x] = 0; continue; }
                ulong* m = mid + at * 2; uint f = shares[x], e = 256 - f; ulong br = m[0] * e + m[2] * f + 0x0000800000008000; uint g = (uint)m[1] * e + (uint)m[3] * f + 32768; any = true;
                o[x] = (uint)(br >> 16) & 0xFF | (uint)(br >> 32) & 0xFF0000 | g >> 8 & 0xFF00;
            }
            return any;
        }
        static unsafe void SkinRow(uint* p, uint* q, int w, int* count, int most, uint share)
        {
            for (uint* end = p + w; p < end; p++, q++)
            {
                // Judged on the smoothed picture, so single spots don't decide. Works from fair to dark skin, which differ in light far more than in hue.
                uint v = *q; if ((v & 0xFFFFFF) == 0) continue; int b = (int)(v & 255), g = (int)(v >> 8 & 255), r = (int)(v >> 16 & 255), l = (b * 29 + g * 150 + r * 77) >> 8, cb = b - l, cr = r - l; if (cr < 6 || cb > -4 || l < 28) continue;
                int like = cr - 6 < -4 - cb ? cr - 6 : -4 - cb; like = like > 11 ? 256 : like * 22; if (cr * 256 >= 151 * (l + 20)) like = like * Math.Max(0, 200 - cr * 256 / (l + 20)) / 50; if (like <= 0) continue;
                // No branches here: camera noise makes them a coin toss, which is what processors are worst at.
                v = *p; int b0 = (int)(v & 255), g0 = (int)(v >> 8 & 255), r0 = (int)(v >> 16 & 255), db = b - b0, dg = g - g0, dr = r - r0, sb = db >> 31, sg = dg >> 31, sr = dr >> 31, left = most - ((db ^ sb) - sb + ((dg ^ sg) - sg) * 2 + ((dr ^ sr) - sr) >> 2); left &= ~(left >> 31);
                int k = (int)((uint)(count[like] * left) * share >> 18); *p = v & 0xFF000000 | (uint)(b0 + (db * k >> 8) | g0 + (dg * k >> 8) << 8 | r0 + (dr * k >> 8) << 16);
            }
        }
        byte[] maybe;

        // Crisper edges. Very small differences are left alone, because those are mostly camera noise.
        unsafe void Sharpen(byte[] px, int w, int h, int amount)
        {
            if (w < 5 || h < 5) return; if (light == null || light.Length != w * h) light = new ushort[w * h]; int far = w >= 1600 ? 2 : 1, k = amount * 256 / 90; var into = px; var lights = light;
            Rows.Blocks(0, h, (from, until) => { fixed (byte* a = into) fixed (ushort* s = lights) { uint* p = (uint*)a; for (int i = from * w, end = until * w; i < end; i++) { uint v = p[i]; s[i] = (ushort)((v & 255) + (v >> 7 & 510) + (v >> 16 & 255)); } } });
            // What each difference adds, with very small ones left alone and large ones held back.
            var adds = new int[1024]; for (int i = 0; i < 1024; i++) { int d = i - 512; d = d > 3 ? d - 3 : d < -3 ? d + 3 : 0; d = d * k >> 8; adds[i] = d > 40 ? 40 : d < -40 ? -40 : d; }
            Rows.Blocks(far, h - far, (from, until) => { fixed (byte* a = into) fixed (ushort* s = lights) fixed (int* add = adds) for (int y = from; y < until; y++) SharpRow(a + ((long)y * w + far) * 4, s + (long)y * w + far, w - far * 2, far * w, far, add + 512); });
        }
        static unsafe void SharpRow(byte* p, ushort* q, int many, int up, int side, int* add)
        {
            for (ushort* end = q + many; q < end; p += 4, q++)
            {
                int d = add[q[0] * 4 - (q[-up] + q[up] + q[-side] + q[side]) >> 4], b = p[0] + d, g = p[1] + d, r = p[2] + d; if ((uint)b > 255) b = ~(b >> 31) & 255; if ((uint)g > 255) g = ~(g >> 31) & 255; if ((uint)r > 255) r = ~(r >> 31) & 255;
                p[0] = (byte)b; p[1] = (byte)g; p[2] = (byte)r;
            }
        }
        ushort[] light;

        // Dark, mid and light versions of one hue, picked by how bright the pixel is. The hue runs the other way round from the tints (green is 240), which saved filters rely on.
        static void WashCurves(int hue, out int[] b, out int[] g, out int[] r)
        {
            b = new int[256]; g = new int[256]; r = new int[256];
            for (int i = 0; i < 256; i++)
            {
                double l = i / 255.0, s = 0.75 * (1 - Math.Abs(2 * l - 1));
                b[i] = Hue(hue + 240, l, s); g[i] = Hue(hue + 120, l, s); r[i] = Hue(hue, l, s);
            }
        }
        static int Hue(double h, double l, double s) { double k = Math.Abs(((h % 360 + 360) % 360) / 60 - 3) - 1; return Clamp((l + s * 0.5 * (Math.Max(0, Math.Min(1, k)) * 2 - 1)) * 255); }

        void Vignette(int w, int h, int amount)
        {
            if (vignette != null && vignetteWidth == w && vignetteHeight == h && vignetteAmount == amount) return;
            var map = new int[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                double dx = (x - w / 2.0) / (w / 2.0), dy = (y - h / 2.0) / (h / 2.0), d = Math.Max(0, (dx * dx + dy * dy) / 2 - 0.12) / 0.88;
                map[y * w + x] = (int)(256 * (1 - d * amount / 100.0));
            }
            vignette = map; vignetteWidth = w; vignetteHeight = h; vignetteAmount = amount;
        }

        static void Pixelate(byte[] px, int w, int h, int size)
        {
            Rows.For(0, (h + size - 1) / size, by =>
            {
                for (int x0 = 0; x0 < w; x0 += size)
                {
                    int x1 = Math.Min(w, x0 + size), y0 = by * size, y1 = Math.Min(h, y0 + size), b = 0, g = 0, r = 0, n = (x1 - x0) * (y1 - y0);
                    for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { int i = (y * w + x) * 4; b += px[i]; g += px[i + 1]; r += px[i + 2]; }
                    for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { int i = (y * w + x) * 4; px[i] = (byte)(b / n); px[i + 1] = (byte)(g / n); px[i + 2] = (byte)(r / n); }
                }
            });
        }

        // A wide blur looks the same worked out on a smaller copy, and takes a fraction of the time.
        byte[] little;
        unsafe void Soften(byte[] from, byte[] to, int w, int h, int radius)
        {
            int by = radius >= 16 ? 4 : radius >= 6 ? 2 : 1; if (by == 1) { Blur(from, to, w, h, radius); return; }
            Lessen(from, w, h, by, radius); var small = little; int W = (w + by - 1) / by, H = (h + by - 1) / by; int[] cell; uint[] share; Places(w, by, W, out cell, out share);
            Rows.Blocks(0, h, (first, until) =>
            {
                var line = new ulong[(W + 1) * 2];
                fixed (byte* a = small, b = to) fixed (uint* shares = share) fixed (int* cells = cell) fixed (ulong* mid = line)
                    for (int y = first; y < until; y++)
                    {
                        Between((uint*)a, W, H, y, by, mid); Enlarge(mid, cells, shares, (uint*)b + (long)y * w, w);
                    }
            });
        }
        static unsafe void Enlarge(ulong* mid, int* cells, uint* shares, uint* o, int w)
        {
            for (int x = 0; x < w; x++)
            {
                ulong* m = mid + cells[x] * 2; uint f = shares[x], e = 256 - f; ulong br = m[0] * e + m[2] * f + 0x0000800000008000; uint g = (uint)m[1] * e + (uint)m[3] * f + 32768;
                o[x] = (uint)(br >> 16) & 0xFF | (uint)(br >> 32) & 0xFF0000 | g >> 8 & 0xFF00 | 0xFF000000;
            }
        }
        // Where each column of the full picture comes from in the small one: which dot, and how far towards the next.
        static void Places(int w, int by, int W, out int[] cell, out uint[] share)
        {
            cell = new int[w]; share = new uint[w]; for (int x = 0; x < w; x++) { int fx = Math.Max(0, (2 * x + 1) * 128 / by - 128); cell[x] = Math.Min(W - 1, fx >> 8); share[x] = (uint)(fx & 255); }
        }
        // Two rows of the small picture blended for one row of the full one, blue and red together, then green. One more at the end stands in for the edge.
        static unsafe int Between(uint* a, int W, int H, int y, int by, ulong* mid)
        {
            int fy = Math.Max(0, (2 * y + 1) * 128 / by - 128), Y = Math.Min(H - 1, fy >> 8), Y2 = Math.Min(H - 1, Y + 1); uint low = (uint)(fy & 255), high = 256 - low; uint* p = a + (long)Y * W, q = a + (long)Y2 * W;
            for (int X = 0; X < W; X++) { uint u = p[X], v = q[X], br = (u & 0xFF00FF) * high + (v & 0xFF00FF) * low; mid[X * 2] = br & 0xFFFF | (ulong)(br & 0xFFFF0000) << 16; mid[X * 2 + 1] = (u >> 8 & 255) * high + (v >> 8 & 255) * low; }
            mid[W * 2] = mid[W * 2 - 2]; mid[W * 2 + 1] = mid[W * 2 - 1]; return Y;
        }
        // The small copy, blurred.
        unsafe void Lessen(byte[] from, int w, int h, int by, int radius)
        {
            int W = (w + by - 1) / by, H = (h + by - 1) / by; if (little == null || little.Length != W * H * 4) little = new byte[W * H * 4];
            var small = little; int fewer = by == 4 ? 4 : 2;   // shifts for a full square
            Rows.For(0, H, Y =>
            {
                fixed (byte* a0 = from, b0 = small)
                {
                    int y0 = Y * by, many = Math.Min(h, y0 + by) - y0, whole = many == by ? w / by : 0; uint* a = (uint*)a0 + (long)y0 * w, o = (uint*)b0 + Y * W;
                    for (int X = 0; X < W; X++, a += by)
                    {
                        // Blue and red are added up together.
                        int wide = Math.Min(by, w - X * by); uint br = 0, g = 0; uint* p = a; for (int y = 0; y < many; y++, p += w) for (int x = 0; x < wide; x++) { uint v = p[x]; br += v & 0xFF00FF; g += v >> 8 & 255; }
                        if (X < whole) o[X] = br >> fewer & 0xFF00FF | g >> fewer << 8 | 0xFF000000; else { uint n = (uint)(many * wide); o[X] = (br & 0xFFFF) / n | g / n << 8 | (br >> 16) / n << 16 | 0xFF000000; }
                    }
                }
            });
            Blur(little, little, W, H, Math.Max(1, (radius + by / 2) / by));
        }

        // Two box passes in each direction. The cost doesn't grow with the radius.
        void Blur(byte[] from, byte[] to, int w, int h, int radius)
        {
            radius = Math.Min(Widest, Math.Min(radius, Math.Min(w, h) / 2 - 1));
            for (int pass = 0; pass < 2; pass++)
            {
                byte[] a = pass == 0 ? from : to;
                Rows.For(0, h, y => Across(a, spare, w, y, radius));
                Rows.Blocks(0, w, (x0, x1) => Down(spare, to, w, h, x0, x1, radius));
            }
        }

        // Dividing by the same number over and over is quicker as a multiplication. Two sums share one number, and up to 256 wide the result is exact.
        const int Widest = 127;
        static ulong Share(int size) { return (1UL << 24) / (ulong)size + 1; }

        static unsafe void Across(byte[] from, byte[] to, int w, int y, int radius)
        {
            uint share = (uint)Share(radius * 2 + 1);
            fixed (byte* f = from, t = to)
            {
                uint* a = (uint*)f + (long)y * w, o = (uint*)t + (long)y * w; int last = w - 1; ulong br = 0; uint g = 0;
                for (int k = -radius; k <= radius; k++) { uint p = a[Math.Max(0, Math.Min(last, k))]; br += p & 0xFF | (ulong)(p & 0xFF0000) << 16; g += p >> 8 & 0xFF; }
                for (int x = 0; x < w; x++)
                {
                    ulong m = br * share; o[x] = (uint)(m >> 24) & 0xFF | (uint)(m >> 40) & 0xFF0000 | g * share >> 24 << 8 | 0xFF000000;
                    uint n = a[x + radius + 1 < w ? x + radius + 1 : last], q = a[x > radius ? x - radius : 0]; br += (n & 0xFF | (ulong)(n & 0xFF0000) << 16) - (q & 0xFF | (ulong)(q & 0xFF0000) << 16); g += (n >> 8 & 0xFF) - (q >> 8 & 0xFF);
                }
            }
        }

        // Several columns side by side, row after row, because memory is read quickest in that order.
        static unsafe void Down(byte[] from, byte[] to, int w, int h, int x0, int x1, int radius)
        {
            uint share = (uint)Share(radius * 2 + 1); int wide = x1 - x0; var sums = new ulong[wide * 2];
            fixed (byte* f = from, t = to) fixed (ulong* sum = sums)
            {
                uint* a = (uint*)f + x0, o = (uint*)t + x0;
                for (int k = -radius; k <= radius; k++) { uint* p = a + (long)Math.Max(0, Math.Min(h - 1, k)) * w; for (int i = 0; i < wide; i++) { uint v = p[i]; sum[i * 2] += v & 0xFF | (ulong)(v & 0xFF0000) << 16; sum[i * 2 + 1] += v >> 8 & 0xFF; } }
                for (int y = 0; y < h; y++, o += w)
                {
                    uint* n = a + (long)Math.Min(h - 1, y + radius + 1) * w, p = a + (long)Math.Max(0, y - radius) * w; ulong* s = sum;
                    for (int i = 0; i < wide; i++, s += 2)
                    {
                        ulong br = s[0], g = s[1], m = br * share; o[i] = (uint)(m >> 24) & 0xFF | (uint)(m >> 40) & 0xFF0000 | (uint)(g * share >> 24) << 8 | 0xFF000000;
                        uint u = n[i], v = p[i]; s[0] = br + (u & 0xFF | (ulong)(u & 0xFF0000) << 16) - (v & 0xFF | (ulong)(v & 0xFF0000) << 16); s[1] = g + (u >> 8 & 0xFF) - (v >> 8 & 0xFF);
                    }
                }
            }
        }
    }
}
