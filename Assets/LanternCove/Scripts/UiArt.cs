using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// Procedural "sticker" UI art that matches the world's bold ink outlines:
    /// chunky 9-sliced bubbles (ink border, darker bottom lip, baked soft shadow) and a few icons.
    /// Bubble sprites are white-based so Image.color tints them; the ink stays dark under any tint.
    public static class UiArt
    {
        public static readonly Color Ink = new Color(0.06f, 0.17f, 0.24f);
        static readonly Color ShadowInk = new Color(0.04f, 0.13f, 0.2f);

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        // ------------------------------------------------------------------ signed distance helpers

        static float RoundRect(Vector2 p, Vector2 c, Vector2 half, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(r, r);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        static float Capsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }

        static float Ellipse(Vector2 p, Vector2 c, Vector2 ab)
        {
            var d = p - c;
            float k = new Vector2(d.x / ab.x, d.y / ab.y).magnitude;
            return (k - 1f) * Mathf.Min(ab.x, ab.y);
        }

        static Color Over(Color top, Color bottom)
        {
            float a = top.a + bottom.a * (1f - top.a);
            if (a <= 1e-5f) return new Color(0, 0, 0, 0);
            Color c = (top * top.a + bottom * bottom.a * (1f - top.a)) / a;
            c.a = a;
            return c;
        }

        static float Cover(float d) => Mathf.Clamp01(0.5f - d);

        static Texture2D NewTex(int w, int h, string name)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
            };
        }

        // ------------------------------------------------------------------ bubbles

        static int PanelRadius(int r) => Mathf.Clamp(Mathf.RoundToInt(r * 0.75f), 10, 26);

        /// "Tide & Tackle" panel: a chunky rounded slab with a dark rim, a soft top-lit gradient and a
        /// baked drop shadow. Grey-based so the skin tints it (sea teal, bobber coral, kelp...). The
        /// aqua inner rim is a separate overlay (Frame) so it can be lighter than the tint.
        public static Sprite Bubble(int r, int b = 5, int l = 7, int s = 6, bool gloss = true)
        {
            int rr = PanelRadius(r);
            string key = $"glass{rr}";
            if (cache.TryGetValue(key, out var sp) && sp != null) return sp;
            const int pad = 9;
            int w = 2 * (rr + pad) + 4, h = w;
            var tex = NewTex(w, h, key);
            var px = new Color[w * h];
            var c = new Vector2(w * 0.5f, h * 0.5f + 2f);
            var half = new Vector2(w * 0.5f - pad, h * 0.5f - pad);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = RoundRect(p, c, half, rr);
                float ds = RoundRect(p + new Vector2(0f, 4f), c, half, rr);
                float v = Mathf.InverseLerp(c.y - half.y, c.y + half.y, p.y);
                float tone = Mathf.Lerp(0.84f, 1f, Mathf.SmoothStep(0f, 1f, v));
                float rim = Mathf.Clamp01(-d - 2.4f + 0.5f);              // 2.4 px dark rim
                float g = Mathf.Lerp(0.42f, tone, rim);
                Color body = new Color(g, g, g, Cover(d));
                Color shadow = new Color(ShadowInk.r, ShadowInk.g, ShadowInk.b, 0.38f * Mathf.Pow(Mathf.Clamp01(1f - ds / (pad - 1f)), 1.6f) * (ds > 0f ? 1f : 0f));
                px[y * w + x] = Over(body, shadow);
            }
            tex.SetPixels(px);
            tex.Apply();
            int side = rr + pad + 1;
            sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(side, side, side, side));
            sp.name = key;
            cache[key] = sp;
            return sp;
        }

        /// The light inner rim drawn over a panel (same geometry as Bubble), plus a soft top sheen.
        public static Sprite Frame(int rr)
        {
            string key = $"frame{rr}";
            if (cache.TryGetValue(key, out var sp) && sp != null) return sp;
            const int pad = 9;
            int w = 2 * (rr + pad) + 4, h = w;
            var tex = NewTex(w, h, key);
            var px = new Color[w * h];
            var c = new Vector2(w * 0.5f, h * 0.5f + 2f);
            var half = new Vector2(w * 0.5f - pad, h * 0.5f - pad);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = RoundRect(p, c, half, rr);
                float line = Mathf.Clamp01(1.2f - Mathf.Abs(d + 4.6f));
                // brighter along the top edge, fading down the sides
                float v = Mathf.InverseLerp(c.y - half.y, c.y + half.y, p.y);
                px[y * w + x] = new Color(1f, 1f, 1f, line * Mathf.Lerp(0.35f, 1f, v));
            }
            tex.SetPixels(px);
            tex.Apply();
            int side = rr + pad + 1;
            sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(side, side, side, side));
            sp.name = key;
            cache[key] = sp;
            return sp;
        }

        /// A soft dark frame: clear in the middle, opaque at the edges. Tinted by the Image colour.
        public static Sprite Vignette() => Icon("vignette", 128, p =>
        {
            var d = new Vector2((p.x - 64f) / 64f, (p.y - 64f) / 64f);
            float r = Mathf.Sqrt(d.x * d.x * 0.85f + d.y * d.y);
            float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.32f, 0.95f, r));
            return new Color(1f, 1f, 1f, a);
        });

        /// A chunky five-point star (species stars, gifts).
        public static Sprite Star() => Icon("star", 64, p =>
        {
            var c = new Vector2(32, 33);
            float Shape(Vector2 q)
            {
                var d = q - c;
                float a = Mathf.Atan2(d.y, d.x) - Mathf.PI * 0.5f;
                float k = Mathf.Repeat(a, Mathf.PI * 0.4f) / (Mathf.PI * 0.4f);      // 0..1 across one point
                float r = Mathf.Lerp(12.5f, 26f, Mathf.Abs(k - 0.5f) * 2f);   // tips at k=0 and k=1
                return (d.magnitude - r) * 0.8f;
            }
            return Sticker(p, Shape, 3.5f, q => q.y > 38 ? Color.Lerp(Palette.Lantern, Color.white, 0.35f) : Palette.Lantern, 3f);
        });

        /// A small ornament diamond (banner flourishes).
        public static Sprite Diamond() => Icon("diamond", 48, p =>
        {
            float Shape(Vector2 q) => (Mathf.Abs(q.x - 24f) + Mathf.Abs(q.y - 25f)) * 0.7071f - 13f;
            return Sticker(p, Shape, 3.5f, q => Palette.Lantern, 3f);
        });

        /// A sunken track for bars: ink border, white inside with a darker top band (inner shadow).
        public static Sprite Track(int r, int b = 3)
        {
            string key = $"track{r}_{b}";
            if (cache.TryGetValue(key, out var sp) && sp != null) return sp;
            int w = 2 * r + 6, h = 2 * r + 6;
            var tex = NewTex(w, h, key);
            var px = new Color[w * h];
            var c = new Vector2(w * 0.5f, h * 0.5f);
            var half = new Vector2((w - 2) * 0.5f, (h - 2) * 0.5f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = RoundRect(p, c, half, r);
                float dTop = RoundRect(p, c - new Vector2(0f, 4f), half, r);
                float tone = dTop < -b ? 1f : 0.8f;
                Color col = Color.Lerp(Ink, new Color(tone, tone, tone), Mathf.Clamp01(-d - b + 0.5f));
                col.a = Cover(d);
                px[y * w + x] = col;
            }
            tex.SetPixels(px);
            tex.Apply();
            int side = r + 2;
            sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(side, side, side, side));
            sp.name = key;
            cache[key] = sp;
            return sp;
        }

        // ------------------------------------------------------------------ icons

        delegate Color Shade(Vector2 p);

        static Sprite Icon(string key, int size, Shade shade)
        {
            if (cache.TryGetValue(key, out var sp) && sp != null) return sp;
            var tex = NewTex(size, size, key);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = shade(new Vector2(x + 0.5f, y + 0.5f));
            tex.SetPixels(px);
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sp.name = key;
            cache[key] = sp;
            return sp;
        }

        /// Shape with ink border and a soft drop shadow; fill() colors the inside.
        static Color Sticker(Vector2 p, System.Func<Vector2, float> sdf, float border, System.Func<Vector2, Color> fill, float shadowOffset = 5f)
        {
            float d = sdf(p);
            Color body = Color.Lerp(Ink, fill(p), Mathf.Clamp01(-d - border * 0.8f + 0.5f));
            body.a = Cover(d);
            Color sh = ShadowInk; sh.a = 0.3f * Cover(sdf(p + new Vector2(0f, shadowOffset * 0.8f)));
            return Over(body, sh);
        }

        /// A fishing bobber: red cap, white belly, a little stem.
        public static Sprite Bobber() => Icon("bobber", 128, p =>
        {
            var c = new Vector2(64, 56);
            float Shape(Vector2 q) => Mathf.Min(Circle(q, c, 34f), Capsule(q, c + new Vector2(0, 30), c + new Vector2(0, 52), 6f));
            return Sticker(p, Shape, 6f, q =>
            {
                if (q.y > c.y + 28f) return new Color(1f, 0.36f, 0.3f);
                Color col = q.y > c.y + 2f ? new Color(1f, 0.36f, 0.3f) : new Color(0.98f, 0.98f, 1f);
                if (Mathf.Abs(q.y - (c.y + 2f)) < 2.2f) col = Ink;                        // the seam
                if (Circle(q, c + new Vector2(-13, 14), 7f) < 0f) col = Color.Lerp(col, Color.white, 0.6f);   // shine
                return col;
            });
        });

        public static Sprite Coin() => Icon("coin", 128, p =>
        {
            var c = new Vector2(64, 68);
            Color gold = Palette.Lantern, deep = new Color(0.9f, 0.6f, 0.16f);
            return Sticker(p, q => Circle(q, c, 54f), 6f, q =>
            {
                float ring = Mathf.Abs(Circle(q, c, 36f));
                Color col = ring < 2.5f ? deep : gold;
                if (Circle(q, c, 33f) < 0f) col = Color.Lerp(gold, Color.white, 0.12f);
                // a little 4-point sparkle in the middle
                var d = q - c;
                float star = Mathf.Abs(d.x) * Mathf.Abs(d.y);
                if (star < 30f && d.magnitude < 20f) col = Color.white;
                if (Ellipse(q, c + new Vector2(-22, 24), new Vector2(12, 7)) < 0f) col = Color.Lerp(col, Color.white, 0.75f);
                return col;
            });
        });

        public static Sprite Sun() => Icon("sun", 128, p =>
        {
            var c = new Vector2(64, 66);
            float Shape(Vector2 q)
            {
                float d = Circle(q, c, 34f);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f + Mathf.PI / 8f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    d = Mathf.Min(d, Capsule(q, c + dir * 40f, c + dir * 52f, 6.5f));
                }
                return d;
            }
            return Sticker(p, Shape, 5f, q =>
            {
                Color col = Palette.Lantern;
                if (Circle(q, c, 34f) > 0f) col = new Color(1f, 0.72f, 0.3f);
                return col;
            });
        });

        /// White-bodied fish (tint with Image.color), ink eye.
        public static Sprite Fish() => Icon("fish", 128, p =>
        {
            var bc = new Vector2(54, 66);
            float Shape(Vector2 q)
            {
                float body = Ellipse(q, bc, new Vector2(40, 28));
                float tail = Mathf.Min(Capsule(q, new Vector2(86, 66), new Vector2(112, 88), 9f), Capsule(q, new Vector2(86, 66), new Vector2(112, 44), 9f));
                tail = Mathf.Min(tail, Capsule(q, new Vector2(108, 86), new Vector2(108, 46), 8f));
                return Mathf.Min(body, tail);
            }
            return Sticker(p, Shape, 5f, q =>
            {
                Color col = Color.white;
                if (Ellipse(q, bc + new Vector2(0, -12), new Vector2(30, 10)) < 0f) col = new Color(1f, 1f, 1f) * 1f;
                if (Ellipse(q, bc + new Vector2(4, 16), new Vector2(26, 7)) < 0f) col = new Color(0.86f, 0.86f, 0.86f);
                if (Circle(q, new Vector2(34, 72), 7f) < 0f) col = Ink;
                if (Circle(q, new Vector2(36, 75), 2.5f) < 0f) col = Color.white;
                if (Ellipse(q, new Vector2(40, 58), new Vector2(6, 3.5f)) < 0f) col = Palette.Blush;
                return col;
            });
        });

        /// Sleepy crescent moon with a nightcap-free smile.
        public static Sprite Moon() => Icon("moon", 128, p =>
        {
            var c = new Vector2(62, 66);
            float Shape(Vector2 q) => Mathf.Max(Circle(q, c, 40f), -Circle(q, c + new Vector2(24, 16), 32f));
            return Sticker(p, Shape, 5f, q =>
            {
                Color col = new Color(1f, 0.93f, 0.62f);
                if (Circle(q, c + new Vector2(-14, -18), 7f) < 0f) col = new Color(0.95f, 0.84f, 0.5f);
                return col;
            });
        });

        static float CloudShape(Vector2 q, Vector2 o, float k = 1f)
        {
            float d = RoundRect(q, o + new Vector2(0, -10) * k, new Vector2(44, 16) * k, 16f * k);
            d = Mathf.Min(d, Circle(q, o + new Vector2(-16, 6) * k, 22f * k));
            d = Mathf.Min(d, Circle(q, o + new Vector2(14, 12) * k, 27f * k));
            return d;
        }

        static Color CloudFill(Vector2 q, Vector2 o, Color body, bool face)
        {
            Color col = body;
            if (Ellipse(q, o + new Vector2(6, 26), new Vector2(16, 6)) < 0f) col = Color.Lerp(body, Color.white, 0.6f);
            if (face)
            {
                if (Ellipse(q, o + new Vector2(-10, -2), new Vector2(3.5f, 4.5f)) < 0f) col = Ink;
                if (Ellipse(q, o + new Vector2(10, -2), new Vector2(3.5f, 4.5f)) < 0f) col = Ink;
                if (Ellipse(q, o + new Vector2(-18, -10), new Vector2(5, 3)) < 0f) col = Palette.Blush;
                if (Ellipse(q, o + new Vector2(18, -10), new Vector2(5, 3)) < 0f) col = Palette.Blush;
            }
            return col;
        }

        public static Sprite Cloud() => Icon("cloud", 128, p =>
        {
            var o = new Vector2(64, 62);
            return Sticker(p, q => CloudShape(q, o), 5f, q => CloudFill(q, o, new Color(0.95f, 0.96f, 1f), true));
        });

        public static Sprite Rain() => Icon("rain", 128, p =>
        {
            var o = new Vector2(64, 76);
            float Shape(Vector2 q)
            {
                float d = CloudShape(q, o, 0.9f);
                for (int i = 0; i < 3; i++)
                {
                    var dc = new Vector2(38 + i * 26, 30 - (i % 2) * 8);
                    d = Mathf.Min(d, Mathf.Min(Circle(q, dc, 7f), Capsule(q, dc, dc + new Vector2(0, 10), 3f)));
                }
                return d;
            }
            return Sticker(p, Shape, 5f, q => q.y < 48 ? new Color(0.55f, 0.8f, 1f) : CloudFill(q, o, new Color(0.84f, 0.88f, 0.95f), true));
        });

        public static Sprite Storm() => Icon("storm", 128, p =>
        {
            var o = new Vector2(64, 78);
            float Bolt(Vector2 q)
            {
                float d = Capsule(q, new Vector2(70, 56), new Vector2(54, 34), 5f);
                d = Mathf.Min(d, Capsule(q, new Vector2(54, 34), new Vector2(72, 34), 5f));
                d = Mathf.Min(d, Capsule(q, new Vector2(72, 34), new Vector2(56, 10), 5f));
                return d;
            }
            float Shape(Vector2 q) => Mathf.Min(CloudShape(q, o, 0.92f), Bolt(q));
            return Sticker(p, Shape, 5f, q => Bolt(q) < 0f && q.y < 58 ? Palette.Lantern : CloudFill(q, o, new Color(0.62f, 0.64f, 0.78f), false));
        });

        public static Sprite Fog() => Icon("fog", 128, p =>
        {
            float Shape(Vector2 q)
            {
                float d = Capsule(q, new Vector2(30, 84), new Vector2(98, 84), 10f);
                d = Mathf.Min(d, Capsule(q, new Vector2(18, 60), new Vector2(84, 60), 10f));
                d = Mathf.Min(d, Capsule(q, new Vector2(40, 36), new Vector2(108, 36), 10f));
                return d;
            }
            return Sticker(p, Shape, 5f, q => new Color(0.9f, 0.92f, 0.97f));
        });

        /// Soft round crosshair: a ring with a dot (tint it).
        public static Sprite Crosshair() => Icon("crosshair", 64, p =>
        {
            var c = new Vector2(32, 32);
            float ring = Mathf.Abs(Circle(p, c, 14f)) - 3.5f;
            float dot = Circle(p, c, 4f);
            float d = Mathf.Min(ring, dot);
            float border = Mathf.Min(Mathf.Abs(Circle(p, c, 14f)) - 6.5f, Circle(p, c, 7f));
            Color col = Over(new Color(1f, 1f, 1f, Cover(d)), new Color(Ink.r, Ink.g, Ink.b, Cover(border) * 0.8f));
            return col;
        });

        public static Sprite Burst() => Icon("burst", 128, p =>
        {
            var c = new Vector2(64, 66);
            float Shape(Vector2 q)
            {
                var d = q - c;
                float a = Mathf.Atan2(d.y, d.x);
                return d.magnitude - (50f + 6f * Mathf.Cos(a * 12f));
            }
            return Sticker(p, Shape, 5f, q => Palette.Lantern);
        });

        /// The Reel Ring track: a thick white band with ink edges and a soft shadow (tint it).
        public static Sprite RingTrack() => Icon("ringtrack", 256, p =>
        {
            var c = new Vector2(128, 128);
            float Band(Vector2 q) => Mathf.Abs((q - c).magnitude - 104f) - 20f;
            return Sticker(p, Band, 4f, q => Color.white, 4f);
        });

        /// A plain anti-aliased band matching the inside of RingTrack: used as Filled/Radial360 arcs.
        public static Sprite RingBand() => Icon("ringband", 256, p =>
        {
            float d = Mathf.Abs((p - new Vector2(128, 128)).magnitude - 104f) - 15.5f;
            Color col = Color.white; col.a = Cover(d);
            return col;
        });

        /// A big soft disc with an ink rim (centre of the ring).
        public static Sprite Disc() => Icon("disc", 128, p => Sticker(p, q => Circle(q, new Vector2(64, 66), 56f), 4f, q => Color.white, 4f));

        public static Sprite Dot() => Icon("dot", 32, p =>
        {
            Color c = Color.white; c.a = Cover(Circle(p, new Vector2(16, 16), 14f));
            return c;
        });
    }

    /// Thick, round text outline for legacy UI Text (the built-in Outline only offsets 4 ways),
    /// plus an optional drop shadow of the outlined shape. Matches the world's ink outlines.
    [RequireComponent(typeof(Graphic))]
    public class ThickOutline : BaseMeshEffect
    {
        public Color color = UiArt.Ink;
        public float size = 4f;
        public int steps = 12;
        public Vector2 shadowOffset = new Vector2(0f, -5f);
        public float shadowAlpha = 0.3f;

        static readonly List<UIVertex> src = new List<UIVertex>();
        static readonly List<UIVertex> dst = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || size <= 0f) return;
            src.Clear(); dst.Clear();
            vh.GetUIVertexStream(src);
            int n = src.Count;
            if (shadowAlpha > 0f)
            {
                var sc = color; sc.a *= shadowAlpha;
                for (int k = 0; k < 8; k++) Copy(shadowOffset + Dir(k, 8) * size, sc, n);
            }
            for (int k = 0; k < steps; k++) Copy(Dir(k, steps) * size, color, n);
            dst.AddRange(src);
            vh.Clear();
            vh.AddUIVertexTriangleStream(dst);
        }

        static Vector2 Dir(int k, int count)
        {
            float a = k * Mathf.PI * 2f / count;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        void Copy(Vector2 off, Color c, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var v = src[i];
                v.position += (Vector3)off;
                var vc = c; vc.a *= v.color.a / 255f;
                v.color = vc;
                dst.Add(v);
            }
        }
    }

    /// Translates the game's old sticker palette (cream panels, cocoa text) into the dark-glass
    /// look, so every panel and label follows the redesign even when game code recolours them.
    /// "Tide & Tackle": maps the game's original sticker colours (cream panels, cocoa text) onto
    /// the sea theme, so every screen follows it even when game code recolours things.
    public static class UiSkin
    {
        public static readonly Color Sea = new Color(0.11f, 0.42f, 0.53f, 0.95f);
        public static readonly Color SeaLight = new Color(0.17f, 0.53f, 0.64f, 0.97f);
        public static readonly Color Deep = new Color(0.06f, 0.24f, 0.32f, 0.95f);
        public static readonly Color Aqua = new Color(0.62f, 0.93f, 0.97f);
        public static readonly Color Foam = new Color(0.96f, 1f, 1f);
        public static readonly Color Sun = new Color(1f, 0.84f, 0.3f);
        public static readonly Color Bobber = new Color(1f, 0.38f, 0.32f);
        public static readonly Color Kelp = new Color(0.47f, 0.86f, 0.42f);

        static bool Accent(Color c, out float h, out float s, out float v)
        {
            Color.RGBToHSV(c, out h, out s, out v);
            return s > 0.35f && v > 0.3f;
        }

        static bool Reddish(float h) => h < 0.05f || h > 0.93f;

        public static Color Panel(Color c, bool nested)
        {
            if (c.a < 0.02f) return Color.clear;
            Color o;
            if (Accent(c, out float h, out float s, out float v))
            {
                o = Reddish(h) ? Bobber : Color.HSVToRGB(h, Mathf.Min(1f, s * 1.05f), Mathf.Max(v, 0.82f));
                o.a = c.a;
                return o;
            }
            o = v < 0.35f ? Deep : nested ? SeaLight : Sea;
            o.a *= c.a;
            return o;
        }

        public static Color Frame(Color panelIn)
        {
            if (panelIn.a < 0.02f) return Color.clear;
            bool accent = Accent(panelIn, out _, out _, out float v);
            Color o = accent ? Color.white : Aqua;
            o.a = (accent ? 0.45f : v < 0.35f ? 0.3f : 0.5f) * panelIn.a;
            return o;
        }

        public static Color Track(Color c)
        {
            if (c.a < 0.02f) return Color.clear;
            if (Accent(c, out float h, out float s, out float v))
            {
                var o = Reddish(h) ? Bobber : Color.HSVToRGB(h, Mathf.Min(1f, s * 1.05f), Mathf.Max(v, 0.85f));
                o.a = c.a; return o;
            }
            var w = Deep; w.a = c.a * (v > 0.6f ? 0.85f : 0.95f); return w;
        }

        /// Text colour on the new panels. Body text (dark or light) becomes foam white, or navy ink
        /// when it sits on a bright panel; bright accents stay, reds turn sunny yellow for contrast.
        public static Color Text(Color c, bool onBright)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s > 0.35f && v > 0.55f && !onBright)
            {
                var o = Reddish(h) ? Sun : Color.Lerp(c, Color.white, 0.3f);
                o.a = c.a; return o;
            }
            var f = onBright ? UiArt.Ink : Foam; f.a = c.a; return f;
        }

        public static bool Bright(Color panel) => panel.a > 0.3f && (0.3f * panel.r + 0.59f * panel.g + 0.11f * panel.b) > 0.62f;
    }

    /// Re-applies UiSkin to an Image whenever game code sets a new colour.
    public class GlassSkin : MonoBehaviour
    {
        public enum Mode { Panel, Track }
        public Mode mode;
        public bool nested;
        public Image frame;
        Image img;
        Color lastOut;
        bool done;

        void Awake() { img = GetComponent<Image>(); Apply(); }
        void LateUpdate() { Apply(); }

        void Apply()
        {
            if (img == null) return;
            var c = img.color;
            if (done && c == lastOut) return;
            lastOut = mode == Mode.Panel ? UiSkin.Panel(c, nested) : UiSkin.Track(c);
            img.color = lastOut;
            if (frame != null) frame.color = UiSkin.Frame(c);
            done = true;
        }
    }

    /// Re-applies UiSkin to a Text whenever game code sets a new colour or text, including inline
    /// <color=#...> tags, and picks ink or foam by how bright the panel behind it is.
    public class TextSkin : MonoBehaviour
    {
        Text txt;
        Image panel;
        Color lastOut;
        string lastText, lastSource, lastMapped;
        bool done, lastBright, outlined;
        static readonly System.Text.RegularExpressions.Regex Tag = new System.Text.RegularExpressions.Regex("<color=#([0-9A-Fa-f]{6})([0-9A-Fa-f]{2})?>");

        void Awake()
        {
            txt = GetComponent<Text>();
            for (var t = transform.parent; t != null && panel == null; t = t.parent)
            {
                var img = t.GetComponent<Image>();
                if (img != null && img.sprite != null && img.sprite.name.StartsWith("glass")) panel = img;
            }
            Apply();
        }

        void LateUpdate() { Apply(); }

        void Apply()
        {
            if (txt == null) return;
            if (!outlined && !done) outlined = GetComponent<ThickOutline>() != null;
            if (!outlined && Time.frameCount % 30 == 0) outlined = GetComponent<ThickOutline>() != null;
            // outlined titles keep foam white on any panel; ink is only for plain body text
            bool bright = panel != null && !outlined && UiSkin.Bright(panel.color);
            var c = txt.color;
            if (!done || c != lastOut || bright != lastBright)
            {
                lastOut = UiSkin.Text(c, bright);
                txt.color = lastOut;
            }
            var s = txt.text;
            if (s != null && s == lastSource && bright == lastBright) { if (s != lastMapped) txt.text = lastMapped; }
            else if (s != null && s != lastText && s.Contains("<color=#"))
            {
                lastSource = s;
                s = Tag.Replace(s, m =>
                {
                    ColorUtility.TryParseHtmlString("#" + m.Groups[1].Value, out var tc);
                    var o = UiSkin.Text(tc, bright);
                    return "<color=#" + ColorUtility.ToHtmlStringRGB(o) + m.Groups[2].Value + ">";
                });
                lastMapped = s;
                txt.text = s;
            }
            lastText = txt.text;
            lastBright = bright;
            done = true;
        }
    }
}
