using UnityEngine;

namespace LanternCove
{
    /// One fish, one idea. A habit sits beside the usual fight (FishingController.Fight.cs) and is asked at a few points:
    /// what it does next, how well you hold it, how the line feels, how fast it comes in and where it swims.
    /// Nothing is ever written: you see it, hear it and feel it. No habit can lose the fish by itself, and each one also gives
    /// way to plain patience, only slower. Bosses, legends and story fish have none.
    public partial class FishingController
    {
        Habit habit;
        /// How many little friends came up with the last catch (Static Sprat).
        int friends;

        static Habit HabitOf(string name) => name switch
        {
            "Pebble Perch" => new UnderDock(), "Ruby Piranha" => new Snaps(), "Woolly Cod" => new Soaks(), "Camel Carp" => new SitsDown(), "Soda Swordtail" => new Fizzy(),
            "Anchor Grouper" => new Anchor(), "Pillow Puffer" => new Balloon(), "Static Sprat" => new Sticky(), "Copper Catfish" => new Metal(), "Thunder Pike" => new Thunder(), "Storm Marlin" => new RunsAlong(),
            _ => CakeHabit(name)
        };

        void StartHabit()
        {
            habit?.End(); friends = 0;
            habit = HookedLegend != null || worm != null || Hooked.junk || AutoFight ? null : HabitOf(Hooked.name);
            if (habit != null) habit.f = this;
        }

        abstract class Habit
        {
            public FishingController f;
            /// Your feet are free. The view is not held to the fish.
            public virtual bool Feet => false;
            public virtual bool Loose => false;
            /// It is about to make this move: another one, or the same with a twist.
            public virtual void Next(ref FishMove m, ref float len) { }
            /// Once a frame before the line is worked out. Gives back how well you hold it, 0..1.
            public virtual float Hold(float hold, bool held, float dt) => hold;
            public virtual void Line(ref float want, bool reel) { }
            public virtual float Rate(float rate, bool reel) => rate;
            public virtual Vector3 Swim(Vector3 p, float dt) => p;
            /// True: it draws its own jump.
            public virtual bool Leap(float dt) => false;
            public virtual void Landed(GameObject fish) { }
            public virtual void End() { }

            // the view swung from one side to the other: a good shake of the rod
            float swung;
            protected bool Swing()
            {
                float x = f.Lean.x; if (Mathf.Abs(x) < 0.32f) return false; float s = Mathf.Sign(x);
                if (s == swung) return false; bool first = swung == 0f; swung = s; if (!first) f.rodKick = 1f; return !first;
            }
            protected void Still() => swung = 0f;
            protected Vector3 You => PlayerController.I != null ? PlayerController.I.transform.position : f.view.position;
            protected Vector3 Middle => Vector3.Lerp(f.castTo, f.shorePoint, f.Progress);
            /// Sideways as you see it: to the right of the fish.
            protected Vector3 Right { get { var d = Vector3.ProjectOnPlane(Middle - You, Vector3.up).normalized; return Vector3.Cross(Vector3.up, d); } }
            protected static bool Wet(Vector3 p, float deep) => Island.WaterAt(p.x, p.z, out float l) != WaterZone.None && l - Island.Height(p.x, p.z) > deep;
        }

        // ------------------------------------------------------------------ the ones that hold on to something

        /// It gets to a spot and will not leave it. The line stands still and hums until you work it loose.
        abstract class Clings : Habit
        {
            protected bool on; protected Vector3 spot; protected float work, mine, ache; bool going; float k, knock; int times;
            /// Where it wants to go, if it does this time.
            protected abstract bool Wants(ref FishMove m, ref float len, int times);
            /// How much looser this frame made it (1 is free).
            protected abstract float Work(bool held, float dt);
            protected abstract void Grab(); protected abstract void Free();
            protected virtual float Patience => 4.5f;

            public override void Next(ref FishMove m, ref float len) { going = false; if (times < 3 && Wants(ref m, ref len, times)) { going = true; f.turned = true; f.chain = 0; } }
            public override float Hold(float hold, bool held, float dt)
            {
                if (f.Tired) { if (on) { on = false; Free(); } going = false; }
                else if (going && f.moveT > f.moveFor * 0.9f) { going = false; on = true; times++; work = mine = 0f; Still(); f.Rest(99f); Grab(); }
                if (!on) return hold;
                // a plain steady pull does it as well, it only takes longer
                float was = work, w = Work(held, dt); mine += w; work += w + (held ? dt / Patience : 0f); ache += dt;
                if (work - was > 0.15f) { AudioHub.Play(AudioHub.Thud, 0.35f, 1.1f + work * 0.5f); FxLibrary.Splash(f.bobber.position, 0.35f); PlayerController.Shake(0.05f); }
                if ((knock -= dt) <= 0f && held) { knock = 0.5f; AudioHub.Play(AudioHub.Tick, 0.4f, 0.5f + work * 0.4f); }
                if (work >= 1f) { on = false; f.Stamina = Mathf.Max(0.02f, f.Stamina - 0.22f); if (mine > 0.3f) f.met = true; f.Rest(1.1f); FxLibrary.Splash(f.bobber.position, 1.1f); PlayerController.Shake(0.12f); Free(); }
                return hold;
            }
            public override void Line(ref float want, bool reel) { if (on) want = reel ? 0.72f + 0.06f * Mathf.Sin(ache * 9f) : 0.32f; }
            public override float Rate(float rate, bool reel) => on ? 0f : rate;
            public override Vector3 Swim(Vector3 p, float dt)
            {
                k = Mathf.MoveTowards(k, on ? 1f : going ? 0.8f * Mathf.Clamp01(f.moveT / Mathf.Max(0.1f, f.moveFor)) : 0f, dt * 2.2f); if (k <= 0f) return p;
                var q = spot; q.y = p.y; if (on) q += Right * (Mathf.Sin(ache * 17f) * 0.05f);
                return Vector3.Lerp(p, q, k * k * (3f - 2f * k));
            }
        }

        /// Pebble Perch: straight under the planks. Pull it out again on the side it came from.
        class UnderDock : Clings
        {
            float dir;
            protected override float Patience => 3f;
            protected override bool Wants(ref FishMove m, ref float len, int times)
            {
                if (times > 1 || times == 1 && Random.value < 0.4f || !Planks(out spot)) return false;
                dir = Vector3.Dot(spot - Middle, Right) >= 0f ? 1f : -1f; m = dir > 0f ? FishMove.Right : FishMove.Left; len = 1.5f; return true;
            }
            /// The dock you stand on or the one beside the line: the nearest spot below its middle.
            bool Planks(out Vector3 at)
            {
                at = default; var a = Middle; BoxCollider deck = null;
                for (int i = 0; i < 7 && deck == null; i++)
                {
                    var p = i == 0 ? You : a + Right * ((i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 2.2f);
                    if (Physics.Raycast(new Vector3(p.x, a.y + 3.2f, p.z), Vector3.down, out var hit, 3.4f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.name == "Dock") deck = hit.collider as BoxCollider;
                }
                if (deck == null) return false;
                var l = deck.transform.InverseTransformPoint(a); float half = deck.size.z * 0.5f - 0.6f;
                l = new Vector3(0f, 0f, Mathf.Clamp(l.z, deck.center.z - half, deck.center.z + half)); at = deck.transform.TransformPoint(l); at.y = a.y;
                return (at - a).magnitude < 9f && Wet(at, 0.3f);
            }
            protected override float Work(bool held, float dt) => Mathf.Clamp01(-f.Lean.x * dir) * dt * 2f;
            protected override void Grab() { AudioHub.Play(AudioHub.Thud, 0.6f, 1.25f); FxLibrary.Ripple(f.bobber.position, 1.6f); }
            protected override void Free() => AudioHub.Play(AudioHub.Plop, 0.7f, 1.1f);
        }

        /// Copper Catfish: swims to the nearest metal and hugs it. Shake it off with the rod, left and right.
        class Metal : Clings
        {
            float buzz;
            protected override bool Wants(ref FishMove m, ref float len, int times)
            {
                if (times > 0 && Random.value < 0.45f || !SeaMetal.Near(Middle, You, out spot)) return false;
                m = Vector3.Dot(spot - Middle, Right) >= 0f ? FishMove.Right : FishMove.Left; len = 1.5f; return true;
            }
            protected override float Work(bool held, float dt)
            {
                if ((buzz -= dt) <= 0f) { buzz = Random.Range(0.5f, 0.9f); var p = f.bobber.position; VoltSky.Arc(p + Vector3.up * 0.1f, p + new Vector3(Random.Range(-0.6f, 0.6f), 0.45f, Random.Range(-0.6f, 0.6f)), 0.025f); }
                return Swing() ? 0.34f : 0f;
            }
            protected override void Grab() { SeaMetal.Ring(spot, 1f); VoltSky.Sparks(f.bobber.position, 9, 3.5f); PlayerController.Shake(0.12f); }
            protected override void Free() { SeaMetal.Ring(spot, 0.5f); VoltSky.Sparks(f.bobber.position, 5, 3f); }
        }

        /// Anchor Grouper: sinks and digs itself in. Rock it out.
        class Anchor : Clings
        {
            protected override bool Wants(ref FishMove m, ref float len, int times)
            {
                if (m != FishMove.Dive && (times > 0 || Random.value < 0.4f)) return false;
                m = FishMove.Dive; len = 1.3f; spot = Middle; return true;
            }
            protected override float Work(bool held, float dt) => Swing() ? 0.34f : 0f;
            protected override void Grab() { AudioHub.Play(AudioHub.Thud, 0.9f, 0.55f); PlayerController.Shake(0.2f); }
            protected override void Free() => AudioHub.Play(AudioHub.Plop, 0.9f, 0.6f);
            public override Vector3 Swim(Vector3 p, float dt) { p = base.Swim(p, dt); if (on) p.y -= 0.9f; return p; }
        }

        /// Camel Carp: sits down and has had enough. Lean to one side and it gets up, and then it trots along.
        class SitsDown : Clings
        {
            protected override float Patience => 3.5f;
            protected override bool Wants(ref FishMove m, ref float len, int times) { if (times > 0 && Random.value < 0.5f) return false; m = FishMove.Dive; len = 0.7f; spot = Middle; return true; }
            protected override float Work(bool held, float dt) => held ? Mathf.InverseLerp(0.3f, 0.7f, Mathf.Abs(f.Lean.x)) * dt * 1.7f : 0f;
            protected override void Grab() { AudioHub.Play(AudioHub.Thud, 0.6f, 0.75f); FxLibrary.Ripple(f.bobber.position, 2f); }
            protected override void Free() { AudioHub.Play(AudioHub.Plop, 0.6f, 0.8f); f.Move = FishMove.TurnIn; f.moveT = 0f; f.moveFor = 1.4f; }
        }

        // ------------------------------------------------------------------ the ones with a trick

        /// Ruby Piranha: after two runs it turns and comes for you. Reel, or it spits the slack out and is off again.
        class Snaps : Habit
        {
            int n; bool coming; float took, chop;
            public override void Next(ref FishMove m, ref float len)
            {
                if (coming) { coming = false; m = took < 0.5f ? FishMove.Leap : m; if (took < 0.5f) { len = 1.05f; f.leaped = false; f.Progress = Mathf.Max(0f, f.Progress - 0.08f); } return; }
                if (++n % 3 != 0) return; coming = true; took = 0f; m = FishMove.TurnIn; len = 1.25f;
            }
            public override float Hold(float hold, bool held, float dt)
            {
                if (!coming || f.Move != FishMove.TurnIn) return hold;
                if (held) took += dt; if ((chop -= dt) <= 0f) { chop = 0.13f; AudioHub.Play(AudioHub.Tick, 0.4f, 1.7f); FxLibrary.Splash(f.bobber.position, 0.3f); }
                return hold;
            }
        }

        /// Woolly Cod: soaks itself full and gets heavy while you drag it. Let the line go loose for a moment and it shakes itself dry.
        class Soaks : Habit
        {
            float wet, drip;
            public override float Hold(float hold, bool held, float dt)
            {
                if (held && !f.Tired) wet = Mathf.Min(1f, wet + dt * 0.42f);
                else if (wet > 0f)
                {
                    wet = Mathf.Max(0f, wet - dt * 2f);
                    if ((drip -= dt) <= 0f) { drip = 0.09f; FxLibrary.Splash(f.bobber.position, 0.5f); AudioHub.Play(AudioHub.Splash, 0.2f, 1.7f); }
                }
                return hold;
            }
            public override void Line(ref float want, bool reel) { if (reel && !f.Tired) want += 0.14f * wet; }
            public override float Rate(float rate, bool reel) => rate > 0f ? rate * (1.2f - 0.85f * wet) : rate;
            public override Vector3 Swim(Vector3 p, float dt) { p.y -= wet * 0.45f; return p; }
        }

        /// Soda Swordtail: shake it and it goes off like a bottle, out of the water and a good way towards you.
        class Fizzy : Habit
        {
            float fizz, hiss, u = -1f; int pops; Vector3 from, to;
            public override float Hold(float hold, bool held, float dt)
            {
                if (u >= 0f) return hold;
                if (f.Move == FishMove.Leap && f.leaped && pops == 0) fizz = Mathf.Max(fizz, 0.35f);      // its own jump shows what is in there
                if (Swing() && !f.Tired) { fizz += 0.27f; AudioHub.Play(AudioHub.Plop, 0.35f, 1.1f + fizz * 0.7f); FxLibrary.Splash(f.bobber.position, 0.3f + fizz * 0.5f); }
                fizz = Mathf.Max(0f, fizz - dt * 0.1f);
                if (fizz > 0.2f && (hiss -= dt) <= 0f) { hiss = 0.3f - 0.2f * Mathf.Min(1f, fizz); FxLibrary.Ripple(f.bobber.position, 0.5f + fizz); FxLibrary.Sparkle(f.bobber.position, 0.15f); }
                if (fizz >= 1f && pops < 2 && !f.LeapAirborne) Pop();
                return hold;
            }
            void Pop()
            {
                pops++; fizz = 0f; u = 0f; f.met = true; from = f.bobber.position; f.Rest(1.6f); f.StartLeapVisual();
                float p = Mathf.Min(0.84f, f.Progress + 0.24f); to = Vector3.Lerp(f.castTo, f.shorePoint, p); f.Stamina = Mathf.Max(0.02f, f.Stamina - 0.3f);
                AudioHub.Play(AudioHub.Whoosh, 0.7f, 1.4f); AudioHub.Play(AudioHub.Snap, 0.4f, 1.7f); FxLibrary.Splash(from, 2.2f); PlayerController.Shake(0.2f);
            }
            public override bool Leap(float dt)
            {
                if (u < 0f) return false; if (f.leapFish == null) { u = -1f; return false; }
                u += dt / 1.05f; var t = f.leapFish.transform;
                if (u >= 1f)
                {
                    u = -1f; f.Progress = Mathf.Max(f.Progress, Mathf.Min(0.84f, f.Progress + 0.24f)); FxLibrary.Splash(t.position, 1.4f); AudioHub.Play(AudioHub.Splash, 0.7f, 1.1f);
                    Destroy(f.leapFish); f.leapFish = null; f.Rest(0.8f); return true;
                }
                var p = Vector3.Lerp(from, to, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 3.6f); var d = p - t.position; t.position = p;
                if (d.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(0f, 0f, u * 900f);
                if (u < 0.55f && (hiss -= dt) <= 0f) { hiss = 0.06f; FxLibrary.Water(p, 2); }
                return true;
            }
        }

        /// Pillow Puffer: a hard pull makes it swallow air, and a ball will not come through the water. Ease off and it whistles itself thin.
        class Balloon : Habit
        {
            float air, toot; bool full; GameObject ball;
            public override float Hold(float hold, bool held, float dt)
            {
                air = Mathf.Clamp01(air + (f.Tired ? -1f : held && !full ? 0.4f : held ? -0.12f : -1f) * dt);
                if (!full && air >= 1f) { full = true; AudioHub.Play(AudioHub.Plop, 0.8f, 0.6f); FxLibrary.Ripple(f.bobber.position, 2.4f); }
                else if (full && air < 0.25f) { full = false; if (!held) f.met = true; f.Stamina = Mathf.Max(0.02f, f.Stamina - 0.12f); }
                if (full && !held && (toot -= dt) <= 0f) { toot = 0.1f; AudioHub.Play(AudioHub.Whoosh, 0.22f, 2f - air * 0.7f); FxLibrary.Splash(f.bobber.position, 0.2f); }
                return hold;
            }
            public override void Line(ref float want, bool reel) { if (full && reel) want = Mathf.Max(want, 0.8f); }
            public override float Rate(float rate, bool reel) => full && rate > 0f ? rate * 0.15f : rate;
            public override Vector3 Swim(Vector3 p, float dt)
            {
                bool show = air > 0.3f && !f.LeapAirborne;
                if (show && ball == null) ball = f.BuildFish(f.Hooked, f.HookedGolden, f.hookLook, f.HookedUnknown && !f.HookedGolden);
                if (ball == null) return p; if (!show) { Destroy(ball); ball = null; return p; }
                float s = Mathf.Lerp(0.5f, 1.5f, air), t = Time.time; ball.transform.localScale = Vector3.one * s;
                ball.transform.position = f.bobber.position + new Vector3(0f, (air - 0.65f) * 0.6f + f.FishDepth * 1.1f + Mathf.Sin(t * 5f) * 0.05f, 0f); ball.transform.rotation = Quaternion.Euler(Mathf.Sin(t * 3f) * 12f, t * (full ? 60f : 25f), 0f);
                return p;
            }
            public override void End() { if (ball != null) Destroy(ball); ball = null; }
        }

        /// Static Sprat: its friends stick to it. Pull smoothly and a whole bunch comes up; a hard jerk shakes them off again.
        class Sticky : Habit
        {
            const int Most = 4;
            readonly GameObject[] pals = new GameObject[Most]; readonly Vector3[] at = new Vector3[Most]; float wait = 1f, zap, shy;
            public override float Hold(float hold, bool held, float dt)
            {
                shy -= dt;
                if (held && f.Tension < 0.74f && (wait -= dt) <= 0f && f.friends < Most)
                {
                    int i = f.friends++; wait = 1.05f; at[i] = f.bobber.position + new Vector3(Random.Range(-1.4f, 1.4f), 0f, Random.Range(-1.4f, 1.4f)); pals[i] = f.BuildFish(f.Hooked, false, f.hookLook + i + 1, f.HookedUnknown);
                    pals[i].transform.localScale = Vector3.one * 0.7f; pals[i].transform.position = at[i];
                    FxLibrary.Splash(at[i], 0.4f); VoltSky.Arc(at[i] + Vector3.up * 0.1f, f.bobber.position + Vector3.up * 0.1f, 0.03f); Cutscene.Sfx("sfx_spark", 0.35f, 1.1f + 0.12f * i, AudioHub.Tick);
                }
                else if (f.Tension > 0.86f && f.friends > 0 && shy <= 0f)
                {
                    int i = --f.friends; shy = 0.45f; wait = 1.2f; if (pals[i] != null) { FxLibrary.Splash(pals[i].transform.position, 0.6f); Destroy(pals[i]); pals[i] = null; }
                    AudioHub.Play(AudioHub.Plop, 0.45f, 1.5f);
                }
                return hold;
            }
            public override Vector3 Swim(Vector3 p, float dt)
            {
                if ((zap -= dt) <= 0f && f.friends > 0) { zap = Random.Range(0.35f, 0.8f); int i = Random.Range(0, f.friends); VoltSky.Arc(at[i] + Vector3.up * 0.12f, p + Vector3.up * 0.12f, 0.022f); }
                // a wet string of pearls: each one hangs on to the one before it
                var ahead = p; float t = Time.time * 9f;
                for (int i = 0; i < f.friends; i++)
                {
                    var d = at[i] - ahead; d.y = 0f; float m = d.magnitude; var to = ahead + (m > 0.01f ? d / m : Vector3.right) * Mathf.Min(m, 0.42f); to.y = p.y; at[i] = Vector3.Lerp(at[i], to, 1f - Mathf.Exp(-9f * dt));
                    if (pals[i] != null) { var q = at[i] + Vector3.up * (0.03f + 0.09f * Mathf.Abs(Mathf.Sin(t + i * 1.3f))); pals[i].transform.position = q; pals[i].transform.rotation = Quaternion.LookRotation(ahead - at[i] + Vector3.up * 0.01f) * Quaternion.Euler(0f, Mathf.Sin(t * 2f + i) * 20f, 0f); }
                    ahead = at[i];
                }
                return p;
            }
            public override void Landed(GameObject fish)
            {
                if (f.friends == 0) return;
                for (int i = 0; i < f.friends; i++)
                {
                    var g = f.BuildFish(f.Hooked, false, f.hookLook + i + 1); g.transform.SetParent(fish.transform, false); float side = i % 2 == 0 ? 1f : -1f;
                    g.transform.localPosition = new Vector3(side * 0.09f, -0.05f - 0.03f * i, -0.13f - 0.08f * i); g.transform.localRotation = Quaternion.Euler(-14f + i * 9f, side * (24f + 8f * i), side * 20f); g.transform.localScale = Vector3.one * 0.6f;
                }
                GameLoop.I?.AddBonus(f.friends * System.Math.Max(1L, f.Hooked.Price / 5)); AudioHub.Play(AudioHub.Coin, 0.4f, 1.3f);
            }
            public override void End() { for (int i = 0; i < Most; i++) if (pals[i] != null) { Destroy(pals[i]); pals[i] = null; } }
        }

        // ------------------------------------------------------------------ the big ones of Thunder Isle

        /// Thunder Pike: lightning far out over the sea, and it holds its breath. When the thunder gets here, it bolts.
        class Thunder : Habit
        {
            bool waits, bolts; FishMove way; int n; float before;
            public override void Next(ref FishMove m, ref float len)
            {
                if (bolts) { bolts = false; f.power = before; }
                if (waits)
                {
                    waits = false; bolts = true; m = way; len = 2f; before = f.power; f.power = Mathf.Min(1.5f, before + 0.25f);
                    AudioHub.Play(AudioHub.Whoosh, 0.6f, 0.8f); FxLibrary.Splash(f.bobber.position, 1.6f); PlayerController.Shake(0.2f); return;
                }
                if (!IsSide(m) || VoltSky.I == null || VoltSky.Quiet || n++ > 0 && Random.value < 0.35f) return;
                way = m; waits = true;
                // out over open water behind the fish, so far that the thunder needs a good second and a half
                var c = Isles.Here.Centre3; var d = Vector3.ProjectOnPlane(f.castTo - c, Vector3.up).normalized; var p = f.castTo + Quaternion.AngleAxis(Random.Range(-12f, 12f), Vector3.up) * d * Random.Range(265f, 340f); p.y = 0f;
                VoltSky.Strike(p, 1.6f);
                m = FishMove.Rest; len = (0.06f + Vector3.Distance(f.view.position, p) / 190f) * (1f - (Tackle.I != null ? Tackle.I.Slow : 0f));
            }
            /// While it listens it already points the way it will go.
            public override Vector3 Swim(Vector3 p, float dt) => waits && !f.Tired ? p + Right * ((way == FishMove.Right ? 0.7f : -0.7f) * Mathf.Clamp01(f.moveT * 2f) + Mathf.Sin(Time.time * 45f) * 0.03f) : p;
            public override float Hold(float hold, bool held, float dt) { if (f.Tired) { waits = false; if (bolts) { bolts = false; f.power = before; } } return hold; }
        }

        /// Storm Marlin: too strong to stand still for. It runs along the shore and you run with it.
        class RunsAlong : Habit
        {
            bool runs; Vector3 home, homeShore, way, castWas, youWere, shore; float look, foam, lag; bool kept;
            bool OnFoot => (Boat.I == null || !Boat.I.Aboard) && PlayerController.I != null && !PlayerController.I.Swimming;
            public override bool Feet => OnFoot || PlayerController.I != null && PlayerController.I.Swimming && kept;
            public override bool Loose => OnFoot;
            void Keep() { if (kept) return; kept = true; home = f.castTo; homeShore = shore = f.shorePoint; }
            public override void Next(ref FishMove m, ref float len)
            {
                Keep(); runs = false; if (!IsSide(m) || !OnFoot) return;
                var r = Right; var d = m == FishMove.Right ? r : -r; if (!Wet(f.castTo + d * 5f, 0.6f)) { d = -d; m = m == FishMove.Right ? FishMove.Left : FishMove.Right; if (!Wet(f.castTo + d * 5f, 0.6f)) return; }
                runs = true; way = d; castWas = f.castTo; youWere = You; lag = 0f; len = 2.6f;
            }
            public override float Hold(float hold, bool held, float dt)
            {
                if (!kept) return hold;
                if (Swam) runs = false;
                if ((look -= dt) <= 0f) { look = 0.2f; shore = f.FindShorePoint(); }
                f.shorePoint = Vector3.MoveTowards(f.shorePoint, shore, dt * 12f);
                if (!runs || f.Tired || !IsSide(f.Move)) return hold;
                if (f.moveT > 0.25f)
                {
                    var to = f.castTo + way * (4.6f * Mathf.Min(1.2f, f.power) * dt);
                    if (Wet(to + way * 1.5f, 0.6f)) f.castTo = to; else { runs = false; f.moveT = f.moveFor; return hold; }      // no more water that way
                    if ((foam -= dt) <= 0f) { foam = 0.12f; FxLibrary.Splash(f.bobber.position, 0.7f); }
                }
                // how far it has got ahead of you
                lag = Vector3.Dot(f.castTo - castWas - (You - youWere), way); float keep = 1f - Mathf.InverseLerp(1.6f, 5f, lag);
                // it drags you a step along on dry land
                if (lag > 1.6f && Island.WaterAt(You.x + way.x * 1.5f, You.z + way.z * 1.5f, out _) == WaterZone.None) PlayerController.I.Slide(way * (1.3f * dt));
                return keep * Mathf.Lerp(0.75f, 1f, hold);
            }
            bool Swam => PlayerController.I != null && PlayerController.I.Swimming;
            public override void Line(ref float want, bool reel) { if (runs && IsSide(f.Move) && !f.Tired) want += 0.12f * Mathf.InverseLerp(3f, 8f, lag); }
            public override void End() { if (kept) { f.castTo = home; f.shorePoint = homeShore; } kept = runs = false; }
        }
    }
}
