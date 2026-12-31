using Grow.Audio;
using Grow.CameraSystem;
using Grow.Plant;
using Grow.Roots;
using Grow.UI;
using Grow.World;
using UnityEngine;

namespace Grow.Core
{
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] PlantCore plant;
        [SerializeField] FogOfWarReveal fogOfWar;
        [SerializeField] CameraModeController cameraController;
        [SerializeField] ResourceBarUI resourceBar;
        [SerializeField] RootGrowthController rootGrowthController;
        [SerializeField] ShootGrowthController shootGrowthController;

        SeedPlacementController seedPlacement;

        void Awake()
        {
            DisplaySettings.ApplySaved();

            if (GetComponent<GrowthPoints>() == null)
            {
                gameObject.AddComponent<GrowthPoints>();
            }

            if (GetComponent<PlayerSeedInventory>() == null)
            {
                gameObject.AddComponent<PlayerSeedInventory>();
            }

            if (GetComponent<PlayerPlantRegistry>() == null)
            {
                gameObject.AddComponent<PlayerPlantRegistry>();
            }

            if (GetComponent<SatelliteSeedPlacementController>() == null)
            {
                gameObject.AddComponent<SatelliteSeedPlacementController>();
            }

            if (GetComponent<GrowVisualDirector>() == null)
            {
                gameObject.AddComponent<GrowVisualDirector>();
            }

            if (GetComponent<GrowPostFxController>() == null)
            {
                gameObject.AddComponent<GrowPostFxController>();
            }

            if (GetComponent<GrowGrowthVfx>() == null)
            {
                gameObject.AddComponent<GrowGrowthVfx>();
            }

            if (GetComponent<EnvironmentController>() == null)
            {
                gameObject.AddComponent<EnvironmentController>();
            }

            if (GetComponent<PlantGrowthSystems>() == null)
            {
                gameObject.AddComponent<PlantGrowthSystems>();
            }

            if (GetComponent<RootBattleSystem>() == null)
            {
                gameObject.AddComponent<RootBattleSystem>();
            }

            if (GetComponent<WorldSurfaceVisuals>() == null)
            {
                gameObject.AddComponent<WorldSurfaceVisuals>();
            }

            CameraModeController camera = cameraController != null
                ? cameraController
                : FindFirstObjectByType<CameraModeController>();
            if (camera != null && camera.GetComponent<UndergroundViewMask>() == null)
            {
                camera.gameObject.AddComponent<UndergroundViewMask>();
            }

            if (GetComponent<DayNightCycle>() == null)
            {
                gameObject.AddComponent<DayNightCycle>();
            }

            if (GetComponent<GardenNeighborhoodVisuals>() == null)
            {
                gameObject.AddComponent<GardenNeighborhoodVisuals>();
            }

            if (GetComponent<GardenPopulation>() == null)
            {
                gameObject.AddComponent<GardenPopulation>();
            }

            if (GetComponent<CanopyShadeSystem>() == null)
            {
                gameObject.AddComponent<CanopyShadeSystem>();
            }

            if (GetComponent<GrowAudioDirector>() == null)
            {
                gameObject.AddComponent<GrowAudioDirector>();
            }

            if (GetComponent<TitleMenuController>() == null)
            {
                gameObject.AddComponent<TitleMenuController>();
            }

            if (GetComponent<GrowRunController>() == null)
            {
                gameObject.AddComponent<GrowRunController>();
            }

            if (GetComponent<GrowPauseMenuController>() == null)
            {
                gameObject.AddComponent<GrowPauseMenuController>();
            }

            if (GetComponent<NutrientHoverTooltip>() == null)
            {
                gameObject.AddComponent<NutrientHoverTooltip>();
            }

            seedPlacement = GetComponent<SeedPlacementController>();
            if (seedPlacement == null)
            {
                seedPlacement = gameObject.AddComponent<SeedPlacementController>();
            }

            seedPlacement.Configure(plant, cameraController, fogOfWar, resourceBar, rootGrowthController);

            ConfigureGameplayCanvas();

            GameObject nutrientsParent = GameObject.Find("Nutrients");
            if (nutrientsParent != null && nutrientsParent.GetComponent<NutrientField>() == null)
            {
                nutrientsParent.AddComponent<NutrientField>();
            }

            EnsureShootGrowth();
            EnsureShootGrowthController();
        }

        void EnsureShootGrowthController()
        {
            if (shootGrowthController == null)
            {
                shootGrowthController = GetComponent<ShootGrowthController>();
            }

            if (shootGrowthController == null)
            {
                shootGrowthController = gameObject.AddComponent<ShootGrowthController>();
            }
        }

        void EnsureNutrientFieldBuilt(Vector3 surfacePosition)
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

            if (!field.IsBuilt)
            {
                field.BuildField(surfacePosition);
            }
        }

        void EnsureShootGrowth()
        {
            if (plant == null)
            {
                return;
            }

            Transform aboveGround = plant.AboveGroundRoot;
            if (aboveGround == null)
            {
                return;
            }

            PlantShootGrowth shootGrowth = aboveGround.GetComponent<PlantShootGrowth>();
            if (shootGrowth == null)
            {
                shootGrowth = aboveGround.gameObject.AddComponent<PlantShootGrowth>();
            }

            shootGrowth.ConfigureForPlayer();

            PlantFloweringSystem flowering = aboveGround.GetComponent<PlantFloweringSystem>();
            if (flowering == null)
            {
                flowering = aboveGround.gameObject.AddComponent<PlantFloweringSystem>();
            }

            flowering.Initialize(plant);

            PlantSupportCollapse support = plant.GetComponent<PlantSupportCollapse>();
            if (support == null)
            {
                support = plant.gameObject.AddComponent<PlantSupportCollapse>();
            }

            support.Initialize(plant, SpeciesSession.Current);
        }

        void Start()
        {
            TitleMenuController titleMenu = GetComponent<TitleMenuController>();
            if (titleMenu != null && !titleMenu.IsDismissed)
            {
                return;
            }

            if (seedPlacement != null && seedPlacement.AwaitingPlacement)
            {
                return;
            }

            BeginGameplay();
        }

        void BeginGameplay()
        {
            if (plant == null)
            {
                plant = FindFirstObjectByType<PlantCore>();
            }

            if (fogOfWar == null)
            {
                fogOfWar = FindFirstObjectByType<FogOfWarReveal>();
            }

            if (cameraController == null)
            {
                cameraController = FindFirstObjectByType<CameraModeController>();
            }

            if (plant == null || cameraController == null)
            {
                Debug.LogWarning("Grow: Assign plant and camera references on GameBootstrap.");
                return;
            }

            EnsureNutrientFieldBuilt(plant.transform.position);
            PopulateGarden(plant.transform.position);

            if (plant.RootNetwork != null)
            {
                plant.RootNetwork.ConfigureForPlayer();
                if (!plant.RootNetwork.HasRoots)
                {
                    plant.RootNetwork.BuildStartingRoots();
                }
            }

            if (fogOfWar != null)
            {
                fogOfWar.Initialize(plant.RootNetwork);
            }
            else
            {
                Debug.LogWarning("Grow: FogOfWarReveal not found — fog reveal will be skipped.");
            }

            cameraController.Initialize(plant.transform);
            resourceBar?.Initialize();
            rootGrowthController?.Initialize(plant.RootNetwork);

            if (shootGrowthController == null)
            {
                shootGrowthController = GetComponent<ShootGrowthController>();
            }

            if (shootGrowthController != null)
            {
                shootGrowthController.enabled = true;
                shootGrowthController.Initialize(plant.GetComponentInChildren<PlantShootGrowth>());
            }
        }

        void PopulateGarden(Vector3 plantPosition)
        {
            GardenPopulation population = GetComponent<GardenPopulation>();
            if (population == null)
            {
                population = FindFirstObjectByType<GardenPopulation>();
            }

            population?.PopulateAround(plantPosition);
        }

        static void ConfigureGameplayCanvas()
        {
            Canvas gameplayCanvas = GrowGameplayCanvas.GetCanvas();
            if (gameplayCanvas == null)
            {
                return;
            }

            GrowGameplayCanvas.FixCanvasTransform(gameplayCanvas);
            GrowGameplayCanvas.EnsureHud();

            GrowRunUI runUi = gameplayCanvas.GetComponent<GrowRunUI>();
            if (runUi == null)
            {
                runUi = gameplayCanvas.gameObject.AddComponent<GrowRunUI>();
            }

            runUi.enabled = false;

            PrototypeHintsUI legacyHints = gameplayCanvas.GetComponent<PrototypeHintsUI>();
            if (legacyHints != null)
            {
                legacyHints.enabled = false;
                Destroy(legacyHints);
            }
        }
    }
}