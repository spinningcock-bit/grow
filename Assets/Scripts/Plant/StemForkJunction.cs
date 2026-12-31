using Grow.Core;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Rounded bulb at a shoot fork so lateral stems visually merge with their parent.
    /// </summary>
    public class StemForkJunction : MonoBehaviour
    {
        public static StemForkJunction Create(Transform parent, float girth)
        {
            GameObject junctionObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            junctionObject.name = "ForkJunction";
            Object.Destroy(junctionObject.GetComponent<Collider>());
            junctionObject.transform.SetParent(parent, false);
            junctionObject.transform.localPosition = Vector3.zero;
            junctionObject.transform.localRotation = Quaternion.identity;
            float diameter = Mathf.Max(girth * 1.15f, 0.045f);
            junctionObject.transform.localScale = Vector3.one * diameter;

            MeshRenderer renderer = junctionObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = GrowStylizedMaterials.Stem;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;

            return junctionObject.AddComponent<StemForkJunction>();
        }
    }
}