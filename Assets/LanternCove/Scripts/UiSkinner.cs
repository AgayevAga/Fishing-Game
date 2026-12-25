using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LanternCove
{
    /// Dresses every UI element in the "expensive" look (2026-12 redesign): dark smoked glass,
    /// a hairline gold frame, ivory serif titles and soft shadows in place of thick cartoon ink.
    /// It works on any canvas, so menus built anywhere in the game follow it without changes.
    public class UiSkinner : MonoBehaviour
    {
        float next;
        readonly HashSet<Object> seen = new HashSet<Object>();

        void LateUpdate()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            foreach (var canvas in FindObjectsByType<Canvas>())
            {
                if (!canvas.isRootCanvas || canvas.name.StartsWith("Menu")) continue;
                foreach (var img in canvas.GetComponentsInChildren<Image>(true)) Dress(img);
                foreach (var txt in canvas.GetComponentsInChildren<Text>(true)) Dress(txt);
            }
        }

        void Dress(Image img)
        {
            if (!seen.Add(img) || img.sprite == null) return;
            string n = img.sprite.name;
            if (n.StartsWith("glass"))
            {
                var skin = img.gameObject.AddComponent<GlassSkin>();
                skin.mode = GlassSkin.Mode.Panel;
                for (var t = img.transform.parent; t != null; t = t.parent)
                {
                    var pi = t.GetComponent<Image>();
                    if (pi != null && pi.sprite != null && pi.sprite.name.StartsWith("glass")) { skin.nested = true; break; }
                }
                if (!int.TryParse(n.Substring(5), out int rim)) return;   // Blender paper has its own edge
                var go = new GameObject("Frame", typeof(RectTransform));
                var rt = (RectTransform)go.transform;
                rt.SetParent(img.transform, false);
                rt.SetAsFirstSibling();   // drawn over the panel, under its content
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var f = go.AddComponent<Image>();
                f.sprite = UiArt.Frame(rim);
                f.type = Image.Type.Sliced;
                f.raycastTarget = false;
                skin.frame = f;
                seen.Add(f);
            }
            else if (n.StartsWith("track"))
            {
                img.gameObject.AddComponent<GlassSkin>().mode = GlassSkin.Mode.Track;
            }
        }

        void Dress(Text t)
        {
            if (!seen.Add(t)) return;
            if (t.GetComponent<OnWorld>() == null) t.gameObject.AddComponent<TextSkin>();
            var o = t.GetComponent<ThickOutline>();
            if (o != null)
            {
                // a soft shadow, not an ink outline
                // chunky navy outline, like the world's ink lines
                o.color = UiArt.Ink;
                o.size = Mathf.Clamp(o.size, 2.5f, 4f);
                o.steps = 12;
                o.shadowOffset = new Vector2(0f, -o.size);
                o.shadowAlpha = 0.45f;
                t.SetVerticesDirty();
            }
            else
            {

            }
        }
    }
}
