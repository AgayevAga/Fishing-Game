using UnityEngine;

namespace LanternCove
{
    /// Two settings for eyes and stomachs, 0..1: how strong lightning lights things up, and how much the picture shakes.
    /// Set in the menu (MenuScreen), asked by everything that flashes or shakes.
    public static class Comfort
    {
        public const string KFlash = "lc_flash", KShake = "lc_shake";
        static float flash = -1f, shake = -1f;
        public static float Flash { get { if (flash < 0f) Load(); return flash; } }
        public static float Shake { get { if (shake < 0f) Load(); return shake; } }
        /// Reads them again after the menu changed something.
        public static void Load() { flash = Mathf.Clamp01(PlayerPrefs.GetFloat(KFlash, 1f)); shake = Mathf.Clamp01(PlayerPrefs.GetFloat(KShake, 1f)); }
    }
}
