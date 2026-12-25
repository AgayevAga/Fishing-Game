using UnityEngine;

namespace LanternCove
{
    /// The E key does one thing at a time: what the prompt at the bottom of the screen says (HudView.cs has the
    /// same order). Where a chest, a person and the boat stand close together, only the first of them answers.
    public static class Hand
    {
        public enum Thing { None, Map, Note, Chest, Shop, Boat, Folk, Books, Egg, Bin, Zone }

        public static Thing Now
        {
            get
            {
                if (MapTable.Near != null) return Thing.Map;
                if (NoteProp.Focused != null) return Thing.Note;
                if (Chest.Near != null) return Thing.Chest;
                var shop = Merchant.Here ?? Merchant.I; bool aboard = Boat.I != null && Boat.I.Aboard;
                if (shop != null && shop.InRange) return Thing.Shop;
                if (Boat.I != null && Boat.I.Prompt != null) return Thing.Boat;
                if (MarketZone.Current != null && MarketZone.Current.kind == ZoneKind.Boat && !aboard) return Thing.Zone;
                if (Villager.Near != null && Villager.Prompt != null) return Thing.Folk;
                if (BookDoor.Near) return Thing.Books;
                if (EasterEgg.Near != null) return Thing.Egg;
                if (Bin.Near != null) return Thing.Bin;
                return MarketZone.Current != null && !aboard ? Thing.Zone : Thing.None;
            }
        }

        static int used = -1;

        /// E was pressed, and it was meant for this. Only one gets it in a frame.
        public static bool Use(Thing t)
        {
            if (!Act.Interact || used == Time.frameCount || Now != t) return false;
            used = Time.frameCount; return true;
        }
    }
}
