using UnityEngine;
using UnityEngine.UI;

namespace Grow.UI
{
    public class TitleSeedPulse : MonoBehaviour
    {
        Image glow;
        float phase;

        void Awake()
        {
            if (transform.childCount > 0 && transform.GetChild(0).TryGetComponent(out Image childGlow))
            {
                glow = childGlow;
            }
        }

        void Update()
        {
            phase += Time.deltaTime * 1.8f;
            float pulse = 0.85f + Mathf.Sin(phase) * 0.15f;
            transform.localScale = Vector3.one * pulse;

            if (glow != null)
            {
                Color color = glow.color;
                color.a = 0.16f + (Mathf.Sin(phase * 1.4f) + 1f) * 0.12f;
                glow.color = color;
            }
        }
    }
}