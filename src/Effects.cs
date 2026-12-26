// Moving special effects, drawn over each filtered frame. Some stay on; bursts play once.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Deskside
{
    partial class EffectEngine
    {
        // As shown in the app, in groups.
        public static readonly KeyValuePair<string, string[]>[] Groups = {
            Group("Hats", "Cowboy hat", "Top hat", "Baseball cap", "Beanie", "Party hat", "Chef hat", "Wizard hat", "Sombrero", "Viking helmet", "Graduation cap", "Crown", "Flower crown", "Headphones", "Space helmet"),
            Group("Glasses and masks", "Sunglasses", "Heart glasses", "Star glasses", "Big glasses", "3D glasses", "Ski goggles", "Funny disguise", "Party mask", "Money eyes", "Laser eyes", "Moustache", "Beard"),
            Group("Faces", "Clown", "Cat", "Dog", "Bunny", "Panda", "Mouse", "Tiger", "Pig", "Unicorn", "Pirate", "Skeleton", "Devil", "Angel", "Lovestruck", "Dizzy stars"),
            Group("Nature", "Rain", "Thunderstorm", "Falling leaves", "Cherry blossom", "Falling flowers", "Dandelion seeds", "Butterflies", "Fireflies", "Jellyfish", "Underwater", "Aurora", "Drifting fog"),
            Group("Light", "Bokeh lights", "Sparkles", "Embers", "Light leaks", "Disco lights", "Neon frame", "Starfield", "Laser show", "Fire frame", "Neon grid"),
            Group("Fun", "Raining money", "Floating hearts", "Music notes", "Soap bubbles", "Paper planes", "Sky lanterns", "Code rain"),
            Group("Picture styles", "Ghost trails", "Neon edges", "Ripple", "Kaleidoscope", "Mirror halves", "Fisheye", "Glitch", "Old TV", "VHS tape", "Hologram", "Pencil sketch", "Comic dots", "Thermal", "Night vision"),
            Group("Halloween", "Witch hat", "Pumpkin head", "Vampire", "Zombie", "Floating ghosts", "Flying bats", "Cobwebs", "Haunted fog", "Falling sweets"),
            Group("Autumn", "Pilgrim hat", "Roast turkey hat", "Maple leaves", "Harvest garland"),
            Group("Christmas", "Christmas lights", "Garland", "Hanging baubles", "Santa's sleigh", "Santa hat", "Reindeer", "Elf", "Snowman", "Christmas treats", "Frosted window", "Snow", "Christmas tree hat", "Candy cane frame"),
            Group("New Year", "New Year glasses", "Gold party hat", "Fireworks sky", "Gold streamers", "Red lanterns", "Golden dragon"),
            Group("Valentine's", "Heart headband", "Kiss marks", "Rose frame", "Heart lights"),
            Group("St Patrick's", "Leprechaun", "Shamrock glasses", "Falling shamrocks", "Rainbow and gold"),
            Group("Easter", "Easter bonnet", "Chick hat", "Egg garland", "Spring meadow"),
            Group("Summer", "Sun hat", "Snorkel", "Tropical leaves", "Sunshine"),
            Group("4th of July", "Stars and stripes hat", "Stars and stripes glasses", "Flag bunting", "Red, white and blue fireworks", "Sparklers"),
            Group("Festivals", "Birthday cake hat", "Balloon frame", "Sugar skull", "Paper banners", "Carnival mask", "Diwali lamps", "Hanukkah candles", "Rainbow glow"),
        };
        public static readonly string[] Lasting = Groups.SelectMany(g => g.Value).ToArray();
        // The first nine have shortcuts.
        public static readonly string[] Bursts = { "Confetti", "Hearts", "Fireworks", "Bubbles", "Snowball", "Gifts", "Balloons", "Party poppers", "Spotlight", "Shooting stars", "Gold coins", "Rose petals", "Money shower", "Money cannon", "Winner", "Laughing faces", "Rocket launch", "Smashed glass", "Lightning strike", "Shockwave", "Warp speed", "Flower burst", "Big idea", "Steaming ears", "Mind blown", "Kisses", "Likes", "Rain cloud", "Peace and love", "Rock flames", "Perfect", "High five", "Magic sparks", "Ringing phone", "Big love",
            "Bat swarm", "Boo!", "Trick or treat", "Witch flight", "Spider drop",
            "Leaf whirl", "Turkey run", "Harvest shower",
            "Jingle bells", "Snow swirl", "Candy canes",
            "Midnight countdown", "Champagne pop", "Firecrackers", "Lucky envelopes",
            "Cupid's arrow", "Love letters", "Heart fireworks",
            "Lucky clovers", "Pot of gold", "Over the rainbow",
            "Egg surprise", "Egg toss", "Bunny hop",
            "Big splash", "Ice cream party", "Beach balls",
            "Freedom fireworks", "Star salute", "Bottle rockets",
            "Happy birthday", "Colour powder", "Bead toss", "Marigold shower", "Spinning dreidels", "Rainbow blast" };
        // The same ones, sorted for the menus.
        public static readonly KeyValuePair<string, string[]>[] BurstGroups = {
            Group("Party", "Confetti", "Party poppers", "Balloons", "Fireworks", "Gifts", "Winner", "Laughing faces"),
            Group("Money", "Money shower", "Money cannon", "Gold coins"),
            Group("Hearts and flowers", "Hearts", "Rose petals", "Flower burst"),
            Group("Around your head", "Big idea", "Steaming ears", "Mind blown", "Kisses"),
            Group("From your hand", "Likes", "Rain cloud", "Peace and love", "Rock flames", "Perfect", "High five", "Magic sparks", "Ringing phone", "Big love"),
            Group("Action", "Snowball", "Smashed glass", "Lightning strike", "Shockwave", "Rocket launch", "Warp speed"),
            Group("Light and bubbles", "Bubbles", "Shooting stars", "Spotlight"),
            Group("Halloween", "Bat swarm", "Boo!", "Trick or treat", "Witch flight", "Spider drop"),
            Group("Autumn", "Leaf whirl", "Turkey run", "Harvest shower"),
            Group("Christmas", "Jingle bells", "Snow swirl", "Candy canes"),
            Group("New Year", "Midnight countdown", "Champagne pop", "Firecrackers", "Lucky envelopes"),
            Group("Valentine's", "Cupid's arrow", "Love letters", "Heart fireworks"),
            Group("St Patrick's", "Lucky clovers", "Pot of gold", "Over the rainbow"),
            Group("Easter", "Egg surprise", "Egg toss", "Bunny hop"),
            Group("Summer", "Big splash", "Ice cream party", "Beach balls"),
            Group("4th of July", "Freedom fireworks", "Star salute", "Bottle rockets"),
            Group("Festivals", "Happy birthday", "Colour powder", "Bead toss", "Marigold shower", "Spinning dreidels", "Rainbow blast"),
        };
        static readonly string[] worn = Groups.Where(g => g.Key == "Hats" || g.Key == "Glasses and masks" || g.Key == "Faces").SelectMany(g => g.Value).Concat(new[] { "Santa hat", "Reindeer", "Elf", "Snowman",
            "Witch hat", "Pumpkin head", "Vampire", "Zombie", "Pilgrim hat", "Roast turkey hat", "Christmas tree hat", "New Year glasses", "Gold party hat", "Heart headband", "Kiss marks", "Leprechaun", "Shamrock glasses", "Easter bonnet", "Chick hat", "Sun hat", "Snorkel", "Stars and stripes hat", "Stars and stripes glasses", "Birthday cake hat", "Sugar skull", "Carnival mask" }).ToArray();
        static KeyValuePair<string, string[]> Group(string name, params string[] each) { return new KeyValuePair<string, string[]>(name, each); }
        static KeyValuePair<string, Action<double>> Step(string name, Action<double> draw) { return new KeyValuePair<string, Action<double>>(name, draw); }

        // In the order they're drawn: first what changes the picture, then what goes on top, the farthest away first.
        readonly KeyValuePair<string, Action<double>>[] lasting; readonly Dictionary<string, Action<int, double>> once;

        public EffectEngine()
        {
            lasting = new[] {
                Step("Mirror halves", MirrorHalves), Step("Fisheye", Fisheye), Step("Kaleidoscope", Kaleidoscope), Step("Ripple", Ripple), Step("Pencil sketch", Sketch), Step("Comic dots", ComicDots), Step("Neon edges", Neon), Step("Thermal", Thermal), Step("Night vision", NightVision), Step("Hologram", Hologram), Step("Ghost trails", Trails), Step("Code rain", CodeRain),
                Step("Underwater", Underwater), Step("Aurora", Aurora), Step("Starfield", Starfield), Step("Neon grid", Synthwave), Step("Disco lights", Disco), Step("Laser show", Lasers), Step("Sky lanterns", Lanterns), Step("Jellyfish", Jellyfish), Step("Bokeh lights", Bokeh), Step("Light leaks", Leaks), Step("Drifting fog", Fog), Step("Embers", Embers), Step("Fireflies", Fireflies),
                Step("Haunted fog", HauntedFog), Step("Rainbow glow", RainbowGlow), Step("Sunshine", Sunshine), Step("Rainbow and gold", RainbowGold), Step("Fireworks sky", FireworksSky), Step("Red, white and blue fireworks", FlagFireworks),
                // Worn from the skin outwards: painted faces, then beards, glasses, hats and what floats around the head.
                Step("Skeleton", Skeleton), Step("Zombie", OnFace("zombie", 1.447, -0.056, Skin)), Step("Sugar skull", OnFace("sugarskull", 1.447, -0.056, Skin)), Step("Vampire", VampireFace), Step("Kiss marks", KissMarks), Step("Clown", Clown), Step("Tiger", Tiger), Step("Panda", Panda), Step("Cat", Cat), Step("Mouse", Mouse), Step("Pig", Pig), Step("Dog", Dog), Step("Bunny", Bunny), Step("Beard", OnFace("beard:5A3A22", 1.12, 0.42, Skin)), Step("Moustache", OnFace("moustache:4A2E1C", 0.66, 0.25, Lip)),
                Step("Money eyes", MoneyEyes), Step("Laser eyes", LaserEyes), Step("Sunglasses", Specs("glasses", 1.04, -0.15, 0x0B0C10)), Step("Heart glasses", Specs("hearts:F0386B", 1.08, -0.15, 0xC01F50)), Step("Star glasses", Specs("stars:F7B51E", 1.12, -0.15, 0xC98A10)), Step("Big glasses", Specs("nerd", 1.02, -0.15, 0x14151A)), Step("3D glasses", Specs("threed", 1.06, -0.15, 0xE8E8E8)), Step("Ski goggles", Specs("goggles", 1.14, -0.16, 0x2A3140, 0.075)), Step("Funny disguise", Specs("disguise", 1.04, 0.01, 0x14151A, 0.022, -0.17)), Step("Party mask", OnFace("mask:8E2BC4", 1.12, -0.16, Skin)),
                Step("Shamrock glasses", Specs("cloverspecs", 1.12, -0.13, 0x23984F)), Step("Stars and stripes glasses", Specs("flagspecs", 1.1, -0.14, 0xE8ECF4)), Step("New Year glasses", Specs("year:" + PartyYear, 1.16, -0.29, 0xD98C12, 0.022, -0.16)), Step("Carnival mask", CarnivalMask), Step("Snorkel", SnorkelMask), Step("Leprechaun", Leprechaun),
                Step("Headphones", Headphones), Step("Unicorn", Unicorn), Step("Devil", Devil), Step("Pirate", Pirate), Step("Elf", Elf), Step("Snowman", Snowman), Step("Reindeer", Reindeer), Step("Santa hat", SantaHat), Step("Crown", Crown), Step("Flower crown", FlowerCrown),
                Step("Cowboy hat", Hat("cowboy", 2, -0.38)), Step("Top hat", Hat("tophat", 1.45, -0.4)), Step("Baseball cap", Cap), Step("Beanie", Hat("beanie:D8344A", 1.22, -0.34)), Step("Party hat", Hat("cone", 0.66, -0.56)), Step("Chef hat", Hat("chef", 1.25, -0.4)), Step("Wizard hat", Hat("wizard", 1.55, -0.36)), Step("Sombrero", Hat("sombrero", 2.5, -0.36)), Step("Viking helmet", Hat("viking", 1.6, -0.38, 0.72)), Step("Graduation cap", Hat("grad", 1.6, -0.38, 0.9)),
                Step("Witch hat", Hat("witchhat", 1.85, -0.34, 0.92)), Step("Pilgrim hat", Hat("pilgrim", 1.7, -0.37, 0.95)), Step("Roast turkey hat", Hat("turkeyhat", 1.45, -0.44, 0.9)), Step("Christmas tree hat", TreeHat), Step("Gold party hat", GlitterHat), Step("Heart headband", HeartHeadband), Step("Easter bonnet", Hat("bonnet", 1.95, -0.34, 0.95)), Step("Chick hat", ChickHat), Step("Sun hat", Hat("sunhat", 2.45, -0.34, 0.95)), Step("Stars and stripes hat", Hat("samhat", 1.6, -0.38, 0.95)), Step("Birthday cake hat", CakeHat), Step("Pumpkin head", PumpkinHead),
                Step("Space helmet", Helmet), Step("Angel", Angel), Step("Lovestruck", HeartHalo), Step("Dizzy stars", DizzyStars),
                Step("Santa's sleigh", Sleigh), Step("Frosted window", Frost), Step("Hanging baubles", Baubles), Step("Garland", Garland), Step("Christmas lights", ChristmasLights),
                Step("Golden dragon", GoldenDragon), Step("Floating ghosts", Ghosts), Step("Flying bats", Bats), Step("Cobwebs", Cobwebs), Step("Harvest garland", HarvestGarland), Step("Candy cane frame", CaneFrame), Step("Gold streamers", Streamers), Step("Red lanterns", RedLanterns), Step("Rose frame", RoseFrame), Step("Heart lights", HeartLights), Step("Egg garland", EggGarland), Step("Spring meadow", Meadow), Step("Tropical leaves", Tropics), Step("Flag bunting", Bunting), Step("Sparklers", Sparklers), Step("Balloon frame", BalloonFrame), Step("Paper banners", PaperBanners), Step("Diwali lamps", DiwaliLamps), Step("Hanukkah candles", HanukkahCandles),
                Step("Fire frame", FireFrame), Step("Dandelion seeds", Seeds), Step("Paper planes", PaperPlanes), Step("Soap bubbles", BubblesUp), Step("Butterflies", Butterflies), Step("Floating hearts", FloatingHearts), Step("Music notes", Notes), Step("Cherry blossom", Blossom), Step("Falling flowers", Flowers), Step("Christmas treats", Treats), Step("Falling leaves", Leaves), Step("Maple leaves", MapleLeaves), Step("Falling sweets", Sweets), Step("Falling shamrocks", Shamrocks), Step("Raining money", RainingMoney), Step("Thunderstorm", Storm), Step("Rain", Rain), Step("Snow", Snow), Step("Sparkles", Sparkles), Step("Neon frame", NeonFrame),
                Step("Glitch", Glitch), Step("VHS tape", Vhs), Step("Old TV", OldTv),
            };
            once = new Dictionary<string, Action<int, double>> { { "Confetti", Confetti }, { "Hearts", Hearts }, { "Fireworks", Fireworks }, { "Bubbles", Bubbles }, { "Snowball", Snowball }, { "Gifts", Gifts }, { "Balloons", Balloons }, { "Party poppers", Poppers }, { "Spotlight", Spotlight }, { "Shooting stars", ShootingStars }, { "Gold coins", Coins }, { "Rose petals", RosePetals },
                { "Money shower", MoneyShower }, { "Money cannon", MoneyCannon }, { "Winner", Winner }, { "Laughing faces", Laughing }, { "Rocket launch", Rocket }, { "Smashed glass", Smash }, { "Lightning strike", Strike }, { "Shockwave", Shockwave }, { "Warp speed", Warp }, { "Flower burst", FlowerBurst },
                { "Big idea", Idea }, { "Steaming ears", Steam }, { "Mind blown", MindBlown }, { "Kisses", Kisses },
                { "Likes", Likes }, { "Rain cloud", RainCloud }, { "Peace and love", PeaceLove }, { "Rock flames", RockFlames }, { "Perfect", Perfect }, { "High five", HighFive }, { "Magic sparks", MagicSparks }, { "Ringing phone", RingingPhone }, { "Big love", BigLove },
                { "Bat swarm", BatSwarm }, { "Boo!", Boo }, { "Trick or treat", TrickOrTreat }, { "Witch flight", WitchFlight }, { "Spider drop", SpiderDrop },
                { "Leaf whirl", LeafWhirl }, { "Turkey run", TurkeyRun }, { "Harvest shower", HarvestShower },
                { "Jingle bells", JingleBells }, { "Snow swirl", SnowSwirl }, { "Candy canes", CandyCanes },
                { "Midnight countdown", Countdown }, { "Champagne pop", ChampagnePop }, { "Firecrackers", Firecrackers }, { "Lucky envelopes", LuckyEnvelopes },
                { "Cupid's arrow", CupidsArrow }, { "Love letters", LoveLetters }, { "Heart fireworks", HeartFireworks },
                { "Lucky clovers", LuckyClovers }, { "Pot of gold", PotOfGold }, { "Over the rainbow", OverRainbow },
                { "Egg surprise", EggSurprise }, { "Egg toss", EggToss }, { "Bunny hop", BunnyHop },
                { "Big splash", Splash }, { "Ice cream party", IceCreams }, { "Beach balls", BeachBalls },
                { "Freedom fireworks", FreedomFireworks }, { "Star salute", StarSalute }, { "Bottle rockets", BottleRockets },
                { "Happy birthday", HappyBirthday }, { "Colour powder", ColourPowder }, { "Bead toss", BeadToss }, { "Marigold shower", MarigoldShower }, { "Spinning dreidels", Dreidels }, { "Rainbow blast", RainbowBlast } };
        }

        public bool Draws(string name) { return once.ContainsKey(name) || lasting.Any(s => s.Key == name); }

        // Some are worn, so the camera has to look for a face.
        public bool NeedsFace
        {
            get
            {
                foreach (string name in on) if (Array.IndexOf(worn, name) >= 0) return true;
                lock (playing) foreach (var p in playing) if (Array.IndexOf(onHead, p.Name) >= 0) return true; return false;
            }
        }
        static readonly string[] onHead = { "Spotlight", "Shockwave", "Flower burst", "Big idea", "Steaming ears", "Mind blown", "Kisses", "Rain cloud", "Cupid's arrow" };
        const double BurstLength = 4.5;

        class Playing { public string Name; public double Start = -1; public int Seed, Hand; public double X, Y, Size; public System.Collections.Generic.List<double[]> Trail; }
        Playing current;   // the one being drawn
        public volatile HandSpot[] Hands = new HandSpot[0];   // in the picture as it's shown

        volatile string[] on = new string[0];
        readonly List<Playing> playing = new List<Playing>();
        int seeds;
        byte[] copy, trail; int w, h; byte[] px;

        public string[] On { get { return on; } set { on = value; } }

        // One started by a gesture comes from that hand, and stays with it.
        public void Burst(string name, HandSpot hand = null)
        {
            // A cap keeps a held-down shortcut from slowing the picture.
            lock (playing) if (playing.Count < 6) { var p = new Playing { Name = name, Seed = ++seeds * 7919 }; if (hand != null) { p.Hand = hand.Id; p.X = hand.X; p.Y = hand.Y; p.Size = hand.Size; } playing.Add(p); }
        }

        // t is seconds since the camera started.
        public void Apply(byte[] pixels, int width, int height, double t)
        {
            px = pixels; w = width; h = height;
            var now = on;
            if (copy == null || copy.Length != px.Length) { copy = new byte[px.Length]; trail = null; }
            if (!now.Contains("Ghost trails")) trail = null;
            foreach (var step in lasting) if (now.Contains(step.Key)) step.Value(t);
            Playing[] bursts;
            lock (playing)
            {
                foreach (var p in playing) if (p.Start < 0) p.Start = t;
                playing.RemoveAll(p => t - p.Start > BurstLength);
                bursts = playing.ToArray();
            }
            foreach (var p in bursts)
            {
                double age = t - p.Start;
                if (p.Hand != 0) foreach (var one in Hands) if (one.Id == p.Hand) { p.X = one.X; p.Y = one.Y; p.Size = one.Size; }
                current = p; once[p.Name](p.Seed, age); current = null;
            }
        }

        // ---- helpers

        // The same inputs always give the same number, so particles need no stored state.
        static double Rand(int seed, int i, int k)
        {
            uint x = (uint)(seed * 73856093 ^ i * 19349663 ^ k * 83492791);
            x ^= x >> 16; x *= 0x45d9f3b; x ^= x >> 16; x *= 0x45d9f3b; x ^= x >> 16;
            return x / 4294967296.0;
        }

        void Dot(int x, int y, int colour, double alpha)
        {
            if (x < 0 || y < 0 || x >= w || y >= h || alpha <= 0) return;
            int a = alpha >= 1 ? 256 : (int)(alpha * 256), i = (y * w + x) * 4;
            px[i] += (byte)(((colour & 255) - px[i]) * a >> 8);
            px[i + 1] += (byte)(((colour >> 8 & 255) - px[i + 1]) * a >> 8);
            px[i + 2] += (byte)(((colour >> 16 & 255) - px[i + 2]) * a >> 8);
        }

        // Fills any shape given as "how far inside is this point", with a one-pixel soft edge.
        void Shape(double cx, double cy, double reach, int colour, double alpha, Func<double, double, double> inside)
        {
            for (int y = (int)Math.Floor(cy - reach); y <= cy + reach; y++)
                for (int x = (int)Math.Floor(cx - reach); x <= cx + reach; x++)
                    Dot(x, y, colour, alpha * Math.Min(1, Math.Max(0, inside(x - cx, y - cy) + 0.5)));
        }

        unsafe void Disc(double cx, double cy, double r, int colour, double alpha)
        {
            if (alpha <= 0) return; double reach = r + 1, sure = r > 0.51 ? (r - 0.51) * (r - 0.51) : -1, none = (r + 0.51) * (r + 0.51); int b = colour & 255, g = colour >> 8 & 255, re = colour >> 16 & 255, whole = alpha >= 1 ? 256 : (int)(alpha * 256);
            int x0 = Math.Max(0, (int)Math.Floor(cx - reach)), y0 = Math.Max(0, (int)Math.Floor(cy - reach)); double x1 = Math.Min(w - 1, cx + reach), y1 = Math.Min(h - 1, cy + reach);
            fixed (byte* p0 = px)
                for (int y = y0; y <= y1; y++)
                {
                    byte* o = p0 + ((long)y * w + x0) * 4; double dy = y - cy; dy *= dy;
                    for (int x = x0; x <= x1; x++, o += 4)
                    {
                        // Only the rim needs working out.
                        double dx = x - cx, d = dx * dx + dy; int a = whole; if (d > none) { if (dx > 0) break; continue; } if (d > sure) { double k = alpha * Math.Min(1, Math.Max(0, r - Math.Sqrt(d) + 0.5)); if (k <= 0) continue; a = k >= 1 ? 256 : (int)(k * 256); }
                        o[0] += (byte)((b - o[0]) * a >> 8); o[1] += (byte)((g - o[1]) * a >> 8); o[2] += (byte)((re - o[2]) * a >> 8);
                    }
                }
        }

        // ---- lasting effects

        void Trails(double t)
        {
            if (trail == null) { trail = (byte[])px.Clone(); return; }
            Rows.For(0, h, y =>
            {
                for (int i = y * w * 4, end = i + w * 4; i < end; i++)
                {
                    int old = trail[i] * 236 >> 8;
                    int v = Math.Max((int)px[i], old);
                    trail[i] = (byte)v; px[i] = (byte)((px[i] + v * 3) >> 2);
                }
            });
        }

        void Neon(double t)
        {
            Buffer.BlockCopy(px, 0, copy, 0, px.Length);
            int row = w * 4; double turn = t * 0.6;
            Rows.For(0, h, y =>
            {
                double p = turn + y * 3.0 / h;
                int b = (int)(150 + 105 * Math.Sin(p)), g = (int)(150 + 105 * Math.Sin(p + 2.1)), r = (int)(150 + 105 * Math.Sin(p + 4.2));
                int up = y > 0 ? -row : 0, down = y < h - 1 ? row : 0;
                for (int x = 0, i = y * row; x < w; x++, i += 4)
                {
                    int left = x > 0 ? -4 : 0, right = x < w - 1 ? 4 : 0;
                    int e = Math.Abs(copy[i + right + 1] - copy[i + left + 1]) + Math.Abs(copy[i + down + 1] - copy[i + up + 1])
                          + Math.Abs(copy[i + right + 2] - copy[i + left + 2]) + Math.Abs(copy[i + down + 2] - copy[i + up + 2]);
                    e = Math.Min(255, Math.Max(0, e - 14) * 4);
                    px[i] = (byte)Math.Min(255, (copy[i] >> 2) + (b * e >> 8)); px[i + 1] = (byte)Math.Min(255, (copy[i + 1] >> 2) + (g * e >> 8)); px[i + 2] = (byte)Math.Min(255, (copy[i + 2] >> 2) + (r * e >> 8));
                }
            });
        }

        void Ripple(double t)
        {
            Buffer.BlockCopy(px, 0, copy, 0, px.Length);
            double size = h * 0.016;
            var across = new int[h]; var down = new int[w];
            for (int y = 0; y < h; y++) across[y] = (int)(Math.Sin(y * 18.0 / h + t * 2.4) * size);
            for (int x = 0; x < w; x++) down[x] = (int)(Math.Sin(x * 18.0 / h + t * 1.9) * size);
            Rows.For(0, h, y =>
            {
                for (int x = 0, i = y * w * 4; x < w; x++, i += 4)
                    Take(i, Math.Max(0, Math.Min(w - 1, x + across[y])), Math.Max(0, Math.Min(h - 1, y + down[x])));
            });
        }

        void Take(int i, int x, int y) { int s = (y * w + x) * 4; px[i] = copy[s]; px[i + 1] = copy[s + 1]; px[i + 2] = copy[s + 2]; }

        void Kaleidoscope(double t)
        {
            Buffer.BlockCopy(px, 0, copy, 0, px.Length);
            // Each pixel's angle and distance never change, and the folding only depends on the angle, so both are looked up.
            double cx = w / 2.0, cy = h / 2.0; const int steps = 8192;
            if (angle == null || shapeWidth != w || angle.Length != w * h) Polar();
            if (foldX == null)
            {
                foldX = new float[steps]; foldY = new float[steps]; double slice = Math.PI / 3;
                for (int k = 0; k < steps; k++)
                {
                    double a = k * 2 * Math.PI / steps; a = Math.Abs(a - slice * Math.Round(a / slice)) - Math.PI / 2;
                    foldX[k] = (float)Math.Cos(a); foldY[k] = (float)Math.Sin(a);
                }
            }
            int spin = (int)(t * 0.15 / (2 * Math.PI) * steps); float mx = (float)cx, my = (float)cy;
            Rows.For(0, h, y =>
            {
                for (int x = 0, n = y * w, i = n * 4; x < w; x++, n++, i += 4)
                {
                    int k = (angle[n] + spin) & (steps - 1); float r = far[n];
                    Take(i, Math.Max(0, Math.Min(w - 1, (int)(mx + r * foldX[k]))), Math.Max(0, Math.Min(h - 1, (int)(my + r * foldY[k]))));
                }
            });
        }

        ushort[] angle; float[] far, foldX, foldY; int shapeWidth;
        void Polar()
        {
            var a = new ushort[w * h]; far = new float[w * h]; shapeWidth = w;
            Rows.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    double dx = x - w / 2.0, dy = y - h / 2.0; far[y * w + x] = (float)(Math.Sqrt(dx * dx + dy * dy) * 0.75);
                    a[y * w + x] = (ushort)((int)((Math.Atan2(dy, dx) / (2 * Math.PI) + 1) * 8192) & 8191);
                }
            });
            angle = a;
        }

        // Slips a few bands sideways now and then. Brightness never flashes.
        void Glitch(double t)
        {
            Buffer.BlockCopy(px, 0, copy, 0, px.Length);
            int beat = (int)(t / 1.6); bool slip = t % 1.6 < 0.45; int step = (int)(t * 12);
            int split = Math.Max(2, w / (slip ? 70 : 220)), band = Math.Max(4, h / 24);
            Rows.For(0, h, y =>
            {
                int k = y / band, move = slip && Rand(beat, k, 5) > 0.6 ? (int)((Rand(step, k, 6) - 0.5) * w * 0.16) : 0;
                for (int x = 0, i = y * w * 4; x < w; x++, i += 4)
                {
                    int m = Math.Max(0, Math.Min(w - 1, x + move)), l = Math.Max(0, m - split), r = Math.Min(w - 1, m + split);
                    px[i] = copy[(y * w + l) * 4]; px[i + 1] = copy[(y * w + m) * 4 + 1]; px[i + 2] = copy[(y * w + r) * 4 + 2];
                }
            });
        }

        void OldTv(double t)
        {
            if (rim == null || rimWidth != w || rim.Length != w * h) Rim();
            int line = Math.Max(2, h / 180); double roll = t * 0.12 % 1.0;
            Rows.For(0, h, y =>
            {
                double d = Math.Abs(y / (double)h - roll); d = Math.Min(d, 1 - d);
                int k = (y / line % 2 == 0 ? 256 : 176) + (int)(Math.Max(0, 0.12 - d) * 260);
                for (int n = y * w, i = n * 4, end = n + w; n < end; n++, i += 4)
                {
                    int m = k * rim[n];
                    px[i] = (byte)Math.Min(255, px[i] * m >> 16); px[i + 1] = (byte)Math.Min(255, px[i + 1] * m >> 16); px[i + 2] = (byte)Math.Min(255, px[i + 2] * m >> 16);
                }
            });
        }

        // The dark rounded corners, worked out once per picture size.
        short[] rim; int rimWidth;
        void Rim()
        {
            var made = new short[w * h];
            Rows.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    double ex = Math.Abs(x * 2.0 / w - 1), ey = Math.Abs(y * 2.0 / h - 1);
                    made[y * w + x] = (short)(256 * Math.Min(1, Math.Max(0, (1.06 - Math.Pow(Math.Pow(ex, 8) + Math.Pow(ey, 8), 0.125)) * 14)));
                }
            });
            rim = made; rimWidth = w;
        }

        // ---- bursts

        static readonly int[] party = { 0xF2545B, 0xF7B538, 0x3BB273, 0x3A86FF, 0xB15EFF, 0xFF8FA3 };

        void Confetti(int seed, double age)
        {
            for (int i = 0; i < 150; i++)
            {
                double t = age - Rand(seed, i, 0) * 1.1; if (t < 0) continue;
                double y = -0.06 + t * (0.28 + Rand(seed, i, 1) * 0.22) + t * t * 0.03, x = Rand(seed, i, 2) + Math.Sin(t * 3 + i) * 0.025;
                double turn = t * (2 + Rand(seed, i, 3) * 4) + i, c = Math.Cos(turn), s = Math.Sin(turn);
                double a = h / 75.0, b = a * 0.55 * (0.25 + 0.75 * Math.Abs(Math.Sin(t * 5 + i)));
                Shape(x * w, y * h, a * 1.2 + 1, party[i % party.Length], Math.Min(1, (BurstLength - age) * 2), (px0, py0) => Math.Min(a - Math.Abs(px0 * c + py0 * s), b - Math.Abs(py0 * c - px0 * s)));
            }
        }

        void Hearts(int seed, double age)
        {
            for (int i = 0; i < 26; i++)
            {
                double t = age - Rand(seed, i, 0) * 1.6; if (t < 0) continue;
                double r = h * (0.022 + Rand(seed, i, 1) * 0.032), y = 1.08 - t * (0.3 + Rand(seed, i, 2) * 0.2), x = Rand(seed, i, 3) + Math.Sin(t * 2 + i) * 0.03;
                Shape(x * w, y * h, r * 1.4, i % 3 == 0 ? 0xFF8FA3 : 0xE63956, 0.92 * Math.Min(1, (BurstLength - age) * 2), (dx, dy) =>
                {
                    double u = dx / r, v = -dy / r + 0.2, q = u * u + v * v - 0.8;
                    return -(q * q * q - u * u * v * v * v) * r * 1.5;
                });
            }
        }

        void Fireworks(int seed, double age)
        {
            for (int k = 0; k < 5; k++)
            {
                double t = age - k * 0.6; if (t < 0 || t > 1.9) continue;
                double cx = 0.15 + Rand(seed, k, 0) * 0.7, cy = 0.14 + Rand(seed, k, 1) * 0.36, spread = (1 - Math.Exp(-t * 3)) * (0.2 + Rand(seed, k, 2) * 0.1);
                int colour = party[(k + seed) % party.Length];
                for (int i = 0; i < 64; i++)
                {
                    double a = i * Math.PI / 32 + k, reach = spread * (0.45 + 0.55 * Rand(seed, i, k + 9));
                    for (int tail = 0; tail < 3; tail++)
                    {
                        double f = 1 - tail * 0.07;
                        Disc(cx * w + Math.Cos(a) * reach * f * h, (cy + t * t * 0.045 * f) * h + Math.Sin(a) * reach * f * h, Math.Max(0.8, h / 210.0 * f), tail == 0 ? 0xFFF4D6 : colour, (1 - t / 1.9) * (1 - tail * 0.25));
                    }
                }
            }
        }

        void Bubbles(int seed, double age)
        {
            for (int i = 0; i < 24; i++)
            {
                double t = age - Rand(seed, i, 0) * 1.5; if (t < 0) continue;
                double r = h * (0.02 + Rand(seed, i, 1) * 0.045), x = (Rand(seed, i, 2) + Math.Sin(t * 1.7 + i) * 0.03) * w, y = (1.1 - t * (0.28 + Rand(seed, i, 3) * 0.2)) * h;
                double fade = Math.Min(1, (BurstLength - age) * 2);
                Disc(x, y, r, 0xBFE9FF, 0.16 * fade);
                Shape(x, y, r + 1, 0xE8FAFF, 0.8 * fade, (dx, dy) => Math.Max(1, r * 0.06) - Math.Abs(Math.Sqrt(dx * dx + dy * dy) - r * 0.95));
                Disc(x - r * 0.38, y - r * 0.38, r * 0.16, 0xFFFFFF, 0.85 * fade);
            }
        }
    }
}
