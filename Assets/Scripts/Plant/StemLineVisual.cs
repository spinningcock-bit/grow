using Grow.Core;
using UnityEngine;

namespace Grow.Plant
{
    public static class StemLineVisual
    {
        static readonly Color StemLineStart = new(0.34f, 0.7f, 0.26f, 1f);
        static readonly Color StemLineEnd = new(0.46f, 0.82f, 0.34f, 1f);

        public static void Configure(LineRenderer line, bool worldSpace)
        {
            line.positionCount = 2;
            line.useWorldSpace = worldSpace;
            line.alignment = LineAlignment.View;
            line.numCapVertices = 5;
            line.numCornerVertices = 5;
            line.textureMode = LineTextureMode.Stretch;
            ApplyStemLineMaterial(line);
        }

        public static void ApplyStemLineMaterial(LineRenderer line)
        {
            if (line == null)
            {
                return;
            }

            Material stemLine = GrowStylizedMaterials.StemLine;
            if (stemLine != null)
            {
                line.sharedMaterial = stemLine;
            }

            line.startColor = StemLineStart;
            line.endColor = StemLineEnd;
        }

        public static void SetThickness(LineRenderer line, float baseWidth)
        {
            SetTaperedThickness(line, baseWidth, baseWidth * 0.82f);
        }

        public static void SetTaperedThickness(LineRenderer line, float baseWidth, float tipWidth)
        {
            line.startWidth = Mathf.Max(0.001f, baseWidth);
            line.endWidth = Mathf.Max(0.001f, tipWidth);
        }

        public static void ApplySoilAnchored(LineRenderer line, Vector3 soilWorld, float worldHeight)
        {
            ApplySoilAnchored(line, soilWorld, worldHeight, Vector3.zero);
        }

        public static void ApplySoilAnchored(
            LineRenderer line,
            Vector3 soilWorld,
            float worldHeight,
            Vector3 tipSwayWorld)
        {
            line.enabled = worldHeight > 0.001f;
            line.useWorldSpace = true;
            Vector3 tip = soilWorld + Vector3.up * worldHeight + tipSwayWorld;
            line.SetPosition(0, soilWorld);
            line.SetPosition(1, tip);
        }

        public static void ApplyLocalUp(LineRenderer line, float localHeight)
        {
            ApplyLocalUp(line, localHeight, Vector3.zero);
        }

        public static void ApplyLocalUp(LineRenderer line, float localHeight, Vector3 tipSwayLocal, float baseOverlap = 0f)
        {
            line.enabled = localHeight + baseOverlap > 0.001f;
            line.useWorldSpace = false;
            line.SetPosition(0, new Vector3(0f, -baseOverlap, 0f));
            line.SetPosition(1, new Vector3(tipSwayLocal.x, localHeight, tipSwayLocal.z));
        }
    }
}