using System;
using System.Reflection;
using UnityEngine;

namespace LanternCove
{
    /// A thin bridge to the CrazyGames SDK, found by name at runtime so the game builds and runs
    /// without it (CrazyGames Basic Launch doesn't need the SDK). Import the SDK's unitypackage
    /// (https://sdk.crazygames.com/UnityCrazySDK.unitypackage) and this starts reporting on its own:
    /// GameplayStart when you are fishing, GameplayStop on every break (menus, shops, journal,
    /// pause), HappyTime on big moments. Without the SDK every call is a no-op.
    public static class Portal
    {
        static Type sdk;
        static object game;
        static bool ready, playing, tried;

        public static bool Ready => ready;

        public static void Init()
        {
            if (tried) return;
            tried = true;
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    sdk = asm.GetType("CrazyGames.CrazySDK");
                    if (sdk != null) break;
                }
                if (sdk == null) return;
                var avail = sdk.GetProperty("IsAvailable", BindingFlags.Public | BindingFlags.Static);
                if (avail != null && !(bool)avail.GetValue(null)) { sdk = null; return; }
                var init = sdk.GetMethod("Init", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Action) }, null);
                if (init == null) { sdk = null; return; }
                init.Invoke(null, new object[] { (Action)OnReady });
            }
            catch (Exception e) { Debug.LogWarning("Lantern Cove: CrazyGames SDK not started: " + e.Message); sdk = null; }
        }

        static void OnReady()
        {
            try
            {
                var p = sdk.GetProperty("Game", BindingFlags.Public | BindingFlags.Static);
                game = p != null ? p.GetValue(null) : sdk.GetField("Game", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                ready = game != null;
                // the game may already be running when the SDK finishes starting
                if (ready && wantPlaying) { playing = false; Gameplay(true); }
            }
            catch (Exception e) { Debug.LogWarning("Lantern Cove: CrazyGames SDK: " + e.Message); }
        }

        static bool wantPlaying;

        /// true while the player is actually playing; false on any break.
        public static void Gameplay(bool on)
        {
            wantPlaying = on;
            if (!ready || on == playing) return;
            playing = on;
            Call(on ? "GameplayStart" : "GameplayStop");
        }

        /// A big moment (a new rod, a Legendary or Mystic catch). The SDK asks to use it sparingly.
        public static void HappyTime() { if (ready) Call("HappyTime"); }

        static void Call(string method)
        {
            try { game.GetType().GetMethod(method, Type.EmptyTypes)?.Invoke(game, null); }
            catch (Exception e) { Debug.LogWarning($"Lantern Cove: CrazyGames {method}: " + e.Message); }
        }
    }
}
