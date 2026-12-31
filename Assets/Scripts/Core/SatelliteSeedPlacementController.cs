using Grow.CameraSystem;
using Grow.Input;
using Grow.Plant;
using Grow.Roots;
using Grow.UI;
using Grow.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Grow.Core
{
    /// <summary>
    /// Spend collected seeds to place additional player plants in the garden.
    /// </summary>
    public class SatelliteSeedPlacementController : MonoBehaviour
    {
        [SerializeField] CameraModeController cameraController;
        [SerializeField] FogOfWarReveal fogOfWar;
        [SerializeField] RootGrowthController rootGrowthController;
        [SerializeField] ShootGrowthController shootGrowthController;
        [SerializeField] float groundHeight = 0f;
        [SerializeField] float seedHoverHeight = 0.06f;
        [SerializeField] float seedPreviewScale = 0.48f;
        [SerializeField] float placementBounds = 12f;
        [SerializeField] float minPlantSpacing = 2.4f;
        [SerializeField] float seedFollowSmoothTime = 0.45f;
        [SerializeField] float seedRotateSpeed = 6f;
        [SerializeField] float seedBobSpeed = 1.1f;

        Transform seedVisual;
        Vector3 previewPosition;
        Vector3 seedFollowVelocity;
        Vector3 seedTargetPosition;
        bool placementActive;
        FlowerSpeciesDefinition placementSpecies;
        int nextPlantIndex = 1;
        int placementStartFrame = -1;
        CameraViewMode resumeViewOnExit = CameraViewMode.Underground;

        public bool IsPlacing => placementActive;

        void Awake()
        {
            ResolveReferences();
            SyncPlacementBoundsFromGarden();
        }

        void ResolveReferences()
        {
            cameraController ??= FindFirstObjectByType<CameraModeController>();
            fogOfWar ??= FindFirstObjectByType<FogOfWarReveal>();
            rootGrowthController ??= FindFirstObjectByType<RootGrowthController>();
            shootGrowthController ??= FindFirstObjectByType<ShootGrowthController>();
        }

        void SyncPlacementBoundsFromGarden()
        {
            GardenNeighborhoodVisuals neighborhood = FindFirstObjectByType<GardenNeighborhoodVisuals>();
            if (neighborhood != null)
            {
                placementBounds = neighborhood.GardenHalfSize - 1.4f;
            }
        }

        public bool TryBeginPlacement()
        {
            PlayerSeedInventory inventory = PlayerSeedInventory.Instance;
            if (inventory == null || !inventory.CanSpendSeed())
            {
                return false;
            }

            placementSpecies = inventory.StoredSpecies ?? SpeciesSession.Current;
            if (placementSpecies == null)
            {
                return false;
            }

            placementActive = true;
            placementStartFrame = Time.frameCount;
            resumeViewOnExit = cameraController != null
                ? cameraController.ViewMode
                : CameraViewMode.Underground;
            Vector3 anchor = GetGardenAnchor();
            previewPosition = FindClearPreviewStart(anchor);
            seedTargetPosition = previewPosition;
            seedFollowVelocity = Vector3.zero;
            CreateSeedVisual();
            cameraController?.EnterPlacementMode(anchor);
            cameraController?.SetPlacementFocus(previewPosition);
            GrowRunController.Instance?.NotifySeedPlacementStarted();
            return true;
        }

        public void CancelPlacement()
        {
            EndPlacementSession(restoreCameraToActivePlant: true);
        }

        void Update()
        {
            if (!placementActive)
            {
                return;
            }

            GrowInputReader input = GrowInputReader.Instance;
            if (input != null && input.CancelPressedThisFrame)
            {
                CancelPlacement();
                return;
            }

            UpdatePreviewPosition();
            UpdateSeedVisual();
            cameraController?.SetPlacementFocus(previewPosition);

            if (input == null)
            {
                return;
            }

            if (input.ClickReleasedThisFrame
                && !IsPointerOverUI()
                && Time.frameCount > placementStartFrame)
            {
                TryConfirmPlacement();
            }
        }

        void UpdatePreviewPosition()
        {
            Camera camera = ResolvePlacementCamera();
            GrowInputReader input = GrowInputReader.Instance;
            if (camera == null || input == null)
            {
                return;
            }

            Vector3 anchor = GetGardenAnchor();

            Ray ray = camera.ScreenPointToRay(input.PointerPosition);
            Plane groundPlane = new(Vector3.up, new Vector3(anchor.x, groundHeight, anchor.z));
            if (!groundPlane.Raycast(ray, out float distance))
            {
                return;
            }

            Vector3 hit = ray.GetPoint(distance);
            hit.y = groundHeight;
            Vector3 local = hit - anchor;
            local.x = Mathf.Clamp(local.x, -placementBounds, placementBounds);
            local.z = Mathf.Clamp(local.z, -placementBounds, placementBounds);
            seedTargetPosition = anchor + local;
            previewPosition = Vector3.SmoothDamp(
                previewPosition,
                seedTargetPosition,
                ref seedFollowVelocity,
                seedFollowSmoothTime);
        }

        void UpdateSeedVisual()
        {
            if (seedVisual == null)
            {
                return;
            }

            float bob = Mathf.Sin(Time.time * seedBobSpeed) * 0.012f;
            seedVisual.position = previewPosition + Vector3.up * (seedHoverHeight + bob);
            seedVisual.Rotate(Vector3.up, seedRotateSpeed * Time.deltaTime, Space.World);
        }

        void TryConfirmPlacement()
        {
            Vector3 plantPosition = seedTargetPosition;
            if (!IsValidPlacementPosition(plantPosition))
            {
                GrowRunController.Instance?.NotifyPlacementBlocked(
                    "Too close to another plant — move the seed further away.");
                return;
            }

            PlayerSeedInventory inventory = PlayerSeedInventory.Instance;
            if (inventory == null || !inventory.TryConsumeSeed(out FlowerSpeciesDefinition species))
            {
                EndPlacementSession(restoreCameraToActivePlant: true);
                return;
            }

            PlantCore newPlant = SpawnPlant(plantPosition, species);
            if (newPlant == null)
            {
                inventory.AddSeeds(1, species);
                EndPlacementSession(restoreCameraToActivePlant: true);
                GrowRunController.Instance?.NotifyPlacementBlocked("Could not plant here — try another spot.");
                return;
            }

            PlayerPlantRegistry registry = PlayerPlantRegistry.Instance;
            registry?.Register(newPlant, setAsActive: true);

            RootNetwork newRoots = newPlant.RootNetwork;
            if (newRoots != null)
            {
                fogOfWar?.RegisterPlayerNetwork(newRoots);
            }

            // Give the new plant its own nutrient pocket underground.
            ExpandNutrientsForSatellite(plantPosition, species);

            EndPlacementSession(restoreCameraToActivePlant: false, focusPlant: newPlant.transform);

            GrowRunController.Instance?.NotifySatellitePlanted(registry != null ? registry.Plants.Count : 1);
        }

        void ExpandNutrientsForSatellite(Vector3 plantPosition, FlowerSpeciesDefinition species)
        {
            NutrientField field = NutrientField.Resolve();
            if (field == null)
            {
                return;
            }

            if (species != null)
            {
                field.ConfigureForSpecies(species);
            }

            // Dedicated pocket under the new seed plant (does not wipe existing nodes).
            NutrientField.EnsurePocketAround(plantPosition, NutrientField.CompanionPocketCount);
        }

        void EndPlacementSession(bool restoreCameraToActivePlant, Transform focusPlant = null)
        {
            placementActive = false;
            placementSpecies = null;
            placementStartFrame = -1;

            if (seedVisual != null)
            {
                Destroy(seedVisual.gameObject);
                seedVisual = null;
            }

            if (cameraController == null)
            {
                ClearSelectedUi();
                return;
            }

            Transform focus = focusPlant;
            if (focus == null && restoreCameraToActivePlant)
            {
                PlantCore active = PlantCore.Player;
                focus = active != null ? active.transform : null;
            }

            bool recenterOnPlant = focusPlant != null && !restoreCameraToActivePlant;
            cameraController.ExitPlacementMode(
                focus,
                resumeViewOnExit,
                forceView: false,
                recenterOnPlant: recenterOnPlant);
            ClearSelectedUi();
            RestoreGameplayControl();
        }

        void RestoreGameplayControl()
        {
            PlantCore activePlant = PlantCore.Player;
            if (activePlant == null)
            {
                return;
            }

            if (rootGrowthController != null)
            {
                rootGrowthController.enabled = true;
                RootNetwork roots = activePlant.RootNetwork;
                if (roots != null)
                {
                    rootGrowthController.Initialize(roots);
                }
            }

            if (shootGrowthController != null)
            {
                shootGrowthController.enabled = true;
                PlantShootGrowth shootGrowth = activePlant.GetComponentInChildren<PlantShootGrowth>(true);
                if (shootGrowth != null)
                {
                    shootGrowthController.Initialize(shootGrowth);
                }
            }
        }

        static void ClearSelectedUi()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        Vector3 FindClearPreviewStart(Vector3 anchor)
        {
            for (int ring = 1; ring <= 6; ring++)
            {
                float radius = minPlantSpacing * ring;
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f * Mathf.Deg2Rad;
                    Vector3 candidate = anchor + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                    candidate = ClampToGarden(candidate, anchor);
                    if (IsValidPlacementPosition(candidate))
                    {
                        return candidate;
                    }
                }
            }

            Vector3 fallback = anchor + Vector3.forward * minPlantSpacing;
            return ClampToGarden(fallback, anchor);
        }

        Vector3 ClampToGarden(Vector3 worldPosition, Vector3 anchor)
        {
            Vector3 local = worldPosition - anchor;
            local.x = Mathf.Clamp(local.x, -placementBounds, placementBounds);
            local.z = Mathf.Clamp(local.z, -placementBounds, placementBounds);
            worldPosition = anchor + local;
            worldPosition.y = groundHeight;
            return worldPosition;
        }

        bool IsValidPlacementPosition(Vector3 position)
        {
            PlayerPlantRegistry registry = PlayerPlantRegistry.Instance;
            if (registry == null)
            {
                return true;
            }

            for (int i = 0; i < registry.Plants.Count; i++)
            {
                PlantCore existing = registry.Plants[i];
                if (existing == null)
                {
                    continue;
                }

                Vector3 delta = existing.transform.position - position;
                delta.y = 0f;
                if (delta.sqrMagnitude < minPlantSpacing * minPlantSpacing)
                {
                    return false;
                }
            }

            return true;
        }

        PlantCore SpawnPlant(Vector3 position, FlowerSpeciesDefinition species)
        {
            Transform parent = PlayerPlantRegistry.Instance != null
                ? PlayerPlantRegistry.Instance.transform.Find("PlayerPlants")
                : null;

            PlantCore plant = GardenPlantBuilder.CreatePlayerPlant(parent, position);
            if (plant == null)
            {
                return null;
            }

            plant.name = $"Plant_Satellite_{nextPlantIndex++}";
            plant.gameObject.SetActive(true);

            if (plant.Stem != null)
            {
                plant.Stem.ResetAtSoil();
            }

            PlantSpeciesApplicator.Apply(plant, species);

            PlantShootGrowth shootGrowth = plant.AboveGroundRoot.GetComponent<PlantShootGrowth>();
            shootGrowth?.EnsureMainStemSetup();

            PlantFloweringSystem flowering = plant.AboveGroundRoot.GetComponent<PlantFloweringSystem>();
            if (flowering == null)
            {
                flowering = plant.AboveGroundRoot.gameObject.AddComponent<PlantFloweringSystem>();
            }

            flowering.Initialize(plant);
            flowering.ResetForNewPlant();

            PlantSupportCollapse support = plant.GetComponent<PlantSupportCollapse>();
            if (support == null)
            {
                support = plant.gameObject.AddComponent<PlantSupportCollapse>();
            }

            support.Initialize(plant, species);

            return plant;
        }

        void CreateSeedVisual()
        {
            if (seedVisual != null)
            {
                Destroy(seedVisual.gameObject);
            }

            GameObject seedObject = new("SatelliteSeedPreview");
            Mesh seedMesh = GrowArtLibrary.SeedMesh;
            Renderer renderer;
            if (seedMesh != null)
            {
                MeshFilter filter = seedObject.AddComponent<MeshFilter>();
                filter.sharedMesh = seedMesh;
                renderer = seedObject.AddComponent<MeshRenderer>();
                seedObject.transform.localScale = Vector3.one * seedPreviewScale;
            }
            else
            {
                seedObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                seedObject.name = "SatelliteSeedPreview";
                seedObject.transform.localScale = Vector3.one * seedPreviewScale;
                Object.Destroy(seedObject.GetComponent<Collider>());
                renderer = seedObject.GetComponent<Renderer>();
            }

            Material material = GrowShaderLibrary.CreateLitMaterial("SatelliteSeedPreview");
            if (material != null)
            {
                Color seedColor = placementSpecies?.seedTint ?? new Color(0.62f, 0.42f, 0.14f, 1f);
                material.SetColor("_BaseColor", seedColor);
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.Lerp(seedColor, Color.white, 0.2f) * 0.6f);
                renderer.sharedMaterial = material;
            }

            seedVisual = seedObject.transform;
            seedVisual.position = previewPosition + Vector3.up * seedHoverHeight;
        }

        Camera ResolvePlacementCamera()
        {
            if (cameraController != null)
            {
                Camera camera = cameraController.ActiveCamera;
                if (camera != null)
                {
                    return camera;
                }
            }

            return Camera.main;
        }

        static Vector3 GetGardenAnchor()
        {
            return PlayerPlantRegistry.Instance != null
                ? PlayerPlantRegistry.Instance.GardenAnchor
                : Vector3.zero;
        }

        static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}