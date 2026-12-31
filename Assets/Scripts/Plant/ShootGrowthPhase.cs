using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Alternates shoot lengthening with girth thickening. Repeats until max height is reached.
    /// </summary>
    public class ShootGrowthPhase
    {
        float segmentStartHeight;
        float currentGirth;
        float targetGirth;
        float minWidth;
        float maxWidth;
        float maxGirthCap;
        float heightPhaseLength;
        int thickenCycles;
        bool thickening;

        public bool IsThickening => thickening;
        public float CurrentGirth => currentGirth;

        public void Reset(float minStemWidth, float maxStemWidth, float heightSegmentLength)
        {
            Begin(minStemWidth, maxStemWidth, heightSegmentLength, minStemWidth);
        }

        public void Begin(float minStemWidth, float maxStemWidth, float heightSegmentLength, float startGirth)
        {
            minWidth = minStemWidth;
            maxWidth = maxStemWidth;
            heightPhaseLength = Mathf.Max(0.12f, heightSegmentLength);
            maxGirthCap = maxStemWidth * 1.22f;
            segmentStartHeight = 0f;
            thickenCycles = 0;
            thickening = false;
            currentGirth = Mathf.Clamp(startGirth, minWidth, maxGirthCap);
            targetGirth = Mathf.Min(
                currentGirth + (maxWidth - minWidth) * 0.14f,
                maxGirthCap);
        }

        public bool WantsGrowth(float height, float maxHeight)
        {
            if (thickening)
            {
                return currentGirth < targetGirth - 0.0005f;
            }

            if (height < maxHeight - 0.001f)
            {
                return true;
            }

            return currentGirth < targetGirth - 0.0005f;
        }

        public GrowthStep Apply(
            ref float height,
            float maxHeight,
            float delta,
            float widthSpeedRatio,
            out float consumed)
        {
            consumed = 0f;
            if (delta <= 0f)
            {
                return GrowthStep.None;
            }

            if (thickening || ShouldEnterThickening(height, maxHeight))
            {
                thickening = true;
                float widthRatio = Mathf.Max(0.15f, widthSpeedRatio);
                float girthBefore = currentGirth;
                float widthDelta = delta * widthRatio;
                currentGirth = Mathf.Min(currentGirth + widthDelta, targetGirth);
                float girthApplied = currentGirth - girthBefore;
                if (girthApplied > 0.0001f)
                {
                    consumed = Mathf.Min(delta, girthApplied / widthRatio);
                }

                if (currentGirth >= targetGirth - 0.0005f)
                {
                    thickening = false;
                    segmentStartHeight = height;
                    thickenCycles++;
                    float step = (maxWidth - minWidth) * Mathf.Lerp(0.28f, 0.12f, Mathf.Clamp01(thickenCycles / 6f));
                    targetGirth = Mathf.Min(currentGirth + step, maxGirthCap);
                }

                return GrowthStep.Width;
            }

            float heightRoom = Mathf.Max(0f, maxHeight - height);
            float heightApplied = Mathf.Min(delta, heightRoom);
            if (heightApplied <= 0.0001f)
            {
                return GrowthStep.None;
            }

            height += heightApplied;
            consumed = heightApplied;

            if (height - segmentStartHeight >= heightPhaseLength)
            {
                thickening = true;
            }

            return GrowthStep.Height;
        }

        bool ShouldEnterThickening(float height, float maxHeight)
        {
            return !thickening
                && height >= maxHeight - 0.001f
                && currentGirth < targetGirth - 0.0005f;
        }

        public enum GrowthStep
        {
            None,
            Height,
            Width
        }
    }
}