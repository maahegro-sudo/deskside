// The seasons and holidays: what they're called, which comes up next, and what goes with each.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Deskside
{
    static class Occasions
    {
        public static readonly string[] Names = { "Halloween", "Autumn", "Christmas", "New Year", "Valentine's", "St Patrick's", "Easter", "Summer", "4th of July", "Festivals" };
        public static bool Is(string name) { return Array.IndexOf(Names, name) >= 0; }

        // The one it's nearly time for.
        public static string Near(DateTime day)
        {
            int at = day.Month * 100 + day.Day; DateTime easter = Easter(day.Year);
            if (at <= 115 || at >= 1227) return "New Year"; if (at <= 214) return "Valentine's"; if (at <= 317) return "St Patrick's"; if (day.Date <= easter.AddDays(1)) return "Easter";
            if (at >= 620 && at <= 704) return "4th of July"; if (at < 901) return "Summer"; if (at < 1001) return "Autumn"; if (at < 1101) return "Halloween"; return at < 1201 ? "Autumn" : "Christmas";
        }
        // Easter Sunday, worked out the usual way.
        public static DateTime Easter(int y)
        {
            int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451, n = h + l - 7 * m + 114; return new DateTime(y, n / 31, n % 31 + 1);
        }

        static KeyValuePair<string, string[]> Set(string name, params string[] each) { return new KeyValuePair<string, string[]>(name, each); }
        // Backgrounds, still and moving together. The rest are in the menus for all year.
        public static readonly KeyValuePair<string, string[]>[] Backgrounds = {
            Set("Halloween", "Haunted house", "Spooky forest", "Pumpkin patch"),
            Set("Autumn", "Autumn leaves", "Autumn woods", "Harvest table"),
            Set("Christmas", "Santa's village", "Christmas tree", "Cosy Christmas", "Candy cane lane"),
            Set("New Year", "New Year fireworks", "Golden sparkle", "Lantern festival", "Midnight clock"),
            Set("Valentine's", "Floating hearts", "Rose wall"),
            Set("St Patrick's", "Lucky clovers", "Rainbow hills"),
            Set("Easter", "Blossom branch", "Easter meadow"),
            Set("Summer", "Palm sunset", "Swimming pool", "Tropical beach"),
            Set("4th of July", "Fireworks on the lake", "Stars and stripes", "Rustic flag"),
            Set("Festivals", "Birthday balloons", "Diwali night", "Hanukkah lights", "Carnival lights", "Rainbow silk", "Day of the Dead"),
        };
        static readonly HashSet<string> placed = new HashSet<string>(Backgrounds.SelectMany(b => b.Value));
        public static bool Has(string background) { return placed.Contains(background); }

        // What the nine gestures play for each, in the order of Gestures.All: thumbs up, thumbs down, peace, rock on, OK, high five, point up, call me, I love you.
        public static readonly KeyValuePair<string, string[]>[] Hands = {
            Set("Halloween", "Trick or treat", "Spider drop", "Boo!", "Bat swarm", "Magic sparks", "Trick or treat", "Witch flight", "Boo!", "Bat swarm"),
            Set("Autumn", "Harvest shower", "Rain cloud", "Leaf whirl", "Turkey run", "Perfect", "Leaf whirl", "Harvest shower", "Turkey run", "Big love"),
            Set("Christmas", "Candy canes", "Snowball", "Snow swirl", "Jingle bells", "Perfect", "Snow swirl", "Shooting stars", "Jingle bells", "Gifts"),
            Set("New Year", "Champagne pop", "Firecrackers", "Lucky envelopes", "Firecrackers", "Gold coins", "Party poppers", "Midnight countdown", "Champagne pop", "Fireworks"),
            Set("Valentine's", "Love letters", "Rain cloud", "Heart fireworks", "Rock flames", "Rose petals", "Hearts", "Cupid's arrow", "Love letters", "Big love"),
            Set("St Patrick's", "Lucky clovers", "Rain cloud", "Over the rainbow", "Pot of gold", "Lucky clovers", "Pot of gold", "Over the rainbow", "Gold coins", "Lucky clovers"),
            Set("Easter", "Egg toss", "Rain cloud", "Bunny hop", "Egg surprise", "Flower burst", "Egg toss", "Egg surprise", "Bunny hop", "Flower burst"),
            Set("Summer", "Ice cream party", "Big splash", "Beach balls", "Rock flames", "Perfect", "Big splash", "Ice cream party", "Beach balls", "Big love"),
            Set("4th of July", "Freedom fireworks", "Firecrackers", "Star salute", "Bottle rockets", "Star salute", "Star salute", "Bottle rockets", "Freedom fireworks", "Freedom fireworks"),
            Set("Festivals", "Happy birthday", "Rain cloud", "Colour powder", "Bead toss", "Marigold shower", "Colour powder", "Spinning dreidels", "Happy birthday", "Rainbow blast"),
        };
    }
}
