using System.Collections.Generic;
using UnityEngine;

namespace LanternCove
{
    /// Bubble Isle: a springy bubble in a ring of coral. Land on it and it throws you up.
    public class BubblePad : MonoBehaviour
    {
        public Transform dome;
        public float power = 13f;
        float squash, v; Vector3 size;

        void Start() { if (dome != null) size = dome.localScale; }

        void Update()
        {
            var pc = PlayerController.I; if (pc == null || dome == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var d = pc.transform.position - transform.position; float s = transform.lossyScale.x;
            if (d.x * d.x + d.z * d.z < s * s * 0.95f && d.y > -0.3f && d.y < 0.9f * s && pc.Rising <= 0.1f && !pc.Flying && !pc.Swimming && pc.Carrier == null)
            {
                pc.Launch(power); v = -9f;
                AudioHub.Play(AudioHub.Plop, 0.7f, 0.55f); AudioHub.Play(AudioHub.Whoosh, 0.35f, 1.35f);
                FxLibrary.Sparkle(transform.position + Vector3.up * 0.8f, 1.2f);
            }
            v += (-squash * 160f - v * 7f) * dt; squash = Mathf.Clamp(squash + v * dt, -0.55f, 0.55f);
            float b = squash + Mathf.Sin(Time.time * 2.1f + transform.position.x) * 0.03f;
            dome.localScale = new Vector3(size.x * (1f - b * 0.5f), size.y * (1f + b), size.z * (1f - b * 0.5f));
        }
    }
}
