using Grow.Core;
using Grow.World;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Decorative neighbor flower — surface visual only, no roots or player control.
    /// </summary>
    public class PassiveGardenFlower : MonoBehaviour
    {
        [SerializeField] float stemHeight = 1.35f;
        [SerializeField] float stemRadius = 0.05f;
        [SerializeField] float bloomRadius = 0.28f;
        [SerializeField] float swayStrength = 3.5f;
        [SerializeField] float swaySpeed = 0.55f;

        Transform bloom;
        float bloomHeightOffset;
        float swayPhase;

        public float CanopyHeight => stemHeight + bloomHeightOffset;
        public float CanopyRadius => bloomRadius * 1.45f;

        public void Build(FlowerSpeciesDefinition species)
        {
            swayPhase = Random.Range(0f, Mathf.PI * 2f);
            Color stemColor = species != null ? species.stemColor * 0.85f : new Color(0.3f, 0.5f, 0.24f);

            GrowPropFactory.SpawnPrimitive(
                PrimitiveType.Cylinder,
                "PassiveStem",
                transform,
                CreateStemMaterial(stemColor),
                new Vector3(0f, stemHeight * 0.5f, 0f),
                Quaternion.identity,
                new Vector3(stemRadius * 2f, stemHeight * 0.5f, stemRadius * 2f));

            FlowerBloomBuilder.BloomBuildResult built = FlowerBloomBuilder.Build(
                transform,
                species,
                bloomRadius,
                "PassiveGardenFlower");
            bloom = built.Root;
            bloomHeightOffset = built.HeightOffset;
            bloom.localPosition = new Vector3(0f, stemHeight, 0f);

            CanopyShadeGroundVisual shade = gameObject.AddComponent<CanopyShadeGroundVisual>();
            shade.Initialize(CanopyHeight);
        }

        void Update()
        {
            if (bloom == null)
            {
                return;
            }

            float wind = PlantWindMotion.GetWindFactor();
            float sway = Mathf.Sin(Time.time * swaySpeed + swayPhase) * swayStrength * wind;
            bloom.localRotation = Quaternion.Euler(sway * 0.35f, sway * 0.2f, sway);
        }

        static Material CreateStemMaterial(Color color)
        {
            Material material = GrowShaderLibrary.CreateLitMaterial("PassiveGardenFlowerStem");
            if (material == null)
            {
                return null;
            }

            material.SetColor("_BaseColor", color);
            material.SetColor("_EmissionColor", color * 0.12f);
            material.EnableKeyword("_EMISSION");
            material.SetFloat("_Smoothness", 0.05f);
            material.SetFloat("_Metallic", 0f);
            return material;
        }
    }
}