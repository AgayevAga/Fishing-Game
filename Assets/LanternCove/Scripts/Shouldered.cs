using UnityEngine;

namespace LanternCove
{
    /// A stick over the right shoulder with the paw round its front end: it goes where the paw goes and always lies on the shoulder.
    [DefaultExecutionOrder(450)]
    public class Shouldered : MonoBehaviour
    {
        public Puppet by;
        static Paw Fist => new Paw(.33f, .8f, .26f, new Vector3(-.85f, .1f, -.3f), curl: .95f, fingers: new Vector3(-.25f, .85f, .4f));
        void Start() { if (by != null) by.PoseR = Fist; }
        void LateUpdate()
        {
            if (by == null) return; by.PoseR = Fist; var paw = by.PawR; if (paw == null) return; float k = by.size;
            var palm = by.rig.InverseTransformPoint(paw.TransformPoint((new Vector3(.095f, -.385f, .05f) - ArmSkin.W) * k)); var over = new Vector3(.4f, .85f, -.03f) * k; var d = palm - over;
            transform.localPosition = palm; transform.localRotation = Quaternion.LookRotation(d, Vector3.up); transform.localScale = Vector3.one * k;
        }
        void OnDestroy() { if (by != null) by.PoseR = null; }
    }
}
