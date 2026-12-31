using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Temporary growth suppression from allelopathic seed landing.
    /// </summary>
    public class WeedGrowthModifier : MonoBehaviour
    {
        [SerializeField] float growthScale = 1f;
        float suppressTimer;

        public float GrowthScale => growthScale;

        public void ApplySuppression(float scale, float durationSeconds)
        {
            growthScale = Mathf.Min(growthScale, Mathf.Clamp(scale, 0.1f, 1f));
            suppressTimer = Mathf.Max(suppressTimer, durationSeconds);
        }

        void Update()
        {
            if (suppressTimer <= 0f)
            {
                return;
            }

            suppressTimer -= Time.deltaTime;
            if (suppressTimer <= 0f)
            {
                growthScale = 1f;
            }
        }
    }
}