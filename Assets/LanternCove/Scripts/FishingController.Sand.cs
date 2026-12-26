using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// What only the Dune Worm does: it swallows the ground you stand on. The sand turns into a funnel and carries
    /// you to the middle, and a moment later the jaws come up there. Run out of it, and it has bitten nothing and
    /// stands stuck with its mouth open: pull then, as hard as you can. Too slow and it spits you out and gets some
    /// strength back. It never costs you the fight.
    public partial class FishingController
    {
        Vector3 gulpAt, sandHome; float gulpT; int gulps, sinceGulp; bool gulpUp, gulpHit, gulpMiss; Funnel funnel;
        bool Sanding => worm is SandWorm;
        /// The sand is going down under you (and where, for tests).
        public Vector3? Gulping => Sanding && State == FishState.Reeling && Move == FishMove.Swallow && !gulpUp ? gulpAt : (Vector3?)null;
        const float GulpWide = 4.4f, GulpWait = 2.5f;

        void StartSand() { EndSand(); gulps = 0; sinceGulp = 0; sandHome = PlayerController.I.transform.position; }
        void EndSand() { if (funnel != null) funnel.Close(); funnel = null; gulpUp = gulpHit = gulpMiss = false; }

        /// Is it time for that again?
        bool GulpMove(ref FishMove m, ref float len)
        {
            if (++sinceGulp <= (BossStage == 0 ? 2 : 1) || (Random.value > 0.5f && sinceGulp <= 3)) return false;
            sinceGulp = 0; gulps++; m = FishMove.Swallow; len = 99f; gulpT = 0f; gulpUp = gulpHit = gulpMiss = false; gulpAt = OnGround(PlayerController.I.transform.position); funnel = Funnel.Open(gulpAt, GulpWide); return true;
        }
        static Vector3 OnGround(Vector3 p) { p.y = Island.Height(p.x, p.z); return p; }

        void SandFight(bool held, float dt)
        {
            var pc = PlayerController.I; if (pc == null) return; PostPrompt = null; var w = (SandWorm)worm;
            // the fight stays by the pit
            var off = pc.transform.position - sandHome; off.y = 0f; var ahead = castTo - sandHome; ahead.y = 0f; ahead.Normalize(); float into = Vector3.Dot(off, ahead) - 2.5f; var back = Vector3.zero; if (into > 0f) back -= ahead * into; if (off.magnitude > 9f) back -= off.normalized * (off.magnitude - 9f); if (back.sqrMagnitude > 1e-6f) pc.Slide(back);
            if (Move != FishMove.Swallow || Tired) { if (funnel != null) { funnel.Close(); funnel = null; } if (Tired && gulpUp) { w.Stay = 0f; gulpUp = false; } return; }

            gulpT += dt; if (!gulpUp && gulpT < 0.8f) { var f = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized; pc.EaseLook(gulpAt + f * 2.4f, 5f); }      // look down: that is where it is
            var d = pc.transform.position - gulpAt; d.y = 0f; float far = d.magnitude;
            if (!gulpUp && gulpT - dt <= 0f && gulps <= 2) Yell(gulps == 1 ? "The sand's going! RUN! Get OUT of there!" : "Under you again! RUN!", "");
            if (!gulpUp)
            {
                worm.Depth = 1f; float k = gulpT / GulpWait;
                // later on it comes after you for a moment
                if (BossStage > 0 && gulpT < 0.9f && far > 0.1f) { gulpAt = OnGround(gulpAt + d / far * Mathf.Min(far, 2.6f * dt)); if (funnel != null) funnel.Move(gulpAt); }
                if (far < GulpWide && far > 0.15f && pc.transform.position.y < gulpAt.y + 1.2f) { var side = Vector3.Cross(Vector3.up, d / far); pc.Slide((-d / far * Mathf.Min(far / dt, Mathf.Lerp(1.8f, 4.4f, k)) + side * 1.1f) * dt); }
                PlayerController.Shake(dt * (1f + 1.5f * k)); if (reelTick <= 0f) { reelTick = 0.22f; AudioHub.Play(AudioHub.Thud, 0.35f + 0.4f * k, 0.55f + 0.25f * k); }
                if (gulpT >= GulpWait) { gulpUp = true; gulpT = 0f; w.Rise(gulpAt, 3.2f); }
                return;
            }
            if (!gulpHit && !gulpMiss)
            {
                if (w.Head.y < gulpAt.y - 0.4f && gulpT < 1.1f) return;
                if (funnel != null) { funnel.Close(); funnel = null; }
                if (far < 2.7f)
                {
                    gulpHit = true; w.Stay = 0.35f; Stamina = Mathf.Min(1f, Stamina + 0.04f); PlayerController.Shake(1f); pc.Launch(8.5f); StartCoroutine(Wash(far > 0.2f ? d / far : -ahead)); FxLibrary.Splash(gulpAt, 3f);
                    AudioHub.Play(AudioHub.Thud, 1f, 0.45f); Word("Spat out!", Tug.Bad); if (gulps <= 2) Yell("It spat you out! It's got its breath back!", ""); gulpT = 0f;
                }
                else { gulpMiss = true; gulpT = 0f; Word("Missed you!", Tug.Good); AudioHub.Play(AudioHub.Ding, 0.45f, 1.2f); if (gulps <= 2) Yell("It's STUCK! Pull! PULL!", ""); }
                return;
            }
            if (gulpHit) { if (gulpT > 1.6f) { EndSand(); Rest(1.2f); } return; }
            // stuck, mouth open: this is when to pull
            pc.EaseLook(w.Head, 5f); PostPrompt = "Pull!"; if (held || AutoFight) { Stamina = Mathf.Max(0f, Stamina - 0.18f * dt); PlayerController.Shake(dt * 1.2f); }
            if (gulpT > 2.7f) { EndSand(); Rest(1.9f); }
        }
    }

    /// Sand running down a hole: turning bands, darker to the middle, inside a rim that is pushed up.
    public class Funnel : MonoBehaviour
    {
        const int Seg = 60, Ring = 12; Mesh mesh; Vector3[] v; Color[] c; float wide, open, age; bool closing;

        public static Funnel Open(Vector3 at, float wide)
        {
            var g = new GameObject("Funnel"); var f = g.AddComponent<Funnel>(); f.wide = wide; f.mesh = new Mesh { name = "Funnel" }; f.mesh.MarkDynamic(); f.v = new Vector3[(Seg + 1) * (Ring + 1)]; f.c = new Color[f.v.Length]; var t = new List<int>();
            for (int i = 0; i < Seg; i++) for (int j = 0; j < Ring; j++) { int a = i * (Ring + 1) + j, b = a + Ring + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            f.Shape(at); f.mesh.vertices = f.v; f.mesh.triangles = t.ToArray(); f.Paint(); f.mesh.RecalculateNormals(); if (f.mesh.normals[Ring / 2].y < 0f) { t.Reverse(); f.mesh.triangles = t.ToArray(); f.mesh.RecalculateNormals(); } f.mesh.RecalculateBounds();
            g.AddComponent<MeshFilter>().sharedMesh = f.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = FishModels.I.whaleSkin; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; AudioHub.Play(AudioHub.Whoosh, 0.7f, 0.35f); return f;
        }
        public void Close() { closing = true; }
        public void Move(Vector3 at) { transform.position = at; }
        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        void Shape(Vector3 at)
        {
            transform.position = at; float size = Mathf.Max(0.02f, wide * open);
            for (int i = 0; i <= Seg; i++) for (int j = 0; j <= Ring; j++)
            {
                float u = j / (float)Ring, a = i * Mathf.PI * 2f / Seg, r = u * size * (1f + 0.04f * Mathf.Sin(a * 5f)); float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, rim = Mathf.Exp(-Mathf.Pow((u - 0.86f) / 0.09f, 2f)) * 0.3f * open;
                v[i * (Ring + 1) + j] = new Vector3(x, Island.Height(at.x + x, at.z + z) - at.y + (j == Ring ? -0.05f : 0.07f) + rim, z);
            }
        }
        void Paint()
        {
            Color light = new Color(0.98f, 0.84f, 0.52f, 0f), band = new Color(0.86f, 0.65f, 0.36f, 0f), dark = new Color(0.36f, 0.22f, 0.16f, 0f);
            for (int i = 0; i <= Seg; i++) for (int j = 0; j <= Ring; j++) { float u = j / (float)Ring, a = i * Mathf.PI * 2f / Seg; float s = Mathf.Clamp01(0.5f + 2.5f * Mathf.Sin(a * 4f + Mathf.Log(0.12f + u) * 5f + age * 7f)); c[i * (Ring + 1) + j] = u > 0.8f ? light : Color.Lerp(dark, Color.Lerp(band, light, s), Mathf.SmoothStep(0f, 1f, (u - 0.1f) / 0.5f)); }
            mesh.colors = c;
        }
        void Update()
        {
            float dt = Time.deltaTime; age += dt; open = Mathf.MoveTowards(open, closing ? 0f : 1f, dt * (closing ? 2.4f : 1.7f)); if (closing && open <= 0f) { Destroy(gameObject); return; }
            Shape(transform.position); mesh.vertices = v; Paint(); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            if (!closing && Random.value < dt * 9f) { float a = Random.value * 6.28f; FxLibrary.Splash(transform.position + new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)) * (wide * 0.8f * open), 0.5f); }
        }
    }
}
