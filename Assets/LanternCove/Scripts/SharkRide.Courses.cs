using System;
using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// The ways through the open sea round Fathom, what stands in them, and what happens where. Everything is built when a ride begins and gone when it ends.
    public partial class SharkRide
    {
        // ------------------------------------------------------------------ numbers to tune: the courses
        const float TourR = 168f, TourSpeed = 19f, HoopR = 4.3f;                        // lesson 1: metres from the middle of the city, m/s, how wide a hoop is
        const float RingR = 212f, RingSpeed = 30f;                                      // lesson 2
        const float HimSpeed = 32f, WreckSpeed = 33f, ChargeSpeed = 36f, UpSpeed = 25f; // the Landlord, part by part
        const float WildLen = 720f, WreckLen = 1000f;                                    // metres of bucking, metres of wrecks
        const float GlassPull = 40f, ScrapePull = 11f, GlassAt = 3.4f;                 // how hard he goes for the glass and for the wrecks; touching the glass (metres from it)
        const float Surface = 398f, ZeroAt = 0.86f, HelixR = 60f;                       // where the ride ends; the part of the climb where the air is gone; how wide the climb winds

        const float DS = 1.5f; Vector3[] rail; Quaternion[] railQ; float length, wildEnd, wreckEnd, turnS, climbS, zeroS; readonly List<float> charges = new List<float>(); Vector3 city, helix; float film;
        enum Kind { Hoop, Bell, Post, Bar, Rock, Arch, Wall }
        class Thing { public Kind kind; public float s, r; public Vector2 at; public bool done, falls, cried; public Transform t; public float pop, y0; public Quaternion q; }
        readonly List<Thing> things = new List<Thing>(); class Cue { public float s; public Action act; public bool done; } readonly List<Cue> cues = new List<Cue>(); readonly List<(Transform t, float a, float b)> chunks = new List<(Transform, float, float)>(); System.Random dice = new System.Random(7);
        float Dice(float a, float b) => a + (float)dice.NextDouble() * (b - a);

        // ------------------------------------------------------------------ the way

        Vector3 Round(float a, float r, float y) { var p = new Vector3(city.x + Mathf.Cos(a) * r, y, city.z + Mathf.Sin(a) * r); p.y = Mathf.Max(y, OpenSea.Floor(p.x, p.z) + 11f); return p; }

        void Rail()
        {
            var c = Isles.Named("city"); city = c.Centre3; film = c.Film; float a0 = Mathf.Atan2(c.outward.y, c.outward.x) + 0.3f; var w = new List<Vector3>(); var mark = new List<int>();
            if (course == "lesson1") for (int i = 0; i <= 23; i++) w.Add(Round(a0 + i * 0.25f, TourR + 5f * Mathf.Sin(i * 1.3f), 37f + 8f * Mathf.Sin(i * 0.8f)));
            else if (course == "lesson2") for (int i = 0; i <= 33; i++) { float up = Mathf.Max(0f, Mathf.Sin((i - 5f) * 0.52f)); w.Add(Round(a0 + i * 0.215f, RingR + 14f * Mathf.Sin(i * 0.9f), 40f + 40f * up * up)); }
            else
            {
                float a = a0, far = 330f; int n = Mathf.CeilToInt((WildLen + WreckLen) / 60f); for (int i = 0; i <= n; i++) { w.Add(Round(a, far + 16f * Mathf.Sin(i * 0.7f), i * 60f < WildLen ? 66f + 19f * Mathf.Sin(i * 1.25f) : 46f + 5f * Mathf.Sin(i * 1.7f))); a += 60f / far; }
                // three times at the glass, each time a little lower
                a += 0.16f; w.Add(Round(a, 262f, 40f)); a += 0.27f; w.Add(Round(a, 200f, 36f)); for (int k = 0; k < 3; k++) { a += 0.3f; w.Add(Round(a, 163f, 34f - k * 3f)); a += 0.16f; mark.Add(w.Count); w.Add(Round(a, film + 8.5f, 32f - k * 3f)); a += 0.16f; w.Add(Round(a, 163f, 33f - k * 3f)); a += 0.3f; w.Add(Round(a, 196f, 36f)); }
                // out again to where he can be turned, and then the long way up, winding round nothing
                a += 0.3f; w.Add(Round(a, 226f, 40f)); a += 0.2f; mark.Add(w.Count); w.Add(Round(a, 236f, 42f)); a += 0.2f; w.Add(Round(a, 236f, 42f)); a += 0.2f; w.Add(Round(a, 236f, 42f)); var u = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var t = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)); var q0 = w[w.Count - 1]; helix = q0 + u * HelixR; mark.Add(w.Count - 1);
                const int H = 23; for (int i = 1; i <= H; i++) { float f = i * 0.52f; w.Add(helix + HelixR * (-u * Mathf.Cos(f) + t * Mathf.Sin(f)) + Vector3.up * ((Surface + 1f - q0.y) * Mathf.Pow(i / (float)H, 1.12f))); }
            }
            // one smooth line through all of that, with points an equal way apart
            var fine = new List<Vector3>(); var at = new List<int>(); int m = w.Count; for (int i = 0; i < m - 1; i++) { at.Add(fine.Count); var a = w[Mathf.Max(0, i - 1)]; var b = w[i]; var d = w[i + 1]; var e = w[Mathf.Min(m - 1, i + 2)]; for (int k = 0; k < 40; k++) { float x = k / 40f; fine.Add(0.5f * (2f * b + (d - a) * x + (2f * a - 5f * b + 4f * d - e) * (x * x) + (3f * b - a - 3f * d + e) * (x * x * x))); } } at.Add(fine.Count); fine.Add(w[m - 1]);
            var way = new float[fine.Count]; for (int i = 1; i < fine.Count; i++) way[i] = way[i - 1] + Vector3.Distance(fine[i - 1], fine[i]); length = way[fine.Count - 1]; int N = Mathf.CeilToInt(length / DS) + 1; rail = new Vector3[N]; railQ = new Quaternion[N]; int j = 0; for (int i = 0; i < N; i++) { float x = Mathf.Min(i * DS, length); while (j < fine.Count - 2 && way[j + 1] < x) j++; rail[i] = Vector3.Lerp(fine[j], fine[j + 1], Mathf.InverseLerp(way[j], way[j + 1], x)); }
            for (int i = 0; i < N; i++) { var d = rail[Mathf.Min(N - 1, i + 3)] - rail[Mathf.Max(0, i - 3)]; railQ[i] = Quaternion.LookRotation(d); }
            if (him) { wildEnd = WildLen; wreckEnd = WildLen + WreckLen; for (int k = 0; k < 3; k++) charges.Add(way[at[mark[k]]]); turnS = way[at[mark[3]]]; climbS = way[at[mark[4]]]; zeroS = Mathf.Lerp(climbS, length, ZeroAt); lastBellS = Mathf.Lerp(climbS, length, 0.44f); }
            else { turnS = course == "lesson2" ? length - 85f : -1f; lastBellS = zeroS = 1e9f; }
        }

        void Frame(float at, out Vector3 p, out Quaternion q) { float x = Mathf.Clamp(at / DS, 0f, rail.Length - 1.001f); int i = (int)x; p = Vector3.Lerp(rail[i], rail[i + 1], x - i); q = Quaternion.Slerp(railQ[i], railQ[i + 1], x - i); }
        Vector3 Spot(float at, float x, float y) { Frame(at, out var p, out var q); return p + q * new Vector3(x, y, 0f); }
        float SpeedAt(float x) => !him ? course == "lesson1" ? TourSpeed : RingSpeed : x < wildEnd ? HimSpeed : x < wreckEnd ? WreckSpeed : x < turnS ? ChargeSpeed : UpSpeed;
        Vector2 Room(float x) => !him ? new Vector2(10f, 6.5f) : x < wreckEnd ? new Vector2(10f, 6.5f) : x < turnS ? new Vector2(8.5f, 5f) : new Vector2(7f, 5f);

        /// What he wants, against what you want: the glass, or the next thing hard enough to scrape you off on.
        Vector2 Pull(float dt)
        {
            if (!him) return Vector2.zero; var p = Vector2.zero;
            foreach (var c in charges) if (s > c - 72f && s < c + 8f) { p.x -= GlassPull; shake = Mathf.Max(shake, 0.34f); }                    // the city is always on the left
            if (s > wildEnd && s < wreckEnd) foreach (var g in things) if (g.kind == Kind.Post && g.s > s + 4f && g.s < s + 60f) { p.x += Mathf.Sign(g.at.x - off.x) * ScrapePull; break; }
            // the glass itself
            var flat = new Vector2(middle.x - city.x, middle.z - city.z); float gap = flat.magnitude - film; if (s > wreckEnd && s < turnS && gap < GlassAt && hurtT <= 0f)
            {
                var at = city + new Vector3(flat.x, 0f, flat.y).normalized * film; at.y = middle.y; Hurt(1.15f); offV.x = 9f; Cutscene.Sfx("sfx_crack", 1f, 1f, AudioHub.Thunder); FxLibrary.Sparkle(at, 3f); Knock?.Invoke(at, 0.6f);
            }
            return p;
        }

        // ------------------------------------------------------------------ passing things

        void Cross(float was, float dt)
        {
            foreach (var g in things)
            {
                if (g.t != null) { bool see = g.s > s - 14f && g.s < s + 330f && !(g.kind == Kind.Wall && g.done); if (g.falls) Topple(g); if (g.t.gameObject.activeSelf != see) g.t.gameObject.SetActive(see); if (g.pop > 0f) { g.pop = Mathf.Max(0f, g.pop - dt * 1.4f); g.t.localScale = Vector3.one * (1f + Mathf.Sin(g.pop * Mathf.PI) * 0.35f); } }
                float ahead = g.s - s; if (g.kind == Kind.Bell) { float clear = eyeP.y + 0.2f; if (g.y0 == 0f) g.y0 = g.t.position.y; var bp = g.t.position; bp.y = Mathf.Lerp(g.y0, Mathf.Max(g.y0, clear), Mathf.InverseLerp(30f, 8f, Mathf.Abs(ahead))); g.t.position = bp; }      // it swings up a little: the brass never hits your face
                if (g.done) continue;
                if (g.kind == Kind.Bell && ahead > 0f && ahead < 60f && (g.at - off).magnitude < BellPull + (him ? 7f : 0f) + tries * 2f) offV += (g.at - off) * (dt * (him ? 4.5f : 2.2f));
                if (g.s > s || g.s <= was - 3f) continue; g.done = true; if (g.s <= was) continue; float d;
                switch (g.kind)
                {
                    case Kind.Hoop:
                        if ((g.at - off).magnitude < g.r + 0.6f) { g.pop = 1f; boost = Mathf.Min(9f, boost + 3.5f); Air = Mathf.Min(1f, Air + 0.03f); AudioHub.Play(AudioHub.Chime, 0.55f, 1f + 0.06f * (row++ % 8)); FxLibrary.Sparkle(g.t.position, 2f); } else row = 0; break;
                    case Kind.Bell:
                        if ((g.at - off).magnitude < BellCatch + (him ? 2.4f : 1f) + tries) { g.pop = 1f; cpS = g.s; tries = 0; if (him && g.s >= lastBellS - 1f) finale = true; Air = 1f; Cutscene.Sfx("sfx_gulpair", 0.9f, 1f, AudioHub.Plop); Cutscene.Sfx("sfx_bell", 0.6f, 1f, AudioHub.Ding); } else if (him) { cpS = g.s; if (g.s >= lastBellS - 1f) { finale = true; Air = Mathf.Max(Air, 0.7f); } } break;      // missed: at least you never go back further than this
                    case Kind.Post: d = Mathf.Abs(g.at.x - off.x) - g.r - 1.35f; Touch(d, Mathf.Sign(off.x - g.at.x), 0f); break;
                    case Kind.Wall: Smash(g); break;
                    case Kind.Bar: d = Mathf.Abs(g.at.y - off.y - 0.9f) - g.r - 1.9f; Touch(d, 0f, Mathf.Sign(off.y + 0.9f - g.at.y)); break;
                    case Kind.Rock: { var v = off + Vector2.up * 0.8f - g.at; Touch(v.magnitude - g.r - 1.6f, Mathf.Sign(v.x), 0f); break; }
                    case Kind.Arch: { var v = new Vector2(off.x, Mathf.Max(0f, off.y + 1.5f)); Touch(g.r - 1.6f - v.magnitude, -Mathf.Sign(off.x), v.y > Mathf.Abs(v.x) ? -1f : 0f); break; }
                }
            }
            for (int i = 0; i < chunks.Count; i++) { var k = chunks[i]; bool see = k.b > s - 40f && k.a < s + 380f; if (k.t.gameObject.activeSelf != see) k.t.gameObject.SetActive(see); }
        }
        int row;
        void Touch(float d, float x, float y)
        {
            if (d < 0f) { Hurt(1f); offV = new Vector2(x * 8f, y * 6f); } else if (d < NearBy) { boost = Mathf.Min(9f, boost + NearBoost); shake = Mathf.Max(shake, 0.4f); AudioHub.Play(AudioHub.Whoosh, 0.75f, 1.25f); }
        }

        void Cues(float was)
        {
            foreach (var c in cues) if (!c.done && c.s <= s) { c.done = true; c.act(); }
            if (turnS > 0f && !turned && s >= turnS) { turned = true; cpS = Mathf.Max(cpS, turnS - 30f); StartTurn(); }
        }
        void At(float x, Action a) => cues.Add(new Cue { s = x, act = a });
        void Reset(float from) { foreach (var g in things) g.done = g.s <= from; foreach (var c in cues) c.done = c.s < from; row = 0; }
        void Say(float x, string text) => At(x, () => fc?.Call("Dorsa", text));

        // ------------------------------------------------------------------ building it

        static readonly Color Brass = new Color(1f, 0.6f, 0.1f), BrassLow = new Color(0.76f, 0.34f, 0.08f), Coral = new Color(1f, 0.3f, 0.22f), Cream = new Color(1f, 0.95f, 0.84f), Teal = new Color(0.3f, 0.78f, 0.76f), WoodA = new Color(0.36f, 0.25f, 0.24f), WoodB = new Color(0.53f, 0.38f, 0.31f), Iron = new Color(0.33f, 0.36f, 0.44f), Rust = new Color(0.66f, 0.36f, 0.24f), RockA = new Color(0.27f, 0.32f, 0.47f), RockB = new Color(0.57f, 0.64f, 0.77f), KelpA = new Color(0.1f, 0.32f, 0.27f), KelpB = new Color(0.45f, 0.68f, 0.3f);
        SeaKit kit = new SeaKit(); float chunkFrom;
        void Flush(float upTo) { if (kit.Count > 0) { var g = kit.Make("Scenery", transform); chunks.Add((g.transform, chunkFrom, upTo)); } chunkFrom = upTo; }

        void Things()
        {
            if (course == "lesson1")
            {
                for (int i = 0; ; i++) { float x = 90f + i * 64f; if (x > length - 70f) break; if (i % 2 == 1) Bell(x + 32f, new Vector2(Dice(-3f, 3f), Dice(-1f, 2.5f))); Hoop(x, new Vector2((i % 2 == 0 ? -1f : 1f) * Mathf.Min(6f, 2f + i * 0.5f), Dice(-2f, 2.5f)), i); }
                for (float x = 40f; x < length - 30f; x += 19f) { Kelp(x, Dice(13f, 24f) * (dice.Next(2) * 2 - 1), 22f); if (dice.Next(4) == 0) Rock(x + 8f, new Vector2((dice.Next(2) * 2 - 1) * Dice(13f, 18f), -6f), Dice(3f, 5f)); if ((int)(x / 19f) % 5 == 4) Flush(x); }
                foreach (var f in new[] { 0.52f, 0.68f, 0.84f }) Rock(length * f, new Vector2(Dice(-4f, 4f), -2f), 2.6f);
                Say(8f, "Hold the strap. Don't steer. Lean."); At(30f, () => Hint("A  D", "Lean", 4f)); At(66f, () => Hint("LMB", "Pull up", 4f)); Say(118f, "There, a bell. Breathe."); Say(length * 0.5f, "You ride like a sack of rice. I've seen worse sacks."); Say(length - 60f, "Not bad. For something with fur.");
            }
            else if (course == "lesson2")
            {
                for (int i = 0; ; i++) { float x = 110f + i * 88f; if (x > length - 160f) break; Hoop(x, new Vector2(Dice(-6f, 6f), Dice(-3f, 3.5f)), i); if (i % 3 == 1) Bell(x + 44f, new Vector2(Dice(-4f, 4f), Dice(-1f, 3f))); else if (i > 2) { if (i % 3 == 0) Rock(x + 44f, new Vector2(Dice(-5f, 5f), Dice(-3f, 1f)), Dice(2.4f, 3.4f)); else Arch(x + 44f, 8.5f, false); } }
                for (float x = 40f; x < length - 30f; x += 17f) { Kelp(x, Dice(14f, 26f) * (dice.Next(2) * 2 - 1), 30f); if ((int)(x / 17f) % 4 == 1) Spire(x, (dice.Next(2) * 2 - 1) * Dice(21f, 34f), Dice(4f, 7f)); if ((int)(x / 17f) % 8 == 7) Flush(x); }
                rivals = new[] { Biscuit.Create(Spot(9f, -7f, 1f), 0f), Biscuit.Create(Spot(4f, 7f, 0f), 0f) }; rivals[0].Paint(new Color(0.72f, 0.88f, 1.15f)); rivals[1].Paint(new Color(1.1f, 0.78f, 0.95f)); rivalS[0] = 9f; rivalS[1] = 4f;
                Say(12f, "The Great Ring. Those two don't wait."); bool said = false; for (float x = 60f; x < length - 90f; x += 6f) { Frame(x, out _, out var q); if (!said && (q * Vector3.forward).y > 0.12f) { said = true; At(x - 10f, () => { Hint("LMB", "Pull up", 5f); fc?.Call("Dorsa", "Pull! Then he has to climb."); }); } }
                Say(turnS - 6f, "Now lean, and keep pulling. Over he goes.");
            }
            else Him();
            Flush(length); foreach (var g in things) if (g.t != null) g.t.gameObject.SetActive(false); things.Sort((a, b) => a.s.CompareTo(b.s));
        }

        void Him()
        {
            // bucking, in open water
            float side = 1f; Bell(wildEnd * 0.86f, new Vector2(0f, 1f)); for (float x = 46f; x < wildEnd - 40f; x += 84f) { float d = side; At(x, () => Throw(d)); side = dice.Next(3) == 0 ? side : -side; } for (float x = 150f; x < wreckEnd - 40f; x += 300f) Bell(x, new Vector2(Dice(-3f, 3f), Dice(0f, 2.5f)));
            Bell(wreckEnd - 14f, new Vector2(0f, 1f)); Bell(charges[0] - 96f, new Vector2(1f, 1f));       // never more than about 15 seconds without one
            for (float x = 20f; x < wildEnd - 10f; x += 27f) { int m = (int)(x / 27f); Spire(x, (m % 2 == 0 ? -1f : 1f) * Dice(19f, 27f), Dice(4f, 8f)); if (m % 5 == 3) Gate(x + 12f); if (m % 4 == 3) Flush(x + 14f); } Flush(wildEnd);
            // the graveyard: masts to lean round, yards to go over or under, and the ribs of a ship to go through
            At(wildEnd, () => cpS = Mathf.Max(cpS, wildEnd)); int n = 0; for (float x = wildEnd + 45f; x < wreckEnd - 20f; x += 50f, n++) { if (n % 6 == 5) { Wall(x); Hulk(x + 26f, (n % 2 == 0 ? -1f : 1f) * 24f); Flush(x + 28f); continue; } switch (n % 7) { case 5: case 6: Mast(x, n % 2 == 0 ? 3.6f : -3f, n % 2 == 0 ? 1f : -1f); break; case 0: Post(x, Dice(-4f, 4f), 0.75f); break; case 1: Post(x, -5.5f, 0.9f); Post(x + 1f, 5f, 0.7f); break; case 2: Bar(x, n % 2 == 0 ? 4.4f : -3.5f, 0.6f); break; case 3: for (int k = 0; k < 5; k++) Arch(x - 8f + k * 5f, 8.2f, true); break; default: Rock(x, new Vector2(Dice(-3.5f, 3.5f), -2f), 3.1f); Post(x + 2f, dice.Next(2) == 0 ? -8f : 8f, 0.8f); break; } Hulk(x + 14f, (n % 2 == 0 ? -1f : 1f) * Dice(20f, 27f)); if (n % 3 == 2) Flush(x + 20f); }
            Flush(wreckEnd);
            // the glass
            for (int k = 0; k < charges.Count; k++) { float c = charges[k]; bool first = k == 0; At(c - 110f, () => cpS = Mathf.Max(cpS, c - 110f)); At(c - 88f, () => { surge = 10f; shake = 0.7f; shark.Burst(); Cutscene.Sfx("sfx_shark", 0.9f, 0.95f, AudioHub.Thunder); Hint("D", "Away from the glass", first ? 4f : 2.4f); }); Bell(c + 48f, new Vector2(1f, 1f)); }
            // up
            At(climbS, () => { cpS = Mathf.Max(cpS, climbS); if (shark != null) shark.Lamp.SetActive(false); }); float H = length - climbS; foreach (var f in new[] { 0.13f, 0.28f }) Bell(climbS + H * f, new Vector2(Dice(-2f, 2f), 1f)); Bell(lastBellS, new Vector2(0f, 1f));
            for (float x = climbS - 90f; x < climbS + H * 0.34f; x += 9f) { Kelp(x, Dice(8.5f, 19f) * (dice.Next(2) * 2 - 1), Dice(26f, 60f)); if ((int)((x - climbS) / 9f) % 6 == 5) Flush(x); } Flush(climbS + H * 0.34f);
            At(climbS + H * 0.2f, () => Throw(1f)); At(climbS + H * 0.36f, () => Throw(-1f)); At(climbS + H * 0.55f, () => Cutscene.Sfx("sfx_whale", 0.55f, 0.85f)); At(climbS + H * 0.6f, () => cpS = Mathf.Max(cpS, climbS + H * 0.6f)); At(climbS + H * 0.68f, () => Cutscene.Sfx("sfx_whale", 0.4f, 0.75f)); At(Mathf.Lerp(zeroS, length, 0.45f), () => fc?.Call("Dorsa", "Light! Go, go!")); At(climbS + H * 0.8f, () => cpS = Mathf.Max(cpS, climbS + H * 0.8f));
        }

        void Hoop(float x, Vector2 at, int i)
        {
            Frame(x, out var p, out var q); var k = new SeaKit(); k.Ring(Vector3.zero, Quaternion.identity, HoopR, 0.24f, i % 2 == 0 ? Coral : Teal, Cream); for (int j = 0; j < 4; j++) { float a = (j * 90f + 45f) * Mathf.Deg2Rad; k.Ball(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * HoopR, Vector3.one * 0.46f, Brass, Cream, Quaternion.identity, 1f, 0f, 10, 6); }
            var g = k.Make("Hoop", transform, true); g.transform.SetPositionAndRotation(p + q * new Vector3(at.x, at.y, 0f), q); things.Add(new Thing { kind = Kind.Hoop, s = x, at = at, r = HoopR, t = g.transform });
        }

        /// A brass cap with a big bubble of air under it.
        void Bell(float x, Vector2 at)
        {
            Frame(x, out var p, out var q); var k = new SeaKit(); k.Tube(new[] { new Vector3(0f, 1.5f, 0f), new Vector3(0f, 1.8f, 0f), new Vector3(0f, 2.3f, 0f), new Vector3(0f, 3f, 0f), new Vector3(0f, 3.7f, 0f), new Vector3(0f, 4.2f, 0f), new Vector3(0f, 4.5f, 0f) }, u => u < 0.1f ? 2.15f : u < 0.25f ? 1.9f : u < 0.4f ? 1.6f : u < 0.6f ? 1.42f : u < 0.75f ? 1.25f : u < 0.9f ? 0.85f : 0.35f, BrassLow, Brass, 18); k.Ring(new Vector3(0f, 1.5f, 0f), Quaternion.Euler(90f, 0f, 0f), 2.1f, 0.22f, Brass, BrassLow, 1, 28); k.Ring(new Vector3(0f, 2.75f, 0f), Quaternion.Euler(90f, 0f, 0f), 1.5f, 0.11f, Teal, Teal, 1, 24, 6); k.Ring(new Vector3(0f, 5f, 0f), Quaternion.identity, 0.42f, 0.13f, Brass, Brass, 1, 18); k.Rod(new Vector3(0f, 5.4f, 0f), new Vector3(0f, 34f, 0f), 0.07f, 0.07f, Cream, Teal, 5);
            var g = k.Make("AirBell", transform, true); g.transform.position = p + q * new Vector3(at.x, at.y, 0f) + Vector3.up * 3.2f;      // your head goes through the bubble, not through the brass
            g.transform.rotation = Quaternion.Euler(0f, q.eulerAngles.y, 0f); var b = FloatBubble.Plain("Air", 2.1f); b.SetParent(g.transform, false); b.localPosition = new Vector3(0f, -0.4f, 0f); things.Add(new Thing { kind = Kind.Bell, s = x, at = at, r = BellCatch, t = g.transform });
        }

        /// A mast, still standing: from the floor to far over your head, with a crow's nest and torn ropes.
        void Post(float x, float ox, float r)
        {
            var p = Spot(x, ox, 0f); float g = Mathf.Max(p.y - 46f, OpenSea.Floor(p.x, p.z) - 1f); var top = p + new Vector3(Dice(-0.6f, 0.6f), 13f + Dice(0f, 5f), Dice(-0.6f, 0.6f)); var foot = new Vector3(p.x, g, p.z); kit.Tube(new[] { foot, Vector3.Lerp(foot, p, 0.6f), p, Vector3.Lerp(p, top, 0.5f), top }, u => r * Mathf.Lerp(1.35f, 0.62f, u), WoodA, WoodB, 9);
            for (int i = 0; i < 3; i++) kit.Ring(Vector3.Lerp(p, top, -0.35f + i * 0.45f), Quaternion.Euler(90f, 0f, 0f), r * 1.12f, 0.13f, Iron, Rust, 1, 14, 6); kit.Ball(Vector3.Lerp(p, top, 0.8f), new Vector3(r * 2.1f, 0.5f, r * 2.1f), WoodA, WoodB, Quaternion.identity, 0.5f); things.Add(new Thing { kind = Kind.Post, s = x, at = new Vector2(ox, 0f), r = r });
        }
        /// A yard hanging across the way, with a rag of sail.
        void Bar(float x, float oy, float r)
        {
            Frame(x, out var p, out var q); Vector3 On(float a, float b) => p + q * new Vector3(a, oy + b, 0f); kit.Tube(new[] { On(-15f, -0.8f), On(-6f, 0f), On(5f, 0.1f), On(15f, 0.7f) }, u => r * (0.7f + 0.3f * Mathf.Sin(u * Mathf.PI)), WoodB, WoodA, 9); for (int i = -2; i <= 2; i++) kit.Ring(On(i * 4.6f, 0f), q * Quaternion.Euler(0f, 90f, 0f), r * 1.05f, 0.11f, Cream, Cream, 1, 12, 6);
            foreach (var e in new[] { -15f, 15f }) { var h = On(e, 0f); kit.Rod(new Vector3(h.x, Mathf.Max(h.y - 40f, OpenSea.Floor(h.x, h.z) - 1f), h.z), h + Vector3.up * 9f, 0.9f, 0.6f, WoodA, WoodB, 9); } things.Add(new Thing { kind = Kind.Bar, s = x, at = new Vector2(0f, oy), r = r });
        }
        /// A tower of rock beside the way, never in it: things that rush past are what makes you fast.
        void Spire(float x, float ox, float r)
        {
            var p = Spot(x, ox, 0f); float g = OpenSea.Floor(p.x, p.z) - 3f, h = Mathf.Max(20f, p.y - g + Dice(-4f, 26f)), e = Dice(0f, 6f); var path = new Vector3[7]; for (int i = 0; i < 7; i++) { float u = i / 6f; path[i] = new Vector3(p.x + Mathf.Sin(e + u * 3f) * r * 0.25f, g + h * u, p.z + Mathf.Cos(e + u * 3f) * r * 0.25f); }
            kit.Tube(path, u => r * (1.25f - 0.7f * u) * (1f + 0.12f * Mathf.Sin(u * 15f + e)), RockA, RockB, 11); for (int i = 0; i < 4; i++) kit.Ball(path[2 + i] + Quaternion.Euler(0f, Dice(0f, 360f), 0f) * Vector3.forward * r * 0.8f, Vector3.one * Dice(0.6f, 1.5f), i % 2 == 0 ? Coral : Teal, Cream, Quaternion.identity, 1f, 0.1f, 9, 7);
        }
        /// A natural gate high over the way. You always fit through.
        void Gate(float x)
        {
            Frame(x, out var p, out var q); q = Quaternion.Euler(0f, q.eulerAngles.y, 0f); var path = new Vector3[11]; float g = OpenSea.Floor(p.x, p.z) - 4f; for (int i = 0; i < 11; i++) { float a = i / 10f * Mathf.PI; path[i] = p + q * new Vector3(-Mathf.Cos(a) * 24f, 0f, Mathf.Sin(a * 3f) * 2f); path[i].y = Mathf.Lerp(g, p.y + 20f, Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.55f)); } kit.Tube(path, u => 5.4f - 1.8f * Mathf.Sin(u * Mathf.PI), RockA, RockB, 12);
        }
        /// A mast that comes down across the way while you race towards it.
        void Mast(float x, float oy, float from)
        {
            Frame(x, out var p, out var q); var k = new SeaKit(); k.Rod(Vector3.left * 3f, Vector3.right * 34f, 0.95f, 0.55f, WoodA, WoodB, 10); for (int i = 0; i < 4; i++) k.Ring(Vector3.right * (4f + i * 7f), Quaternion.Euler(0f, 90f, 0f), 0.95f, 0.13f, Iron, Rust, 1, 14, 6); k.Rod(new Vector3(24f, 0f, -6f), new Vector3(24f, 0f, 6f), 0.4f, 0.4f, WoodB, WoodA);
            var turn = q * Quaternion.Euler(0f, from < 0f ? 180f : 0f, 0f); var g = k.Make("Mast", transform); g.transform.SetPositionAndRotation(p + q * new Vector3(-from * 17f, oy, 0f), turn); things.Add(new Thing { kind = Kind.Bar, s = x, at = new Vector2(0f, oy), r = 0.75f, t = g.transform, falls = true, q = turn });
        }
        void Topple(Thing g)
        {
            float f = Mathf.InverseLerp(185f, 62f, g.s - s); g.t.rotation = g.q * Quaternion.Euler(0f, 0f, 84f * (1f - f * f)); if (f <= 0f) g.cried = false; else if (!g.cried) { g.cried = true; Cutscene.Sfx("sfx_crack", 0.8f, 0.7f, AudioHub.Thunder); }
        }
        /// The side of a sunken ship, right across the way. He does not go round it.
        void Wall(float x)
        {
            Frame(x, out var p, out var q); var k = new SeaKit(); for (int i = 0; i < 11; i++) { float y = -13f + i * 2.5f, w = 21f - 0.09f * (y + 1f) * (y + 1f); k.Ball(new Vector3(0f, y, 0f), new Vector3(w, 1.32f, 0.7f), WoodA, i % 2 == 0 ? WoodB : Rust, Quaternion.Euler(0f, 0f, (i % 3 - 1) * 1.2f), 0.45f, 0f, 16, 8); }
            for (int i = -3; i <= 3; i++) { k.Rod(new Vector3(i * 5.2f, -13f, -0.7f), new Vector3(i * 5.2f, 11f, -0.7f), 0.5f, 0.42f, WoodA, WoodA, 7); if (i % 2 == 0) k.Ring(new Vector3(i * 5.2f + 2.6f, 3f, -0.75f), Quaternion.identity, 1.25f, 0.26f, Brass, BrassLow, 1, 20); } var g = k.Make("ShipSide", transform); g.transform.SetPositionAndRotation(p, q); things.Add(new Thing { kind = Kind.Wall, s = x, r = 20f, t = g.transform }); At(x - 75f, () => { surge = 14f; shark?.Burst(); Cutscene.Sfx("sfx_shark", 1f, 0.85f, AudioHub.Thunder); });
        }
        class Plank { public Transform t; public Vector3 v, spin; public float life; } readonly List<Plank> planks = new List<Plank>(); Mesh plankMesh; Material[] plankMat;
        void Smash(Thing g)
        {
            shake = 1f; Knocked = Mathf.Max(Knocked, 0.35f); if (!finale) Air = Mathf.Min(1f, Air + 0.3f);      // there was air under her deck
            AudioHub.Play(AudioHub.Thunder, 1f, 0.75f); AudioHub.Play(AudioHub.Thud, 1f, 0.45f); Cutscene.Sfx("sfx_crack", 1f, 0.6f, AudioHub.Thud); Frame(g.s, out var p, out var q); g.t.gameObject.SetActive(false);
            if (plankMesh == null) { var k = new SeaKit(); k.Ball(Vector3.zero, new Vector3(2.2f, 0.36f, 0.16f), WoodA, WoodB, Quaternion.identity, 0.4f, 0f, 10, 6); var o = k.Make("Plank", transform); plankMesh = o.GetComponent<MeshFilter>().sharedMesh; plankMat = o.GetComponent<MeshRenderer>().sharedMaterials; Destroy(o); }
            for (int i = 0; i < 70; i++)
            {
                var o = new GameObject("Plank").transform; o.SetParent(transform, false); o.gameObject.AddComponent<MeshFilter>().sharedMesh = plankMesh; o.gameObject.AddComponent<MeshRenderer>().sharedMaterials = plankMat; float a = UnityEngine.Random.value * 6.28f, r = UnityEngine.Random.Range(3.5f, 13f); var side = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.8f, 0f); o.SetPositionAndRotation(p + q * (side * r + new Vector3(off.x, off.y, 3f)), UnityEngine.Random.rotation); o.localScale = Vector3.one * UnityEngine.Random.Range(0.5f, 1.4f);
                planks.Add(new Plank { t = o, v = q * (side * UnityEngine.Random.Range(5f, 13f) + Vector3.forward * (sp * UnityEngine.Random.Range(0.75f, 1.35f))), spin = UnityEngine.Random.insideUnitSphere * 420f, life = 3.2f });
            }
        }
        void Wrack(float dt)
        {
            for (int i = planks.Count - 1; i >= 0; i--) { var k = planks[i]; k.life -= dt; if (k.life <= 0f) { Destroy(k.t.gameObject); planks.RemoveAt(i); continue; } k.v *= Mathf.Exp(-0.9f * dt); k.v.y -= dt * 1.5f; k.t.position += k.v * dt; k.t.Rotate(k.spin * dt * Mathf.Clamp01(k.life), Space.World); if (k.life < 0.6f) k.t.localScale *= Mathf.Exp(-5f * dt); }
        }
        void Rock(float x, Vector2 at, float r)
        {
            var p = Spot(x, at.x, at.y); kit.Ball(p, new Vector3(r, r * 1.1f, r), RockA, RockB, Quaternion.Euler(Dice(-14f, 14f), Dice(0f, 360f), 0f), 0.8f, 0.09f, 14, 10); float g = OpenSea.Floor(p.x, p.z) - 2f; if (p.y - g < 70f) kit.Tube(new[] { new Vector3(p.x, g, p.z), Vector3.Lerp(new Vector3(p.x, g, p.z), p, 0.55f), p }, u => r * Mathf.Lerp(1.5f, 0.7f, u), RockA, RockB, 10);
            for (int i = 0; i < 3; i++) kit.Ball(p + Quaternion.Euler(Dice(-70f, 10f), Dice(0f, 360f), 0f) * Vector3.forward * r * 0.95f, Vector3.one * Dice(0.35f, 0.7f), Coral, Cream, Quaternion.identity, 1f, 0f, 8, 6); things.Add(new Thing { kind = Kind.Rock, s = x, at = at, r = r });
        }
        /// A rib of a ship, or on the race course an arch of coral.
        void Arch(float x, float r, bool rib)
        {
            Frame(x, out var p, out var q); var path = new Vector3[13]; for (int i = 0; i < 13; i++) { float a = Mathf.Lerp(-55f, 235f, i / 12f) * Mathf.Deg2Rad; path[i] = p + q * new Vector3(Mathf.Cos(a) * (r + 0.7f), Mathf.Sin(a) * (r + 0.7f) * (rib ? 0.92f : 1f) - 0.5f, rib ? 0f : Mathf.Sin(a * 3f) * 0.6f); }
            kit.Tube(path, u => (rib ? 0.55f : 0.8f) * (0.75f + 0.35f * Mathf.Sin(u * Mathf.PI)), rib ? WoodA : Coral, rib ? WoodB : Teal, 8); if (rib) kit.Rod(path[0], path[0] + q * Vector3.forward * 5f, 0.5f, 0.5f, WoodA, WoodA); things.Add(new Thing { kind = Kind.Arch, s = x, at = Vector2.zero, r = r });
        }
        /// A dead ship lying beside the way: only to look at.
        void Hulk(float x, float ox)
        {
            Frame(x, out var p, out var q); var c = p + q * new Vector3(ox, 0f, 0f); c.y = Mathf.Max(p.y - 16f, OpenSea.Floor(c.x, c.z) + 2.5f); var t = Quaternion.Euler(0f, q.eulerAngles.y + Dice(-28f, 28f), 0f) * Quaternion.Euler(Dice(-9f, 9f), 0f, Mathf.Sign(ox) * Dice(10f, 26f)); Vector3 On(float a, float b, float d) => c + t * new Vector3(a, b, d);
            kit.Ball(On(0f, -0.6f, 0f), new Vector3(3.6f, 3.2f, 11f), WoodA, WoodB, t, 0.8f, 0f, 16, 10); kit.Tube(new[] { On(0f, 1.6f, -11f), On(0f, 1f, 0f), On(0f, 1.9f, 9f), On(0f, 4.2f, 14.5f) }, u => 0.42f, WoodB, WoodB); kit.Ball(On(0f, 3.4f, -7.5f), new Vector3(2.9f, 1.7f, 2.6f), WoodB, WoodA, t, 0.4f); for (int i = -1; i <= 1; i++) kit.Ball(On(0f, 3.7f, -10f + 0.05f * i), new Vector3(0.1f, 0.1f, 0.1f), Brass, Brass, t);
            kit.Rod(On(0f, 1f, 2f), On(Dice(-3f, 3f), 13f, 1f), 0.6f, 0.3f, WoodA, WoodB); for (int i = 0; i < 4; i++) { float z = -4f + i * 3.2f; kit.Ring(On(Mathf.Sign(-ox) * 3.35f, 0.5f, z), t * Quaternion.Euler(0f, 90f, 0f), 0.5f, 0.14f, Brass, Rust, 1, 14, 6); }
        }
        /// One tall strand, leaning in the current, with soft leaves.
        void Kelp(float x, float ox, float tall)
        {
            var p = Spot(x, ox, 0f); float g = OpenSea.Floor(p.x, p.z) - 0.5f; if (p.y - g > 75f) g = p.y - 50f; var path = new Vector3[8]; float a = Dice(0f, 6f), h = Mathf.Max(tall, p.y - g + Dice(4f, 14f)); for (int i = 0; i < 8; i++) { float u = i / 7f; path[i] = new Vector3(p.x + Mathf.Sin(a + u * 4f) * 1.5f * u, g + h * u, p.z + Mathf.Cos(a * 2f + u * 3f) * 1.5f * u); }
            kit.Tube(path, u => Mathf.Lerp(0.5f, 0.2f, u), KelpA, KelpB, 6); for (int i = 2; i < 8; i++) for (int k = 0; k < 2; k++) { float f = a + i * 1.9f + k * 3.1f; var d = new Vector3(Mathf.Cos(f), 0.55f, Mathf.Sin(f)); var b = Vector3.Lerp(path[i - 1], path[i], 0.5f + k * 0.4f); kit.Ball(b + d * 1.7f, new Vector3(0.2f, 0.72f, 1.95f), KelpA, KelpB, Quaternion.LookRotation(d), 1f, 0f, 6, 6); }
        }

        // ------------------------------------------------------------------ company

        /// The other two racers: never far ahead, never far behind, and it does not matter who wins.
        void Rivals(float dt)
        {
            for (int i = 0; i < rivals.Length; i++)
            {
                if (rivals[i] == null) continue; float want = s + (i == 0 ? 9f : 3f) + Mathf.Sin(clock * (0.31f + 0.09f * i) + i * 2f) * 13f; rivalS[i] += (Mathf.Max(sp, phase == Phase.Turn ? RingSpeed : 4f) + Mathf.Clamp((want - rivalS[i]) * 0.5f, -5f, 5f)) * dt; if (rivalS[i] > length - 2f) { rivals[i].gameObject.SetActive(false); continue; }
                float home = i == 0 ? -7f : 7.5f; var o = new Vector2(home + Mathf.Sin(clock * 0.7f + i * 3f) * 2f, Mathf.Sin(clock * 0.9f + i) * 2.4f); if (Mathf.Abs(rivalS[i] - s) < 10f && Mathf.Abs(o.x - off.x) < 6.8f) o.x = off.x + (i == 0 ? -6.8f : 6.8f);       // they give way
                rivalOff[i] = Vector2.Lerp(rivalOff[i], o, K(1.8f, dt)); rivals[i].Effort = 1.2f; rivals[i].Glide(Spot(rivalS[i], rivalOff[i].x, rivalOff[i].y));
            }
        }
        /// Far up, somebody you know goes by.
        void Wander(float dt)
        {
            if (!him || s < climbS) return; if (whale == null) { if (cam.position.y < 175f || cam.position.y > 230f || finaleWhale) return; finaleWhale = true; whaleA = Mathf.Atan2(cam.position.z - helix.z, cam.position.x - helix.x) + 1.9f; whale = Whale.Swimmer(helix + new Vector3(Mathf.Cos(whaleA) * 96f, 240f, Mathf.Sin(whaleA) * 96f)); }
            whaleA += dt * 0.05f; whale.Glide(helix + new Vector3(Mathf.Cos(whaleA) * 96f, 240f - helix.y * 0f + 4f * Mathf.Sin(clock * 0.3f), Mathf.Sin(whaleA) * 96f)); if (cam.position.y > 330f) { Destroy(whale.gameObject); whale = null; }
        }
        bool finaleWhale;
    }
}
