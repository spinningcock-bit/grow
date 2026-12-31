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
    [DefaultExecutionOrder(-100)]
    public class SeedPlacementController : MonoBehaviour
    {
        [SerializeField] PlantCore plant;
        [SerializeField] CameraModeController cameraController;
        [SerializeField] FogOfWarReveal fogOfWar;
        [SerializeField] ResourceBarUI resourceBar;
        [SerializeField] RootGrowthController rootGrowthController;
        [SerializeField] ShootGrowthController shootGrowthController;
        [SerializeField] float groundHeight = 0f;
        [SerializeField] float seedHoverHeight = 0.06f;
        [SerializeField] float seedPreviewScale = 0.52f;
        [SerializeField] float placementBounds = 12f;
        [SerializeField] float seedFollowSmoothTime = 0.55f;
        [SerializeField] float seedRotateSpeed = 6f;
        [SerializeField] float seedBobSpeed = 1.1f;
        Transform seedVisual;
        Vector3 previewPosition;
        Vector3 seedFollowVelocity;
        Vector3 seedTargetPosition;
        bool awaitingPlacement = true;
        int placementStartFrame = -1;

        public bool AwaitingPlacement => awaitingPlacement;

        public void Configure(
            PlantCore plantCore,
            CameraModeController camera,
            FogOfWarReveal fog,
            ResourceBarUI resourceUi,
            RootGrowthController rootController)
        {
            plant = plantCore ?? plant;
            cameraController = camera ?? cameraController;
            fogOfWar = fog ?? fogOfWar;
            resourceBar = resourceUi ?? resourceBar;
            rootGrowthController = rootController ?? rootGrowthController;

            SyncPlacementBoundsFromGarden();
            ResolveMissingReferences();
            PrepareForPlacement();
        }

        void Awake()
        {
            SyncPlacementBoundsFromGarden();
            ResolveMissingReferences();
            PrepareForPlacement();
        }

        void SyncPlacementBoundsFromGarden()
        {
            GardenNeighborhoodVisuals neighborhood = FindFirstObjectByType<GardenNeighborhoodVisuals>();
            if (neighborhood != null)
            {
                placementBounds = neighborhood.GardenHalfSize;
            }
        }

        void ResolveMissingReferences()
        {
            if (plant == null)
            {
                plant = FindFirstObjectByType<PlantCore>();
            }

            if (cameraController == null)
            {
                cameraController = FindFirstObjectByType<CameraModeController>();
            }

            if (fogOfWar == null)
            {
                fogOfWar = FindFirstObjectByType<FogOfWarReveal>();
            }

            if (resourceBar == null)
            {
                resourceBar = FindFirstObjectByType<ResourceBarUI>();
            }

            if (rootGrowthController == null)
            {
                rootGrowthController = FindFirstObjectByType<RootGrowthController>();
            }
        }

        void PrepareForPlacement()
        {
            if (!awaitingPlacement)
            {
                return;
            }

            if (plant != null && plant.gameObject.activeSelf)
            {
                plant.gameObject.SetActive(false);
            }

            if (rootGrowthController != null)
            {
                rootGrowthController.enabled = false;
            }

            if (shootGrowthController == null)
            {
                shootGrowthController = FindFirstObjectByType<ShootGrowthController>();
            }

            if (shootGrowthController != null)
            {
                shootGrowthController.enabled = false;
            }
        }

        void Start()
        {
            TitleMenuController titleMenu = FindFirstObjectByType<TitleMenuController>();
            if (titleMenu != null && !titleMenu.IsDismissed)
            {
                enabled = false;
                return;
            }

            BeginPlacementFlow();
        }

        public void BeginPlacementFlow()
        {
            GrowSaveData pendingSave = GrowSaveSystem.ConsumePendingLoad();
            if (pendingSave != null)
            {
                if (!string.IsNullOrEmpty(pendingSave.speciesId))
                {
                    SpeciesSession.SetById(pendingSave.speciesId);
                }

                FinishPlacementAt(
                    new Vector3(pendingSave.plantX, pendingSave.plantY, pendingSave.plantZ),
                    pendingSave);
                return;
            }

            if (!SpeciesSession.HasSelection)
            {
                SpeciesSession.Set(FlowerSpeciesRegistry.Species[0]);
            }

            previewPosition = Vector3.zero;
            seedTargetPosition = previewPosition;
            placementStartFrame = Time.frameCount;
            CreateSeedVisual();
            cameraController?.EnterPlacementMode(previewPosition);

            GrowHudUI hud = GrowGameplayCanvas.EnsureHud();
            if (hud != null)
            {
                // Placement UI only — no second "OK" gate (how-to already ran).
                hud.ShowGameplayHud(placementActive: true);
                hud.SkipPlacementIntro();
            }

            if (resourceBar != null)
            {
                resourceBar.gameObject.SetActive(true);
            }

            resourceBar?.Initialize();
        }

        void Update()
        {
            if (!awaitingPlacement)
            {
                return;
            }

            UpdatePreviewPosition();
            UpdateSeedVisual();
            cameraController?.SetPlacementFocus(previewPosition);
        }

        void LateUpdate()
        {
            if (!awaitingPlacement)
            {
                return;
            }

            GrowInputReader input = GrowInputReader.Instance;
            if (input == null)
            {
                return;
            }

            // Ignore the same click/release that closed the how-to / flower pick.
            if (Time.frameCount <= placementStartFrame + 1)
            {
                return;
            }

            if (input.ClickReleasedThisFrame && !IsPointerOverUI())
            {
                ConfirmPlacement();
            }
        }

        void UpdatePreviewPosition()
        {
            Camera camera = cameraController != null ? cameraController.ActiveCamera : Camera.main;
            GrowInputReader input = GrowInputReader.Instance;
            if (camera == null || input == null)
            {
                return;
            }

            Ray ray = camera.ScreenPointToRay(input.PointerPosition);
            Plane groundPlane = new(Vector3.up, new Vector3(0f, groundHeight, 0f));
            if (!groundPlane.Raycast(ray, out float distance))
            {
                return;
            }

            Vector3 hit = ray.GetPoint(distance);
            hit.y = groundHeight;
            hit.x = Mathf.Clamp(hit.x, -placementBounds, placementBounds);
            hit.z = Mathf.Clamp(hit.z, -placementBounds, placementBounds);
            seedTargetPosition = hit;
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

        void ConfirmPlacement()
        {
            if (plant == null)
            {
                return;
            }

            FinishPlacementAt(seedTargetPosition);
        }

        void FinishPlacementAt(Vector3 plantPosition, GrowSaveData restoreData = null)
        {
            if (plant == null)
            {
                return;
            }

            awaitingPlacement = false;
            previewPosition = plantPosition;
            plant.transform.position = plantPosition;
            plant.gameObject.SetActive(true);
            PlayerPlantRegistry.Instance?.Register(plant, setAsActive: true, isGardenAnchor: true);

            GrowHudUI hud = GrowGameplayCanvas.EnsureHud();
            hud?.ShowGameplayHud(placementActive: false);

            if (plant.Stem != null)
            {
                plant.Stem.ResetAtSoil();
            }

            FlowerSpeciesDefinition species = SpeciesSession.Current ?? FlowerSpeciesRegistry.Species[0];
            PlantSpeciesApplicator.Apply(plant, species);

            PlantShootGrowth shootGrowth = plant.AboveGroundRoot.GetComponent<PlantShootGrowth>();
            shootGrowth?.ConfigureForPlayer();
            shootGrowth?.EnsureMainStemSetup();

            PlantFloweringSystem flowering = plant.AboveGroundRoot.GetComponent<PlantFloweringSystem>();
            if (flowering == null)
            {
                flowering = plant.AboveGroundRoot.gameObject.AddComponent<PlantFloweringSystem>();
            }

            flowering.Initialize(plant);

            BuildNutrientField(plantPosition, species);

            RootNetwork network = plant.RootNetwork;
            if (network != null)
            {
                network.ConfigureForPlayer();
                network.BuildStartingRoots();
            }

            PopulateGarden(plantPosition);
            BeginGameplay();

            if (restoreData != null)
            {
                GrowSaveSystem.ApplyLoadedResources(restoreData);
            }

            GrowRunController runController = GetComponent<GrowRunController>();
            if (runController == null)
            {
                runController = FindFirstObjectByType<GrowRunController>();
            }

            runController?.BeginRun();
            runController?.NotifyGardenPlanted(showFirstSessionNudge: restoreData == null);

            cameraController?.ExitPlacementMode(plant.transform);

            if (seedVisual != null)
            {
                Destroy(seedVisual.gameObject);
                seedVisual = null;
            }
        }

        void PopulateGarden(Vector3 plantPosition)
        {
            GardenPopulation population = GetComponent<GardenPopulation>();
            if (population == null)
            {
                population = FindFirstObjectByType<GardenPopulation>();
            }

            if (population == null)
            {
                GameObject systems = GameObject.Find("GameSystems");
                if (systems != null)
                {
                    population = systems.GetComponent<GardenPopulation>();
                    if (population == null)
                    {
                        population = systems.AddComponent<GardenPopulation>();
                    }
                }
            }

            population?.PopulateAround(plantPosition);
        }

        void BuildNutrientField(Vector3 plantPosition, FlowerSpeciesDefinition species)
        {
            GameObject nutrients = GameObject.Find("Nutrients");
            if (nutrients == null)
            {
                return;
            }

            NutrientField field = nutrients.GetComponent<NutrientField>();
            if (field == null)
            {
                field = nutrients.AddComponent<NutrientField>();
            }

            field.ConfigureForSpecies(species);
            field.BuildField(plantPosition);
        }

        void BeginGameplay()
        {
            if (rootGrowthController != null)
            {
                rootGrowthController.enabled = true;
            }

            ResolveMissingReferences();

            if (plant == null || cameraController == null)
            {
                Debug.LogWarning("Grow: Seed placement could not start gameplay — plant or camera missing.");
                return;
            }

            if (fogOfWar == null)
            {
                Debug.LogWarning("Grow: FogOfWarReveal not found — fog reveal will be skipped.");
            }
            else
            {
                fogOfWar.Initialize(plant.RootNetwork);
            }

            rootGrowthController?.Initialize(plant.RootNetwork);

            if (shootGrowthController == null)
            {
                shootGrowthController = FindFirstObjectByType<ShootGrowthController>();
            }

            if (shootGrowthController != null)
            {
                shootGrowthController.enabled = true;
                shootGrowthController.Initialize(plant.GetComponentInChildren<PlantShootGrowth>());
            }
        }

        void CreateSeedVisual()
        {
            GameObject seedObject = new("SeedPreview");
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
                seedObject.name = "SeedPreview";
                seedObject.transform.localScale = Vector3.one * seedPreviewScale;
                Collider collider = seedObject.GetComponent<Collider>();
                if (collider != null)
                {
                    Destroy(collider);
                }

                renderer = seedObject.GetComponent<Renderer>();
            }
            Material material = GrowShaderLibrary.CreateLitMaterial("GrowSeedPreview");
            if (material == null)
            {
                return;
            }
            Color seedColor = SpeciesSession.Current?.seedTint ?? new Color(0.62f, 0.42f, 0.14f, 1f);
            material.SetColor("_BaseColor", seedColor);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.Lerp(seedColor, Color.white, 0.2f) * 0.6f);
            renderer.sharedMaterial = material;

            seedVisual = seedObject.transform;
            seedVisual.position = previewPosition + Vector3.up * seedHoverHeight;
        }

        static bool IsPointerOverUI()
        {
            return GrowUiInput.IsPointerOverInteractiveUi();
        }
    }
}