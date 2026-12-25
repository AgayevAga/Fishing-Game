using System;
using UnityEngine;

namespace LanternCove
{
    /// Coin text. Prices are small on purpose (Design/Balance.md, "Cozy economy"), so: plain numbers.
    public static class Num
    {
        public static string Short(double v) => Math.Floor(v).ToString("N0");
    }
}
