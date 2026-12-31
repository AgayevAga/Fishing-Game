using UnityEngine;

namespace LanternCove
{
    /// Hands the things isle9 built (VoltStage) to the finale and the kettle of the test menu. The only file that needs both parts.
    static class GuardLink
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Link() => VoltGuard.Real = () =>
        {
            var s = VoltStage.I; if (s == null) return null;
            return new VoltGuard.Set { Blue = s.Blue, Winch = s.Winch, Kettle = s.Kettle, WirePath = s.WirePath, Way = s.Way, Pole = s.Pole, Lamp = s.Lamp, Storm = s.Storm, Far = s.Far, Wave = s.Wave, Wire = s.Wire, Winched = s.Winched };
        };
    }
}
