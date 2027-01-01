using UnityEngine;

namespace LanternCove
{
    /// Grey boxes for the rising sea (test menu): three split bridges next to each other, and a big dome behind them.
    public class CakeSeaTest : MonoBehaviour
    {
        static readonly Color Toast = new Color(0.8f, 0.58f, 0.38f), Biscuit = new Color(0.88f, 0.71f, 0.5f), Dough = new Color(0.95f, 0.78f, 0.42f);
        static readonly float[] Wide = { 1.3f, 2.2f, 3.2f }; readonly Transform[] a = new Transform[3], b = new Transform[3]; Transform dome; float high;

        internal static CakeSea.Set Build()
        {
            var pc = PlayerController.I; var p = pc.transform.position; if (!IcingTest.Find(p, pc.Yaw, out var at, out float yaw)) { at = new Vector2(p.x, p.z); yaw = pc.Yaw; }
            var t = new GameObject("Rising sea test").AddComponent<CakeSeaTest>(); float h = Island.Height(at.x, at.y); for (int i = 0; i < 12; i++) h = Mathf.Max(h, Island.Height(at.x + Mathf.Sin(i * 0.5236f) * 7f, at.y + Mathf.Cos(i * 0.5236f) * 7f));
            t.transform.SetPositionAndRotation(new Vector3(at.x, h + 0.9f, at.y), Quaternion.Euler(0f, yaw, 0f)); t.Make(); Physics.SyncTransforms(); pc.Warp(t.transform.TransformPoint(new Vector3(0f, 0.1f, -3f)), yaw, 0f);
            return new CakeSea.Set { Rise = t.Rise, Crack = t.Crack, Top = () => t.dome.position + Vector3.up * t.high * 25f, Pot = i => t.transform.TransformPoint(new Vector3(-7f + (i - 1) * 5f, 0f, -3.2f)), Gone = () => { if (t != null) Destroy(t.gameObject); } };
        }

        void Make()
        {
            IcingTest.Part(transform, PrimitiveType.Cube, new Vector3(0f, -0.6f, -4.4f), new Vector3(17f, 1.2f, 4f), Biscuit);      // you start here
            for (int i = 0; i < 3; i++)
            {
                a[i] = Side(i, -1); b[i] = Side(i, 1); var c = new GameObject("Crack " + (i + 1)).AddComponent<IcingCrack>(); c.transform.SetParent(transform, false); c.id = "test:sea" + (i + 1); c.number = i + 1; c.width = 3.2f; c.edgeA = a[i].GetChild(0); c.edgeB = b[i].GetChild(0);
            }
            dome = IcingTest.Part(transform, PrimitiveType.Sphere, new Vector3(0f, -4f, 62f), new Vector3(70f, 1f, 50f), Dough).transform; Destroy(dome.GetComponent<Collider>()); Rise(0f); for (int i = 1; i <= 3; i++) Crack(i, 0f);
        }
        Transform Side(int i, int s) { var t = new GameObject("Side").transform; t.SetParent(transform, false); t.localPosition = new Vector3((i - 1) * 5f, 0f, 0f); var e = new GameObject("Edge").transform; e.SetParent(t, false); IcingTest.Part(t, PrimitiveType.Cube, new Vector3(0f, -0.6f, s * 2f), new Vector3(3.6f, 1.2f, 4f), Toast); return t; }
        void Rise(float k) { high = k; if (dome != null) dome.localScale = new Vector3(70f, 0.5f + 50f * k, 50f); }
        void Crack(int i, float k) { if (a[i - 1] == null) return; float g = Mathf.Max(0.02f, Wide[i - 1] * k) * 0.5f; var p = a[i - 1].localPosition; p.z = -g; a[i - 1].localPosition = p; p.z = g; b[i - 1].localPosition = p; }
    }
}
