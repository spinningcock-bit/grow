using Grow.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.Plant
{
    /// <summary>
    /// Higher-detail species blooms from layered primitives (soft clay look).
    /// </summary>
    public static class FlowerBloomBuilder
    {
        public readonly struct BloomBuildResult
        {
            public BloomBuildResult(Transform root, float heightOffset, float radius)
            {
                Root = root;
                HeightOffset = heightOffset;
                Radius = radius;
            }

            public Transform Root { get; }
            public float HeightOffset { get; }
            public float Radius { get; }
        }

        public static BloomBuildResult Build(
            Transform parent,
            FlowerSpeciesDefinition species,
            float scale,
            string materialKey = "FlowerBloom")
        {
            string id = species != null ? species.id : "sunflower";
            return id switch
            {
                "sunflower" => BuildSunflower(parent, species, scale, materialKey),
                "delphinium" => BuildDelphinium(parent, species, scale, materialKey),
                "hollyhock" => BuildHollyhock(parent, species, scale, materialKey),
                "foxglove" => BuildFoxglove(parent, species, scale, materialKey),
                "snapdragon" => BuildSnapdragon(parent, species, scale, materialKey),
                _ => BuildSunflower(parent, species, scale, materialKey),
            };
        }

        static BloomBuildResult BuildSunflower(Transform parent, FlowerSpeciesDefinition species, float scale, string materialKey)
        {
            GameObject root = new("SunflowerBloom");
            root.transform.SetParent(parent, false);

            Color petal = species?.flowerColor ?? new Color(0.98f, 0.82f, 0.12f);
            Color petalTip = Color.Lerp(petal, Color.white, 0.28f);
            Color petalDeep = Color.Lerp(petal, new Color(0.85f, 0.45f, 0.08f), 0.35f);
            Color disk = new(0.42f, 0.28f, 0.1f);
            Color diskRim = new(0.55f, 0.36f, 0.12f);
            Color sepal = new(0.28f, 0.52f, 0.22f);

            // Seed disk — layered for depth
            SpawnPart(PrimitiveType.Sphere, root.transform, Vector3.zero,
                new Vector3(0.22f, 0.12f, 0.22f) * scale, Quaternion.identity, disk, 0.1f, materialKey);
            SpawnPart(PrimitiveType.Sphere, root.transform, Vector3.up * 0.02f * scale,
                new Vector3(0.18f, 0.08f, 0.18f) * scale, Quaternion.identity, diskRim, 0.14f, materialKey);

            // Spiral seed texture (tiny bumps on disk)
            const int seedDots = 18;
            for (int i = 0; i < seedDots; i++)
            {
                float a = i * 137.5f;
                float r = (0.04f + (i % 5) * 0.018f) * scale;
                Quaternion rot = Quaternion.Euler(0f, a, 0f);
                Vector3 pos = rot * Vector3.forward * r + Vector3.up * 0.04f * scale;
                SpawnPart(PrimitiveType.Sphere, root.transform, pos,
                    Vector3.one * 0.018f * scale, Quaternion.identity,
                    Color.Lerp(disk, diskRim, (i % 3) / 2f), 0.08f, materialKey);
            }

            // Outer petal ring
            const int petalCount = 22;
            for (int i = 0; i < petalCount; i++)
            {
                float angle = i * 360f / petalCount;
                float tipBias = (i % 2) * 0.02f;
                Quaternion rotation = Quaternion.Euler(12f + tipBias * 40f, angle, (i % 3 - 1) * 4f);
                Vector3 offset = rotation * Vector3.forward * 0.24f * scale;
                Color color = i % 3 == 0 ? petalTip : (i % 3 == 1 ? petal : petalDeep);

                // Flat rounded petal (sphere squashed + tip)
                SpawnPart(PrimitiveType.Sphere, root.transform, offset + Vector3.up * 0.015f * scale,
                    new Vector3(0.07f, 0.028f, 0.2f) * scale, rotation, color, 0.22f, materialKey);
                SpawnPart(PrimitiveType.Sphere, root.transform, offset + rotation * Vector3.forward * 0.08f * scale,
                    new Vector3(0.045f, 0.02f, 0.08f) * scale, rotation, Color.Lerp(color, Color.white, 0.15f), 0.18f, materialKey);
            }

            // Inner shorter petal ring for fullness
            for (int i = 0; i < 12; i++)
            {
                float angle = (i + 0.5f) * 360f / 12f;
                Quaternion rotation = Quaternion.Euler(22f, angle, 0f);
                Vector3 offset = rotation * Vector3.forward * 0.16f * scale;
                SpawnPart(PrimitiveType.Sphere, root.transform, offset,
                    new Vector3(0.05f, 0.02f, 0.12f) * scale, rotation, petalDeep, 0.14f, materialKey);
            }

            // Sepals under head
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f;
                Quaternion rotation = Quaternion.Euler(55f, angle, 0f);
                Vector3 offset = rotation * Vector3.forward * 0.1f * scale + Vector3.down * 0.03f * scale;
                SpawnPart(PrimitiveType.Sphere, root.transform, offset,
                    new Vector3(0.04f, 0.015f, 0.08f) * scale, rotation, sepal, 0.08f, materialKey);
            }

            // Face petals in the XY plane so the head looks sideways when parent pitches ~80°.
            root.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return new BloomBuildResult(root.transform, 0.28f * scale, 0.55f * scale);
        }

        static BloomBuildResult BuildDelphinium(Transform parent, FlowerSpeciesDefinition species, float scale, string materialKey)
        {
            GameObject root = new("DelphiniumBloom");
            root.transform.SetParent(parent, false);

            Color bloom = species?.flowerColor ?? new Color(0.34f, 0.48f, 0.95f);
            Color accent = Color.Lerp(bloom, Color.white, 0.4f);
            Color deep = Color.Lerp(bloom, new Color(0.15f, 0.12f, 0.45f), 0.35f);
            Color eye = new(0.95f, 0.92f, 0.45f);
            Color stem = new(0.32f, 0.55f, 0.28f);

            SpawnPart(PrimitiveType.Cylinder, root.transform, Vector3.zero,
                new Vector3(0.035f, 0.28f, 0.035f) * scale, Quaternion.identity, stem, 0.08f, materialKey);

            const int floretCount = 10;
            for (int i = 0; i < floretCount; i++)
            {
                float t = i / (float)(floretCount - 1);
                float y = Mathf.Lerp(0.02f, 0.42f, t) * scale;
                float side = Mathf.Sin(i * 1.7f) * 0.055f * scale;
                float z = Mathf.Cos(i * 1.3f) * 0.03f * scale;
                Vector3 pos = new Vector3(side, y, z);
                float size = Mathf.Lerp(0.1f, 0.065f, t);

                // Floret body
                SpawnPart(PrimitiveType.Sphere, root.transform, pos,
                    Vector3.one * size * scale, Quaternion.identity, Color.Lerp(bloom, deep, t * 0.4f), 0.2f, materialKey);

                // 4 tiny petal lobes
                for (int p = 0; p < 4; p++)
                {
                    float a = p * 90f + i * 12f;
                    Quaternion rot = Quaternion.Euler(-15f, a, 0f);
                    Vector3 petalPos = pos + rot * Vector3.forward * (size * 0.45f * scale);
                    SpawnPart(PrimitiveType.Sphere, root.transform, petalPos,
                        new Vector3(0.035f, 0.02f, 0.05f) * scale * (1.1f - t * 0.3f),
                        rot, p % 2 == 0 ? accent : bloom, 0.18f, materialKey);
                }

                SpawnPart(PrimitiveType.Sphere, root.transform, pos + Vector3.forward * 0.03f * scale,
                    Vector3.one * 0.022f * scale, Quaternion.identity, eye, 0.28f, materialKey);
            }

            // Top bud
            SpawnPart(PrimitiveType.Sphere, root.transform, Vector3.up * 0.48f * scale,
                new Vector3(0.05f, 0.07f, 0.05f) * scale, Quaternion.identity, deep, 0.12f, materialKey);

            return new BloomBuildResult(root.transform, 0.5f * scale, 0.2f * scale);
        }

        static BloomBuildResult BuildHollyhock(Transform parent, FlowerSpeciesDefinition species, float scale, string materialKey)
        {
            GameObject root = new("HollyhockBloom");
            root.transform.SetParent(parent, false);

            Color petal = species?.flowerColor ?? new Color(0.92f, 0.42f, 0.58f);
            Color inner = Color.Lerp(petal, Color.white, 0.48f);
            Color throat = new(0.72f, 0.28f, 0.48f);
            Color rim = Color.Lerp(petal, new Color(0.75f, 0.2f, 0.35f), 0.25f);

            SpawnPart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, -0.05f * scale, 0f),
                new Vector3(0.12f, 0.07f, 0.12f) * scale, Quaternion.identity, throat, 0.1f, materialKey);

            SpawnPart(PrimitiveType.Sphere, root.transform, Vector3.zero,
                new Vector3(0.2f, 0.09f, 0.2f) * scale, Quaternion.identity, inner, 0.22f, materialKey);

            // Stamen cluster
            for (int i = 0; i < 7; i++)
            {
                float a = i * 360f / 7f;
                Vector3 pos = Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.04f * scale + Vector3.up * 0.04f * scale;
                SpawnPart(PrimitiveType.Sphere, root.transform, pos,
                    Vector3.one * 0.02f * scale, Quaternion.identity, new Color(0.95f, 0.85f, 0.35f), 0.3f, materialKey);
            }

            const int petalCount = 6;
            for (int i = 0; i < petalCount; i++)
            {
                float angle = i * 360f / petalCount;
                Quaternion rotation = Quaternion.Euler(6f, angle, (i % 2) * 3f);
                Vector3 offset = rotation * Vector3.forward * 0.18f * scale;

                SpawnPart(PrimitiveType.Sphere, root.transform, offset,
                    new Vector3(0.16f, 0.04f, 0.2f) * scale, rotation, petal, 0.2f, materialKey);
                SpawnPart(PrimitiveType.Sphere, root.transform, offset + Vector3.up * 0.02f * scale,
                    new Vector3(0.12f, 0.035f, 0.12f) * scale, rotation, Color.Lerp(petal, inner, 0.4f), 0.16f, materialKey);
                // Soft rim edge
                SpawnPart(PrimitiveType.Sphere, root.transform, offset + rotation * Vector3.forward * 0.06f * scale,
                    new Vector3(0.1f, 0.025f, 0.08f) * scale, rotation, rim, 0.14f, materialKey);
            }

            return new BloomBuildResult(root.transform, 0.36f * scale, 0.34f * scale);
        }

        static BloomBuildResult BuildFoxglove(Transform parent, FlowerSpeciesDefinition species, float scale, string materialKey)
        {
            GameObject root = new("FoxgloveBloom");
            root.transform.SetParent(parent, false);

            Color tube = species?.flowerColor ?? new Color(0.78f, 0.34f, 0.82f);
            Color lip = Color.Lerp(tube, Color.white, 0.32f);
            Color deep = Color.Lerp(tube, new Color(0.45f, 0.12f, 0.5f), 0.35f);
            Color spot = new(0.98f, 0.88f, 0.42f);
            Color stem = new(0.3f, 0.5f, 0.26f);

            SpawnPart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.1f * scale, 0f),
                new Vector3(0.032f, 0.22f, 0.032f) * scale, Quaternion.identity, stem, 0.08f, materialKey);

            const int bellCount = 7;
            for (int i = 0; i < bellCount; i++)
            {
                float t = i / (float)(bellCount - 1);
                float y = (0.08f - i * 0.1f) * scale;
                float size = Mathf.Lerp(0.1f, 0.07f, t);
                Quaternion rotation = Quaternion.Euler(8f + i * 5f, i * 8f, 0f);
                Vector3 pos = new Vector3(Mathf.Sin(i) * 0.015f * scale, y, i * 0.015f * scale);

                // Bell tube
                SpawnPart(PrimitiveType.Cylinder, root.transform, pos,
                    new Vector3(size, 0.11f, size) * scale, rotation, Color.Lerp(tube, deep, t * 0.4f), 0.16f, materialKey);
                // Open lip
                SpawnPart(PrimitiveType.Sphere, root.transform, pos + rotation * new Vector3(0f, -0.08f * scale, 0.02f * scale),
                    new Vector3(size * 1.25f, 0.05f, size * 1.15f) * scale, rotation, lip, 0.2f, materialKey);
                // Speckles inside lip
                for (int s = 0; s < 3; s++)
                {
                    Vector3 speck = pos + rotation * new Vector3((s - 1) * 0.025f * scale, -0.05f * scale, 0.04f * scale);
                    SpawnPart(PrimitiveType.Sphere, root.transform, speck,
                        Vector3.one * 0.018f * scale, Quaternion.identity, spot, 0.28f, materialKey);
                }
            }

            // Top buds
            SpawnPart(PrimitiveType.Sphere, root.transform, Vector3.up * 0.28f * scale,
                new Vector3(0.05f, 0.07f, 0.05f) * scale, Quaternion.identity, deep, 0.1f, materialKey);
            SpawnPart(PrimitiveType.Sphere, root.transform, Vector3.up * 0.34f * scale,
                new Vector3(0.035f, 0.05f, 0.035f) * scale, Quaternion.identity, deep * 0.9f, 0.08f, materialKey);

            return new BloomBuildResult(root.transform, 0.34f * scale, 0.18f * scale);
        }

        static BloomBuildResult BuildSnapdragon(Transform parent, FlowerSpeciesDefinition species, float scale, string materialKey)
        {
            GameObject root = new("SnapdragonBloom");
            root.transform.SetParent(parent, false);

            Color petal = species?.flowerColor ?? new Color(0.98f, 0.46f, 0.38f);
            Color upper = Color.Lerp(petal, Color.white, 0.28f);
            Color lower = Color.Lerp(petal, new Color(0.85f, 0.25f, 0.2f), 0.2f);
            Color throat = new(0.95f, 0.78f, 0.35f);
            Color deep = Color.Lerp(petal, new Color(0.6f, 0.15f, 0.12f), 0.35f);

            // Throat / mouth
            SpawnPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, 0.04f * scale),
                new Vector3(0.12f, 0.1f, 0.14f) * scale, Quaternion.identity, throat, 0.14f, materialKey);
            SpawnPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, 0.08f * scale),
                new Vector3(0.08f, 0.07f, 0.08f) * scale, Quaternion.identity, deep, 0.1f, materialKey);

            // Upper "dragon" hood — layered
            SpawnPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.06f * scale, 0.1f * scale),
                new Vector3(0.16f, 0.08f, 0.14f) * scale, Quaternion.Euler(-22f, 0f, 0f), upper, 0.22f, materialKey);
            SpawnPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.09f * scale, 0.14f * scale),
                new Vector3(0.1f, 0.05f, 0.1f) * scale, Quaternion.Euler(-30f, 0f, 0f), Color.Lerp(upper, Color.white, 0.2f), 0.18f, materialKey);

            // Lower lip
            SpawnPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, -0.05f * scale, 0.1f * scale),
                new Vector3(0.14f, 0.06f, 0.14f) * scale, Quaternion.Euler(28f, 0f, 0f), lower, 0.2f, materialKey);
            SpawnPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, -0.04f * scale, 0.16f * scale),
                new Vector3(0.08f, 0.04f, 0.08f) * scale, Quaternion.Euler(18f, 0f, 0f), Color.Lerp(lower, throat, 0.3f), 0.16f, materialKey);

            // Side "cheeks"
            SpawnPart(PrimitiveType.Sphere, root.transform, new Vector3(-0.08f * scale, 0.02f * scale, 0.12f * scale),
                new Vector3(0.07f, 0.05f, 0.09f) * scale, Quaternion.Euler(-8f, -28f, 10f), upper, 0.18f, materialKey);
            SpawnPart(PrimitiveType.Sphere, root.transform, new Vector3(0.08f * scale, 0.02f * scale, 0.12f * scale),
                new Vector3(0.07f, 0.05f, 0.09f) * scale, Quaternion.Euler(-8f, 28f, -10f), upper, 0.18f, materialKey);

            // Small side florets for a fuller spike feel
            for (int i = 0; i < 3; i++)
            {
                float y = (0.12f + i * 0.08f) * scale;
                SpawnPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, y, -0.02f * scale),
                    Vector3.one * (0.06f - i * 0.008f) * scale, Quaternion.identity,
                    Color.Lerp(petal, deep, i * 0.2f), 0.14f, materialKey);
            }

            return new BloomBuildResult(root.transform, 0.3f * scale, 0.24f * scale);
        }

        static GameObject SpawnPart(
            PrimitiveType type,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Quaternion localRotation,
            Color color,
            float emission,
            string materialKey)
        {
            GameObject part = GrowPropFactory.SpawnPrimitive(
                type,
                type.ToString(),
                parent,
                CreateMaterial(color, emission, materialKey),
                localPosition,
                localRotation,
                localScale);
            return part;
        }

        static Material CreateMaterial(Color color, float emission, string materialKey)
        {
            Material material = GrowShaderLibrary.CreatePlantClayMaterial(materialKey);
            if (material == null)
            {
                material = GrowShaderLibrary.CreateLitMaterial(materialKey);
            }

            if (material == null)
            {
                return null;
            }

            float boostedEmission = Mathf.Max(0.18f, emission * 1.55f);
            material.SetColor("_BaseColor", color);
            if (material.HasProperty("_RimColor"))
            {
                material.SetColor("_RimColor", Color.Lerp(color, Color.white, 0.5f));
                material.SetColor("_SssColor", Color.Lerp(color, Color.white, 0.4f));
                material.SetFloat("_SssStrength", 0.6f);
                material.SetFloat("_Wrap", 0.52f);
                material.SetFloat("_RimStrength", 0.75f);
                material.SetFloat("_Cull", 0f);
            }

            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * boostedEmission);
            material.SetFloat("_Smoothness", 0.32f);
            return material;
        }
    }
}
