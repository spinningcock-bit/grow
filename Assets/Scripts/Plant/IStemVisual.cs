using UnityEngine;

namespace Grow.Plant
{
    public interface IStemVisual
    {
        float CurrentHeight { get; }
        float CurrentGirth { get; }
        bool IsThickening { get; }
        void SetHeight(float height);
        void SetGirth(float baseWidth);
        void SetThickness(float baseWidth);
        Vector3 GetTipWorldPosition();
    }
}