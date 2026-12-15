using UnityEngine;

namespace LanternCove
{
    // Art bible — "Lantern Cove: Sunny Meadow"
    // Style:   Cozy storybook toon island: soft chunky shapes with rounded edges, banded light with
    //          lavender-tinted shadows, swaying grass, and big-eyed cute characters.
    // Palette: below. Every color in the project reads from here.
    // Mood:    A bright, breezy afternoon with puffy clouds that slides into a peach-and-lavender sunset,
    //          when the lanterns come on.
    public static class Palette
    {
        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        // Sky and light
        public static readonly Color SkyDay = H("#62C3F0");
        public static readonly Color SkyWarm = H("#9AD8F5");     // daytime upper sky blend
        public static readonly Color Horizon = H("#FFF1D6");
        public static readonly Color SkyDusk = H("#8C7BC9");
        public static readonly Color HorizonDusk = H("#FFB07E");
        public static readonly Color SunGold = H("#FFF2DC");
        public static readonly Color SunDusk = H("#FFAA72");
        public static readonly Color Shadow = H("#7D6FB8");      // lavender shadow tint
        public static readonly Color AmbientSky = H("#BFE4FF");
        public static readonly Color AmbientGround = H("#A7B98A");
        public static readonly Color CloudShadow = H("#D9D2F2");

        // Water
        public static readonly Color WaterShallow = H("#62E1D2");
        public static readonly Color WaterDeep = H("#2B86D3");
        public static readonly Color WaterLight = H("#A9F2EA");
        public static readonly Color Foam = H("#FFFFFF");
        public static readonly Color Seabed = H("#E9D29A");

        // Land
        public static readonly Color Grass = H("#7BD45A");
        public static readonly Color GrassLight = H("#A8E66A");
        public static readonly Color GrassDark = H("#52B04E");
        public static readonly Color Foliage = H("#5CC264");
        public static readonly Color FoliageLight = H("#9BE36E");
        public static readonly Color Sand = H("#FFE2A1");
        public static readonly Color Rock = H("#B7B0CF");
        public static readonly Color RockDark = H("#8F87AE");
        public static readonly Color Moss = H("#8ED35F");

        // Built things
        public static readonly Color Dock = H("#D39A5E");
        public static readonly Color DockDark = H("#9C6740");
        public static readonly Color Wall = H("#FFF4E0");
        public static readonly Color Roof = H("#FF7F6E");
        public static readonly Color RoofDark = H("#E0604F");
        public static readonly Color Coat = H("#FF7F6E");        // coral accent on props
        public static readonly Color Oat = H("#FFF4E0");         // cream

        // Characters
        public static readonly Color Fur = H("#C98A5B");
        public static readonly Color FurDark = H("#9A6440");
        public static readonly Color Muzzle = H("#FFE9CF");
        public static readonly Color Raincoat = H("#FFC93C");
        public static readonly Color Blush = H("#FF9DB5");
        public static readonly Color Eye = H("#2E2233");
        public static readonly Color White = H("#FFFFFF");
        public static readonly Color Skin = Muzzle;

        // Flowers
        public static readonly Color PetalPink = H("#FF9BC4");
        public static readonly Color PetalYellow = H("#FFE05C");
        public static readonly Color PetalWhite = H("#FFF9F2");
        public static readonly Color PetalLilac = H("#C9A8FF");

        // Accent and UI
        public static readonly Color Lantern = H("#FFC93C");
        public static readonly Color Cream = H("#FFF6E6");
        public static readonly Color Cocoa = H("#5B3B2E");
        public static readonly Color Ink = H("#4A3340");
        public static readonly Color Danger = H("#FF5E6C");
        public static readonly Color Good = H("#7BD45A");

        // Fish
        public static readonly Color FishPerch = H("#8ED35F");
        public static readonly Color FishCarp = H("#FF9A4D");
        public static readonly Color FishTrout = H("#9FE7F2");
        public static readonly Color FishEel = H("#6B7FE0");
        public static readonly Color FishKoi = H("#FFF9F2");
        public static readonly Color FishMackerel = H("#8FB8E8");
        public static readonly Color FishPuffer = H("#FF8FC0");
        public static readonly Color FishClown = H("#FF8A3D");
        public static readonly Color FishRay = H("#B07FE0");
        public static readonly Color FishJelly = H("#E3B8FF");
        public static readonly Color FishLily = H("#FFB3A1");
        public static readonly Color FishFrog = H("#6FCF6A");
        public static readonly Color FishSalmon = H("#FF8E8E");
        public static readonly Color FishPike = H("#E5D94A");
        public static readonly Color FishChar = H("#B5E4FF");
        public static readonly Color FishGhost = H("#E8F1FF");
        public static readonly Color FishCrystal = H("#7FF0E6");
        public static readonly Color FishMarlin = H("#3F64C8");
        public static readonly Color FishAngler = H("#3E7A86");

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }
}
