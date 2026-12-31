using System.Collections.Generic;
using Grow.CameraSystem;
using Grow.Core;
using Grow.Input;
using Grow.Roots;
using Grow.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Grow.Plant
{
    public enum FloweringPhase
    {
        Dormant = 0,
        Budding = 1,
        Blooming = 2,
        Seeded = 3,
        Stressed = 4,
        Recovering = 5,
    }

    /// <summary>
    /// Hold Caps Lock + click a long-enough stem tip to start flowering on that stem.
    /// F releases seeds when blooming. Bloom follows the stem tip through wind sway.
    /// </summary>
    [DefaultExecutionOrder(-18)]
    public class PlantFloweringSystem : MonoBehaviour
    {
        [Header("Start flowering (Caps + click tip)")]
        [SerializeField] float minStemHeightToFlower = 1.35f;
        [SerializeField] float minStemHeightFraction = 0.28f;
        [SerializeField] float flowerOrbScale = 0.28f;
        [SerializeField] float flowerOrbOffset = 0.35f;

        [Header("Bloom")]
        [SerializeField] float buddingDuration = 14f;
        [SerializeField] float bloomScale = 1.85f;
        [SerializeField] float seedLaunchSpeed = 2.8f;
        [SerializeField] float seedArcUpward = 1.6f;
        [SerializeField] float seedSpreadYaw = 48f;

        [Header("Resource stress")]
        [SerializeField] float stressResourceThreshold = 0.25f;
        [SerializeField] float stressHaltDays = 3f;
        [SerializeField] float recoverHalfSpeedDays = 1f;
        [SerializeField] Color stressBrown = new(0.55f, 0.4f, 0.22f, 1f);

        PlantCore plant;
        PlantShootGrowth shootGrowth;
        StemGrowth mainStem;
        IStemVisual floweringStem;
        Transform bloomRoot;
        Transform bloomAnchor;
        Transform flowerOrb;
        Material flowerOrbMaterial;
        float bloomHeightOffset = 0.2f;
        float buddingTimer;
        float seededResetTimer;
        float stressTimer;
        float recoverTimer;
        FloweringPhase phase = FloweringPhase.Dormant;
        bool firstBloomThriveShown;
        Color[] cachedBloomColors;
        bool bloomColorsCached;
        CameraModeController cameraMode;
        Camera inputCamera;

        static readonly float DaySeconds = 90f;

        public FloweringPhase Phase => phase;
        public float BuddingProgress => phase == FloweringPhase.Budding
            ? Mathf.Clamp01(buddingTimer / buddingDuration)
            : phase >= FloweringPhase.Blooming && phase != FloweringPhase.Stressed ? 1f : 0f;

        public bool CanReleaseSeeds =>
            phase == FloweringPhase.Blooming
            && GrowthResourceManager.Instance != null
            && GrowthResourceManager.Instance.CanAffordSeeding();

        public string StatusLabel
        {
            get
            {
                return phase switch
                {
                    FloweringPhase.Budding => $"Budding {Mathf.RoundToInt(BuddingProgress * 100f)}%",
                    FloweringPhase.Blooming => "Bloom ready — press F to release seeds",
                    FloweringPhase.Seeded => "Seeds released",
                    FloweringPhase.Stressed => "Stressed — growth halted",
                    FloweringPhase.Recovering => "Recovering — half growth speed",
                    _ => "Caps Lock + click stem tip to flower (when tall enough)",
                };
            }
        }

        public void Initialize(PlantCore plantCore)
        {
            plant = plantCore;
            ResolveReferences();
            EnsureFlowerOrb();
        }

        public void ResetForNewPlant()
        {
            phase = FloweringPhase.Dormant;
            buddingTimer = 0f;
            seededResetTimer = 0f;
            stressTimer = 0f;
            recoverTimer = 0f;
            firstBloomThriveShown = false;
            bloomColorsCached = false;
            floweringStem = null;
            GrowthResourceManager.Instance?.SetVitalityGrowthScale(1f);
            DestroyBloom();
            HideFlowerOrb();
        }

        void Awake()
        {
            if (plant == null)
            {
                plant = GetComponentInParent<PlantCore>();
            }

            ResolveReferences();
            EnsureFlowerOrb();
        }

        void ResolveReferences()
        {
            if (plant == null)
            {
                return;
            }

            shootGrowth = plant.GetComponentInChildren<PlantShootGrowth>(true);
            mainStem = shootGrowth != null ? shootGrowth.MainStem : plant.Stem;
            cameraMode = FindFirstObjectByType<CameraModeController>();
            inputCamera = Camera.main;
        }

        void Update()
        {
            GrowRunController run = GrowRunController.Instance;
            if (run != null && !run.AllowsGrowth)
            {
                HideFlowerOrb();
                return;
            }

            if (plant != null && plant.IsDead)
            {
                HideFlowerOrb();
                return;
            }

            if (mainStem == null)
            {
                ResolveReferences();
            }

            if (mainStem == null || plant == null || !plant.IsPlayer)
            {
                return;
            }

            if (cameraMode != null && cameraMode.ActiveCamera != null)
            {
                inputCamera = cameraMode.ActiveCamera;
            }

            if (phase != FloweringPhase.Stressed && phase != FloweringPhase.Recovering && IsResourceStressed())
            {
                EnterStress();
            }

            // Caps + click stem to start flowering on that stem.
            if (phase == FloweringPhase.Dormant)
            {
                TickFlowerTargeting();
            }
            else
            {
                HideFlowerOrb();
            }

            switch (phase)
            {
                case FloweringPhase.Budding:
                    TickBudding();
                    break;
                case FloweringPhase.Blooming:
                    TryReleaseSeeds();
                    break;
                case FloweringPhase.Seeded:
                    TickSeededReset();
                    break;
                case FloweringPhase.Stressed:
                    TickStress();
                    break;
                case FloweringPhase.Recovering:
                    TickRecover();
                    break;
            }
        }

        void LateUpdate()
        {
            // Follow tip after stem wind/sway is applied.
            UpdateBloomFollowTip();
        }

        void TickFlowerTargeting()
        {
            GrowInputReader input = GrowInputReader.Instance;
            bool surface = cameraMode == null || cameraMode.ViewMode == CameraViewMode.Surface;
            if (input == null || !surface || !input.CapsHeld || input.ShiftHeld)
            {
                HideFlowerOrb();
                return;
            }

            IStemVisual stem = RaycastFlowerableStem(input.PointerPosition, out Vector3 tipWorld);
            if (stem == null || !IsStemTallEnough(stem))
            {
                HideFlowerOrb();
                return;
            }

            ShowFlowerOrb(tipWorld);

            if (input.ClickPressedThisFrame && !IsPointerOverUI())
            {
                floweringStem = stem;
                BeginBudding();
                HideFlowerOrb();
            }
        }

        bool IsStemTallEnough(IStemVisual stem)
        {
            if (stem == null)
            {
                return false;
            }

            float h = stem.CurrentHeight;
            float maxH = maxHeightOf(stem);
            // Laterals can flower a bit sooner than the main stalk.
            float floor = stem is StemGrowth ? minStemHeightToFlower : minStemHeightToFlower * 0.72f;
            float need = Mathf.Max(floor, maxH * minStemHeightFraction);
            return h >= need;
        }

        float maxHeightOf(IStemVisual stem)
        {
            if (stem is StemGrowth sg)
            {
                return sg.MaxHeight;
            }

            if (shootGrowth != null)
            {
                return shootGrowth.BranchStemMaxHeight;
            }

            return 4f;
        }

        IStemVisual RaycastFlowerableStem(Vector2 screen, out Vector3 tipWorld)
        {
            tipWorld = Vector3.zero;
            if (inputCamera == null)
            {
                return null;
            }

            Ray ray = inputCamera.ScreenPointToRay(screen);
            RaycastHit[] hits = Physics.RaycastAll(ray, 200f, ~0, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            IStemVisual bestStem = null;
            Vector3 bestTip = Vector3.zero;

            foreach (RaycastHit hit in hits)
            {
                if (hit.distance >= best)
                {
                    continue;
                }

                ShootTipHandle tipHandle = hit.collider.GetComponent<ShootTipHandle>()
                    ?? hit.collider.GetComponentInParent<ShootTipHandle>();
                if (tipHandle != null)
                {
                    ShootBranch branch = tipHandle.GetBranch();
                    if (IsPlayerBranch(branch) && branch.Stem != null)
                    {
                        best = hit.distance;
                        bestStem = branch.Stem;
                        bestTip = branch.GetTipWorldPosition();
                        continue;
                    }
                }

                // Main stem tip proxy collider.
                StemGrowth stem = hit.collider.GetComponentInParent<StemGrowth>();
                if (stem != null && stem.GetComponentInParent<PlantCore>() == plant)
                {
                    best = hit.distance;
                    bestStem = stem;
                    bestTip = stem.GetTipWorldPosition();
                }
            }

            // Near-miss on any player shoot tip (main + laterals), not just the main stem.
            if (bestStem == null)
            {
                bestStem = FindNearestPlayerStemTip(ray, 0.42f, out bestTip);
            }

            tipWorld = bestTip;
            return bestStem;
        }

        bool IsPlayerBranch(ShootBranch branch)
        {
            if (branch == null || branch.Stem == null)
            {
                return false;
            }

            PlantCore owner = branch.GetComponentInParent<PlantCore>();
            return owner == plant;
        }

        IStemVisual FindNearestPlayerStemTip(Ray ray, float maxDistance, out Vector3 tipWorld)
        {
            tipWorld = Vector3.zero;
            IStemVisual best = null;
            float bestDist = maxDistance;

            if (mainStem != null)
            {
                EnsureMainStemTipCollider();
                Vector3 tip = mainStem.GetTipWorldPosition();
                float dist = DistanceRayToPoint(ray, tip);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = mainStem;
                    tipWorld = tip;
                }
            }

            if (shootGrowth == null)
            {
                return best;
            }

            IReadOnlyList<ShootBranch> shoots = shootGrowth.Shoots;
            for (int i = 0; i < shoots.Count; i++)
            {
                ShootBranch branch = shoots[i];
                if (!IsPlayerBranch(branch))
                {
                    continue;
                }

                Vector3 tip = branch.GetTipWorldPosition();
                float dist = DistanceRayToPoint(ray, tip);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = branch.Stem;
                    tipWorld = tip;
                }
            }

            return best;
        }

        static float DistanceRayToPoint(Ray ray, Vector3 point)
        {
            return Vector3.Cross(ray.direction, point - ray.origin).magnitude;
        }

        void EnsureMainStemTipCollider()
        {
            if (mainStem == null)
            {
                return;
            }

            Transform tip = mainStem.transform.Find("FlowerTipHandle");
            if (tip == null)
            {
                // Empty collider only — never a visible primitive (default green mesh was leaking).
                GameObject go = new("FlowerTipHandle");
                go.transform.SetParent(mainStem.transform, true);
                SphereCollider col = go.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = 0.35f;
                tip = go.transform;
            }

            tip.position = mainStem.GetTipWorldPosition();
            tip.localScale = Vector3.one;
        }

        void EnsureFlowerOrb()
        {
            if (flowerOrb != null)
            {
                return;
            }

            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "FlowerSelectOrb";
            orb.transform.SetParent(transform, false);
            Object.Destroy(orb.GetComponent<Collider>());
            flowerOrbMaterial = GrowShaderLibrary.CreateLitMaterial("GrowFlowerSelectOrb");
            if (flowerOrbMaterial != null)
            {
                flowerOrbMaterial.SetColor("_BaseColor", new Color(1f, 0.85f, 0.25f, 0.95f));
                flowerOrbMaterial.EnableKeyword("_EMISSION");
                flowerOrbMaterial.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.2f) * 1.2f);
                orb.GetComponent<Renderer>().sharedMaterial = flowerOrbMaterial;
            }

            flowerOrb = orb.transform;
            flowerOrb.gameObject.SetActive(false);
        }

        void ShowFlowerOrb(Vector3 tipWorld)
        {
            EnsureFlowerOrb();
            flowerOrb.gameObject.SetActive(true);
            float pulse = 0.85f + Mathf.Sin(Time.unscaledTime * 5f) * 0.15f;
            flowerOrb.position = tipWorld + Vector3.up * flowerOrbOffset;
            flowerOrb.localScale = Vector3.one * flowerOrbScale * pulse;
        }

        void HideFlowerOrb()
        {
            if (flowerOrb != null)
            {
                flowerOrb.gameObject.SetActive(false);
            }
        }

        static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        bool IsResourceStressed()
        {
            GrowthResourceManager resources = GrowthResourceManager.Instance;
            if (resources == null)
            {
                return false;
            }

            bool growing = phase == FloweringPhase.Budding
                || (mainStem != null && mainStem.IsActivelyGrowing)
                || (shootGrowth != null && shootGrowth.GrowingShootCount > 0);
            if (!growing && phase == FloweringPhase.Dormant)
            {
                return false;
            }

            return resources.Sunlight01 < stressResourceThreshold
                || resources.Water01 < stressResourceThreshold
                || resources.Nutrients01 < stressResourceThreshold;
        }

        void EnterStress()
        {
            phase = FloweringPhase.Stressed;
            stressTimer = 0f;
            GrowthResourceManager.Instance?.SetVitalityGrowthScale(0f);
            ApplyBloomBrown(true);
        }

        void TickStress()
        {
            stressTimer += Time.deltaTime;
            GrowthResourceManager.Instance?.SetVitalityGrowthScale(0f);
            if (stressTimer >= DaySeconds * stressHaltDays)
            {
                if (TryGetAbove(out Transform above))
                {
                    above.localRotation = Quaternion.Euler(35f, above.localEulerAngles.y, 0f);
                }

                phase = FloweringPhase.Recovering;
                recoverTimer = 0f;
                GrowthResourceManager.Instance?.SetVitalityGrowthScale(0.5f);
                ApplyBloomBrown(false);
            }
        }

        void TickRecover()
        {
            recoverTimer += Time.deltaTime;
            GrowthResourceManager.Instance?.SetVitalityGrowthScale(0.5f);
            if (recoverTimer >= DaySeconds * recoverHalfSpeedDays)
            {
                if (TryGetAbove(out Transform above))
                {
                    above.localRotation = Quaternion.identity;
                }

                GrowthResourceManager.Instance?.SetVitalityGrowthScale(1f);
                phase = FloweringPhase.Dormant;
            }
        }

        bool TryGetAbove(out Transform above)
        {
            above = plant != null ? plant.AboveGroundRoot : null;
            return above != null;
        }

        void TickSeededReset()
        {
            seededResetTimer -= Time.deltaTime;
            if (seededResetTimer > 0f)
            {
                return;
            }

            DestroyBloom();
            phase = FloweringPhase.Dormant;
            floweringStem = null;
        }

        void TickBudding()
        {
            buddingTimer += Time.deltaTime;
            float progress = BuddingProgress;
            if (bloomRoot != null)
            {
                bloomRoot.localScale = Vector3.one * Mathf.Lerp(0.25f, 1f, progress);
            }

            if (buddingTimer >= buddingDuration)
            {
                EnterBlooming();
            }
        }

        void BeginBudding()
        {
            phase = FloweringPhase.Budding;
            buddingTimer = 0f;
            EnsureBloomVisual();
            GrowRunController.Instance?.NotifyFlowerBudding();
        }

        /// <summary>Root duel hit while the bud is still opening — lose the flower progress.</summary>
        public void KillBudFromRootBattle()
        {
            if (phase != FloweringPhase.Budding)
            {
                return;
            }

            DestroyBloom();
            phase = FloweringPhase.Dormant;
            buddingTimer = 0f;
            floweringStem = null;
        }

        void EnterBlooming()
        {
            phase = FloweringPhase.Blooming;
            if (bloomRoot != null)
            {
                bloomRoot.localScale = Vector3.one;
            }

            if (!firstBloomThriveShown)
            {
                firstBloomThriveShown = true;
                GrowRunController.Instance?.NotifyFlowerBlooming();
            }
        }

        void TryReleaseSeeds()
        {
            CameraModeController cam = cameraMode ?? FindFirstObjectByType<CameraModeController>();
            if (cam != null && cam.ViewMode != CameraViewMode.Surface)
            {
                return;
            }

            GrowInputReader input = GrowInputReader.Instance;
            if (input == null || !input.FlowerPressedThisFrame)
            {
                return;
            }

            if (!CanReleaseSeeds)
            {
                return;
            }

            GrowthResourceManager resources = GrowthResourceManager.Instance;
            if (resources == null || !resources.TrySpendForSeeding())
            {
                return;
            }

            ReleaseSeeds();
        }

        void ReleaseSeeds()
        {
            FlowerSpeciesDefinition species = SpeciesSession.Current
                ?? GrowthResourceManager.Instance?.ActiveSpecies
                ?? FlowerSpeciesRegistry.GetById("sunflower");

            // Always 2 plantable seeds per bloom — keeps satellite gardens from exploding.
            int seedCount = 2;
            if (species != null)
            {
                seedCount = Mathf.Clamp(
                    Mathf.RoundToInt(species.seedsPerMainFlower * Mathf.Max(0.01f, species.flowerSeedMultiplier)),
                    1,
                    2);
            }

            Vector3 origin = GetFlowerTipWorld();

            for (int i = 0; i < seedCount; i++)
            {
                float yaw = (i - (seedCount - 1) * 0.5f) * seedSpreadYaw;
                Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Vector3 launchVelocity = direction * seedLaunchSpeed + Vector3.up * seedArcUpward;

                GameObject seedObject = new($"DispersedSeed_{i}");
                DispersedSeed seed = seedObject.AddComponent<DispersedSeed>();
                seed.Launch(origin, launchVelocity, species);
            }

            phase = FloweringPhase.Seeded;
            seededResetTimer = 8f;
            GrowRunController.Instance?.NotifySeedsReleased(seedCount);
        }

        void EnsureBloomVisual()
        {
            if (bloomRoot != null)
            {
                return;
            }

            FlowerSpeciesDefinition species = SpeciesSession.Current
                ?? GrowthResourceManager.Instance?.ActiveSpecies;

            // Anchor follows stem tip — parent bloom under anchor so it moves with the plant.
            if (bloomAnchor == null)
            {
                GameObject anchorGo = new("BloomAnchor");
                Transform host = plant != null ? plant.AboveGroundRoot : transform;
                anchorGo.transform.SetParent(host, false);
                bloomAnchor = anchorGo.transform;
            }

            FlowerBloomBuilder.BloomBuildResult bloom = FlowerBloomBuilder.Build(
                bloomAnchor,
                species,
                bloomScale,
                "PlayerFlowerBloom");
            bloomRoot = bloom.Root;
            bloomHeightOffset = 0.08f;
            bloomRoot.localPosition = Vector3.forward * bloomHeightOffset;
            // Disk faces outward (sideways) relative to stem tip.
            bloomRoot.localRotation = Quaternion.Euler(90f, 0f, 0f);
            bloomRoot.localScale = Vector3.one * 0.3f;

            // Small sepal under the bloom — parented so it scales with budding (no giant green ball).
            GameObject collar = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            collar.name = "BloomCollar";
            collar.transform.SetParent(bloomRoot, false);
            collar.transform.localPosition = new Vector3(0f, -0.04f, 0f);
            collar.transform.localScale = new Vector3(0.12f, 0.06f, 0.12f);
            Collider collarCol = collar.GetComponent<Collider>();
            if (collarCol != null)
            {
                Object.DestroyImmediate(collarCol);
            }

            Material collarMat = GrowShaderLibrary.CreatePlantClayMaterial("BloomCollar");
            if (collarMat == null)
            {
                collarMat = GrowShaderLibrary.CreateLitMaterial("BloomCollar");
            }

            if (collarMat != null)
            {
                collarMat.SetColor("_BaseColor", new Color(0.32f, 0.58f, 0.22f));
                if (collarMat.HasProperty("_EmissionColor"))
                {
                    collarMat.SetColor("_EmissionColor", new Color(0.1f, 0.2f, 0.06f));
                }

                collar.GetComponent<Renderer>().sharedMaterial = collarMat;
            }

            CacheBloomColors();
            UpdateBloomFollowTip();
        }

        void DestroyBloom()
        {
            if (bloomRoot != null)
            {
                Destroy(bloomRoot.gameObject);
                bloomRoot = null;
            }

            if (bloomAnchor != null)
            {
                Destroy(bloomAnchor.gameObject);
                bloomAnchor = null;
            }
        }

        Vector3 GetFlowerTipWorld()
        {
            if (floweringStem != null)
            {
                return floweringStem.GetTipWorldPosition();
            }

            if (mainStem != null)
            {
                return mainStem.GetTipWorldPosition();
            }

            return transform.position + Vector3.up;
        }

        void UpdateBloomFollowTip()
        {
            if (bloomAnchor == null || phase == FloweringPhase.Dormant)
            {
                return;
            }

            if (phase == FloweringPhase.Recovering && bloomRoot == null)
            {
                return;
            }

            Vector3 tip = GetFlowerTipWorld();
            Vector3 soil = plant != null ? plant.transform.position : tip - Vector3.up;
            soil.y = 0f;
            Vector3 up = (tip - soil);
            if (up.sqrMagnitude < 0.0001f)
            {
                up = Vector3.up;
            }
            else
            {
                up.Normalize();
            }

            // Face the head roughly toward the sun / open garden (horizontal).
            Vector3 face = Vector3.ProjectOnPlane(Vector3.forward + Vector3.right * 0.15f, up);
            if (face.sqrMagnitude < 0.01f)
            {
                face = Vector3.ProjectOnPlane(Vector3.right, up);
            }

            face.Normalize();

            bloomAnchor.position = tip;
            bloomAnchor.rotation = Quaternion.LookRotation(face, up);

            if (bloomRoot != null)
            {
                bloomRoot.gameObject.SetActive(true);
                // Sit right on the tip; slight forward so face is clear without floating.
                bloomRoot.localRotation = Quaternion.Euler(90f, 0f, 0f);
                bloomRoot.localPosition = Vector3.forward * 0.06f;
            }
        }

        void CacheBloomColors()
        {
            if (bloomRoot == null)
            {
                return;
            }

            Renderer[] renderers = bloomRoot.GetComponentsInChildren<Renderer>(true);
            cachedBloomColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].sharedMaterial != null
                    && renderers[i].sharedMaterial.HasProperty("_BaseColor"))
                {
                    cachedBloomColors[i] = renderers[i].sharedMaterial.GetColor("_BaseColor");
                }
                else
                {
                    cachedBloomColors[i] = Color.white;
                }
            }

            bloomColorsCached = true;
        }

        void ApplyBloomBrown(bool brown)
        {
            if (bloomRoot == null)
            {
                return;
            }

            Renderer[] renderers = bloomRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    continue;
                }

                Material mat = r.material;
                if (mat == null)
                {
                    continue;
                }

                Color c = brown
                    ? stressBrown
                    : (bloomColorsCached && i < cachedBloomColors.Length ? cachedBloomColors[i] : Color.white);
                if (mat.HasProperty("_BaseColor"))
                {
                    mat.SetColor("_BaseColor", c);
                }

                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", c * (brown ? 0.05f : 0.25f));
                }
            }
        }
    }
}
