using System.Collections;
using UnityEngine;

namespace LanternCove
{
    /// The scenes of the first island: how it begins, the golden fish, the feast, the boat.
    public partial class Chapter
    {
        static Cutscene.Line L(string who, string text) => new Cutscene.Line(who, text);

        // ------------------------------------------------------------------ how it begins

        float openIn = 1.2f, introIn = 0.15f;

        /// The very first moments of a new game.
        void Intro(bool idle)
        {
            if (Now != Stage.Arrived || Done("intro") || !idle) return;
            if (Caught > 0) { Mark("intro"); return; }                // a game from before this scene existed
            introIn -= Time.deltaTime; if (introIn > 0f) return;
            Mark("intro"); StartCoroutine(IntroScene());
        }

        /// A stick over the shoulder with everything you own.
        static void Bundle(Puppet p)
        {
            var g = new GameObject("Bundle"); p.held.Add(g); g.transform.SetParent(p.rig, false); g.AddComponent<Shouldered>().by = p;
            PropKit.Part(g.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.38f), new Vector3(0.035f, 0.5f, 0.035f), new Vector3(90f, 0f, 0f), Palette.Dock);
            PropKit.Part(g.transform, PrimitiveType.Sphere, new Vector3(0f, -0.15f, -0.8f), new Vector3(0.3f, 0.3f, 0.28f), Vector3.zero, Palette.Roof); PropKit.Part(g.transform, PrimitiveType.Sphere, new Vector3(0f, 0f, -0.8f), new Vector3(0.12f, 0.1f, 0.12f), Vector3.zero, Palette.Roof);
        }
        static Vector3 OnDock(float x, float along) { var c = Isles.Cove; var w = c.World(x, c.DockY - along); return Physics.Raycast(new Vector3(w.x, 4f, w.y), Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore) && h.point.y > 0.3f && !(h.collider is CharacterController) ? h.point : new Vector3(w.x, 0.9f, w.y); }

        /// You step off the mailboat with a rod and a bundle. Barnaby asks where from and where to, and you know
        /// neither. What you can do is fish, and that is what the village needs tonight.
        IEnumerator IntroScene()
        {
            var cs = Cutscene.I; var pc = PlayerController.I; var stall = Merchant.I.transform.position; var front = Flat(Merchant.I.transform.forward).normalized; var right = Vector3.Cross(Vector3.up, front);
            cs.Begin(); cs.Dark(1f, Cutscene.Night); WorldClock.I?.SetHour(8.3f); Weather.I?.Set(WeatherKind.Clear, true); cs.Look(Cutscene.Tone.Warm);
            var outward = new Vector3(Isles.Cove.outward.x, 0f, Isles.Cove.outward.y); var beam = new Vector3(Isles.Cove.Right.x, 0f, Isles.Cove.Right.y);
            pc.Warp(OnDock(0f, 13f) + Vector3.up * 0.1f, 0f, 4f); yield return new WaitForSeconds(0.7f);
            Survey(OnDock(0f, 10f), beam, 24f); var y = Enter(cs, stall); moved_ = true; Bundle(y); var land = OnDock(0f, -14f) + Vector3.up;
            y.At(OnDock(0f, 22.4f), OnDock(0f, 0f)); y.Feel(Mood.Calm).Look(DockLantern.At); y.WalkTo(OnDock(0f, 5.5f), 1.15f);
            cs.Score("cue_island", 0.6f); AudioHub.Play(AudioHub.Waves, 0.6f, 1f);
            // small, on a long dock, and the village at the end of it
            var tip = OnDock(0f, 19.5f); cs.Look(tip + outward * 8.5f + beam * 3.6f + Vector3.up * 1.1f, tip - outward * 3f + Vector3.up * 1.3f, 44f); cs.Move(tip + outward * 5.5f + beam * 2.8f + Vector3.up * 2.6f, tip - outward * 9f + Vector3.up * 1.6f, 48f, 5.4f); cs.Hand = 0.25f; cs.Blur = 0.15f; cs.Lit(null);
            yield return cs.FadeTo(0f, 1.6f); y.Look(land); yield return cs.Hold(3.4f);
            // walking with you: you look round, nothing here looks like anything you know
            var side_ = beam; cs.Look(y.Face - outward * 2.5f + side_ * 0.9f, y.Face, 34f); cs.Follow(() => y != null ? y.Face + Vector3.down * 0.05f : tip); float w = 0f; int looked = 0; var lens = y.Face - outward * 2.6f + side_ * 0.9f;
            while (w < 2.6f && !cs.Skipping) { w += Time.deltaTime; lens = y.Face - outward * 2.5f + side_ * 0.9f; cs.Drive(lens, y.Face + Vector3.down * 0.06f, 34f); cs.Lit(() => y != null ? y.Face : lens); int look = w < 1.3f ? 1 : 2; if (look != looked) { looked = look; y.Look(y.Face - outward * 30f + (look == 1 ? beam : -beam) * 20f + Vector3.up * 2f); } yield return null; }
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night);

            // the stall. Three small fish on the crate, and Barnaby counting them again
            var b = Cast("Barnaby"); Survey(stall, right, 22f); y.At(Spot(stall, Quaternion.Euler(0f, -24f, 0f) * front, 5.4f), stall); y.WalkTo(Spot(stall, Quaternion.Euler(0f, -24f, 0f) * front, 2.7f), 1.5f); y.Look(b);
            var props = new GameObject("Intro").transform; var crateAt = Puppet.Ground(stall + front * 1.15f + right * 1.15f); SmallCatch(props, crateAt, 3);
            var j = Cast("Juniper").At(Spot(stall, Quaternion.Euler(0f, 62f, 0f) * front, 2.6f), stall); j.At(Spot(stall, Quaternion.Euler(0f, 84f, 0f) * front, 3.1f), stall); j.Feel(Mood.Sad).Look(crateAt);
            partner = "Barnaby"; side = right; b.Feel(Mood.Calm).Look(crateAt); cs.Score("cue_opening", 0.5f);
            Crane(cs, stall + Vector3.up * 1.1f, front - right * 0.5f, 7.2f, 3.2f, 1.7f, 3.4f, 44f, 12f); yield return cs.FadeTo(0f, 0.8f); yield return cs.Hold(1.9f);
            b.Look(y).Feel(Mood.Happy); yield return cs.Hold(0.4f); framed = null;
            yield return Talk(cs,
                L("Barnaby", "Ahoy! A new face! We don't get many of those. I'm Barnaby.").M(Mood.Happy).G(Gest.Nod).C(Cutscene.Cut.Over),
                L("Barnaby", "They put you off with the post, did they? Where's home, then?").M(Mood.Calm).C(Cutscene.Cut.Close));
            y.Do(Gest.LookDown, 1.3f); Close(cs, y, b.Face, 1.1f); yield return cs.Hold(1.1f);
            yield return Talk(cs, L("You", "I don't know. I was very small.").M(Mood.Sad).G(Gest.Shrug).C(Cutscene.Cut.Keep));
            b.Feel(Mood.Worried); Close(cs, b, y.Face); yield return cs.Hold(0.9f);
            yield return Talk(cs,
                L("Barnaby", "Well. Be from here, then. Nobody checks. Lantern Cove, it's called.").M(Mood.Calm).G(Gest.Nod).C(Cutscene.Cut.Two));
            // a lamp that burns in the morning. He says who it's for, and not who that is
            y.Feel(Mood.Calm).Look(DockLantern.At); LampShot(cs, outward, beam); yield return cs.Hold(1.7f); framed = null;
            yield return Talk(cs,
                L("You", "There's a lamp on. It's morning.").M(Mood.Calm).C(Cutscene.Cut.Close),
                L("Barnaby", "That one stays on. It's for whoever's late.").M(Mood.Calm).C(Cutscene.Cut.Over),
                L("You", "Who's late?").M(Mood.Calm).C(Cutscene.Cut.Close));
            b.Feel(Mood.Weary).Look(DockLantern.At); Close(cs, b, y.Face, 1.1f); yield return cs.Hold(1.9f);
            yield return Talk(cs,
                L("Barnaby", "Nets have been empty all week. I mended them. It wasn't the nets.").M(Mood.Weary).G(Gest.Sigh).C(Cutscene.Cut.Close));
            var low = Eye(crateAt + Vector3.up * 0.2f, front, 1.6f, 0.75f); cs.Look(low, crateAt + Vector3.up * 0.14f, 36f); cs.Lit(null);
            yield return cs.Say(L("Barnaby", "Three. For nine of us. Don't look at the big green one, it's wood."));
            j.Look(y).Do(Gest.Sigh, 1.8f); Close(cs, j, y.Face); Cutscene.Sfx("sfx_sigh", 0.5f, 1.2f); yield return cs.Hold(1.5f);
            b.Look(y); y.Look(b); var dock = OnDock(0f, 12f) + Vector3.up; framed = null;
            yield return Talk(cs,
                L("Barnaby", "That's a rod you've got there. ...I'm not asking. I'm just saying three more would do it.").M(Mood.Calm).G(Gest.Point, dock).C(Cutscene.Cut.Over),
                L("Barnaby", "There's a bed, if you want one. It creaks. Supper too, if there's supper.").M(Mood.Happy).G(Gest.Nod).C(Cutscene.Cut.Close));
            y.Feel(Mood.Proud).Do(Gest.Nod, 1.5f); y.Look(dock).Turn(dock); Hero(cs, y, dock); yield return cs.Hold(2.2f); if (Story.I != null && Story.I.HeardTalk < 1) Story.I.HeardTalk = 1;
            var at = y.Feet; yield return cs.FadeTo(1f, 0.6f, Cutscene.Night); Destroy(props.gameObject);
            pc.Warp(at + Vector3.up * 0.1f, 0f, 4f); yield return null;
            yield return Exit(cs, dock);
            News("New goal: catch 3 fish off the dock for supper");
        }

        /// Small fish in a row on a flat crate by the stall.
        static void SmallCatch(Transform props, Vector3 at, int n)
        {
            float yaw = Merchant.I.transform.eulerAngles.y + 20f;
            PropKit.Part(props, PrimitiveType.Cube, at + Vector3.up * 0.04f, new Vector3(0.24f + 0.13f * n, 0.07f, 0.34f), new Vector3(0f, yaw, 0f), Palette.Dock);
            for (int i = 0; i < n; i++)
            {
                var g = FishingController.I.BuildFish(FishTable.Find("Sunny Minnow")); g.transform.SetParent(props, false); g.transform.localScale = Vector3.one * 0.62f;
                g.transform.SetPositionAndRotation(at + Quaternion.Euler(0f, yaw, 0f) * new Vector3((i - (n - 1) * 0.5f) * 0.15f, 0.14f, 0f), Quaternion.Euler(0f, yaw + 80f + i * 9f % 25f, 88f)); Pile.Lay(g.transform, at.y + 0.075f);
            }
        }

        /// Somebody heard you shout in your sleep. For the first time you ask the question.
        IEnumerator WhatIsBesbu(Cutscene cs)
        {
            yield return cs.FadeTo(1f, 0.35f, Cutscene.Night); framed = null;
            var f = Meet(cs, "Fen", out bool walks, 1.7f); var y = You; if (f == null) yield break;
            y.Feel(Mood.Worried); f.Feel(Mood.Worried); cs.Look(Cutscene.Tone.Warm); Two(cs, y, f, 1.9f, 38f); yield return cs.FadeTo(0f, 0.5f); yield return cs.Hold(walks ? 1.7f : 0.9f);
            yield return Talk(cs,
                L("Fen", "Easy, easy. You nodded off. You were shouting. The gulls have only just come back.").M(Mood.Worried).G(Gest.Nod).C(Cutscene.Cut.Over));
            y.Do(Gest.LookDown, 1.4f); Close(cs, y, f.Face, 1.15f); yield return cs.Hold(0.8f);
            yield return Talk(cs,
                L("You", "There was a fire. My mom said a word. Besbu.").M(Mood.Sad).C(Cutscene.Cut.Keep),
                L("You", "What is Besbu?").M(Mood.Worried).G(Gest.Reach).C(Cutscene.Cut.Two),
                L("Fen", "Bes-what? No. Is it a sort of bean?").M(Mood.Calm).G(Gest.Shake).C(Cutscene.Cut.Close),
                L("Fen", "Try Barnaby, when you take him the fish. He talks to every sailor who can't get away.").M(Mood.Happy).G(Gest.Nod));
            y.Feel(Mood.Calm).Do(Gest.Nod, 1.3f); Close(cs, y, f.Face, 1.1f); yield return cs.Hold(1.3f);
        }

        /// The three fish are delivered: supper for everybody, and nobody knows Besbu. But somebody might.
        void Opening(bool idle)
        {
            if (Now != Stage.Arrived || Done("open") || !idle || Brought < SupperNeed || !Dreamed) return;
            openIn -= Time.deltaTime;
            if (openIn > 0f) return;
            Mark("open"); StartCoroutine(OpeningScene());
        }

        IEnumerator OpeningScene()
        {
            var cs = Cutscene.I; var stall = Merchant.I.transform.position; var pc = PlayerController.I;
            cs.Begin(); cs.Score("cue_opening"); cs.Look(Cutscene.Tone.Warm);
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night);
            var b = Cast("Barnaby"); var front = Flat(Merchant.I.transform.forward).normalized; var right = Vector3.Cross(Vector3.up, front);
            Survey(stall, right, 22f);
            var j = Cast("Juniper").At(Spot(stall, Quaternion.Euler(0f, 50f, 0f) * front, 2.3f), stall); j.Feel(Mood.Calm).Look(b);
            // you stand where you were if that is close by; else a few steps off
            bool here = Flat(pc.transform.position - stall).magnitude < 7f && Flat(pc.transform.position - stall).magnitude > 3.2f; stood = pc.transform.position; moved_ = !here;
            var y = You.At(here ? pc.transform.position : Spot(stall, Quaternion.Euler(0f, -28f, 0f) * front, 4.6f), stall); y.Look(b);
            // the three from this morning and your three
            var props = new GameObject("Opening").transform; var crateAt = Puppet.Ground(Vector3.Lerp(stall, j.Feet, 0.55f) + right * 0.1f); SmallCatch(props, crateAt, 6);
            b.Feel(Mood.Weary).Look(crateAt + Vector3.up * 0.1f);

            // the village, waking up slowly; down to the one small stall
            Crane(cs, stall + Vector3.up * 1.4f, front + right * 0.35f, 9.5f, 7.5f, 1.5f, 5.2f, 44f, -18f);
            yield return cs.FadeTo(0f, 1.3f);
            yield return cs.Hold(4.2f);

            framed = null; partner = "Barnaby";
            Medium(cs, b, crateAt); cs.Hand = 0.25f;
            for (int i = 0; i < 3; i++) { b.Do(Gest.LookDown, 0.7f); AudioHub.Play(AudioHub.Tick, 0.4f, 1f + i * 0.1f); yield return cs.Hold(0.45f); }
            yield return Talk(cs, L("Barnaby", "Four, five, SIX! Juniper! Juniper, get the BIG pot!").To("Juniper").M(Mood.Happy).C(Cutscene.Cut.Keep));
            var box = Eye(crateAt + Vector3.up * 0.2f, front, 1.7f, 0.8f); cs.Look(box, crateAt + Vector3.up * 0.14f, 38f); cs.Lit(null); FxLibrary.Sparkle(crateAt + Vector3.up * 0.3f, 0.6f); yield return cs.Hold(1.3f);
            yield return Talk(cs, L("Juniper", "Soup with REAL fish in it! I'll get the big pot!").To("Barnaby").M(Mood.Excited).G(Gest.Clap).C(Cutscene.Cut.Close));
            y.Feel(Mood.Happy); Two(cs, b, y, 1.7f); yield return cs.Hold(0.8f);
            yield return Talk(cs, L("Barnaby", "Sit, sit, before Juniper gives your bowl to the twins. ...What's the matter?").M(Mood.Happy).C(Cutscene.Cut.Over));
            // now you can ask
            y.Do(Gest.LookDown, 1.2f); Close(cs, y, b.Face, 1.1f); yield return cs.Hold(0.9f);
            yield return Talk(cs,
                L("You", "Do you know what Besbu is? My mom said it. I was asleep.").M(Mood.Worried).C(Cutscene.Cut.Keep),
                L("Barnaby", "Besbu. Hm. No. And I'd remember, I collect odd words. Mind you, I've never been past the rocks.").M(Mood.Worried).G(Gest.Shake).C(Cutscene.Cut.Close));
            y.Feel(Mood.Sad).Do(Gest.Sigh, 1.7f); Close(cs, y, b.Face, 1.2f); Cutscene.Sfx("sfx_sigh", 0.5f, 1f); yield return cs.Hold(1.6f);
            var isle1 = Isles.All[1]; var way = stall + new Vector3(isle1.centre.x - stall.x, 0f, isle1.centre.y - stall.z).normalized * 50f + Vector3.up * 4f;
            yield return Talk(cs,
                L("Barnaby", "There's Sol. Sloth, out on Parrot Isle. When my grandfather was small, Sol was already old.").M(Mood.Calm).G(Gest.Point, way).C(Cutscene.Cut.Over),
                L("Barnaby", "It's a long swim, though. And there hasn't been wood for a boat since... well. There hasn't been wood.").M(Mood.Weary).G(Gest.Sigh).C(Cutscene.Cut.Close));
            y.Look(way); Hero(cs, y, way); yield return cs.Hold(1.8f);

            // someone pulls at your coat
            var at = Spot(y.Feet, Flat(y.Feet - stall) + right * 1.2f, 1.25f, 0.2f); var n = Cast("Nettie"); n.At(Spot(at, at - y.Feet, 2.6f, 0.2f), y.Feet).Feel(Mood.Excited).Look(y); n.WalkTo(at, 3.2f);
            var nib = Cast("Nib"); nib.At(Spot(n.Feet, n.Feet - y.Feet, 0.9f, 0.2f), y.Feet).Feel(Mood.Shy).Look(y); nib.WalkTo(Spot(at, at - y.Feet + right * 0.6f, 0.8f, 0.2f), 2.4f);
            var axis = Flat(at - y.Feet); side = Vector3.Cross(Vector3.up, axis).normalized; if (Spoiled(y.Face, y.Face + side * 3.5f) > Spoiled(y.Face, y.Face - side * 3.5f)) side = -side;
            Close(cs, y, stall); y.Look(b); yield return cs.Hold(0.7f);
            Cutscene.Sfx("sfx_giggle", 0.7f); yield return cs.Hold(0.4f);
            y.Look(n).Do(Gest.Gasp, 0.9f); yield return cs.Hold(0.8f);
            partner = "Nettie";
            yield return Talk(cs,
                L("Nettie", "Psst! Down here! You want a BOAT? We know a FISH!").M(Mood.Excited).G(Gest.ArmsUp).C(Cutscene.Cut.Over),
                L("Nettie", "It's gold ALL OVER. And if you catch it, it has to do what you say! Once! That's the rule!").M(Mood.Happy).G(Gest.Secret).C(Cutscene.Cut.Close));
            y.Feel(Mood.Worried).Look(nib); Close(cs, y, nib.Face); yield return cs.Hold(0.8f); partner = "Nib";
            yield return Talk(cs, L("Nib", "...it's true. It lives under the dock. It winked.").M(Mood.Shy).G(Gest.Nod).C(Cutscene.Cut.Close)); partner = "Nettie";
            // and they are gone
            nib.Look(y).Do(Gest.Secret, 1.2f); y.Feel(Mood.Excited); yield return cs.Hold(0.9f);
            var dock = Isles.Cove.World(0f, Isles.Cove.DockY); var sea = new Vector3(dock.x, 0f, dock.y);
            Two(cs, y, n, 2.4f, 40f); n.WalkTo(at + Flat(sea - at).normalized * 9f, 4.4f); nib.WalkTo(nib.Feet + Flat(sea - nib.Feet).normalized * 9f, 4f); y.Look(n); Cutscene.Sfx("sfx_giggle", 0.6f, 1.08f);
            yield return cs.Hold(1.7f);
            // and what is it, out there? A glint of gold.
            var o = new Vector3(Isles.Cove.outward.x, 0f, Isles.Cove.outward.y); var tip = Isles.Cove.World(-6f, Isles.Cove.DockY - 17f); var glint = new Vector3(tip.x, 0f, tip.y);
            var e = glint + Quaternion.Euler(0f, 40f, 0f) * o * 3.9f + Vector3.up * 0.55f; cs.Look(e, glint + Vector3.up * 0.55f, 42f, Vector3.zero); cs.Blur = 0.4f; cs.Lit(null); cs.Look(Cutscene.Tone.Gold); cs.Hand = 0.5f;
            yield return cs.Hold(0.8f);
            var gold = FishingController.I.BuildFish(FishTable.Find("Sunny Minnow"), true); gold.transform.SetParent(props, false); gold.transform.localScale = Vector3.one * 3f; var along = Vector3.Cross(Vector3.up, o);
            FxLibrary.Splash(glint - along * 1.2f, 0.9f); AudioHub.Play(AudioHub.Splash, 0.45f, 1.4f); AudioHub.Play(AudioHub.Ding, 0.7f, 1.5f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.15f)
            {
                gold.transform.SetPositionAndRotation(glint + along * Mathf.Lerp(-1.2f, 1.2f, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.35f - 0.15f), Quaternion.LookRotation(along) * Quaternion.Euler(Mathf.Lerp(-55f, 60f, t), 0f, 0f));
                if (Random.value < Time.deltaTime * 22f) FxLibrary.Sparkle(gold.transform.position, 0.5f);
                yield return null;
            }
            gold.SetActive(false); FxLibrary.Splash(glint + along * 1.2f, 0.8f); FxLibrary.Ripple(glint + along * 1.2f, 2f); AudioHub.Play(AudioHub.Plop, 0.6f, 1.1f);
            yield return cs.Hold(1.5f);
            Destroy(props.gameObject);
            yield return cs.FadeTo(1f, 0.5f, Cutscene.Night);
            Now = Stage.Heard;
            yield return Exit(cs, sea + Vector3.up);
            News("New goal: catch the golden fish off the dock");
        }

        // ------------------------------------------------------------------ the golden fish

        IEnumerator WishScene(FishSpecies fish)
        {
            var cs = Cutscene.I;
            if (cs == null) { Now = Stage.Wished; yield break; }
            yield return new WaitForSeconds(1.6f);
            var fc = FishingController.I;
            for (float t = 0f; t < 2.5f && fc != null && fc.State != FishState.Idle; t += Time.deltaTime) yield return null;
            yield return Clear(cs);
            var spot = WaterAhead(); cs.Begin(); Survey(spot, Vector3.right, 18f);
            var y = Enter(cs, spot); y.Look(spot); side = Vector3.Cross(Vector3.up, Flat(spot - y.Feet)).normalized; if (Spoiled(y.Face, y.Face + side * 3f) > Spoiled(y.Face, y.Face - side * 3f)) side = -side;
            cs.Score("cue_wish"); cs.Look(Cutscene.Tone.Gold);
            // the water starts to shine, before there is anything to see
            var glow = new GameObject("Shine").AddComponent<Light>(); glow.type = LightType.Point; glow.color = new Color(1f, 0.76f, 0.28f); glow.range = 9f; glow.intensity = 0f; glow.transform.position = spot + Vector3.up * 0.4f;
            var d = Flat(y.Feet - spot).normalized; var low = spot + d * 2.3f; float bad = 99f;
            for (int i = 0; i < 18; i++) { var e = spot + Quaternion.Euler(0f, i * 20f, 0f) * d * 2.3f + Vector3.up * 0.95f; float q = Spoiled(spot + Vector3.up * 0.3f, e) + (Sky(e, 0.5f) ? 0f : 6f) + Mathf.Abs(Mathf.DeltaAngle(i * 20f, 80f * Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, d), side)))) / 60f; if (q < bad) { bad = q; low = e; } }
            cs.Look(low, spot + Vector3.up * 0.1f, 42f); cs.Hand = 0.4f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.6f)
            {
                glow.intensity = t * t * 4f;
                if (Random.value < Time.deltaTime * (4f + 14f * t)) FxLibrary.Sparkle(spot + new Vector3(Random.Range(-0.8f, 0.8f), 0.1f, Random.Range(-0.8f, 0.8f)), 0.4f);
                if (Random.value < Time.deltaTime * 3f) FxLibrary.Ripple(spot, 0.8f + t);
                yield return null;
            }
            y.Feel(Mood.Worried); Close(cs, y, spot, 1.15f); cs.Lit(() => y != null ? y.Face : spot, 1.3f, new Color(1f, 0.74f, 0.26f)); yield return cs.Hold(1.1f);
            var gold = Actor.Make(fish, true, spot, PlayerController.I.transform.position); Destroy(glow.gameObject);
            FxLibrary.Splash(gold.spot, 2f); FxLibrary.Sparkle(gold.spot + Vector3.up * 0.5f, 3f); AudioHub.Play(AudioHub.Splash, 0.8f, 1.1f); AudioHub.Play(AudioHub.Ding, 0.8f, 1.5f); Cutscene.Sfx("sfx_swell", 0.4f);
            FishShot(cs, gold, 0.85f, 0.42f, 34f); cs.Hand = 0.5f; yield return cs.Hold(2.2f);
            y.Feel(Mood.Excited).Do(Gest.Gasp, 1.6f); Close(cs, y, spot); cs.Lit(() => y != null ? y.Face : spot, 1.2f, new Color(1f, 0.74f, 0.26f)); yield return cs.Hold(1.4f);
            FishOver(cs, gold); yield return FishSays(cs, gold, new Cutscene.Line("Golden fish", "Oh, bother. Fair and square, too."));
            y.Feel(Mood.Calm); FishShot(cs, gold, 1.25f, 0.45f, 30f, 14f); gold.nod = 1f; yield return FishSays(cs, gold, new Cutscene.Line("Golden fish", "One wish, then. Don't tell me, it's all over your face. You want a boat."));
            // you look back at the village before you choose
            var home = new Vector3(Island.Village.x, 4f, Island.Village.y); y.Look(home); Two(cs, y, y, 2.6f, 40f); yield return cs.Hold(1.8f);
            y.Feel(Mood.Sad); y.Do(Gest.Sigh, 1.7f); Close(cs, y, home, 1.05f); yield return cs.Hold(1.2f);
            FishShot(cs, gold, 1.25f, 0.45f, 30f, -12f); yield return FishSays(cs, gold, new Cutscene.Line("Golden fish", "...You keep looking back over your shoulder, though. At them. So? What'll it be?"));
            y.Look(spot).Feel(Mood.Calm); y.Do(Gest.Nod, 1.2f); FishOver(cs, gold);
            int pick = 0;
            yield return cs.Ask("One wish", "", new[] { "Food for the village", "Coins for the village" }, new[] { "", "" }, p => pick = p);
            Wish = pick + 1;
            Now = Stage.Wished;
            SaveGame.Save();
            FishShot(cs, gold, 1.35f, 0.4f, 28f, 10f); gold.nod = 1f;
            yield return FishSays(cs, gold, new Cutscene.Line("Golden fish", Wish == 1 ? "Done. Tonight, every table in Lantern Cove is full." : "Done. Tell them to look in the nets."));
            // off it goes, and the gold runs over the water towards the houses
            FishOver(cs, gold); cs.Follow(() => gold != null ? gold.transform.position : spot); y.Do(Gest.Wave, 2.4f);
            FxLibrary.Sparkle(gold.spot + Vector3.up * 0.5f, 3f); gold.Dive(); Cutscene.Sfx("sfx_swell", 0.5f);
            bool cut = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.6f)
            {
                if (!cut && t > 0.48f) { cut = true; y.Look(spot).Feel(Mood.Happy); Close(cs, y, spot, 1.05f); cs.Lit(() => y != null ? y.Face : spot, 1f, new Color(1f, 0.74f, 0.26f)); }
                var p = Vector3.Lerp(spot, home, t); p.y = Mathf.Max(Island.Height(p.x, p.z), 0f) + 0.4f + Mathf.Sin(t * 9f) * 0.3f + t * 2f;
                FxLibrary.Sparkle(p, 0.6f); yield return null;
            }
            yield return cs.FadeTo(1f, 1.2f, Cutscene.Night);
            yield return Thanks(cs);
        }

        /// The night of the feast and the morning of the boat. Also played when the game was closed in between.
        IEnumerator Thanks(Cutscene cs)
        {
            yield return FeastScene(cs);
            yield return BoatScene_(cs);
            yield return Exit(cs);
            SaveGame.Save();
        }
        IEnumerator ResumeThanks()
        {
            var cs = Cutscene.I; cs.Begin(); yield return cs.FadeTo(1f, 1.2f, Cutscene.Night); yield return Thanks(cs);
        }

        // ------------------------------------------------------------------ the wish comes true

        IEnumerator FeastScene(Cutscene cs)
        {
            WorldClock.I?.SetHour(20.4f); Puppet.ReleaseAll(); framed = null; moved_ = true;
            var fire = NearestFire(Island.Village); var props = new GameObject("Feast").transform; flames.Clear(); flames.Add(fire);
            Survey(fire, Vector3.back, 20f);
            var from = Eye(fire + Vector3.up * 1.2f, Vector3.back, 7.5f, 1.8f); var open = Flat(from - fire).normalized; side = open;
            Vector3 Ring(float a, float r = 2.35f) => Puppet.Ground(fire + Quaternion.Euler(0f, a, 0f) * -open * r + Vector3.up);
            // a horseshoe round the fire, open to the camera; you and Nib side by side
            var y = You.At(Ring(38f), fire); y.Sitting = true; y.Feel(Mood.Happy);
            var nib = Cast("Nib").At(Ring(66f, 2.5f), fire); nib.Sitting = true; nib.Feel(Mood.Happy);
            var fen = Cast("Fen").At(Ring(-34f), fire); fen.Sitting = true; fen.Feel(Mood.Happy);
            var jun = Cast("Juniper").At(Ring(2f, 2.5f), fire); jun.Feel(Mood.Excited);
            var net = Cast("Nettie").At(Ring(100f), fire); net.Feel(Mood.Excited);
            var til = Cast("Tilda").At(Ring(-70f), fire); til.Feel(Mood.Happy); var mar = Cast("Marlow").At(Ring(-102f), fire); mar.Feel(Mood.Happy);
            foreach (var p in Puppet.All) p.Look(fire + Vector3.up * 0.7f);
            // the wish itself, heaped up by the fire
            var heap = Pile.Bare(Puppet.Ground(fire + open * 1.7f), fire, 0.6f); var pileUp = new Pile(heap);
            for (int i = 0; i < (Wish == 1 ? 34 : 60); i++)
            {
                float wide = Mathf.Lerp(0.66f, 0.42f, i / (Wish == 1 ? 34f : 60f));
                if (Wish == 1)
                {
                    var f = FishTable.Find(i % 3 == 0 ? "Sea Bream" : i % 3 == 1 ? "Sunny Minnow" : "Pebble Perch"); if (f == null) continue;
                    var g = FishingController.I.BuildFish(f); g.transform.SetParent(props, false); g.transform.localScale = Vector3.one * 0.9f; pileUp.Drop(g.transform, 88f, wide);
                }
                else pileUp.Drop(PropKit.Part(props, PrimitiveType.Cylinder, heap, new Vector3(0.27f, 0.026f, 0.27f), Vector3.zero, Palette.Lantern).transform, 0f, wide, 0.004f);
            }
            if (Wish == 1) { Hold(jun, Loaf(0.85f), new Vector3(-0.1f, -0.01f, 0.03f)); foreach (var p in new[] { fen, nib, y }) Hold(p, Loaf(0.55f), new Vector3(-0.075f, 0f, 0.01f)); }

            cs.Score("cue_feast"); cs.Look(Cutscene.Tone.Gold);
            Crane(cs, fire + Vector3.up * 0.9f, open, 8.6f, 5.6f, 1.6f, 5f, 44f, 20f); cs.Focus = fire + Vector3.up; cs.Blur = 0.35f;
            yield return cs.FadeTo(0f, 1.4f);
            Cutscene.Sfx("sfx_cheer", 0.6f); foreach (var p in new[] { jun, net, til, mar }) p.Hop(0.25f);
            yield return cs.Hold(3.8f);
            var pile = Eye(heap + Vector3.up * 0.35f, open, 2.3f, 0.6f);
            if (Wish == 1)
            {
                yield return Talk(cs, L("Juniper", "I cut the loaf and it doesn't get smaller! Eat! EAT!").M(Mood.Excited).G(Gest.ArmsUp).To("Fen"));
                cs.Look(pile, heap + Vector3.up * 0.3f, 40f); cs.Lit(() => heap + Vector3.up * 0.4f); FxLibrary.Sparkle(heap + Vector3.up * 0.6f, 1.2f); yield return cs.Hold(1.5f);
                yield return Talk(cs, L("Fen", "I had to let my belt out. I haven't done that in years.").M(Mood.Happy).G(Gest.Belly).To("Tilda"));
                Close(cs, til, fen.Face); til.Look(fen).Do(Gest.Laugh, 1.8f); mar.Do(Gest.Laugh, 1.8f); yield return cs.Hold(1.3f);
                // it goes quiet round the two of you
                Two(cs, nib, y, 1.5f); nib.Look(fire + Vector3.up * 0.5f); y.Look(nib); yield return cs.Hold(1.5f);
                yield return Talk(cs, L("Nib", "...supper. My wish came true.").M(Mood.Happy).G(Gest.Heart).C(Cutscene.Cut.Close));
            }
            else
            {
                yield return Talk(cs, L("Marlow", "Coins! In the NETS! I bit every one. They're real!").M(Mood.Excited).G(Gest.ArmsUp).To("Tilda"));
                cs.Look(pile, heap + Vector3.up * 0.3f, 40f); cs.Lit(() => heap + Vector3.up * 0.4f); FxLibrary.Sparkle(heap + Vector3.up * 0.6f, 1.2f); yield return cs.Hold(1.5f);
                yield return Talk(cs,
                    L("Tilda", "I could buy wood with that. Proper wood. That's Juniper's roof, and Fen's, and... hm. Hold on. How tall are you?").M(Mood.Proud).G(Gest.Secret).To("Marlow"),
                    L("Nettie", "A PONY? ...fine. A roof.").M(Mood.Excited).G(Gest.ArmsUp).To("Tilda"));
                Two(cs, nib, y, 1.5f); nib.Look(y).Do(Gest.Laugh, 1.6f); y.Look(nib); yield return cs.Hold(1.5f);
            }
            nib.Look(y); y.Look(nib).Do(Gest.Heart, 2.4f); Close(cs, y, nib.Face, 1.15f); yield return cs.Hold(2.1f);
            // up and away: one warm light in a dark cove
            foreach (var p in Puppet.All) p.Look(fire + Vector3.up * 0.8f);
            var e0 = Eye(fire + Vector3.up * 1.2f, open, 6f, 1.8f); cs.Look(e0, fire + Vector3.up * 0.9f, 44f); cs.Move(e0 + open * 7f + Vector3.up * 8f, fire + Vector3.up * 2f, 42f, 5.5f); cs.Blur = 0.25f; cs.Lit(null);
            Cutscene.Sfx("sfx_cheer", 0.35f, 0.95f);
            yield return cs.Hold(3.2f);
            yield return cs.FadeTo(1f, 1.5f, Cutscene.Night);
            Puppet.ReleaseAll(); Destroy(props.gameObject); framed = null; flames.Clear();
        }

        // ------------------------------------------------------------------ the boat

        /// Eyes shut, a morning later, on the dock.
        IEnumerator BoatScene_(Cutscene cs)
        {
            WorldClock.I?.SetHour(9f); cs.LookOff(); cs.Lit(null); cs.Look(Cutscene.Tone.Warm); moved_ = true;
            var cove = Isles.Cove; var pc = PlayerController.I;
            Vector3 Dock(float x, float along) { var w = cove.World(x, cove.DockY - along); return Physics.Raycast(new Vector3(w.x, 4f, w.y), Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore) && h.point.y > 0.3f ? h.point : new Vector3(w.x, 0.9f, w.y); }
            var stand = Dock(0.5f, 14.2f); pc.Warp(stand + Vector3.up * 0.05f, 0f, 4f); stood = stand;
            GiveBoat();
            yield return null; yield return null;
            var b = Boat.I; var boat = b != null ? b.transform.position : cove.Berth; boat.y = 0.4f; pc.LookAtPoint(boat);
            Survey(stand, Vector3.right, 20f);
            var starboard = new Vector3(cove.Right.x, 0f, cove.Right.y); var outward = new Vector3(cove.outward.x, 0f, cove.outward.y);
            var y = You.At(stand, boat); y.Eyes(true).Look(boat); y.Feel(Mood.Shy);
            Puppet Put(string who, float x, float along, Mood m) { var p = Cast(who); if (p == null) return null; p.At(Dock(x, along), stand).Feel(m).Look(y); return p; }
            var til = Put("Tilda", 0.55f, 16f, Mood.Proud); var net = Put("Nettie", 0.95f, 13.1f, Mood.Excited); var nib = Put("Nib", 0.15f, 13.2f, Mood.Shy); var fen = Put("Fen", -0.4f, 17.2f, Mood.Happy); var jun = Put("Juniper", -0.55f, 15.4f, Mood.Happy); var mar = Put("Marlow", 0.5f, 11.9f, Mood.Happy); var bar = Put("Barnaby", -0.5f, 11.3f, Mood.Happy);
            side = starboard;

            // in the dark, with only their voices
            cs.LidsTo(1f, 0f).MoveNext(); cs.Dark(0f); cs.Look(y.Face, boat + Vector3.up * 0.7f, 58f, Vector3.zero); cs.Hand = 0.8f; cs.Blur = 0.5f; AudioHub.Play(AudioHub.Waves, 0.4f, 1.1f);
            yield return new WaitForSeconds(0.5f);
            Cutscene.Sfx("sfx_giggle", 0.5f);
            yield return cs.Say(L("Nettie", "No peeking! Nib, are those eyes shut?"), L("Nib", "...shut."));
            cs.Score("cue_boat", 0.7f); yield return cs.Hold(0.9f);
            yield return cs.Say(L("Nettie", "One... two... three. LOOK!"));
            yield return cs.Until(3.35f);
            yield return cs.OpenEyes(1.7f); y.Eyes(false);
            yield return cs.Hold(0.9f);
            // there she is
            var bow = b != null ? b.transform.forward : outward; var beam = b != null ? b.transform.right : starboard; if (Vector3.Dot(beam, starboard) < 0f) beam = -beam;
            y.Feel(Mood.Excited); foreach (var p in Puppet.All) { p.Hop(0.3f); p.Look(boat + Vector3.up); if (p != y) p.Do(Gest.ArmsUp, 3f); } Cutscene.Sfx("sfx_cheer", 0.7f, 1f, AudioHub.Fanfare); FxLibrary.Sparkle(boat + Vector3.up * 1.6f, 2f);
            cs.Look(boat + bow * 3.4f + beam * 1.7f + Vector3.up * 0.55f, boat + bow * 0.7f + Vector3.up * 0.9f, 50f); cs.Move(boat + beam * 7.4f + bow * 2.4f + Vector3.up * 2.5f, boat + Vector3.up * 1.1f - beam * 1.1f, 46f, 5.2f); cs.Blur = 0.35f; cs.Hand = 0.2f; cs.Lit(null);
            yield return cs.Hold(5f);
            y.Do(Gest.Gasp, 1.5f); Close(cs, y, boat, 1.1f); yield return cs.Hold(1.5f);
            y.Feel(Mood.Happy).Do(Gest.Heart, 2.4f); yield return cs.Hold(1.7f);
            foreach (var p in Puppet.All) if (p != y) p.Feel(p == nib ? Mood.Shy : Mood.Happy);

            framed = null; partner = "Tilda"; y.Look(til);
            yield return Talk(cs,
                L("Tilda", "She's yours. Don't cry on the varnish, it's still wet. We all did a bit. You can tell which bit was Nib.").M(Mood.Proud).G(Gest.Hips),
                L("Tilda", "Go on, then. Before I think of something else to sand.").M(Mood.Happy).G(Gest.Nod).C(Cutscene.Cut.Close),
                L("Nib", "...I did the wobbly bit.").M(Mood.Shy).G(Gest.Secret).C(Cutscene.Cut.Close));
            y.Do(Gest.Laugh, 1.4f); Close(cs, y, nib.Face); yield return cs.Hold(1.1f);
            // the compass: seen from close by, and the needle already knows
            bar.At(Dock(0.35f, 12.6f), stand).Look(y); mar.At(Dock(-0.6f, 11.6f), stand); net.At(Dock(0.95f, 12.2f), stand); y.Turn(bar.Feet).Look(bar);
            var disc = Compass(); disc.transform.position = Vector3.Lerp(bar.Face, y.Face, 0.5f) + Vector3.down * 0.42f; disc.transform.rotation = Quaternion.Euler(-18f, Quaternion.LookRotation(Flat(y.Face - bar.Face)).eulerAngles.y, 0f);
            partner = "Barnaby"; y.Do(Gest.Offer, 5f);
            yield return Talk(cs, L("Barnaby", "And take my old compass. It won't tell you where to go. But it knows where north is.").M(Mood.Happy).C(Cutscene.Cut.Over));
            var dp = disc.transform.position; cs.Look(dp + side * 0.35f + Vector3.up * 0.95f + Flat(y.Face - dp).normalized * 0.45f, dp, 34f); cs.Lit(() => dp + Vector3.up * 0.2f); cs.Blur = 0.9f; AudioHub.Play(AudioHub.Tick, 0.5f, 1.4f);
            var needle = disc.transform.Find("Needle"); float want = 100f, turn = -160f, v = 0f;
            for (float t = 0f; t < 2.1f; t += Time.deltaTime) { v += ((want - turn) * 26f - v * 3.2f) * Mathf.Min(0.04f, Time.deltaTime); turn += v * Mathf.Min(0.04f, Time.deltaTime); needle.localRotation = Quaternion.Euler(0f, turn, 0f); yield return null; }
            Destroy(disc);
            // and the lamp: the one thing in his life that he is sure of
            framed = null; foreach (var p in Puppet.All) if (p.who == "Barnaby") { p.Look(DockLantern.At); Close(cs, p, DockLantern.At, 0.8f); } yield return cs.Hold(0.4f); yield return cs.Say(L("Barnaby", "And if you're late, look for the lantern. My gran hung it up for one late boat. He found it. That's how there's a me.").M(Mood.Happy).G(Gest.Point, DockLantern.At));
            foreach (var p in Puppet.All) p.Look(DockLantern.At); LampShot(cs, outward, starboard); yield return cs.Hold(1.7f);
            // Fen has seen it. Everybody looks out, and nobody says anything for a moment
            var far = stand + outward * 60f + Vector3.up * 4f; partner = "Fen"; framed = null;
            yield return Talk(cs, L("Fen", "If you go past Parrot Isle, you'll have to tell me what's there. I've been making it up.").M(Mood.Worried).G(Gest.Point, far));
            foreach (var p in Puppet.All) p.Look(far);
            cs.Look(stand + starboard * 5.4f - outward * 4.6f + Vector3.up * 1.5f, stand + outward * 7f + starboard * 0.6f + Vector3.up * 1.2f, 46f, outward * 0.3f); cs.Lit(null); cs.Blur = 0.25f; yield return cs.Hold(2.3f);
            partner = "Tilda"; framed = null; til.Feel(Mood.Happy);
            yield return Talk(cs, L("Tilda", "Keep the morning sun on your nose and you'll bump into Parrot Isle. Bram's there. Big fellow. Tell him I said hello.").M(Mood.Happy).G(Gest.Nod),
                L("Tilda", "And when you find Sol, don't rush him. He was halfway through a sentence when I met him. I think he still is.").M(Mood.Happy).C(Cutscene.Cut.Close));
            y.Feel(Mood.Proud).Look(far); y.Turn(far); foreach (var p in Puppet.All) if (p != y) p.Do(Gest.Wave, 3f);
            Hero(cs, y, far); yield return cs.Hold(2.4f);
            yield return cs.FadeTo(1f, 0.7f, Cutscene.Night);
            Puppet.ReleaseAll(); cs.LookOff(); framed = null; moved_ = false; pc.LookAtPoint(boat);
        }

        /// Barnaby's old compass.
        static GameObject Compass()
        {
            var g = new GameObject("Compass"); var brass = new Color(0.93f, 0.7f, 0.28f);
            PropKit.Part(g.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.3f, 0.03f, 0.3f), Vector3.zero, brass);
            PropKit.Part(g.transform, PrimitiveType.Cylinder, Vector3.up * 0.024f, new Vector3(0.25f, 0.012f, 0.25f), Vector3.zero, Palette.Cream, false);
            for (int i = 0; i < 4; i++) PropKit.Part(g.transform, PrimitiveType.Cube, Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.1f + Vector3.up * 0.038f, new Vector3(0.012f, 0.004f, 0.03f), new Vector3(0f, i * 90f, 0f), Palette.Ink, false);
            var n = new GameObject("Needle").transform; n.SetParent(g.transform, false); n.localPosition = Vector3.up * 0.046f;
            PropKit.Part(n, PrimitiveType.Cube, Vector3.forward * 0.045f, new Vector3(0.02f, 0.008f, 0.09f), Vector3.zero, Palette.Roof, false); PropKit.Part(n, PrimitiveType.Cube, Vector3.back * 0.045f, new Vector3(0.02f, 0.008f, 0.09f), Vector3.zero, Palette.Ink, false); PropKit.Part(n, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.03f, Vector3.zero, brass, false);
            return g;
        }
    }
}
