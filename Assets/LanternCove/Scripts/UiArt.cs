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
        public static readonly Color Ink = new Color(0.18f, 0.133f, 0.2f);          // #2E2233, the world's ink (Design/UI.md)
        static readonly Color ShadowInk = new Color(0.13f, 0.09f, 0.15f);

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

        /// Supersampling: every UI sprite is drawn at SS times its layout size (with mipmaps), so it
        /// stays sharp on 1440p/4K screens. Shapes are still described in layout pixels.
        const int SS = 2;

        static float Cover(float d) => Mathf.Clamp01(0.5f - d * SS);

        static Texture2D NewTex(int w, int h, string name)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2, hideFlags = HideFlags.DontSave,
            };
        }

        // ------------------------------------------------------------------ bubbles

        static int PanelRadius(int r) => Mathf.Clamp(Mathf.RoundToInt(r * 0.75f), 10, 26);

        /// A nine-sliced Blender piece. The name starts with "glass" so the skin tints it and text reads its colour.
        static Sprite Paper(string id, int bx, int by, float ppu, string prefix = "glass")
        {
            string key = prefix + id + Mathf.RoundToInt(ppu);
            if (cache.TryGetValue(key, out var sp) && sp != null) return sp;
            var src = UiPictures.Find(id);
            if (src == null) return null;
            sp = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, new Vector4(bx, by, bx, by));
            sp.name = key;
            cache[key] = sp;
            return sp;
        }

        /// The piece of paper that suits a panel of this size: a torn sheet, a strip, or a small tag.
        public static Sprite Sheet(Vector2 size, int radius)
        {
            float small = Mathf.Min(size.x, size.y);
            Sprite sp = small < 30f ? null
                : size.y > 170f && size.x > 300f ? Paper("PlainPanelPaper", 40, 40, 100f)
                : Paper("PlainPillPaper", 30, 26, small < 64f ? 170f : 100f);
            return sp != null ? sp : Bubble(radius, 5, 7, 0);
        }

        /// A folded ribbon, drawn for this height. Its tails stick out RibbonTail * height on each side.
        public const float RibbonTail = 0.53f;
        public static Sprite Ribbon(float height) => Paper("PlainRibbonBlue", 112, 0, 10200f / height);

        /// A square to keep a fish in. Plain ones take a tint, the others are already paper-coloured.
        public static Sprite Slot(bool plain) => plain ? Paper("PlainSlotPaper", 30, 30, 170f) : Paper("SlotPaper", 30, 30, 170f, "slot");

        public static Sprite KeyCap(float height) => Paper("KeyCap", 58, 58, 17000f / height, "key");
        public static Sprite Pin() => UiPictures.Find("IconPin") ?? Disc();
        public static Sprite Lantern() => UiPictures.Find("IconLantern") ?? Sun();
        public static Sprite Bag() => UiPictures.Find("IconBag") ?? Jar();
        public static Sprite Shack() => UiPictures.Find("IconShack") ?? Star();
        public static Sprite Book() => UiPictures.Find("IconBook") ?? Disc();

        /// "Tide & Tackle" panel: a chunky rounded slab with a dark rim, a soft top-lit gradient and a
        /// baked drop shadow. Grey-based so the skin tints it (sea teal, bobber coral, kelp...). The
        /// aqua inner rim is a separate overlay (Frame) so it can be lighter than the tint.
        public static Sprite Bubble(int r, int b = 5, int l = 7, int s = 6, bool gloss = true)
        {
            if (s > 0) { var paper = Paper("PlainPillPaper", 30, 26, 100f); if (paper != null) return paper; }   // s == 0: bar fills
            int rr = PanelRadius(r);
            string key = $"glass{rr}";
            if (cache.TryGetValue(key, out var sp) && sp != null) return sp;
            const int pad = 9;
            int w = 2 * (rr + pad) + 4, h = w;
            int tw = w * SS, th = h * SS;
            var tex = NewTex(tw, th, key);
            var px = new Color[tw * th];
            var c = new Vector2(w * 0.5f, h * 0.5f + 2f);
            var half = new Vector2(w * 0.5f - pad, h * 0.5f - pad);
            for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                var p = new Vector2((x + 0.5f) / SS, (y + 0.5f) / SS);
                float d = RoundRect(p, c, half, rr);
                float ds = RoundRect(p + new Vector2(0f, 4f), c, half, rr);
                float v = Mathf.InverseLerp(c.y - half.y, c.y + half.y, p.y);
                float tone = Mathf.Lerp(0.84f, 1f, Mathf.SmoothStep(0f, 1f, v));
                float rim = Mathf.Clamp01((-d - 2.4f) * SS + 0.5f);              // 2.4 px dark rim
                float g = Mathf.Lerp(0.2f, tone, rim);                    // dark rim reads as ink under the sand tint
                Color body = new Color(g, g, g, Cover(d));
                Color shadow = new Color(ShadowInk.r, ShadowInk.g, ShadowInk.b, 0.38f * Mathf.Pow(Mathf.Clamp01(1f - ds / (pad - 1f)), 1.6f) * (ds > 0f ? 1f : 0f));
                px[y * tw + x] = Over(body, shadow);
            }
            tex.SetPixels(px);
            tex.Apply(true);
            int side = (rr + pad + 1) * SS;
            sp = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), 100f * SS, 0, SpriteMeshType.FullRect, new Vector4(side, side, side, side));
            sp.name = key;
            cache[key] = sp;
            return sp;
        }

        /// The light inner rim drawn over a panel (same geometry as Bubble), plus a soft top sheen.
        public static Sprite Frame(int rr)
        {
            if (rr < 0 || UiPictures.I != null) return Icon("noframe", 4, p => Color.clear);   // paper needs no rim
            string key = $"frame{rr}";
            if (cache.TryGetValue(key, out var sp) && sp != null) return sp;
            const int pad = 9;
            int w = 2 * (rr + pad) + 4, h = w;
            int tw = w * SS, th = h * SS;
            var tex = NewTex(tw, th, key);
            var px = new Color[tw * th];
            var c = new Vector2(w * 0.5f, h * 0.5f + 2f);
            var half = new Vector2(w * 0.5f - pad, h * 0.5f - pad);
            for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                var p = new Vector2((x + 0.5f) / SS, (y + 0.5f) / SS);
                float d = RoundRect(p, c, half, rr);
                float line = Mathf.Clamp01((1.2f - Mathf.Abs(d + 4.6f)) * SS - (SS - 1) * 0.5f);
                // brighter along the top edge, fading down the sides
                float v = Mathf.InverseLerp(c.y - half.y, c.y + half.y, p.y);
                px[y * tw + x] = new Color(1f, 1f, 1f, line * Mathf.Lerp(0.35f, 1f, v));
            }
            tex.SetPixels(px);
            tex.Apply(true);
            int side = (rr + pad + 1) * SS;
            sp = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), 100f * SS, 0, SpriteMeshType.FullRect, new Vector4(side, side, side, side));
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
        public static Sprite Star() => UiPictures.Find("IconStar") ?? Icon("star", 64, p =>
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

        /// A chunky arrow pointing right (tint it).
        public static Sprite Arrow() => Icon("arrow", 96, p =>
        {
            float Shape(Vector2 q)
            {
                q -= new Vector2(48f, 50f);
                float shaft = Mathf.Max(Mathf.Abs(q.y) - 11f, Mathf.Max(-34f - q.x, q.x - 6f));
                float head = Mathf.Max(0f - q.x, (q.x - 34f) * 0.7071f + Mathf.Abs(q.y) * 0.7071f);
                return Mathf.Min(shaft, head) - 5f;
            }
            return Sticker(p, Shape, 4.5f, q => Color.white, 4f);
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
            int tw = w * SS, th = h * SS;
            var tex = NewTex(tw, th, key);
            var px = new Color[tw * th];
            var c = new Vector2(w * 0.5f, h * 0.5f);
            var half = new Vector2((w - 2) * 0.5f, (h - 2) * 0.5f);
            for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                var p = new Vector2((x + 0.5f) / SS, (y + 0.5f) / SS);
                float d = RoundRect(p, c, half, r);
                float dTop = RoundRect(p, c - new Vector2(0f, 4f), half, r);
                float tone = dTop < -b ? 1f : 0.8f;
                Color col = Color.Lerp(Ink, new Color(tone, tone, tone), Mathf.Clamp01((-d - b) * SS + 0.5f));
                col.a = Cover(d);
                px[y * tw + x] = col;
            }
            tex.SetPixels(px);
            tex.Apply(true);
            int side = (r + 2) * SS;
            sp = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), 100f * SS, 0, SpriteMeshType.FullRect, new Vector4(side, side, side, side));
            sp.name = key;
            cache[key] = sp;
            return sp;
        }

        // ------------------------------------------------------------------ icons

        delegate Color Shade(Vector2 p);

        static Sprite Icon(string key, int size, Shade shade)
        {
            if (cache.TryGetValue(key, out var sp) && sp != null) return sp;
            int ts = size * SS;
            var tex = NewTex(ts, ts, key);
            var px = new Color[ts * ts];
            for (int y = 0; y < ts; y++)
            for (int x = 0; x < ts; x++)
                px[y * ts + x] = shade(new Vector2((x + 0.5f) / SS, (y + 0.5f) / SS));
            tex.SetPixels(px);
            tex.Apply(true);
            sp = Sprite.Create(tex, new Rect(0, 0, ts, ts), new Vector2(0.5f, 0.5f), 100f * SS);
            sp.name = key;
            cache[key] = sp;
            return sp;
        }

        /// Shape with ink border and a soft drop shadow; fill() colors the inside.
        static Color Sticker(Vector2 p, System.Func<Vector2, float> sdf, float border, System.Func<Vector2, Color> fill, float shadowOffset = 5f)
        {
            float d = sdf(p);
            Color body = Color.Lerp(Ink, fill(p), Mathf.Clamp01((-d - border * 0.8f) * SS + 0.5f));
            body.a = Cover(d);
            Color sh = ShadowInk; sh.a = 0.3f * Cover(sdf(p + new Vector2(0f, shadowOffset * 0.8f)));
            return Over(body, sh);
        }

        /// A fishing bobber: red cap, white belly, a little stem.
        public static Sprite Bobber() => UiPictures.Find("IconBobber") ?? Icon("bobber", 128, p =>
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

        public static Sprite Coin() => UiPictures.Find("IconCoin") ?? Icon("coin", 128, p =>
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

        public static Sprite Sun() => UiPictures.Find("IconSun") ?? Icon("sun", 128, p =>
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
        public static Sprite Moon() => UiPictures.Find("IconMoon") ?? Icon("moon", 128, p =>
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

        public static Sprite Cloud() => UiPictures.Find("IconCloud") ?? Icon("cloud", 128, p =>
        {
            var o = new Vector2(64, 62);
            return Sticker(p, q => CloudShape(q, o), 5f, q => CloudFill(q, o, new Color(0.95f, 0.96f, 1f), true));
        });

        public static Sprite Rain() => UiPictures.Find("IconRain") ?? Icon("rain", 128, p =>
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

        public static Sprite Storm() => UiPictures.Find("IconStorm") ?? Icon("storm", 128, p =>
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

        public static Sprite Fog() => UiPictures.Find("IconFog") ?? Icon("fog", 128, p =>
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
        /// The coin jar beside the bag tray (Design/UI.md): sea-glass jar, dock-wood lid, gold coins inside.
        public static Sprite Jar() => UiPictures.Find("IconJar") ?? Icon("jar", 128, p =>
        {
            float Body(Vector2 q) => RoundRect(q, new Vector2(64, 54), new Vector2(40, 42), 16f);
            float Lid(Vector2 q) => RoundRect(q, new Vector2(64, 104), new Vector2(32, 10), 5f);
            float Shape(Vector2 q) => Mathf.Min(Body(q), Lid(q));
            return Sticker(p, Shape, 4.5f, q =>
            {
                if (Lid(q) < 0f) return q.y > 106f ? new Color(0.9f, 0.68f, 0.45f) : new Color(0.83f, 0.6f, 0.37f);
                if (q.y < 60f)
                {
                    // coins: gold, with darker rims every few px and a sparkle
                    Color gold = new Color(1f, 0.79f, 0.24f);
                    float band = Mathf.Repeat(q.y + (q.x * 0.15f), 11f);
                    Color col = band < 2.2f ? new Color(0.89f, 0.6f, 0.16f) : gold;
                    if (Circle(q, new Vector2(48, 44), 4f) < 0f) col = Color.Lerp(col, Color.white, 0.8f);
                    return col;
                }
                Color glass = new Color(0.73f, 0.94f, 0.91f);
                if (Ellipse(q, new Vector2(40, 74), new Vector2(5, 14)) < 0f) glass = Color.Lerp(glass, Color.white, 0.75f);   // shine
                return glass;
            }, 4f);
        });

        // ------------------------------------------------------------------ rare catch reveal

        /// Soft light rays fanning out from the centre (white; tint it). Spin two of them.
        public static Sprite Rays() => Icon("rays", 256, p =>
        {
            var d = p - new Vector2(128, 128);
            float r = d.magnitude / 128f;
            float a = Mathf.Atan2(d.y, d.x);
            float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 7f)), 10f);           // 14 sharp rays
            float ray2 = 0.45f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 7f + 1.5708f)), 22f);   // thin ones between
            float fade = Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 6f);
            return new Color(1f, 1f, 1f, Mathf.Clamp01((ray + ray2) * fade * fade * 1.6f));
        });

        /// A big soft glow disc (white; tint it).
        public static Sprite Glow() => Icon("glow", 128, p =>
        {
            float r = (p - new Vector2(64, 64)).magnitude / 64f;
            float a = Mathf.Clamp01(1f - r);
            return new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
        });

        /// A thin bright ring for shockwaves (white; tint it).
        public static Sprite ShockRing() => Icon("shockring", 256, p =>
        {
            float r = (p - new Vector2(128, 128)).magnitude;
            float band = Mathf.Clamp01(1f - Mathf.Abs(r - 112f) / 12f);
            return new Color(1f, 1f, 1f, band * band);
        });

        /// A four-point twinkle (white; tint it).
        public static Sprite Twinkle() => Icon("twinkle", 64, p =>
        {
            var d = p - new Vector2(32, 32);
            float ax = Mathf.Abs(d.x), ay = Mathf.Abs(d.y);
            float star = Mathf.Clamp01(1f - (Mathf.Sqrt(ax) * Mathf.Sqrt(ay)) / 3.2f) * Mathf.Clamp01(1f - d.magnitude / 31f);
            float core = Mathf.Clamp01(1f - d.magnitude / 9f);
            return new Color(1f, 1f, 1f, Mathf.Clamp01(star * 1.4f + core));
        });

        /// A fishing rod with a reel: white body so the shop can tint it by tier.
        public static Sprite RodIcon() => UiPictures.Find("IconRod") ?? Icon("rod", 128, p =>
        {
            float Pole(Vector2 q) => Capsule(q, new Vector2(26, 18), new Vector2(110, 112), 5f);
            float Grip(Vector2 q) => Capsule(q, new Vector2(24, 16), new Vector2(46, 40), 8.5f);
            float Reel(Vector2 q) => Circle(q, new Vector2(58, 40), 13f);
            float Shape(Vector2 q) => Mathf.Min(Pole(q), Mathf.Min(Grip(q), Reel(q)));
            return Sticker(p, Shape, 4f, q =>
            {
                if (Reel(q) < 0f) return Circle(q, new Vector2(58, 40), 5f) < 0f ? new Color(0.55f, 0.55f, 0.58f) : new Color(0.86f, 0.86f, 0.9f);
                if (Grip(q) < 0f) return new Color(0.72f, 0.5f, 0.32f);
                return Color.white;
            }, 4f);
        });

        /// A round bait lure with a hook (white; tint it).
        public static Sprite BaitIcon() => UiPictures.Find("IconBait") ?? Icon("bait", 128, p =>
        {
            float Ball(Vector2 q) => Ellipse(q, new Vector2(58, 70), new Vector2(34, 30));
            float Tail(Vector2 q) => Capsule(q, new Vector2(88, 74), new Vector2(110, 90), 7f);
            float Hook(Vector2 q) => Mathf.Min(Mathf.Abs(Circle(q, new Vector2(50, 30), 14f)) - 3.5f + (q.y > 30f && q.x > 50f ? 99f : 0f), Capsule(q, new Vector2(64, 30), new Vector2(60, 42), 3.5f));
            float Shape(Vector2 q) => Mathf.Min(Ball(q), Mathf.Min(Tail(q), Hook(q)));
            return Sticker(p, Shape, 4f, q =>
            {
                if (Hook(q) < 0f && Ball(q) > 0f) return new Color(0.7f, 0.72f, 0.78f);
                if (Circle(q, new Vector2(44, 80), 7f) < 0f) return Circle(q, new Vector2(44, 80), 3.5f) < 0f ? UiArt.Ink : Color.white;
                return Ellipse(q, new Vector2(52, 88), new Vector2(14, 7)) < 0f ? Color.white : new Color(0.92f, 0.92f, 0.92f);
            }, 4f);
        });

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
        // "Harbor" palette, see Assets/LanternCove/Design/UI.md. Every colour is from the world.
        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        public static readonly Color Sand = H("#F9E7C6");        // card face: notebook paper
        public static readonly Color SandDeep = H("#F3DDB0");    // nested card
        public static readonly Color Sunk = H("#EAD7A6");        // wells, tracks
        public static readonly Color Deep = H("#2B86D3");        // the rare dark panel: sea blue
        public static readonly Color Aqua = H("#A9F2EA");
        public static readonly Color Foam = H("#FFF6E6");        // text on blue
        public static readonly Color Sun = H("#FFC93C");
        public static readonly Color Bobber = H("#FF7F6E");      // coral roof
        public static readonly Color Kelp = new Color(0.47f, 0.86f, 0.42f);
        public static readonly Color Sea = Sand;                 // old names, kept for callers
        public static readonly Color SeaLight = SandDeep;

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
            o = v < 0.35f ? Deep : nested ? SandDeep : Sand;
            o.a *= c.a;
            return o;
        }

        public static Color Frame(Color panelIn)
        {
            if (panelIn.a < 0.02f) return Color.clear;
            bool accent = Accent(panelIn, out _, out _, out float v);
            Color o = Color.white;
            o.a = (accent ? 0.45f : v < 0.35f ? 0.3f : 0.65f) * panelIn.a;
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
            var w = v > 0.95f ? Sand : Sunk; w.a = c.a; return w;
        }

        /// Text colour on the new panels. Body text (dark or light) becomes foam white, or navy ink
        /// when it sits on a bright panel; bright accents stay, reds turn sunny yellow for contrast.
        public static Color Text(Color c, bool onBright)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s > 0.35f && v > 0.55f)
            {
                // accents stay coloured: lighter on blue, deeper on sand so they keep contrast
                var o = !onBright ? (Reddish(h) ? Sun : Color.Lerp(c, Color.white, 0.3f))
                                  : Color.HSVToRGB(h, Mathf.Max(s, 0.6f), Reddish(h) ? 0.78f : 0.6f);
                o.a = c.a; return o;
            }
            var f = onBright ? UiArt.Ink : Foam; f.a = c.a; return f;
        }

        public static float Luma(Color c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;

        public static bool Neutral(Color panel) { Color.RGBToHSV(panel, out _, out float s, out _); return s < 0.35f; }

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

    /// Marks a label that sits on the world, not on paper: it keeps its own colour and ink outline
    /// even when a card passes behind it.
    public class OnWorld : MonoBehaviour { }

    /// Re-applies UiSkin to a Text whenever game code sets a new colour or text, including inline
    /// <color=#...> tags, and picks ink or foam by how bright the panel behind it is.
    public class TextSkin : MonoBehaviour
    {
        Text txt;
        Image panel;
        readonly List<Image> panels = new List<Image>();
        int searches, stagger;
        bool onIcon;   // panel searches tried; frame offset that spreads them out
        Color lastOut;
        string lastText, lastSource, lastMapped;
        bool done, lastBright, outlined;
        static readonly System.Text.RegularExpressions.Regex Tag = new System.Text.RegularExpressions.Regex("<color=#([0-9A-Fa-f]{6})([0-9A-Fa-f]{2})?>");

        void Awake()
        {
            txt = GetComponent<Text>();
            stagger = Random.Range(0, 60);
            // text drawn straight on an icon (a level disc, a burst badge) keeps its own colours
            var pimg = transform.parent != null ? transform.parent.GetComponent<Image>() : null;
            onIcon = pimg != null && pimg.sprite != null && !pimg.sprite.name.StartsWith("glass") && !pimg.sprite.name.StartsWith("track");
            for (var t = transform.parent; t != null; t = t.parent)
            {
                var img = t.GetComponent<Image>();
                if (img != null && img.sprite != null && img.sprite.name.StartsWith("glass")) panels.Add(img);
            }
            Apply();
        }

        void LateUpdate() { Apply(); }

        /// Text that is a sibling of its card (not a child) still needs to know what it sits on:
        /// collect the glass panels on the same canvas whose rect covers the text's centre, smallest first.
        void FindPanelUnder()
        {
            var canvas = txt.canvas != null ? txt.canvas.rootCanvas : null;
            if (canvas == null) return;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 centre = RectTransformUtility.WorldToScreenPoint(cam, txt.rectTransform.TransformPoint(txt.rectTransform.rect.center));
            var hits = new List<Image>();
            foreach (var img in canvas.GetComponentsInChildren<Image>())
                if (img.sprite != null && img.sprite.name.StartsWith("glass") && !img.transform.IsChildOf(transform)
                    && RectTransformUtility.RectangleContainsScreenPoint(img.rectTransform, centre, cam)) hits.Add(img);
            hits.Sort((a, b) => (a.rectTransform.rect.width * a.rectTransform.rect.height).CompareTo(b.rectTransform.rect.width * b.rectTransform.rect.height));
            panels.AddRange(hits);
        }

        void Apply()
        {
            if (txt == null || onIcon) return;
            // the panel that decides the text colour is the nearest one you can actually see:
            // faint highlight strips (row tints) are skipped in favour of the card under them
            panel = null;
            // retry once a second (panels may be hidden on the title screen), then every 5 s: free-floating titles have no card
            if (panels.Count == 0 && Time.frameCount % (searches < 40 ? 60 : 300) == stagger) { searches++; FindPanelUnder(); }
            foreach (var pi in panels) if (pi != null && pi.color.a > 0.3f) { panel = pi; break; }
            if (!outlined && !done) outlined = GetComponent<ThickOutline>() != null;
            if (!outlined && Time.frameCount % 30 == 0) outlined = GetComponent<ThickOutline>() != null;
            // outlined titles keep cream-with-ink on coloured ribbons; on a plain sand card the
            // outline is dropped and the text turns ink, or it would be white on cream (Design/UI.md)
            // ...and on a very light accent (sunny yellow) too: white on yellow does not read
            bool onSand = panel != null && UiSkin.Bright(panel.color) && (UiSkin.Neutral(panel.color) || UiSkin.Luma(panel.color) > 0.75f);
            if (outlined && onSand)
            {
                var ol = GetComponent<ThickOutline>();
                if (ol != null && ol.enabled) { ol.enabled = false; txt.SetVerticesDirty(); }
                outlined = false;
            }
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
