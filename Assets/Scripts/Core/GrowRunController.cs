using System;
using Grow.Plant;
using Grow.Roots;
using Grow.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Grow.Core
{
    public class GrowRunController : MonoBehaviour
    {
        public static GrowRunController Instance { get; private set; }

        [SerializeField] PlantCore plant;
        [SerializeField] RootGrowthController rootGrowthController;
        [SerializeField] ShootGrowthController shootGrowthController;

        [Header("Starvation")]
        [SerializeField] float lowResourceThreshold = 10f;
        [SerializeField] float starveDurationSeconds = 10f;
        [SerializeField] float placementGraceSeconds = 75f;

        bool runActive;
        bool plantAlive = true;
        bool hasLost;
        int alivePlantCount = 1;
        float runStartTime;
        float starveTimer;
        string starveCause;

        bool firstNutrientThriveShown;
        bool firstBranchThriveShown;
        bool firstShadeThriveShown;
        bool firstFlowerBudThriveShown;
        bool firstFlowerBloomThriveShown;
        bool gardenPlantedNudgeShown;
        public bool IsRunActive => runActive && !hasLost;
        public bool IsPlantAlive => plantAlive;
        public bool HasLost => hasLost;
        public bool AllowsGrowth => IsRunActive && plantAlive;

        public float StarveDurationSeconds => starveDurationSeconds;

        public float StarveProgress =>
            !runActive || !plantAlive || IsInGracePeriod
                ? 0f
                : Mathf.Clamp01(starveTimer / starveDurationSeconds);

        public float StarveSecondsRemaining =>
            !IsStarving ? starveDurationSeconds : Mathf.Max(0f, starveDurationSeconds - starveTimer);

        public bool IsStarving => runActive && plantAlive && !IsInGracePeriod && starveTimer > 0f;
        public string StarveCause => starveCause ?? string.Empty;

        bool IsInGracePeriod => Time.time - runStartTime < placementGraceSeconds;

        public event Action<string> OnThrive;
        public event Action<string> OnPlantDied;
        public event Action OnRunLost;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            ResolveReferences();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void ResolveReferences()
        {
            plant ??= FindFirstObjectByType<PlantCore>();
            rootGrowthController ??= FindFirstObjectByType<RootGrowthController>();
            shootGrowthController ??= FindFirstObjectByType<ShootGrowthController>();
        }

        public void NotifyGardenPlanted(bool showFirstSessionNudge)
        {
            // Cute pun a moment after a fresh seed plant (not when loading a save).
            if (showFirstSessionNudge)
            {
                GardenPunToast.ShowRandomDelayed(1.5f);
            }

            if (!showFirstSessionNudge || gardenPlantedNudgeShown)
            {
                return;
            }

            gardenPlantedNudgeShown = true;
            OnThrive?.Invoke("Press V to see your roots underground — drag root tips toward nutrients.");
            GrowHudUI hud = GrowGameplayCanvas.EnsureHud();
            hud?.ShowUndergroundViewHint();
        }

        public void BeginRun()
        {
            ResolveReferences();
            runActive = true;
            plantAlive = true;
            hasLost = false;
            alivePlantCount = 1;
            runStartTime = Time.time;
            starveTimer = 0f;
            starveCause = null;
            firstNutrientThriveShown = false;
            firstBranchThriveShown = false;
            firstShadeThriveShown = false;
            firstFlowerBudThriveShown = false;
            firstFlowerBloomThriveShown = false;
            gardenPlantedNudgeShown = false;
            GrowthPoints.Instance?.ResetForNewRun();
            PlayerSeedInventory.Instance?.ResetForNewRun();

            GrowRunUI runUi = FindFirstObjectByType<GrowRunUI>();
            if (runUi != null)
            {
                runUi.enabled = true;
            }
        }

        void Update()
        {
            if (!runActive || hasLost || !plantAlive)
            {
                return;
            }

            if (IsInGracePeriod)
            {
                return;
            }

            GrowthResourceManager resources = GrowthResourceManager.Instance;
            if (resources == null)
            {
                return;
            }

            bool sunLow = resources.Sunlight < lowResourceThreshold;
            bool waterLow = resources.Water < lowResourceThreshold;
            bool nutrientsLow = resources.Nutrients < lowResourceThreshold && firstNutrientThriveShown;

            if (sunLow || waterLow || nutrientsLow)
            {
                starveTimer += Time.deltaTime;
                starveCause ??= GetDominantStarveCause(sunLow, waterLow, nutrientsLow);

                if (starveTimer >= starveDurationSeconds)
                {
                    KillPlant(starveCause);
                }
            }
            else
            {
                starveTimer = 0f;
                starveCause = null;
            }
        }

        static string GetDominantStarveCause(bool sunLow, bool waterLow, bool nutrientsLow)
        {
            if (nutrientsLow)
            {
                return "nutrients";
            }

            if (waterLow)
            {
                return "water";
            }

            return "sunlight";
        }

        /// <summary>
        /// Called when the player plant dies outside starvation (e.g. all roots killed in battle).
        /// </summary>
        public void NotifyPlantKilledByWorld(string cause)
        {
            if (!runActive || hasLost || !plantAlive)
            {
                return;
            }

            KillPlant(cause ?? "world");
        }

        void KillPlant(string cause)
        {
            plantAlive = false;
            starveTimer = 0f;
            if (plant != null && !plant.IsDead)
            {
                plant.MarkDead();
            }

            LogDeathSnapshot(cause);
            DisableGrowthSystems();
            ApplyWiltingVisual();
            OnPlantDied?.Invoke(cause);
            CheckForLoss();
        }

        void LogDeathSnapshot(string cause)
        {
            GrowthResourceManager resources = GrowthResourceManager.Instance;
            RootNetwork roots = plant != null ? plant.RootNetwork : null;
            PlantShootGrowth shootGrowth = plant != null
                ? plant.GetComponentInChildren<PlantShootGrowth>(true)
                : null;
            StemGrowth stem = shootGrowth != null ? shootGrowth.MainStem : null;

            float runSeconds = Time.time - runStartTime;
            string sun = resources != null ? $"{resources.Sunlight:0.0}/{resources.MaxSunlight:0.0}" : "n/a";
            string water = resources != null ? $"{resources.Water:0.0}/{resources.MaxWater:0.0}" : "n/a";
            string nutrients = resources != null ? $"{resources.Nutrients:0.0}/{resources.MaxNutrients:0.0}" : "n/a";
            float rootLength = roots != null ? roots.TotalRootLength : 0f;
            int rootTips = roots != null ? roots.ActiveBranchCount : 0;
            float stemHeight = stem != null ? stem.CurrentHeight : 0f;
            float stemReservoir = stem != null ? stem.GrowthReservoir : 0f;
            int shootCount = shootGrowth != null ? shootGrowth.ShootCount : 0;
            int growingShoots = shootGrowth != null ? shootGrowth.GrowingShootCount : 0;
            int gp = GrowthPoints.Instance != null ? GrowthPoints.Instance.Points : 0;

            Debug.Log(
                $"[Grow:Run] Plant died — cause={cause} run={runSeconds:0.0}s " +
                $"sun={sun} water={water} nutrients={nutrients} gp={gp} " +
                $"roots={rootLength:0.00}m tips={rootTips} " +
                $"stem={stemHeight:0.00}m reservoir={stemReservoir:0.000} " +
                $"shoots={shootCount} growing={growingShoots}",
                this);
        }

        void DisableGrowthSystems()
        {
            if (rootGrowthController != null)
            {
                rootGrowthController.enabled = false;
            }

            if (shootGrowthController != null)
            {
                shootGrowthController.enabled = false;
            }

            RootPathFollower[] followers = FindObjectsByType<RootPathFollower>(FindObjectsSortMode.None);
            foreach (RootPathFollower follower in followers)
            {
                follower.SetGrowthPaused(true);
            }

            PlantShootGrowth shootGrowth = FindFirstObjectByType<PlantShootGrowth>();
            if (shootGrowth != null)
            {
                shootGrowth.enabled = false;
            }
        }

        void ApplyWiltingVisual()
        {
            if (plant == null)
            {
                return;
            }

            Renderer[] renderers = plant.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                MaterialPropertyBlock block = new();
                renderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", new Color(0.42f, 0.36f, 0.28f, 1f));
                block.SetColor("_Color", new Color(0.42f, 0.36f, 0.28f, 1f));
                block.SetColor("_EmissionColor", Color.black);
                renderer.SetPropertyBlock(block);
            }
        }

        void CheckForLoss()
        {
            alivePlantCount = Mathf.Max(0, alivePlantCount - 1);
            if (alivePlantCount <= 0)
            {
                hasLost = true;
                OnRunLost?.Invoke();
            }
        }

        public void NotifyNutrientCollected()
        {
            if (!runActive || firstNutrientThriveShown)
            {
                return;
            }

            firstNutrientThriveShown = true;
            OnThrive?.Invoke("First nutrients — your roots found food!");
        }

        public void NotifyShootBranched(int totalShootCount)
        {
            // Every new stem gets a quick pun toast.
            if (runActive && totalShootCount >= 2)
            {
                GardenPunToast.ShowRandomDelayed(0.35f);
            }

            if (!runActive || firstBranchThriveShown || totalShootCount < 2)
            {
                return;
            }

            firstBranchThriveShown = true;
            OnThrive?.Invoke("First branch — main stem keeps priority; laterals grow slower.");
        }

        public void NotifyShadePressure(float shade01)
        {
            if (!runActive || firstShadeThriveShown || shade01 < 0.18f)
            {
                return;
            }

            firstShadeThriveShown = true;
            OnThrive?.Invoke("Rival shade — grow your main stem taller to reach full sun.");
        }

        public void NotifyFlowerBudding()
        {
            if (runActive)
            {
                GardenPunToast.ShowRandomDelayed(0.4f);
            }

            if (!runActive || firstFlowerBudThriveShown)
            {
                return;
            }

            firstFlowerBudThriveShown = true;
            OnThrive?.Invoke("Flower bud forming — keep resources up while it opens.");
        }

        public void NotifyFlowerBlooming()
        {
            if (!runActive || firstFlowerBloomThriveShown)
            {
                return;
            }

            firstFlowerBloomThriveShown = true;
            OnThrive?.Invoke("Main flower open — Surface view, press F to release seeds. (Caps+click stem to flower)");
        }

        public void NotifySeedsReleased(int seedCount)
        {
            if (!runActive)
            {
                return;
            }

            OnThrive?.Invoke($"Seeds released — {seedCount} collected in stockpile. Click the seed icon to plant more.");
        }

        public void NotifySeedPlacementStarted()
        {
            if (!runActive)
            {
                return;
            }

            OnThrive?.Invoke("Place your seed in the garden — click soil to plant, Esc to cancel.");
        }

        public void NotifyPlacementBlocked(string message)
        {
            if (!runActive || string.IsNullOrEmpty(message))
            {
                return;
            }

            OnThrive?.Invoke(message);
        }

        public void NotifySatellitePlanted(int totalPlants)
        {
            if (!runActive)
            {
                return;
            }

            alivePlantCount = Mathf.Max(alivePlantCount, totalPlants);
            OnThrive?.Invoke($"New plant rooted — {totalPlants} plants now growing in your garden.");
        }

        public static string FormatStarveCause(string cause)
        {
            return cause switch
            {
                "nutrients" => "nutrients",
                "water" => "water",
                "sunlight" => "sunlight",
                _ => "resources"
            };
        }

        public void RestartRun()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}