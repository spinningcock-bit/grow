using Grow.Audio;
using Grow.Core;
using Grow.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.Plant
{
    public class DispersedSeed : MonoBehaviour
    {
        [SerializeField] float gravity = 7.5f;
        [SerializeField] float allelopathyRadius = 2.6f;
        [SerializeField] float weedSuppressionScale = 0.34f;
        [SerializeField] float weedSuppressionSeconds = 52f;
        [SerializeField] float groundHeight = 0.04f;

        Vector3 velocity;
        FlowerSpeciesDefinition species;
        bool landed;

        public void Launch(Vector3 origin, Vector3 initialVelocity, FlowerSpeciesDefinition flowerSpecies)
        {
            transform.position = origin;
            velocity = initialVelocity;
            species = flowerSpecies;
            BuildVisual();
        }

        void Update()
        {
            if (landed)
            {
                return;
            }

            GrowRunController run = GrowRunController.Instance;
            if (run != null && !run.AllowsGrowth)
            {
                return;
            }

            EnvironmentController environment = FindFirstObjectByType<EnvironmentController>();
            float wind = environment != null ? environment.WindSpeed * 0.08f : 0f;
            Vector3 windPush = Vector3.right * wind;

            velocity += (Vector3.down * gravity + windPush) * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(velocity.normalized, 180f * Time.deltaTime, Space.World);

            if (transform.position.y <= groundHeight)
            {
                Land();
            }
        }

        void Land()
        {
            landed = true;
            Vector3 landPoint = transform.position;
            landPoint.y = groundHeight;
            transform.position = landPoint;

            ApplyAllelopathy(landPoint);
            PlayerSeedInventory.Instance?.AddSeeds(1, species);
            GrowAudioDirector.Instance?.PlayNutrientCollect();
            Destroy(gameObject, 0.35f);
        }

        void ApplyAllelopathy(Vector3 landPoint)
        {
            GardenPopulation population = FindFirstObjectByType<GardenPopulation>();
            if (population == null)
            {
                return;
            }

            for (int i = 0; i < population.Weeds.Count; i++)
            {
                PlantCore weed = population.Weeds[i];
                if (weed == null || !weed.isActiveAndEnabled)
                {
                    continue;
                }

                float distance = Vector3.Distance(weed.transform.position, landPoint);
                if (distance > allelopathyRadius)
                {
                    continue;
                }

                WeedGrowthModifier modifier = weed.GetComponent<WeedGrowthModifier>();
                if (modifier == null)
                {
                    modifier = weed.gameObject.AddComponent<WeedGrowthModifier>();
                }

                modifier.ApplySuppression(weedSuppressionScale, weedSuppressionSeconds);
            }
        }

        void BuildVisual()
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "SeedBody";
            body.transform.SetParent(transform, false);
            body.transform.localScale = Vector3.one * 0.1f;
            Object.Destroy(body.GetComponent<Collider>());

            Color tint = species != null ? species.seedTint : new Color(0.42f, 0.3f, 0.12f);
            Material material = GrowShaderLibrary.CreateLitMaterial("DispersedSeed");
            if (material != null)
            {
                material.SetColor("_BaseColor", tint);
                material.SetColor("_EmissionColor", tint * 0.18f);
                material.EnableKeyword("_EMISSION");
                body.GetComponent<Renderer>().sharedMaterial = material;
                body.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}