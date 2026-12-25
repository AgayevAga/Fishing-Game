using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// A small silly secret. Walk up and press E; the ones at sea go off as you sail past.
    /// Found ones are kept in Villager.Helped ("egg:...").
    public class EasterEgg : MonoBehaviour
    {
        public string id, look, text;
        public bool atSea;
        public float reach = 2.4f;

        static readonly List<EasterEgg> all = new List<EasterEgg>();
        public static EasterEgg Near { get; private set; }
        public string Prompt => look;
        bool Found => Villager.Helped.Contains("egg:" + id);
        float hop, rest; Vector3 size;

        void OnEnable() { all.Add(this); size = transform.localScale; }
        void OnDisable() { all.Remove(this); if (Near == this) Near = null; }

        void Update()
        {
            hop = Mathf.MoveTowards(hop, 0f, Time.deltaTime * 1.6f); rest -= Time.deltaTime;
            float s = Mathf.Sin(hop * Mathf.PI * 3f) * hop * 0.22f;
            transform.localScale = new Vector3(size.x * (1f - s), size.y * (1f + s), size.z * (1f - s));
            var pc = PlayerController.I; var loop = GameLoop.I; var fc = FishingController.I;
            bool aboard = Boat.I != null && Boat.I.Aboard;
            bool near = pc != null && loop != null && loop.State == RunState.Running && aboard == atSea && (pc.transform.position - transform.position).magnitude < reach;
            if (atSea)
            {
                if (near && rest <= 0f) { rest = 20f; Open(fc); }
                return;
            }
            near &= (fc == null || fc.State == FishState.Idle) && Villager.Near == null && Chest.Near == null && Bin.Near == null && MapTable.Near == null && MarketZone.Current == null
                && NoteProp.Focused == null && Merchant.Here == null && (Boat.I == null || Boat.I.Prompt == null);
            if (near) Near = this; else if (Near == this) Near = null;
            if (Near == this && Hand.Use(Hand.Thing.Egg)) Open(fc);
        }

        void Open(FishingController fc)
        {
            hop = 1f;
            bool first = Villager.Helped.Add("egg:" + id);
            int n = 0; foreach (var e in all) if (e.Found) n++;
            fc?.Notify(first ? $"{text}  Secret {n} of {all.Count}!" : text, true);
            AudioHub.Play(first ? AudioHub.Ding : AudioHub.Plop, 0.7f, 1.5f);
            if (!first) return;
            FxLibrary.Sparkle(transform.position + Vector3.up * 0.6f, 1.8f);
            GameLoop.I.AddBonus(10);
            SaveGame.Save();
        }
    }
}
