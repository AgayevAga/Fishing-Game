using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Little things people do while nobody asks anything of them.
    public enum Idle { None, Shade, Stretch, Scratch, Think, Sway, Rub, Dust, Yawn, Count, Fan, Blow, Tap, Collar, Behind, Poke, Hug, Plane, Clap, Conduct, Peek, Belly, Flex, Sneeze, LookUp, Heels, Kick, Huff, Nose, Hands, Brow, Listen, Glance }

    /// How somebody moves, whatever they do: quick or slow, light or heavy.
    public class Manner
    {
        public float tempo = 1f, bounce = 1f, sway = 1f, swing = 1f, breath = 1f, stoop; public Gest hello = Gest.Wave;
        static readonly Dictionary<string, Manner> all = new Dictionary<string, Manner>
        {
            ["Fen"] = M(.78f, .7f, .9f, .8f, .85f, 3f, Gest.Nod), ["Marlow"] = M(1.05f, 1f, .8f, 1.2f, 1f, -2f, Gest.Salute), ["Juniper"] = M(1.1f, 1.2f, 1.2f, 1.1f), ["Tilda"] = M(1.05f, .9f, .8f, 1.1f), ["Olga"] = M(.8f, .8f, 1.5f, .8f, 1.2f), ["Nettie"] = M(1.35f, 1.5f, 1.1f, 1.4f, 1.3f, 0f, Gest.ArmsUp), ["Nib"] = M(1.1f, 1f, .8f, .7f, 1.2f, 3f),
            ["Pearl"] = M(.95f, .9f, 1.2f, .9f, 1f, -3f), ["Bram"] = M(.72f, 1.1f, 1.7f, 1.2f, 1.2f, 2f, Gest.ArmsUp), ["Lulu"] = M(1.25f, 1.5f, 1.3f, 1.3f, 1.1f, 0f, Gest.ArmsUp), ["Sol"] = M(.5f, .5f, 1.1f, .5f, .6f, 5f, Gest.Nod), ["Kiki"] = M(1.4f, 1.6f, 1.2f, 1.4f, 1.3f), ["Mango"] = M(1.15f, 1.2f, 1.3f, 1.2f, 1f, -4f, Gest.Bow), ["Sigrid"] = M(.92f, 1f, 1.3f, 1.3f, 1.1f, -3f, Gest.Salute),
            ["Yuki"] = M(1.15f, 1.2f, .9f, .9f, 1.2f, 1f), ["Halvar"] = M(.8f, .7f, 1f, .6f, .9f, 2f, Gest.Bow), ["Pim"] = M(1.3f, 1.4f, 1.8f, 1f, 1.3f), ["Pom"] = M(1.35f, 1.5f, 1.8f, 1f, 1.3f, 0f, Gest.ArmsUp), ["Zahra"] = M(.88f, .8f, 1.4f, .8f, .9f, -2f), ["Tarik"] = M(.95f, 1f, 1.1f, 1.1f, 1f, -2f), ["Morrow"] = M(.75f, .7f, .8f, .5f, .8f, 6f, Gest.Nod), ["Suds"] = M(.8f, .9f, 1.5f, .9f, 1.1f, 3f), ["Blip"] = M(1.45f, 1.7f, 1.2f, 1.4f, 1.4f, 0f, Gest.ArmsUp), ["Fizz"] = M(1.2f, 1f, .9f, .8f, 1.3f, 4f),
            ["Otto"] = M(.85f, .8f, 1.2f, .8f, .9f, 2f, Gest.Nod), ["Marina"] = M(.95f, 1f, 1.3f, .9f, 1f), ["Finn"] = M(1.3f, 1.4f, 1.1f, 1.3f, 1.2f, -2f, Gest.Salute),
            ["Dorsa"] = M(.68f, .6f, 1.1f, .6f, .75f, 5f, Gest.Nod), ["Ori"] = M(1.4f, 1.2f, .9f, 1.1f, 1.5f, 1f), ["Coral"] = M(1.05f, 1.1f, 1.2f, 1f), ["Bosun"] = M(.8f, .8f, 1.5f, 1f, 1f, -4f, Gest.Salute), ["Pip"] = M(1.35f, 1.5f, 1.2f, 1.4f, 1.3f, 0f, Gest.ArmsUp), ["Dot"] = M(1.25f, 1.3f, 1f, 1f, 1.2f), ["Madam Sepia"] = M(.8f, .6f, 1.7f, .7f, .9f, -5f, Gest.Bow), ["Sepia"] = M(.8f, .6f, 1.7f, .7f, .9f, -5f, Gest.Bow), ["Tank"] = M(1.1f, 1.1f, 1.5f, .7f, 1.6f, 3f), ["Quill"] = M(1.2f, 1f, .8f, 1f, 1f, 1f, Gest.Salute),
            ["Rook"] = M(.75f, .7f, .7f, .6f, .8f, 2f, Gest.Nod), ["Nell"] = M(1.05f, 1f, 1.1f, .9f, 1.05f, 3f, Gest.Nod), ["Amber"] = M(1.15f, 1.1f, 1.4f, 1f), ["Wick"] = M(1.2f, 1.3f, .9f, .9f, 1.2f), ["Sable"] = M(.8f, .7f, 1.4f, .7f, .8f, -2f, Gest.Nod), ["Tama"] = M(1.4f, 1.6f, 1.2f, 1.4f, 1.3f, 0f, Gest.ArmsUp),
        };
        static Manner M(float tempo, float bounce, float sway, float swing, float breath = 1f, float stoop = 0f, Gest hello = Gest.Wave) => new Manner { tempo = tempo, bounce = bounce, sway = sway, swing = swing, breath = breath, stoop = stoop, hello = hello };
        public static Manner Of(string who)
        {
            if (who != null && all.TryGetValue(who, out var m)) return m; int h = 7; foreach (char c in who ?? "") h = h * 31 + c; float R(int n) => Mathf.Repeat(Mathf.Sin(h % 997 * 12.99f + n * 78.2f) * 437.5f, 1f); m = who == "You" ? M(1f, 1f, 1f, 1f) : M(.85f + .35f * R(1), .8f + .5f * R(2), .8f + .6f * R(3), .8f + .4f * R(4), .85f + .35f * R(5), R(6) * 4f - 1f); if (who != null) all[who] = m; return m;
        }
    }

    /// Every pose of a paw in one place, for people in scenes (Puppet) and people at home (Villager).
    public static class Poses
    {
        /// A whole body: the paws, and how far the rest leans (degrees), bobs and stretches.
        public struct Body { public Paw l, r; public float lean, chin, yaw, tilt, bob, squash, side, turn; public bool shut; public float open; public float legL, legR, apart, liftL, liftR; }

        static readonly Vector3 In = new Vector3(-1f, -.1f, .12f), Fore = Vector3.forward, Back = Vector3.back, Up = Vector3.up, Down = Vector3.down, Wide = new Vector3(1f, -.45f, -.1f), Low = new Vector3(.55f, -1f, -.15f);
        static float S(float a) => Mathf.Sin(a);

        public static Paw Hang(float t, float seed = 0f) => new Paw(.375f + S(t * 1.9f) * .006f, .468f, .075f + S(t * .8f + seed) * .012f);
        static Paw Hips => new Paw(.27f, .6f, .1f, new Vector3(-1f, -.1f, -.25f), new Vector3(1f, .25f, -.45f), .55f, new Vector3(-.55f, -.35f, .75f)).On();
        /// Folded arms: short thick sleeves do not go over each other, so one lies above the other.
        static Paw FoldT(float up) => new Paw(.0f, .76f + up, .35f, Back, new Vector3(1f, .1f, .1f), .45f, new Vector3(-1f, -.12f, 0f)).On(.6f);
        static Paw FoldB(float up) => new Paw(.01f, .59f + up, .37f, Back, new Vector3(1f, -.45f, .1f), .45f, new Vector3(-1f, .1f, 0f)).On(.6f);
        static Paw Chest(float x, float y = .74f) => new Paw(x, y, .36f, Back, new Vector3(1f, -.6f, .05f), .2f, new Vector3(-1f, .25f, 0f)).On();
        static Paw Behind(float t) => new Paw(.05f, .53f + S(t * 1.3f) * .008f, -.36f, Fore, new Vector3(1f, -.1f, -.5f), .4f).On(.7f);
        /// An open paw, held out: "you see?"
        static Paw Open(float x, float y, float z) => new Paw(x, y, z, new Vector3(-.25f, 1f, .15f), Low, .12f, new Vector3(.25f, .1f, 1f), .7f);

        /// Left for right, for people and moments that do it with the other paw.
        public static void Flip(ref Body b) { (b.l, b.r) = (b.r, b.l); (b.legL, b.legR) = (b.legR, b.legL); (b.liftL, b.liftR) = (b.liftR, b.liftL); b.yaw = -b.yaw; b.tilt = -b.tilt; b.side = -b.side; b.turn = -b.turn; }

        static float Rnd(float n) => Mathf.Repeat(S(n * 12.9898f) * 43758.547f, 1f);
        /// Nobody stands on both feet for long: the weight goes over to one leg, the other goes soft, shoulders and head answer.
        public static void Stand(Manner m, float t, float seed, float still, ref Body b)
        {
            if (still <= 0f) return; float x = t * m.tempo / 4.6f + seed, n = Mathf.Floor(x); float To(float i) => (Mathf.Repeat(i, 2f) < 1f ? 1f : -1f) * (.25f + .75f * Rnd(i + seed)); float at = Mathf.Lerp(.05f, .55f, Rnd(n * 1.7f + seed)), u = Mathf.Clamp01((x - n - at) / .24f), w = Mathf.LerpUnclamped(To(n - 1f), To(n), u * u * (3f - 2f * u) + S(u * Mathf.PI) * S(u * Mathf.PI) * u * .18f) * still;
            float a = Mathf.Abs(w); b.side += w * .021f * m.sway; b.tilt -= w * 3.4f * m.sway; b.turn += w * 3.5f; b.bob -= S(u * Mathf.PI) * .008f * still; if (w > 0f) { b.legL += 9f * a; b.liftL += .006f * a; } else { b.legR += 9f * a; b.liftR += .006f * a; } b.apart += 2.5f * a;
            // the chest fills and the paws rise with it
            float br = S(t * 1.9f * m.breath) * still; b.l.at.y += br * .006f; b.r.at.y += br * .006f; b.chin -= br * .9f; b.lean += m.stoop * still * .7f;
        }

        /// One step of a walk or a run, for the whole body. `phase` in radians, `go` 0..1, `run` 0..1. The leg that carries is under the body, the hips go
        /// over it, the paws come a little after the feet, and the mood says how much of all that there is.
        public static void Step(Manner m, Mood mood, float phase, float go, float run, ref Body b)
        {
            if (go <= .001f && run <= .001f) return; float s = S(phase), c = Mathf.Cos(phase), late = S(phase - .42f), swing = m.swing, hop = m.bounce, chin = 0f, lean = 5f;
            switch (mood)
            {
                case LanternCove.Mood.Happy: swing *= 1.25f; hop *= 1.35f; chin = -3f; lean = 3f; break; case LanternCove.Mood.Excited: swing *= 1.4f; hop *= 1.6f; chin = -4f; break; case LanternCove.Mood.Sad: swing *= .4f; hop *= .45f; chin = 6f; lean = 7f; break; case LanternCove.Mood.Weary: swing *= .5f; hop *= .5f; chin = 6f; lean = 9f; break;
                case LanternCove.Mood.Proud: swing *= 1.2f; chin = -4f; lean = 0f; break; case LanternCove.Mood.Stern: swing *= .9f; hop *= .7f; lean = 7f; break; case LanternCove.Mood.Cold: swing *= .35f; hop *= 1.1f; break; case LanternCove.Mood.Worried: case LanternCove.Mood.Shy: swing *= .55f; hop *= .8f; break;
            }
            float k = Mathf.Max(go, run), up = Mathf.Abs(c), light = up * up * (3f - 2f * up);
            Paw St(float f) => new Paw(.37f - .035f * Mathf.Max(0f, f), .49f + .075f * Mathf.Max(0f, f) + .02f * Mathf.Abs(f), .06f + f * .2f, curl: .45f); Paw Ru(float f) => new Paw(.31f - .06f * Mathf.Max(0f, f), .7f + f * .15f, .13f + f * .27f, elbow: new Vector3(.35f, -.45f, -1f), curl: .95f);
            float carry = mood == LanternCove.Mood.Cold || mood == LanternCove.Mood.Worried || mood == LanternCove.Mood.Shy || mood == LanternCove.Mood.Stern ? .35f : 1f;
            b.l = Paw.Mix(Paw.Mix(b.l, St(late * swing), go * carry), Ru(late), run); b.r = Paw.Mix(Paw.Mix(b.r, St(-late * swing), go * carry), Ru(-late), run);
            b.side += -c * Mathf.Lerp(.02f * m.sway, .012f, run) * k; b.turn -= s * Mathf.Lerp(5f, 7f, run) * k; b.tilt += c * 2.2f * m.sway * k; b.yaw += s * 2f * k;
            b.bob += light * Mathf.Lerp(.046f * hop, .1f, run) * k; b.squash += (light - .55f) * Mathf.Lerp(.035f * hop, .08f, run) * k; b.lean += (lean + S(phase * 2f + .6f) * 1.6f) * go * (1f - run) + 17f * run; b.chin += chin * go + S(phase * 2f - .5f) * 2.4f * k - 8f * run;
            float leg = Mathf.Lerp(35f, 60f, run) * k; b.legL -= s * leg; b.legR += s * leg; b.liftL += Mathf.Max(0f, -c) * Mathf.Lerp(.032f, .08f, run) * k; b.liftR += Mathf.Max(0f, c) * Mathf.Lerp(.032f, .08f, run) * k;
        }

        public static void Mood(Mood m, float t, ref Body b)
        {
            float br = S(t * 1.9f), slow = S(t * .73f); b.l = Hang(t); b.r = Hang(t, 1.7f); b.side = slow * .012f; b.turn = S(t * .41f) * 2f;
            switch (m)
            {
                case LanternCove.Mood.Happy: b.l.at += new Vector3(.05f, .06f, .05f); b.r.at += new Vector3(.05f, .06f, .05f); /* the body is glad, the hands are at rest */ b.l.curl = b.r.curl = .25f; b.side = S(t * 1.7f) * .02f; b.turn = S(t * 1.7f + .6f) * 4f; break;
                case LanternCove.Mood.Excited: { float a = S(t * 5.6f) * .005f; b.l = new Paw(.27f, .82f + a, .36f, In, Low, .95f); b.r = new Paw(.27f, .82f - a, .36f, In, Low, .95f); b.turn = S(t * 5.6f) * 3f; break; }
                case LanternCove.Mood.Sad: b.l = new Paw(.31f, .46f, .13f, new Vector3(-.4f, 0f, -1f), curl: .5f); b.r = b.l; b.side = slow * .006f; break;
                case LanternCove.Mood.Weary: b.l = new Paw(.33f, .455f, .1f, curl: .45f); b.r = b.l.Move(0f, -.01f, .02f); break;
                case LanternCove.Mood.Worried: { float w = S(t * 1.9f) * .004f; b.l = new Paw(.055f, .69f + w, .39f + w * .6f, new Vector3(-1f, .2f, -.4f), Low, .7f, new Vector3(-.4f, .9f, .5f)); b.r = new Paw(.055f, .69f - w, .39f - w * .6f, new Vector3(-1f, -.2f, -.4f), Low, .55f, new Vector3(-.5f, .8f, .5f)); break; }
                case LanternCove.Mood.Shy: { float w = S(t * 1.9f) * .003f; b.l = new Paw(.04f, .52f + w, .37f, new Vector3(-1f, 0f, -.5f), Wide, .55f, new Vector3(-.3f, -.6f, .6f)); b.r = new Paw(.05f, .535f - w, .39f, new Vector3(-1f, 0f, -.5f), Wide, .45f, new Vector3(-.3f, -.6f, .6f)); b.turn = slow * 7f; break; }
                case LanternCove.Mood.Proud: b.l = b.r = Hips; b.l.at.y += br * .005f; b.r.at.y += br * .005f; break;
                case LanternCove.Mood.Stern: b.l = FoldB(br * .004f); b.r = FoldT(br * .004f); break;
                case LanternCove.Mood.Cold: { float sh = S(t * 47f) * .001f; b.l = FoldT(sh); b.r = FoldB(-sh);  break; }
            }
        }

        /// The paws of a gesture. `k` 0..1 through it, `e` how much of it there is, `to` for pointing (in front of the body).
        public static void Gesture(Gest g, float k, float e, float t, Vector3 to, ref Body b)
        {
            float w = t * 10f; Paw l = b.l, r = b.r; bool L = false, R = false; void Both(Paw a, Paw c) { l = a; r = c; L = R = true; } void Right(Paw a) { r = a; R = true; }
            switch (g)
            {
                case Gest.Point:
                {
                    // a little jab, and the finger stays on it
                    float a = Mathf.Clamp(Mathf.Atan2(to.x, to.z), -1.5f, 1.5f), up = Mathf.Clamp(Mathf.Atan2(to.y - .8f, new Vector2(to.x, to.z).magnitude), -.7f, .8f), s = a >= 0f ? 1f : -1f; var d = new Vector3(S(a * s) * Mathf.Cos(up), S(up), Mathf.Cos(a) * Mathf.Cos(up)); float jab = .39f + .05f * Mathf.Clamp01(S(k * 14f)) * (1f - k);
                    var p = new Paw { at = Paw.Shoulder + d * jab, palm = new Vector3(-.45f, -1f, 0f), elbow = Low, fingers = d, curl = .95f, point = 1f }; if (s > 0f) { r = p; R = true; } else { l = p; L = true; } b.turn += a * 9f * e; break;
                }
                case Gest.ArmsUp: { float a = S(w * 1.3f) * .05f; Both(new Paw(.52f + a, 1.2f, .12f, new Vector3(-.4f, 0f, 1f), Wide, .05f, new Vector3(.25f, 1f, .1f), 1f), new Paw(.52f - a, 1.2f, .12f, new Vector3(-.4f, 0f, 1f), Wide, .05f, new Vector3(.25f, 1f, .1f), 1f)); break; }
                case Gest.Shrug: { float a = .05f * S(Mathf.Clamp01(k * 2.4f) * Mathf.PI); Both(Open(.5f, .72f + a, .2f), Open(.5f, .72f + a, .2f)); break; }
                case Gest.Wave: { float a = S(w * 1.25f); Right(new Paw(.5f + a * .075f, 1.13f - Mathf.Abs(a) * .012f, .2f, new Vector3(-.12f, 0f, 1f), new Vector3(.8f, -1f, -.1f), .06f, new Vector3(a * .5f, 1f, .05f), .9f)); b.side += .015f * e; b.turn -= 4f * e; break; }
                case Gest.Hips: Both(Hips, Hips); break;
                case Gest.Secret: Right(new Paw(.17f, 1.04f, .42f, new Vector3(-.9f, 0f, -.5f), Low, .15f, new Vector3(-.15f, 1f, 0f))); break;
                case Gest.Gasp: Both(new Paw(.2f, 1.04f, .36f, new Vector3(-.5f, 0f, -1f), Low, .12f, new Vector3(.1f, 1f, .1f), .5f).On(), new Paw(.2f, 1.04f, .36f, new Vector3(-.5f, 0f, -1f), Low, .12f, new Vector3(.1f, 1f, .1f), .5f).On()); break;
                case Gest.Belly: Both(new Paw(.12f + S(w) * .05f, .55f + Mathf.Cos(w) * .04f, .38f, Back, Wide, .15f, new Vector3(-1f, 0f, 0f)).On(), new Paw(.12f - S(w) * .05f, .57f - Mathf.Cos(w) * .04f, .38f, Back, Wide, .15f, new Vector3(-1f, 0f, 0f)).On()); break;
                case Gest.Shiver: { var c = FoldT(0f); var d = FoldB(0f); c.at.x += S(t * 9f) * .03f; d.at.x -= S(t * 9f) * .03f; Both(c, d); break; }
                case Gest.Clap: { float c = Mathf.Abs(S(w * .58f)); Both(new Paw(.04f + c * .2f, .76f, .42f, In, Low, .12f, new Vector3(-.1f, .55f, 1f)), new Paw(.04f + c * .2f, .77f, .42f, In, Low, .12f, new Vector3(-.1f, .55f, 1f))); break; }
                case Gest.Heart: { Both(Chest(.05f, .635f), Chest(.03f, .77f)); break; }
                case Gest.Offer: Both(Open(.13f, .66f, .43f), Open(.13f, .66f, .43f)); break;
                case Gest.Bow: { Right(new Paw(.02f, .62f, .36f, Back, Wide, .2f, new Vector3(-1f, 0f, 0f)).On()); l = Behind(t); L = true; break; }
                case Gest.Laugh: { float j = Mathf.Abs(S(w * 1.2f)) * .02f; Both(new Paw(.08f, .56f + j, .38f, Back, Wide, .2f, new Vector3(-1f, 0f, 0f)).On(), k > .45f ? new Paw(.22f, 1.03f + j, .38f, new Vector3(-.4f, 0f, -1f), Low, .3f, new Vector3(-.4f, 1f, 0f)).On() : new Paw(.1f, .6f + j, .4f, Back, Wide, .2f, new Vector3(-1f, 0f, 0f)).On()); b.side += S(w * .6f) * .012f * e; break; }
                case Gest.Beckon: { float a = S(w * 1.1f); Right(new Paw(.3f, .86f + a * .035f, .34f - a * .05f, new Vector3(0f, 1f, -.45f), Low, .35f + a * .35f, new Vector3(0f, .55f - a * .4f, .8f))); break; }
                case Gest.Reach: { float a = S(t * .73f) * .02f; Both(new Paw(.2f, .84f + a, .42f, new Vector3(-.5f, -1f, 0f), Low, .08f, new Vector3(-.1f, .2f, 1f), .8f), new Paw(.2f, .87f - a, .42f, new Vector3(-.5f, -1f, 0f), Low, .08f, new Vector3(-.1f, .2f, 1f), .8f)); break; }
                case Gest.Cover: Both(new Paw(.12f, 1.15f, .38f, Back, Low, .1f, new Vector3(-.25f, 1f, 0f), .1f).On(), new Paw(.12f, 1.15f, .38f, Back, Low, .1f, new Vector3(-.25f, 1f, 0f), .1f).On()); break;
                case Gest.Stomp: Both(new Paw(.42f, .55f, .02f, In, Wide, 1f), new Paw(.42f, .55f, .02f, In, Wide, 1f)); break;
                case Gest.Shake: Right(new Paw(.3f + S(k * 24f) * .05f, .78f, .36f, new Vector3(0f, -.2f, 1f), Low, .1f, Up, .5f)); break;
                case Gest.LookDown: { var c = Chest(.05f, .6f); Right(c); break; }
                case Gest.Knock: { float a = k > .16f && k < .8f ? Mathf.Pow(Mathf.Abs(S((k - .16f) / .64f * Mathf.PI * 3f)), .6f) : 0f; Right(new Paw(.2f, .9f, .36f + .1f * a, Down, new Vector3(.9f, -.8f, -.1f), 1f, new Vector3(-.1f, .15f, 1f))); break; }
                case Gest.Brace: { float a = S(t * 23f) * .006f; Both(new Paw(.5f, .66f + a, .24f, new Vector3(-.1f, -1f, .3f), Wide, .1f, new Vector3(.5f, .35f, .8f), 1f), new Paw(.5f, .66f - a, .24f, new Vector3(-.1f, -1f, .3f), Wide, .1f, new Vector3(.5f, .35f, .8f), 1f)); break; }
                case Gest.HoldOn: { float a = S(t * 31f) * .005f; Both(new Paw(.12f, .8f + a, .43f, new Vector3(-1f, 0f, -.3f), Low, 1f), new Paw(.12f, .8f - a, .43f, new Vector3(-1f, 0f, -.3f), Low, 1f)); break; }
                case Gest.Salute: Right(new Paw(.27f, 1.2f, .33f, new Vector3(-.3f, -1f, -.2f), Wide, .06f, new Vector3(-1f, .35f, .2f)).On(.5f)); break;
                case Gest.CrossArms: Both(FoldB(0f), FoldT(0f)); break;
                case Gest.PointUp: { float a = .03f * Mathf.Clamp01(S(k * 15f)) * (1f - k); Right(new Paw(.43f, 1.2f + a, .18f, new Vector3(-.5f, 0f, 1f), Wide, .95f, new Vector3(.05f, 1f, .1f), 0f, 1f)); break; }
                case Gest.Think: Both(new Paw(-.02f, .62f, .37f, Back, Wide, .3f, new Vector3(-1f, 0f, 0f)).On(.6f), new Paw(.09f, .93f + S(t * 4f) * .006f, .42f, new Vector3(-.2f, .5f, -1f), new Vector3(.2f, -1f, .2f), .6f, new Vector3(-.5f, .7f, 0f)).On()); break;
                case Gest.Wring: { float a = S(t * 7f) * .03f; Both(new Paw(.055f, .7f + a, .4f, new Vector3(-1f, .2f, -.3f), Low, .6f, new Vector3(-.4f, .9f, .5f)), new Paw(.055f, .7f - a, .4f, new Vector3(-1f, -.2f, -.3f), Low, .6f, new Vector3(-.5f, .8f, .5f))); break; }
                case Gest.Sigh: b.l.at.y += .03f * e * S(k * 6f); b.r.at.y = b.l.at.y; return;
                default: return;
            }
            if (L) b.l = Paw.Mix(b.l, l, e); if (R) b.r = Paw.Mix(b.r, r, e);
        }

        /// Hands that talk. `n` picks the figure, `k` how much, `beat` 0..1 since the last stressed syllable.
        public static void Talk(Mood m, int n, float k, float beat, float t, ref Body b)
        {
            float hit = Mathf.Exp(-beat * 5f) * .05f; Paw l = b.l, r = b.r; bool low = m == LanternCove.Mood.Sad || m == LanternCove.Mood.Weary || m == LanternCove.Mood.Shy || m == LanternCove.Mood.Cold;
            switch (n % (low ? 3 : 8))
            {
                case 0: r = Open(.34f, .66f - hit, .33f + hit); if (low) k *= .7f; break;
                case 1: r = Chest(.06f, .72f); r.at.z += hit * .6f; if (low) k *= .8f; break;                                                 // me
                case 2: l = Open(.33f, .64f - hit, .32f); r = Open(.33f, .66f + hit, .32f); if (low) k *= .5f; break;                           // well, you know
                case 3: r = new Paw(.24f, .82f - hit * 1.6f, .4f, new Vector3(-.6f, -.6f, .2f), Low, .9f, new Vector3(-.1f, .8f, .8f), 0f, 1f); break;          // one thing
                case 4: { float a = t * 5f; r = new Paw(.3f + Mathf.Cos(a) * .05f, .74f + S(a) * .06f, .37f, new Vector3(-.4f, -.3f, 0f), Low, .3f); break; }     // and so on, and so on
                case 5: l = new Paw(.17f, .72f, .4f, In, Low, .1f, new Vector3(0f, .15f, 1f)); r = new Paw(.17f, .72f - hit, .4f, In, Low, .1f, new Vector3(0f, .15f, 1f)); break;       // about this big
                case 6: l = Hips; r = Open(.42f, .74f - hit, .28f); break;
                default: l = new Paw(.06f, .6f, .37f, Up, Low, .15f, new Vector3(-.6f, 0f, .8f)); r = new Paw(.05f, .765f - hit * .5f, .39f, Down, Low, .6f, new Vector3(-.6f, -.2f, .8f)); break;  // paw in paw, on every word
            }
            b.l = Paw.Mix(b.l, l, k); b.r = Paw.Mix(b.r, r, k); b.turn += S(t * 1.6f) * 3f * k; b.side += S(t * 1.1f) * .01f * k;
        }

        static readonly Dictionary<string, Idle[]> own = new Dictionary<string, Idle[]>
        {
            ["Fen"] = new[] { Idle.Behind, Idle.Shade, Idle.Collar }, ["Marlow"] = new[] { Idle.Shade, Idle.Belly, Idle.Yawn }, ["Juniper"] = new[] { Idle.Conduct, Idle.Sway, Idle.Dust }, ["Tilda"] = new[] { Idle.Dust, Idle.Stretch, Idle.Think }, ["Olga"] = new[] { Idle.Rub, Idle.Belly, Idle.Count },
            ["Nettie"] = new[] { Idle.Clap, Idle.Peek, Idle.Tap }, ["Nib"] = new[] { Idle.Scratch, Idle.Poke, Idle.Sneeze }, ["Pearl"] = new[] { Idle.Count, Idle.Collar, Idle.Sway }, ["Bram"] = new[] { Idle.Flex, Idle.Scratch, Idle.Belly }, ["Lulu"] = new[] { Idle.Sway, Idle.Peek, Idle.Clap }, ["Sol"] = new[] { Idle.Yawn, Idle.Stretch, Idle.Behind },
            ["Kiki"] = new[] { Idle.Peek, Idle.Clap, Idle.Scratch }, ["Mango"] = new[] { Idle.Conduct, Idle.Fan, Idle.Count }, ["Sigrid"] = new[] { Idle.Shade, Idle.Flex, Idle.Rub }, ["Halvar"] = new[] { Idle.Think, Idle.Behind, Idle.Blow }, ["Yuki"] = new[] { Idle.Blow, Idle.Hug, Idle.Tap }, ["Pim"] = new[] { Idle.Hug, Idle.Clap, Idle.Sneeze }, ["Pom"] = new[] { Idle.Sneeze, Idle.Poke, Idle.Blow },
            ["Zahra"] = new[] { Idle.Fan, Idle.Shade, Idle.Think }, ["Tarik"] = new[] { Idle.Shade, Idle.Dust, Idle.Fan }, ["Morrow"] = new[] { Idle.Think, Idle.Count, Idle.Behind }, ["Suds"] = new[] { Idle.Stretch, Idle.Yawn, Idle.Rub }, ["Blip"] = new[] { Idle.Poke, Idle.Clap, Idle.Tap }, ["Fizz"] = new[] { Idle.Think, Idle.Rub, Idle.Collar },
            ["Otto"] = new[] { Idle.Behind, Idle.LookUp, Idle.Heels, Idle.Kick, Idle.Huff, Idle.Glance }, ["Marina"] = new[] { Idle.Sway, Idle.Dust, Idle.Collar }, ["Finn"] = new[] { Idle.Poke, Idle.Peek, Idle.Stretch },
            ["Dorsa"] = new[] { Idle.Heels, Idle.Huff, Idle.LookUp }, ["Ori"] = new[] { Idle.Rub, Idle.Hands, Idle.Tap }, ["Coral"] = new[] { Idle.Count, Idle.Dust, Idle.Sway }, ["Bosun"] = new[] { Idle.Behind, Idle.Belly, Idle.Shade }, ["Pip"] = new[] { Idle.Kick, Idle.Peek, Idle.Poke }, ["Dot"] = new[] { Idle.Think, Idle.Heels, Idle.Clap }, ["Madam Sepia"] = new[] { Idle.Fan, Idle.Collar, Idle.Conduct }, ["Sepia"] = new[] { Idle.Fan, Idle.Collar, Idle.Conduct }, ["Tank"] = new[] { Idle.Glance, Idle.Flex, Idle.Hug }, ["Quill"] = new[] { Idle.Count, Idle.Brow, Idle.Blow },
            ["Rook"] = new[] { Idle.Behind, Idle.Shade, Idle.LookUp }, ["Nell"] = new[] { Idle.Shade, Idle.Dust, Idle.Hands }, ["Amber"] = new[] { Idle.Count, Idle.Rub, Idle.Collar }, ["Wick"] = new[] { Idle.LookUp, Idle.Dust, Idle.Hands }, ["Sable"] = new[] { Idle.Listen, Idle.Count, Idle.LookUp }, ["Tama"] = new[] { Idle.LookUp, Idle.Poke, Idle.Clap },
        };
        static readonly Idle[] any = { Idle.Sway, Idle.Scratch, Idle.Stretch };
        /// The next little habit of this person, never the same twice running.
        static readonly Idle[] quiet = { Idle.LookUp, Idle.Glance, Idle.Huff, Idle.Heels, Idle.Sway, Idle.Kick };      // head, back and feet: the hands hang still
        static readonly Idle[] small = { Idle.LookUp, Idle.Heels, Idle.Kick, Idle.Huff, Idle.Nose, Idle.Hands, Idle.Brow, Idle.Listen, Idle.Glance, Idle.Sway, Idle.Stretch, Idle.Scratch };
        /// Their own habits half of the time, small ones that everybody has in between, and none of the last three. Otto only his own: he has tentacles where the others put their paws.
        public static Idle Next(string who, Idle a, Idle b, Idle c, bool calm)
        {
            // most of the time nobody does anything with their hands, and never while you stand in front of them
            if (calm || Random.value < .75f) for (int i = 0; i < 12; i++) { var n = quiet[Random.Range(0, quiet.Length)]; if (n != a && n != b && n != c && (who != "Otto" || n != Idle.Sway)) return n; }
            if (!own.TryGetValue(who, out var mine)) mine = any; for (int i = 0; i < 12; i++) { var from = Random.value < .5f || who == "Otto" ? mine : small; var n = from[Random.Range(0, from.Length)]; if (n != a && n != b && n != c) return n; } return small[Random.Range(0, small.Length)];
        }
        public static Idle Next(string who, Idle last) { if (!own.TryGetValue(who, out var a)) a = any; var n = a[Random.Range(0, a.Length)]; return n != last ? n : a[(System.Array.IndexOf(a, n) + 1) % a.Length]; }
        public static float Long(Idle i) => i switch { Idle.Sneeze => 2.6f, Idle.Yawn => 3.4f, Idle.Stretch => 3.2f, Idle.Behind => 6.5f, Idle.Sway => 5f, Idle.Think => 4.6f, Idle.Conduct => 4.4f, Idle.Kick => 2.2f, Idle.Huff => 2.8f, Idle.Nose => 1.9f, Idle.Glance => 2.4f, Idle.Listen => 4f, Idle.LookUp => 4.2f, Idle.Brow => 2.6f, _ => 3.6f };

        public static void Habit(Idle i, float k, float t, ref Body b)
        {
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / .14f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - k) / .16f)); Paw l = b.l, r = b.r; const float P = Mathf.PI;
            switch (i)
            {
                case Idle.Shade: r = new Paw(.27f, 1.21f, .33f, new Vector3(-.3f, -1f, -.2f), Wide, .06f, new Vector3(-1f, .35f, .2f)).On(.6f); b.yaw += S((k - .15f) * 7f) * 34f * e; b.lean += 5f * e; b.turn += S((k - .22f) * 7f) * 12f * e; break;
                case Idle.Stretch: { float u = Mathf.SmoothStep(0f, 1f, k / .5f); l = new Paw(.48f - .02f * u, 1.1f + .2f * u, .02f, Fore, Wide, .8f, Up); r = new Paw(.48f - .02f * u, 1.1f + .2f * u, .02f, Fore, Wide, .8f, Up); b.lean -= 8f * e; b.chin -= 13f * e; b.squash += .055f * e * u; b.tilt += S(k * 9f) * 5f * e; b.shut |= k > .25f && k < .75f; break; }
                case Idle.Scratch: r = new Paw(.4f, 1.12f + S(t * 17f) * .02f, .1f, new Vector3(-1f, -.35f, -.2f), Wide, .5f + S(t * 17f) * .3f, new Vector3(-1f, .2f, 0f)).On(); b.tilt -= 11f * e; b.chin += 5f * e; break;
                case Idle.Think: l = new Paw(-.02f, .64f, .37f, Up, Wide, .3f, new Vector3(-1f, 0f, 0f)); r = new Paw(.08f, .92f + S(t * 4f) * .006f, .43f, new Vector3(-.2f, .5f, -1f), new Vector3(.2f, -1f, .2f), .6f, new Vector3(-.5f, .7f, 0f)).On(); b.tilt += 9f * e; b.chin -= 6f * e; b.yaw += 16f * e * (k < .55f ? 1f : -.6f); break;
                case Idle.Sway: { float a = S(k * P * 6f); b.side += a * .045f * e; b.tilt -= a * 9f * e; b.turn += a * 9f * e; b.bob += Mathf.Abs(Mathf.Cos(k * P * 6f)) * .02f * e; break; }
                case Idle.Rub: { float a = S(t * 13f) * .045f; l = new Paw(.05f, .7f + a, .4f, In, Low, .1f, new Vector3(-.1f, .8f, .8f)); r = new Paw(.05f, .7f - a, .4f, In, Low, .1f, new Vector3(-.1f, .8f, .8f)); b.lean += 4f * e; break; }
                case Idle.Dust: { float a = Mathf.Abs(S(t * 8f)); if (k < .5f) { l = new Paw(.16f, .52f - a * .07f, .37f, Back, Wide, .1f, new Vector3(-.7f, -.5f, 0f)).On(); r = new Paw(.16f, .46f + a * .07f, .37f, Back, Wide, .1f, new Vector3(-.7f, -.5f, 0f)).On(); b.chin += 15f * e; b.lean += 7f * e; } else { l = new Paw(.045f + a * .1f, .74f + a * .03f, .42f, In, Low, .1f, new Vector3(0f, .4f, 1f)); r = new Paw(.045f + a * .1f, .74f - a * .03f, .42f, In, Low, .1f, new Vector3(0f, .4f, 1f)); } break; }
                case Idle.Yawn: { float u = S(Mathf.Clamp01(k * 1.15f) * P); r = new Paw(.07f, 1.05f, .45f, Back, Low, .15f, new Vector3(-.5f, 1f, 0f)).On(); l = new Paw(.52f, .9f, .0f, new Vector3(0f, -1f, .4f), Wide, .7f); b.chin -= 15f * u * e; b.squash += .04f * u; b.lean -= 5f * u; b.shut |= k > .2f && k < .72f; b.open = Mathf.Max(b.open, u); break; }
                case Idle.Count: { float n = Mathf.Repeat(k * 6f, 1f); l = new Paw(.13f, .68f, .4f, new Vector3(-.2f, .8f, -.8f), Low, .1f, new Vector3(-.1f, .8f, .5f), .9f); r = new Paw(-.02f + Mathf.Floor(k * 6f) * .012f, .8f + S(n * P) * .035f, .43f, new Vector3(-.4f, -1f, 0f), Low, .9f, new Vector3(-1f, .1f, 0f), 0f, 1f); b.chin += 11f * e + (n < .25f ? 4f : 0f); break; }
                case Idle.Fan: { float a = S(t * 15f); r = new Paw(.25f + a * .03f, 1f, .46f, new Vector3(-.3f, 0f, -1f), Low, .03f, new Vector3(a * .8f - .3f, 1f, 0f), .3f); b.chin -= 8f * e; b.tilt += 5f * e; b.shut |= k > .35f && k < .6f; break; }
                case Idle.Blow: { float a = S(k * P * 4f); l = new Paw(.045f, .98f, .5f, new Vector3(-1f, .2f, -.5f), Low, .45f, new Vector3(-.2f, 1f, 0f)); r = l; if (a > 0f && k < .85f) b.open = Mathf.Max(b.open, .35f * a); b.chin += 9f * e; b.lean += 4f * e; b.squash += .02f * a * e; break; }
                case Idle.Tap: l = Hips; r = Hips; b.bob += Mathf.Abs(S(t * 7f)) * .014f * e; b.yaw += S(k * 8f) * 24f * e; b.tilt += 5f * e; break;
                case Idle.Collar: { float a = S(t * 6f) * .02f; l = new Paw(.1f, .86f + a, .37f, Back, Low, .75f, Up).On(); r = new Paw(.1f, .86f - a, .37f, Back, Low, .75f, Up).On(); b.chin -= 9f * e; b.tilt += S(t * 3f) * 5f * e; break; }
                case Idle.Behind: l = Behind(t); r = Behind(t + 1f); r.at.z -= .05f; b.lean -= 3f * e; b.bob += Mathf.Max(0f, S(k * P * 5f)) * .022f * e; b.yaw += S(k * 6f) * 22f * e; break;
                case Idle.Poke: { float a = Mathf.Repeat(k * 4f, 1f); r = new Paw(.2f, 1.02f + S(k * 9f) * .08f, .42f + .06f * S(a * P), new Vector3(-.5f, -1f, 0f), Low, .95f, new Vector3(0f, .5f, 1f), 0f, 1f); b.chin -= 14f * e; b.bob += S(a * P) * .03f * e; b.lean += 6f * e; break; }
                case Idle.Hug: { float a = S(t * 6f) * .035f; l = FoldT(0f); r = FoldB(0f); l.at.x += a; r.at.x -= a; b.tilt += S(t * 44f) * 1f * e; b.lean += 5f * e; b.chin += 6f * e; break; }
                case Idle.Plane: l = r = new Paw(.62f, .86f, 0f, Down, Back, .05f, new Vector3(1f, 0f, 0f), .6f); break;
                case Idle.Clap: { float a = Mathf.Abs(S(t * 5.8f)); l = r = new Paw(.04f + a * .2f, .78f, .42f, In, Low, .1f, new Vector3(-.1f, .6f, 1f)); b.bob += a * .03f * e; break; }
                case Idle.Conduct: { float a = t * 4.2f; l = new Paw(.34f + Mathf.Cos(a) * .08f, .92f + S(a * 2f) * .06f, .36f, new Vector3(-.3f, -1f, .2f), Low, .4f, new Vector3(0f, .4f, 1f), 0f, .7f); r = new Paw(.34f - Mathf.Cos(a) * .08f, .92f + S(a * 2f) * .06f, .36f, new Vector3(-.3f, -1f, .2f), Low, .4f, new Vector3(0f, .4f, 1f), 0f, .7f); b.tilt += S(a) * 7f * e; b.side += S(a) * .025f * e; b.shut |= k > .3f && k < .7f; break; }
                case Idle.Peek: { float u = k < .55f ? 1f : 0f; l = new Paw(.12f + (1f - u) * .2f, 1.15f, .4f, u > 0f ? Back : Fore, Low, .08f, Up, 1f - u).On(u); r = l; b.shut |= u > 0f && k > .1f; b.chin += (u > 0f ? 9f : -9f) * e; b.bob += k > .55f && k < .7f ? S((k - .55f) / .15f * P) * .09f : 0f; break; }
                case Idle.Belly: { float a = t * 5f; r = new Paw(.06f + Mathf.Cos(a) * .05f, .55f + S(a) * .045f, .38f, Back, Wide, .12f, new Vector3(-1f, 0f, 0f)).On(); b.lean -= 7f * e; b.chin += 5f * e; break; }
                case Idle.Flex: { float a = .5f + .5f * S(k * P * 5f); l = r = new Paw(.52f - .05f * a, 1.04f + .04f * a, .06f, In, new Vector3(1f, -.1f, 0f), 1f, new Vector3(-.5f, 1f, 0f)); b.squash += .025f * a * e; b.lean -= 5f * e; b.yaw += (k < .5f ? 28f : -28f) * e; break; }
                case Idle.Sneeze: { float u = Mathf.Clamp01(k / .55f), h = k > .55f ? Mathf.Exp(-(k - .55f) * 11f) : 0f; r = new Paw(.06f, 1.02f, .46f, Back, Low, .3f, new Vector3(-1f, .3f, 0f)).On(); b.chin -= 18f * u * u * (k < .55f ? 1f : 0f); b.lean += (k < .55f ? -9f * u : 26f * h); b.chin += 20f * h; b.shut |= k > .35f && k < .72f; b.open = Mathf.Max(b.open, k < .55f ? u * .5f : h); b.squash += .04f * u * (k < .55f ? 1f : 0f) - .09f * h; break; }
                case Idle.LookUp: b.chin -= 24f * e; b.lean -= 4f * e; b.yaw += S(k * 5f + .6f) * 20f * e; b.tilt += S(k * 4f) * 6f * e; break;
                case Idle.Heels: { float a = S(k * P * 7f); b.lean += a * 5.5f * e; b.bob += Mathf.Max(0f, a) * .022f * e; b.chin -= a * 4f * e; break; }
                case Idle.Kick: { float back = S(Mathf.InverseLerp(.18f, .42f, k) * P * .5f) * (k < .42f ? 1f : 0f), go = k >= .42f ? S(Mathf.InverseLerp(.42f, .74f, k) * P) : 0f; b.legR += (go * 46f - back * 24f) * e; b.liftR += (back + go) * .03f * e; b.side -= .024f * e; b.chin += 14f * e * (k < .5f ? 1f : -.3f); b.lean += (back * 6f - go * 7f) * e; break; }
                case Idle.Huff: { float u = Mathf.SmoothStep(0f, 1f, k / .42f) - 1.5f * Mathf.SmoothStep(0f, 1f, (k - .46f) / .2f); b.squash += .045f * u * e; b.chin -= 11f * u * e; b.lean -= 5f * u * e; b.l.at.y += .035f * u * e; b.r.at.y += .035f * u * e; if (k > .46f && k < .74f) b.open = Mathf.Max(b.open, .35f); return; }
                case Idle.Nose: r = new Paw(.05f + S(t * 15f) * .022f, 1.05f, .46f, Back, Low, .8f, new Vector3(-.7f, .7f, 0f)).On(.8f); b.chin += 5f * e; b.tilt -= 5f * e; b.shut |= k > .25f && k < .7f; break;
                case Idle.Hands: { float a = Mathf.SmoothStep(-1f, 1f, (k - .4f) / .2f); var n = new Vector3(-.2f, -a, -.35f); l = new Paw(.13f, .73f, .4f, n, Low, .12f, new Vector3(-.05f, .25f, 1f), .5f); r = l; b.chin += 15f * e; b.tilt += S(k * 7f) * 5f * e; break; }
                case Idle.Brow: { float a = Mathf.SmoothStep(0f, 1f, (k - .16f) / .4f); r = k < .64f ? new Paw(.24f - .17f * a, 1.21f, .36f, new Vector3(-.2f, 0f, -1f), Wide, .2f, new Vector3(-1f, .15f, 0f)).On() : new Paw(.44f, .62f, .26f, Down, Wide, .05f, new Vector3(.5f, -.8f, .4f), .6f); b.chin -= 7f * e; b.shut |= k > .16f && k < .56f; b.squash -= .015f * e; break; }
                case Idle.Listen: r = new Paw(.41f, 1.13f, .1f, new Vector3(-.5f, 0f, 1f), Wide, .15f, new Vector3(-.1f, 1f, -.1f), .3f).On(.4f); b.tilt -= 12f * e; b.yaw += 26f * e; b.lean += 6f * e; b.side += .02f * e; break;
                case Idle.Glance: { float a = Mathf.SmoothStep(0f, 1f, (k - .1f) / .16f) - Mathf.SmoothStep(0f, 1f, (k - .62f) / .2f); b.yaw += 58f * a; b.turn += 13f * a; b.lean += 2f * a; b.chin -= 3f * a; return; }
                default: return;
            }
            b.l = Paw.Mix(b.l, l, e); b.r = Paw.Mix(b.r, r, e);
        }

        /// The swing of a step: `s` -1..1, `go` 0..1 how much, `run` 0..1.
        public static void Walk(float s, float go, float run, ref Body b)
        {
            Paw St(float f) => new Paw(.36f - .03f * Mathf.Max(0f, f), .5f + .07f * Mathf.Max(0f, f) + .02f * Mathf.Abs(f), .06f + f * .2f, curl: .5f); Paw Ru(float f) => new Paw(.31f - .06f * Mathf.Max(0f, f), .7f + f * .15f, .13f + f * .27f, elbow: new Vector3(.35f, -.45f, -1f), curl: .95f);
            b.l = Paw.Mix(Paw.Mix(b.l, St(s), go), Ru(s), run); b.r = Paw.Mix(Paw.Mix(b.r, St(-s), go), Ru(-s), run);
        }
    }
}
