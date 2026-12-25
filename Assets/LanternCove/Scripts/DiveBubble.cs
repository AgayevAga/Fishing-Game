using UnityEngine;

namespace LanternCove
{
    /// The big bubble that goes down to Under and comes back up. Walk in and it takes you.
    public class DiveBubble : MonoBehaviour
    {
        public bool down;
        public Mesh ball; public Material film;
        Transform skin; float t; bool taken;
        public const float Size = 3f;

        void OnEnable() { taken = false; }

        void Update()
        {
            var pc = PlayerController.I; if (pc == null) return; t += Time.deltaTime;
            if (skin == null) { var g = new GameObject("Skin"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = ball; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = film; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; skin = g.transform; }
            float j = Mathf.Sin(t * 2.2f) * 0.03f; skin.localScale = new Vector3(1f + j, 1f - j, 1f + j) * Size; skin.localPosition = Vector3.up * (Size * 0.5f + 0.1f + Mathf.Sin(t * 1.1f) * 0.1f);
            var d = pc.transform.position - transform.position; float flat = new Vector2(d.x, d.z).magnitude;
            if (taken) { if (flat > 3f) taken = false; return; }
            if (flat > 1.1f || Mathf.Abs(d.y) > 2f || pc.Flying || pc.Carrier != null || Chapter.I == null || Cutscene.I == null || Cutscene.I.Blocking || BoatScene.On) return;
            if (FishingController.I != null && FishingController.I.State != FishState.Idle) return;
            taken = true; AudioHub.Play(AudioHub.Plop, 0.8f, 0.45f); Chapter.I.TakeBubble(down);
        }
    }

    /// Lights far down in the water off Bubble Isle. You only see them when it is dark.
    public class SeaLights : MonoBehaviour
    {
        public MeshRenderer[] lights = new MeshRenderer[0];
        MaterialPropertyBlock mpb; float shown = -1f;
        void Update()
        {
            var dc = DayCycle.I; if (dc == null) return;
            float on = Mathf.InverseLerp(0.45f, 0.95f, dc.NightGlow); bool any = on > 0.01f; if (!any && shown <= 0f) { if (shown < 0f) Set(0f); shown = 0f; return; }
            shown = on; Set(on);
        }
        void Set(float on)
        {
            mpb ??= new MaterialPropertyBlock();
            for (int i = 0; i < lights.Length; i++)
            {
                float k = on * (0.75f + 0.25f * Mathf.Sin(Time.time * (0.5f + i * 0.07f) + i * 1.9f)); lights[i].enabled = on > 0.01f; mpb.SetFloat("_Power", k); lights[i].SetPropertyBlock(mpb);
                var p = lights[i].transform.position; p.y = Waves.Height(p.x, p.z) + 0.05f; lights[i].transform.position = p;
            }
        }
    }

    /// One of the golden bubbles that come up at Bubble Isle with somebody's voice in them.
    public class WordBubble : MonoBehaviour
    {
        public Vector3 at; public float drift; public System.Action caught;
        float t; Light glow; Transform skin; bool gone;
        public static WordBubble Make(Vector3 at, float drift, System.Action caught)
        {
            var b = new GameObject("WordBubble").AddComponent<WordBubble>(); b.at = at; b.drift = drift; b.caught = caught; b.transform.position = at;
            b.skin = Gold("Skin", 0.55f); b.skin.SetParent(b.transform, false);
            b.glow = new GameObject("Glow").AddComponent<Light>(); b.glow.transform.SetParent(b.transform, false); b.glow.type = LightType.Point; b.glow.color = new Color(1f, 0.8f, 0.36f); b.glow.range = 6f; b.glow.intensity = 1.6f; return b;
        }
        static Material gold;
        /// A golden bubble of this radius.
        public static Transform Gold(string name, float radius)
        {
            var g = FloatBubble.Plain(name, radius); var r = g.GetComponent<MeshRenderer>(); if (r == null) return g;
            if (gold == null) { gold = new Material(r.sharedMaterial) { name = "GoldBubble" }; gold.SetColor("_Tint", new Color(1.5f, 1.02f, 0.28f)); gold.SetFloat("_Clear", 0.34f); gold.SetFloat("_Film", 0.6f); gold.SetColor("_Ink", new Color(0.55f, 0.3f, 0.08f)); }
            r.sharedMaterial = gold; return g;
        }
        void Update()
        {
            var pc = PlayerController.I; if (pc == null || gone) return; t += Time.deltaTime;
            transform.position = at + new Vector3(Mathf.Sin(t * 0.31f) * drift, Mathf.Sin(t * 0.9f) * 0.18f, Mathf.Cos(t * 0.23f) * drift * 0.6f); float j = Mathf.Sin(t * 4f) * 0.05f; if (skin != null) skin.localScale = new Vector3(1f + j, 1f - j, 1f + j) * 1.1f;
            if (Random.value < Time.deltaTime * 1.6f) FxLibrary.Sparkle(transform.position + Random.insideUnitSphere * 0.6f, 0.3f);
            if (Cutscene.I != null && Cutscene.I.Blocking || pc.Flying) return;
            if ((pc.transform.position + Vector3.up * 1f - transform.position).sqrMagnitude > 1.5f * 1.5f) return;
            gone = true; AudioHub.Play(AudioHub.Plop, 0.8f, 1.3f); AudioHub.Play(AudioHub.Chime, 0.35f, 1.4f); FxLibrary.Sparkle(transform.position, 1.6f); caught?.Invoke(); Destroy(gameObject);
        }
    }
}
