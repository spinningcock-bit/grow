using Grow.CameraSystem;
using Grow.Core;
using Grow.Plant;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.World
{
    /// <summary>
    /// Cartoony garden fence, grass meadow outside the plot, and neighborhood backdrop props.
    /// Inside the fence the scene Ground dirt is left untouched.
    /// </summary>
    public class GardenNeighborhoodVisuals : MonoBehaviour
    {
        [Header("Flower garden scale")]
        [SerializeField] float propScale = 4.5f;
        [SerializeField] float horizonDistanceScale = 2.25f;

        [Header("Garden bounds")]
        [SerializeField] float gardenHalfSize = 12f;
        [SerializeField] float fenceInset = 0.18f;

        [Header("Fence")]
        [SerializeField] float postSpacing = 2.15f;
        [SerializeField] float postHeight = 1.15f;
        [SerializeField] float postWidth = 0.13f;
        [SerializeField] int railCount = 3;

        [Header("Outer meadow")]
        [SerializeField] float groundHalfSize = 19f;
        [SerializeField] float meadowOuterHalf = 19f;
        [SerializeField] float meadowExtensionHalf = 48f;
        [SerializeField] float meadowSurfaceHeight = 0.003f;
        [SerializeField] float grassRingPadding = 0.35f;
        [SerializeField] float grassRingOuter = 44f;
        [SerializeField] int grassTuftCount = 320;
        [SerializeField] int backgroundTreeCount = 10;
        [SerializeField] int bushClusterCount = 14;
        [SerializeField] int gardenGrassTuftCount = 48;
        [SerializeField] int gardenStoneCount = 36;
        [SerializeField] int mulchPatchCount = 10;
        [SerializeField] int pathPaversCount = 18;

        [SerializeField] PlantCore plant;

        Transform decorRoot;
        Material woodMaterial;
        Material meadowMaterial;
        Material grassTuftMaterial;
        Material grassTuftLightMaterial;
        Material stoneMaterial;
        Material stoneLightMaterial;
        Material mulchMaterial;
        Material houseWallMaterial;
        Material houseRoofMaterial;
        Material houseTrimMaterial;
        Material houseDoorMaterial;
        Material houseWindowGlowMaterial;
        Material houseFoliageMaterial;
        Material houseFlowerYellowMaterial;
        Material houseFlowerPurpleMaterial;
        Material houseAccentMaterial;
        Material birdMaterial;
        Material treeTrunkMaterial;
        Material treeLeafMaterial;
        Material treeLeafLightMaterial;
        Material skylineNearMaterial;
        Material skylineMidMaterial;
        Material skylineFarMaterial;

        CameraModeController cameraMode;
        SeedPlacementController seedPlacement;

        public float GardenHalfSize => gardenHalfSize;

        float ScaledPostHeight => postHeight * propScale;
        float ScaledPostWidth => postWidth * propScale;

        float ScaleProp(float value) => value * propScale;
        float ScaleHorizon(float value) => value * horizonDistanceScale;

        void Awake()
        {
            if (plant == null)
            {
                plant = FindFirstObjectByType<PlantCore>();
            }

            cameraMode = FindFirstObjectByType<CameraModeController>();
            seedPlacement = FindFirstObjectByType<SeedPlacementController>();
            BuildMaterials();
            BuildNeighborhood();
        }

        void Update()
        {
            if (decorRoot == null)
            {
                return;
            }

            bool visible = ShouldShowSurfaceDecor();
            if (decorRoot.gameObject.activeSelf != visible)
            {
                decorRoot.gameObject.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            decorRoot.position = GetWorldAnchor();
        }

        bool ShouldShowSurfaceDecor()
        {
            if (cameraMode != null && cameraMode.IsPlacementMode)
            {
                return true;
            }

            if (seedPlacement != null && seedPlacement.AwaitingPlacement)
            {
                return true;
            }

            return cameraMode == null || cameraMode.ViewMode == CameraViewMode.Surface;
        }

        Vector3 GetWorldAnchor()
        {
            PlayerPlantRegistry registry = PlayerPlantRegistry.Instance;
            if (registry != null && registry.Plants.Count > 0)
            {
                return registry.GardenAnchor;
            }

            if (plant != null && plant.isActiveAndEnabled)
            {
                return plant.transform.position;
            }

            return Vector3.zero;
        }

        void BuildMaterials()
        {
            Texture2D woodTex = GrowProceduralTextures.CreateWood(256);
            Texture2D meadowTex = GrowProceduralTextures.CreateMeadowGrass(256);
            Texture2D foliageTex = GrowProceduralTextures.CreateFoliage(256);
            Texture2D barkTex = GrowProceduralTextures.CreateBark(256);
            Texture2D sidingTex = GrowProceduralTextures.CreateHouseSiding(256);
            Texture2D roofTex = GrowProceduralTextures.CreateRoofShingles(256);

            woodMaterial = CreateStylizedLit(
                "GrowFenceWood",
                new Color(0.88f, 0.88f, 0.88f),
                new Color(0.62f, 0.42f, 0.24f),
                0.05f,
                woodTex,
                new Vector2(1.4f, 2.8f));

            meadowMaterial = CreateStylizedLit(
                "GrowOuterMeadow",
                new Color(0.84f, 0.9f, 0.76f),
                new Color(0.42f, 0.66f, 0.3f),
                0.015f,
                meadowTex,
                new Vector2(4f, 4f));

            grassTuftMaterial = CreateStylizedLit(
                "GrowNeighborhoodGrass",
                Color.white,
                new Color(0.52f, 0.86f, 0.38f),
                0.03f,
                foliageTex,
                new Vector2(2f, 2f));

            grassTuftLightMaterial = CreateStylizedLit(
                "GrowNeighborhoodGrassLight",
                new Color(0.95f, 1f, 0.92f),
                new Color(0.68f, 0.95f, 0.45f),
                0.04f,
                foliageTex,
                new Vector2(2.4f, 2.4f));

            stoneMaterial = CreateStylizedLit(
                "GrowGardenStone",
                new Color(0.72f, 0.7f, 0.66f),
                new Color(0.52f, 0.5f, 0.46f),
                0.08f);

            stoneLightMaterial = CreateStylizedLit(
                "GrowGardenStoneLight",
                new Color(0.86f, 0.84f, 0.8f),
                new Color(0.62f, 0.6f, 0.56f),
                0.1f);

            mulchMaterial = CreateStylizedLit(
                "GrowGardenMulch",
                new Color(0.42f, 0.28f, 0.16f),
                new Color(0.32f, 0.2f, 0.1f),
                0.02f,
                woodTex,
                new Vector2(2.5f, 2.5f));

            houseWallMaterial = CreateStylizedLit(
                "GrowHouseWalls",
                Color.white,
                new Color(1f, 0.9f, 0.72f),
                0.06f,
                sidingTex,
                new Vector2(2.5f, 2.5f));

            houseWindowGlowMaterial = CreateStylizedLit(
                "GrowHouseWindowGlow",
                new Color(1f, 0.92f, 0.62f),
                new Color(1f, 0.82f, 0.42f),
                0.08f,
                emissionStrength: 0.55f);

            houseRoofMaterial = CreateStylizedLit(
                "GrowHouseRoof",
                Color.white,
                new Color(0.82f, 0.38f, 0.28f),
                0.05f,
                roofTex,
                new Vector2(3f, 3f));

            houseTrimMaterial = CreateStylizedLit(
                "GrowHouseTrim",
                new Color(0.88f, 0.88f, 0.88f),
                new Color(0.62f, 0.44f, 0.3f),
                0.04f,
                woodTex,
                new Vector2(1.2f, 1.8f));

            houseDoorMaterial = CreateStylizedLit(
                "GrowHouseDoor",
                new Color(0.42f, 0.28f, 0.16f),
                new Color(0.32f, 0.2f, 0.1f),
                0.05f,
                woodTex,
                new Vector2(0.8f, 1.6f));

            houseFoliageMaterial = CreateStylizedLit(
                "GrowHouseFoliage",
                new Color(0.48f, 0.78f, 0.34f),
                new Color(0.38f, 0.68f, 0.28f),
                0.04f,
                foliageTex,
                new Vector2(1.6f, 1.6f),
                0.2f);

            houseFlowerYellowMaterial = CreateStylizedLit(
                "GrowHouseFlowerYellow",
                new Color(1f, 0.88f, 0.32f),
                new Color(1f, 0.78f, 0.22f),
                0.1f);

            houseFlowerPurpleMaterial = CreateStylizedLit(
                "GrowHouseFlowerPurple",
                new Color(0.72f, 0.48f, 0.92f),
                new Color(0.62f, 0.38f, 0.82f),
                0.1f);

            houseAccentMaterial = CreateStylizedLit(
                "GrowHouseAccent",
                new Color(0.82f, 0.28f, 0.32f),
                new Color(0.72f, 0.22f, 0.26f),
                0.08f);

            birdMaterial = CreateStylizedLit(
                "GrowGardenBird",
                new Color(0.42f, 0.52f, 0.72f),
                new Color(0.32f, 0.42f, 0.62f),
                0.06f);

            treeTrunkMaterial = CreateStylizedLit(
                "GrowTreeTrunk",
                Color.white,
                new Color(0.5f, 0.32f, 0.18f),
                0.04f,
                barkTex,
                new Vector2(1f, 2.8f));

            treeLeafMaterial = CreateStylizedLit(
                "GrowTreeLeaves",
                new Color(0.56f, 0.86f, 0.4f),
                new Color(0.42f, 0.78f, 0.34f),
                0.05f,
                foliageTex,
                new Vector2(1.8f, 1.8f),
                0.42f);

            treeLeafLightMaterial = CreateStylizedLit(
                "GrowTreeLeavesLight",
                new Color(0.68f, 0.94f, 0.48f),
                new Color(0.58f, 0.9f, 0.4f),
                0.06f,
                foliageTex,
                new Vector2(2f, 2f),
                0.38f);

            skylineNearMaterial = CreateStylizedLit(
                "GrowSkylineNear",
                new Color(0.38f, 0.66f, 0.34f),
                new Color(0.3f, 0.56f, 0.28f),
                0.02f,
                meadowTex,
                new Vector2(2.5f, 2.5f),
                0.24f);

            skylineMidMaterial = CreateStylizedLit(
                "GrowSkylineMid",
                new Color(0.32f, 0.58f, 0.3f),
                new Color(0.26f, 0.48f, 0.26f),
                0.02f,
                meadowTex,
                new Vector2(3f, 3f),
                0.2f);

            skylineFarMaterial = CreateStylizedLit(
                "GrowSkylineFar",
                new Color(0.26f, 0.5f, 0.28f),
                new Color(0.22f, 0.42f, 0.24f),
                0.015f,
                meadowTex,
                new Vector2(3.5f, 3.5f),
                0.16f);
        }

        void BuildNeighborhood()
        {
            decorRoot = new GameObject("GardenNeighborhood").transform;
            decorRoot.SetParent(transform, false);
            decorRoot.position = GetWorldAnchor();

            float fenceHalf = gardenHalfSize + fenceInset;
            float meadowInnerHalf = fenceHalf + 0.12f;

            BuildOuterMeadowRing(decorRoot, meadowInnerHalf);
            BuildExtendedMeadowField(decorRoot, meadowOuterHalf);
            BuildPerimeterSkyline(decorRoot);
            BuildWestHorizonAccent(decorRoot);
            BuildFence(decorRoot, fenceHalf);
            BuildGrassTufts(decorRoot, meadowInnerHalf + grassRingPadding);
            BuildGardenPlotDressing(decorRoot, gardenHalfSize);

            Vector3 housePosition = new Vector3(-12f, 0f, 14f);
            BuildCartoonHouse(decorRoot, housePosition, ComputeYawTowardGarden(housePosition));
            AttachBirdFlock(housePosition);
            BuildMailbox(decorRoot, new Vector3(8.8f, 0f, 9.4f), -52f);

            for (int i = 0; i < backgroundTreeCount; i++)
            {
                float angle = i * (360f / backgroundTreeCount) + 18f;
                float radius = Random.Range(11.5f, 17.5f);
                float radians = angle * Mathf.Deg2Rad;
                Vector3 treePos = new Vector3(Mathf.Cos(radians) * radius, 0f, Mathf.Sin(radians) * radius);
                if (!CanPlaceTree(treePos, housePosition))
                {
                    continue;
                }

                float scale = Random.Range(0.62f, 0.82f) * propScale;
                BuildCartoonTree(decorRoot, treePos, scale, angle + 90f);
            }

            Vector3[] westAccentTrees =
            {
                new(-15f, 0f, 5f),
                new(-14.5f, 0f, -6f),
                new(-13.5f, 0f, -12f),
            };

            for (int i = 0; i < westAccentTrees.Length; i++)
            {
                Vector3 treePos = westAccentTrees[i];
                if (!CanPlaceTree(treePos, housePosition))
                {
                    continue;
                }

                float scale = (0.58f + i * 0.04f) * propScale;
                BuildCartoonTree(decorRoot, treePos, scale, 110f + i * 18f);
            }

            for (int i = 0; i < bushClusterCount; i++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float radius = Random.Range(meadowInnerHalf + 0.6f, grassRingOuter);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                if (!IsOnGround(pos))
                {
                    continue;
                }

                BuildBushCluster(decorRoot, pos, Random.Range(0.65f, 0.95f) * propScale);
            }
        }

        void BuildOuterMeadowRing(Transform parent, float innerHalf)
        {
            GameObject meadowRoot = new("OuterMeadowRing");
            meadowRoot.transform.SetParent(parent, false);

            float band = meadowOuterHalf - innerHalf;
            float outerSpan = meadowOuterHalf * 2f;
            float innerSpan = innerHalf * 2f;

            float thickness = 0.002f;
            CreateMeadowStrip(meadowRoot.transform, "MeadowNorth",
                new Vector3(0f, meadowSurfaceHeight, innerHalf + band * 0.5f),
                new Vector3(outerSpan, thickness, band));

            CreateMeadowStrip(meadowRoot.transform, "MeadowSouth",
                new Vector3(0f, meadowSurfaceHeight, -(innerHalf + band * 0.5f)),
                new Vector3(outerSpan, thickness, band));

            CreateMeadowStrip(meadowRoot.transform, "MeadowEast",
                new Vector3(innerHalf + band * 0.5f, meadowSurfaceHeight, 0f),
                new Vector3(band, thickness, innerSpan));

            CreateMeadowStrip(meadowRoot.transform, "MeadowWest",
                new Vector3(-(innerHalf + band * 0.5f), meadowSurfaceHeight, 0f),
                new Vector3(band, thickness, innerSpan));
        }

        void CreateMeadowStrip(Transform parent, string name, Vector3 position, Vector3 scale)
        {
            GameObject strip = CreatePrimitive(PrimitiveType.Cube, name, meadowMaterial, parent);
            strip.transform.localPosition = position;
            strip.transform.localScale = scale;
        }

        bool IsOnGround(Vector3 localPosition)
        {
            return Mathf.Abs(localPosition.x) <= groundHalfSize - 0.6f
                && Mathf.Abs(localPosition.z) <= groundHalfSize - 0.6f;
        }

        bool IsClearOfHouse(Vector3 localPosition, Vector3 housePosition)
        {
            float clearance = ScaleProp(3.6f);
            Vector3 offset = localPosition - housePosition;
            offset.y = 0f;
            return offset.sqrMagnitude >= clearance * clearance;
        }

        bool CanPlaceTree(Vector3 localPosition, Vector3 housePosition)
        {
            return IsOnGround(localPosition) && IsClearOfHouse(localPosition, housePosition);
        }

        void BuildExtendedMeadowField(Transform parent, float innerHalf)
        {
            if (innerHalf >= meadowExtensionHalf)
            {
                return;
            }

            GameObject meadowRoot = new("ExtendedMeadowField");
            meadowRoot.transform.SetParent(parent, false);

            float outerHalf = meadowExtensionHalf;
            float band = outerHalf - innerHalf;
            float mid = innerHalf + band * 0.5f;
            float outerSpan = outerHalf * 2f;
            float innerSpan = innerHalf * 2f;
            float thickness = 0.001f;
            float y = meadowSurfaceHeight * 0.5f;

            CreateMeadowStrip(meadowRoot.transform, "ExtMeadowNorth",
                new Vector3(0f, y, mid),
                new Vector3(outerSpan, thickness, band));

            CreateMeadowStrip(meadowRoot.transform, "ExtMeadowSouth",
                new Vector3(0f, y, -mid),
                new Vector3(outerSpan, thickness, band));

            CreateMeadowStrip(meadowRoot.transform, "ExtMeadowEast",
                new Vector3(mid, y, 0f),
                new Vector3(band, thickness, innerSpan));

            CreateMeadowStrip(meadowRoot.transform, "ExtMeadowWest",
                new Vector3(-mid, y, 0f),
                new Vector3(band, thickness, innerSpan));
        }

        void BuildPerimeterSkyline(Transform parent)
        {
            GameObject skylineRoot = new("PerimeterSkyline");
            skylineRoot.transform.SetParent(parent, false);

            BuildRollingHorizonRing(skylineRoot.transform, 24f, 16, skylineNearMaterial, 1.2f, 2.8f);
            BuildRollingHorizonRing(skylineRoot.transform, 34f, 22, skylineNearMaterial, 2f, 4.5f);
            BuildRollingHorizonRing(skylineRoot.transform, 46f, 30, skylineMidMaterial, 3.2f, 6.8f);
            BuildRollingHorizonRing(skylineRoot.transform, 60f, 38, skylineFarMaterial, 4.5f, 9f);
            ScatterHorizonTrees(skylineRoot.transform, 46f, 12);
        }

        void BuildWestHorizonAccent(Transform parent)
        {
            GameObject accentRoot = new("WestHorizonAccent");
            accentRoot.transform.SetParent(parent, false);

            BuildRollingHorizonArc(accentRoot.transform, -30f, 14, skylineNearMaterial, 2.2f, 5f);
            BuildRollingHorizonArc(accentRoot.transform, -40f, 16, skylineMidMaterial, 3.2f, 7f);
            BuildRollingHorizonArc(accentRoot.transform, -52f, 18, skylineFarMaterial, 4.2f, 8.8f);
        }

        void BuildRollingHorizonArc(
            Transform parent,
            float x,
            int count,
            Material material,
            float minHeight,
            float maxHeight)
        {
            float half = count * 0.5f;
            float scaledX = ScaleHorizon(x);
            for (int i = 0; i < count; i++)
            {
                float z = ScaleHorizon((i - half) * 4.1f);
                float wave = Mathf.Sin(i * 0.61f) * 0.4f + Mathf.Sin(i * 1.33f + 0.5f) * 0.3f;
                float normalized = Mathf.Clamp01(
                    wave * 0.5f + 0.5f + (Mathf.PerlinNoise(i * 0.19f, scaledX * 0.04f) - 0.5f) * 0.32f);
                float height = Mathf.Lerp(minHeight, maxHeight, normalized);
                float width = 10f + Mathf.PerlinNoise(i * 0.27f, scaledX * 0.06f) * 7f;
                CreateGroundHill(parent, new Vector3(scaledX, z), width, height, material);
            }
        }

        void BuildRollingHorizonRing(
            Transform parent,
            float radius,
            int count,
            Material material,
            float minHeight,
            float maxHeight)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i / (float)count * Mathf.PI * 2f;
                float ringRadius = ScaleHorizon(radius);
                float x = Mathf.Cos(angle) * ringRadius;
                float z = Mathf.Sin(angle) * ringRadius;

                float wave = Mathf.Sin(i * 0.58f) * 0.42f + Mathf.Sin(i * 1.38f + 0.8f) * 0.32f;
                float normalized = Mathf.Clamp01(
                    wave * 0.5f + 0.5f + (Mathf.PerlinNoise(i * 0.17f, ringRadius * 0.03f) - 0.5f) * 0.35f);
                float height = Mathf.Lerp(minHeight, maxHeight, normalized);
                float width = 10f + Mathf.PerlinNoise(i * 0.24f, ringRadius * 0.05f) * 8f;
                CreateGroundHill(parent, new Vector3(x, z), width, height, material);
            }
        }

        void ScatterHorizonTrees(Transform parent, float radius, int count)
        {
            int balancedCount = Mathf.Max(5, count / 2);
            int westCount = count - balancedCount;

            for (int i = 0; i < balancedCount; i++)
            {
                float angle = (i * (360f / balancedCount) + 24f) * Mathf.Deg2Rad;
                PlaceHorizonTree(parent, radius, angle, i * 0.17f);
            }

            for (int i = 0; i < westCount; i++)
            {
                float angle = (102f + i * (156f / Mathf.Max(1, westCount - 1))) * Mathf.Deg2Rad;
                PlaceHorizonTree(parent, radius, angle, i * 0.23f + 2.4f);
            }
        }

        void PlaceHorizonTree(Transform parent, float radius, float angle, float noiseSeed)
        {
            float treeRadius = ScaleHorizon(radius + (Mathf.PerlinNoise(noiseSeed, 0.7f) - 0.5f) * 12f);
            float x = Mathf.Cos(angle) * treeRadius;
            float z = Mathf.Sin(angle) * treeRadius;
            float scale = (0.42f + Mathf.PerlinNoise(noiseSeed + 1.1f, 1.2f) * 0.28f) * propScale;
            BuildCartoonTree(parent, new Vector3(x, 0f, z), scale, angle * Mathf.Rad2Deg + 90f);
        }

        void CreateGroundHill(Transform parent, Vector3 groundXZ, float width, float height, Material material)
        {
            GameObject hill = CreatePrimitive(PrimitiveType.Sphere, "SkylineHill", material, parent);
            float scaleY = ScaleProp(height) * 0.64f;
            hill.transform.localPosition = new Vector3(groundXZ.x, scaleY * 0.5f, groundXZ.y);
            hill.transform.localScale = new Vector3(ScaleProp(width) * 1.15f, scaleY, ScaleProp(width) * 0.44f);
        }

        void BuildFence(Transform parent, float half)
        {
            GameObject fenceRoot = new("GardenFence");
            fenceRoot.transform.SetParent(parent, false);

            BuildFenceSide(fenceRoot.transform, new Vector3(-half, 0f, -half), new Vector3(half, 0f, -half));
            BuildFenceSide(fenceRoot.transform, new Vector3(half, 0f, -half), new Vector3(half, 0f, half));
            BuildFenceSide(fenceRoot.transform, new Vector3(half, 0f, half), new Vector3(-half, 0f, half), gateCenterT: 0.42f, gateWidth: ScaleProp(1.8f));
            BuildFenceSide(fenceRoot.transform, new Vector3(-half, 0f, half), new Vector3(-half, 0f, -half));
        }

        void BuildFenceSide(
            Transform parent,
            Vector3 start,
            Vector3 end,
            float gateCenterT = -1f,
            float gateWidth = 0f)
        {
            Vector3 edge = end - start;
            float length = edge.magnitude;
            if (length < 0.01f)
            {
                return;
            }

            Vector3 direction = edge / length;
            Vector3 sideNormal = Vector3.Cross(Vector3.up, direction).normalized;
            int postCount = Mathf.Max(2, Mathf.CeilToInt(length / postSpacing) + 1);
            float step = length / (postCount - 1);

            float gateStart = gateCenterT >= 0f ? Mathf.Clamp01(gateCenterT - gateWidth / (length * 2f)) : -1f;
            float gateEnd = gateCenterT >= 0f ? Mathf.Clamp01(gateCenterT + gateWidth / (length * 2f)) : -1f;

            for (int i = 0; i < postCount; i++)
            {
                float along = postCount <= 1 ? 0f : i / (float)(postCount - 1);
                if (gateCenterT >= 0f && along > gateStart && along < gateEnd)
                {
                    continue;
                }

                Vector3 basePos = start + direction * (step * i);
                float heightJitter = Random.Range(-0.04f, 0.07f) * propScale;
                float lean = Random.Range(-2.5f, 2.5f);
                CreateFencePost(parent, basePos, ScaledPostHeight + heightJitter, lean, sideNormal);
            }

            for (int rail = 0; rail < railCount; rail++)
            {
                float t = (rail + 1f) / (railCount + 1f);
                float railHeight = Mathf.Lerp(ScaleProp(0.22f), ScaledPostHeight * 0.88f, t);
                float railThickness = ScaleProp(rail == railCount - 1 ? 0.055f : 0.07f);
                if (gateCenterT >= 0f && gateWidth > 0.01f)
                {
                    CreateFenceRailSegment(parent, start, end, gateStart, gateEnd, railHeight, railThickness, direction);
                }
                else
                {
                    CreateFenceRail(parent, start, end, railHeight, railThickness, direction);
                }
            }

            if (gateCenterT >= 0f)
            {
                Vector3 gatePos = start + direction * (length * gateCenterT);
                CreateFenceGatePosts(parent, gatePos, direction, sideNormal);
            }
        }

        void CreateFenceRailSegment(
            Transform parent,
            Vector3 start,
            Vector3 end,
            float gapStartT,
            float gapEndT,
            float height,
            float thickness,
            Vector3 direction)
        {
            float length = Vector3.Distance(start, end);
            if (gapStartT > 0.001f)
            {
                Vector3 segEnd = start + direction * (length * gapStartT);
                CreateFenceRail(parent, start, segEnd, height, thickness, direction);
            }

            if (gapEndT < 0.999f)
            {
                Vector3 segStart = start + direction * (length * gapEndT);
                CreateFenceRail(parent, segStart, end, height, thickness, direction);
            }
        }

        void CreateFenceGatePosts(Transform parent, Vector3 center, Vector3 direction, Vector3 sideNormal)
        {
            float halfGap = ScaleProp(0.95f);
            Vector3 left = center - direction * halfGap;
            Vector3 right = center + direction * halfGap;
            CreateFencePost(parent, left, ScaledPostHeight * 1.08f, 0f, sideNormal);
            CreateFencePost(parent, right, ScaledPostHeight * 1.08f, 0f, sideNormal);

            GameObject arch = CreatePrimitive(PrimitiveType.Cube, "GateArch", woodMaterial, parent);
            arch.transform.localPosition = center + Vector3.up * (ScaledPostHeight * 0.92f);
            arch.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            arch.transform.localScale = new Vector3(ScaleProp(0.08f), ScaleProp(0.08f), halfGap * 2.1f);
        }

        void CreateFencePost(Transform parent, Vector3 basePos, float height, float leanDegrees, Vector3 sideNormal)
        {
            GameObject post = GrowPropFactory.SpawnPrimitive(
                PrimitiveType.Cube,
                "FencePost",
                parent,
                woodMaterial,
                basePos + Vector3.up * (height * 0.5f),
                Quaternion.AngleAxis(leanDegrees, sideNormal),
                new Vector3(ScaledPostWidth, height, ScaledPostWidth * 0.9f));

            if (Random.value < 0.28f)
            {
                GrowPropFactory.SpawnPrimitive(
                    PrimitiveType.Cube,
                    "PostCap",
                    post.transform,
                    woodMaterial,
                    Vector3.up * 0.56f,
                    Quaternion.identity,
                    new Vector3(1.35f, ScaleProp(0.18f) / Mathf.Max(height, 0.01f), 1.35f));
            }
        }

        void CreateFenceRail(Transform parent, Vector3 start, Vector3 end, float height, float thickness, Vector3 direction)
        {
            Vector3 center = (start + end) * 0.5f + Vector3.up * height;
            float length = Vector3.Distance(start, end);
            GrowPropFactory.SpawnPrimitive(
                PrimitiveType.Cube,
                "FenceRail",
                parent,
                woodMaterial,
                center,
                Quaternion.LookRotation(direction, Vector3.up),
                new Vector3(thickness, thickness * 0.85f, length));
        }

        void BuildGrassTufts(Transform parent, float minRadius)
        {
            GameObject grassRoot = new("NeighborhoodGrass");
            grassRoot.transform.SetParent(parent, false);

            for (int i = 0; i < grassTuftCount; i++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float radius = Random.Range(minRadius, grassRingOuter);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, meadowSurfaceHeight + 0.006f, Mathf.Sin(angle) * radius);
                Material mat = Random.value > 0.45f ? grassTuftMaterial : grassTuftLightMaterial;
                CreateGrassTuft(grassRoot.transform, pos, Random.Range(0.7f, 1.1f) * propScale, mat);
            }
        }

        /// <summary>
        /// Fills the play plot (inside the fence) with stones, mulch, grass edges, and a simple path.
        /// </summary>
        void BuildGardenPlotDressing(Transform parent, float plotHalf)
        {
            GameObject plotRoot = new("GardenPlotDressing");
            plotRoot.transform.SetParent(parent, false);

            // Soft mulch beds near corners / beds (keeps center clear for planting).
            for (int i = 0; i < mulchPatchCount; i++)
            {
                float angle = (i / (float)mulchPatchCount) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                float radius = Random.Range(plotHalf * 0.55f, plotHalf * 0.88f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0.008f, Mathf.Sin(angle) * radius);
                float size = Random.Range(0.9f, 1.6f);
                GameObject mulch = CreatePrimitive(PrimitiveType.Cylinder, $"Mulch_{i}", mulchMaterial, plotRoot.transform);
                mulch.transform.localPosition = pos;
                mulch.transform.localScale = new Vector3(size, 0.02f, size * Random.Range(0.75f, 1.15f));
                mulch.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }

            // Stepping stones / path from gate (north-ish) toward garden center.
            Vector3 gate = new Vector3(0f, 0.012f, plotHalf * 0.92f);
            for (int i = 0; i < pathPaversCount; i++)
            {
                float t = (i + 1) / (float)(pathPaversCount + 1);
                Vector3 pos = Vector3.Lerp(gate, new Vector3(0f, 0.012f, 1.2f), t);
                pos.x += Mathf.Sin(i * 0.9f) * 0.22f;
                Material mat = i % 2 == 0 ? stoneMaterial : stoneLightMaterial;
                GameObject paver = CreatePrimitive(PrimitiveType.Cylinder, $"PathPaver_{i}", mat, plotRoot.transform);
                paver.transform.localPosition = pos;
                float s = Random.Range(0.28f, 0.42f);
                paver.transform.localScale = new Vector3(s, 0.025f, s * Random.Range(0.85f, 1.1f));
                paver.transform.localRotation = Quaternion.Euler(0f, Random.Range(-20f, 20f), 0f);
            }

            // Scatter stones around the plot edges (not in the exact center plant bed).
            for (int i = 0; i < gardenStoneCount; i++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float radius = Random.Range(plotHalf * 0.35f, plotHalf * 0.95f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0.02f, Mathf.Sin(angle) * radius);
                if (pos.sqrMagnitude < 1.8f * 1.8f)
                {
                    continue; // leave open soil near default plant start
                }

                Material mat = Random.value > 0.4f ? stoneMaterial : stoneLightMaterial;
                GameObject stone = CreatePrimitive(PrimitiveType.Cube, $"PlotStone_{i}", mat, plotRoot.transform);
                stone.transform.localPosition = pos;
                stone.transform.localScale = new Vector3(
                    Random.Range(0.12f, 0.28f),
                    Random.Range(0.05f, 0.12f),
                    Random.Range(0.1f, 0.24f));
                stone.transform.localRotation = Quaternion.Euler(
                    Random.Range(-8f, 8f),
                    Random.Range(0f, 360f),
                    Random.Range(-8f, 8f));
            }

            // Grass tufts along the inside of the fence line.
            for (int i = 0; i < gardenGrassTuftCount; i++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float radius = Random.Range(plotHalf * 0.72f, plotHalf * 0.98f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, meadowSurfaceHeight + 0.01f, Mathf.Sin(angle) * radius);
                Material mat = Random.value > 0.35f ? grassTuftMaterial : grassTuftLightMaterial;
                CreateGrassTuft(plotRoot.transform, pos, Random.Range(0.45f, 0.75f) * propScale, mat);
            }

            // Tiny flower pops at four corners of the plot.
            Vector3[] corners =
            {
                new(plotHalf * 0.78f, 0f, plotHalf * 0.78f),
                new(-plotHalf * 0.78f, 0f, plotHalf * 0.78f),
                new(plotHalf * 0.78f, 0f, -plotHalf * 0.78f),
                new(-plotHalf * 0.78f, 0f, -plotHalf * 0.78f),
            };
            for (int c = 0; c < corners.Length; c++)
            {
                BuildCornerFlowerBed(plotRoot.transform, corners[c], c);
            }
        }

        void BuildCornerFlowerBed(Transform parent, Vector3 position, int seed)
        {
            GameObject bed = new($"CornerBed_{seed}");
            bed.transform.SetParent(parent, false);
            bed.transform.localPosition = position;

            GameObject mulch = CreatePrimitive(PrimitiveType.Cylinder, "BedMulch", mulchMaterial, bed.transform);
            mulch.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            mulch.transform.localScale = new Vector3(1.1f, 0.02f, 1.1f);

            Material flowerMat = seed % 2 == 0 ? houseFlowerYellowMaterial : houseFlowerPurpleMaterial;
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.28f, 0.08f, Mathf.Sin(a) * 0.28f);
                GameObject bloom = CreatePrimitive(PrimitiveType.Sphere, $"BedFlower_{i}", flowerMat, bed.transform);
                bloom.transform.localPosition = p;
                bloom.transform.localScale = Vector3.one * Random.Range(0.12f, 0.18f);

                GameObject stalk = CreatePrimitive(PrimitiveType.Cylinder, $"BedStalk_{i}", grassTuftMaterial, bed.transform);
                stalk.transform.localPosition = new Vector3(p.x, 0.04f, p.z);
                stalk.transform.localScale = new Vector3(0.04f, 0.05f, 0.04f);
            }
        }

        void CreateGrassTuft(Transform parent, Vector3 position, float scale, Material bladeMaterial)
        {
            GameObject tuft = new($"GrassTuft_{position.x:0}_{position.z:0}");
            tuft.transform.SetParent(parent, false);
            tuft.transform.localPosition = position;

            int bladeCount = Random.Range(3, 6);
            for (int i = 0; i < bladeCount; i++)
            {
                float yaw = Random.Range(0f, 360f);
                float lean = Random.Range(10f, 24f);
                float height = Random.Range(0.18f, 0.36f) * scale;
                GrowPropFactory.SpawnPrimitive(
                    PrimitiveType.Cube,
                    "Blade",
                    tuft.transform,
                    bladeMaterial,
                    new Vector3(Random.Range(-0.1f, 0.1f), height * 0.45f, Random.Range(-0.1f, 0.1f)),
                    Quaternion.Euler(lean, yaw, Random.Range(-5f, 5f)),
                    new Vector3(0.05f * scale, height, 0.03f * scale));
            }
        }

        static float ComputeYawTowardGarden(Vector3 housePosition)
        {
            Vector3 toGarden = new Vector3(-housePosition.x, 0f, -housePosition.z);
            if (toGarden.sqrMagnitude < 0.01f)
            {
                return 0f;
            }

            return Mathf.Atan2(toGarden.x, toGarden.z) * Mathf.Rad2Deg;
        }

        void BuildCartoonHouse(Transform parent, Vector3 position, float yaw)
        {
            GameObject house = new("NeighborHouse");
            house.transform.SetParent(parent, false);
            house.transform.localPosition = position;
            house.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            house.transform.localScale = Vector3.one * propScale;

            const float gardenFaceZ = 1.92f;
            const float sideFaceX = 2.18f;
            const float backFaceZ = -1.92f;

            GameObject foundation = CreatePrimitive(PrimitiveType.Cube, "Foundation", houseTrimMaterial, house.transform);
            foundation.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            foundation.transform.localScale = new Vector3(5f, 0.28f, 4.2f);

            GameObject body = CreatePrimitive(PrimitiveType.Cube, "HouseBody", houseWallMaterial, house.transform);
            body.transform.localPosition = new Vector3(0f, 1.22f, 0f);
            body.transform.localScale = new Vector3(4.6f, 2.35f, 3.85f);

            GameObject roof = CreatePrimitive(PrimitiveType.Cube, "HouseRoof", houseRoofMaterial, house.transform);
            roof.transform.localPosition = new Vector3(0f, 2.72f, 0f);
            roof.transform.localScale = new Vector3(5.3f, 0.58f, 4.55f);

            GameObject roofPeak = CreatePrimitive(PrimitiveType.Cube, "RoofPeak", houseRoofMaterial, house.transform);
            roofPeak.transform.localPosition = new Vector3(0f, 3.28f, 0f);
            roofPeak.transform.localScale = new Vector3(3.85f, 0.52f, 3.95f);

            GameObject gardenEave = CreatePrimitive(PrimitiveType.Cube, "GardenEave", houseTrimMaterial, house.transform);
            gardenEave.transform.localPosition = new Vector3(0f, 2.38f, gardenFaceZ + 0.18f);
            gardenEave.transform.localScale = new Vector3(3.4f, 0.12f, 0.42f);

            GameObject chimney = CreatePrimitive(PrimitiveType.Cube, "Chimney", houseTrimMaterial, house.transform);
            chimney.transform.localPosition = new Vector3(1.45f, 3.42f, -1.05f);
            chimney.transform.localScale = new Vector3(0.62f, 1.22f, 0.62f);

            GameObject chimneyCap = CreatePrimitive(PrimitiveType.Cube, "ChimneyCap", houseTrimMaterial, chimney.transform);
            chimneyCap.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            chimneyCap.transform.localScale = new Vector3(1.18f, 0.18f, 1.18f);

            CreateGardenBayWindow(house.transform, new Vector3(0f, 1.38f, gardenFaceZ));
            CreateHouseWindow(house.transform, new Vector3(1.25f, 1.48f, gardenFaceZ), true, 0.68f);
            CreateHouseWindow(house.transform, new Vector3(0f, 2.35f, gardenFaceZ - 0.02f), false, 0.52f);
            CreateHouseWindow(house.transform, new Vector3(sideFaceX, 1.45f, -0.35f), false, 0.62f);
            CreateHouseWindow(house.transform, new Vector3(-0.35f, 1.45f, backFaceZ), false, 0.62f);

            CreateFlowerBox(house.transform, new Vector3(1.25f, 0.96f, gardenFaceZ + 0.08f));
            CreateFlowerBox(house.transform, new Vector3(0f, 0.82f, gardenFaceZ + 0.1f), wide: true);

            BuildHouseBusyDetails(house.transform, gardenFaceZ, sideFaceX, backFaceZ);
        }

        void AttachBirdFlock(Vector3 housePosition)
        {
            GameObject flockObject = new("GardenBirdFlock");
            flockObject.transform.SetParent(decorRoot, false);
            GardenBirdFlock flock = flockObject.AddComponent<GardenBirdFlock>();
            flock.Configure(housePosition, propScale, birdMaterial);
        }

        void BuildHouseBusyDetails(Transform house, float gardenFaceZ, float sideFaceX, float backFaceZ)
        {
            CreateRoofDetails(house);
            CreateGardenFaceTrim(house, gardenFaceZ);
            CreateFoundationGardenLedge(house, gardenFaceZ);
            CreateGardenEntryDoor(house, gardenFaceZ);
            CreateGardenStringLights(house, gardenFaceZ);
            CreatePorchClutter(house, sideFaceX);
            CreateGardenSeat(house, gardenFaceZ);
            CreateWindowHerbPots(house, gardenFaceZ);
            CreateAtticDetails(house, gardenFaceZ, backFaceZ);
        }

        void CreateGardenEntryDoor(Transform house, float gardenFaceZ)
        {
            const float doorX = -1.52f;
            float faceZ = gardenFaceZ + 0.06f;

            GameObject stoopTop = CreatePrimitive(PrimitiveType.Cube, "GardenStoopTop", houseTrimMaterial, house);
            stoopTop.transform.localPosition = new Vector3(doorX, 0.1f, faceZ + 0.16f);
            stoopTop.transform.localScale = new Vector3(0.92f, 0.08f, 0.34f);

            GameObject stoopStep = CreatePrimitive(PrimitiveType.Cube, "GardenStoopStep", houseTrimMaterial, house);
            stoopStep.transform.localPosition = new Vector3(doorX, 0.04f, faceZ + 0.28f);
            stoopStep.transform.localScale = new Vector3(1.02f, 0.06f, 0.18f);

            GameObject frame = CreatePrimitive(PrimitiveType.Cube, "GardenDoorFrame", houseTrimMaterial, house);
            frame.transform.localPosition = new Vector3(doorX, 0.94f, faceZ);
            frame.transform.localScale = new Vector3(0.92f, 1.72f, 0.12f);

            GameObject recess = CreatePrimitive(PrimitiveType.Cube, "GardenDoorRecess", houseWallMaterial, house);
            recess.transform.localPosition = new Vector3(doorX, 0.78f, faceZ - 0.02f);
            recess.transform.localScale = new Vector3(0.78f, 1.48f, 0.08f);

            GameObject door = CreatePrimitive(PrimitiveType.Cube, "GardenDoor", houseDoorMaterial, house);
            door.transform.localPosition = new Vector3(doorX, 0.72f, faceZ + 0.04f);
            door.transform.localScale = new Vector3(0.68f, 1.38f, 0.08f);

            for (int i = 0; i < 2; i++)
            {
                float panelX = doorX + (i == 0 ? -0.16f : 0.16f);
                GameObject panel = CreatePrimitive(PrimitiveType.Cube, $"GardenDoorPanel_{i}", houseDoorMaterial, house);
                panel.transform.localPosition = new Vector3(panelX, 0.72f, faceZ + 0.09f);
                panel.transform.localScale = new Vector3(0.28f, 1.18f, 0.02f);
            }

            GameObject knob = CreatePrimitive(PrimitiveType.Sphere, "GardenDoorKnob", houseAccentMaterial, house);
            knob.transform.localPosition = new Vector3(doorX + 0.24f, 0.72f, faceZ + 0.1f);
            knob.transform.localScale = Vector3.one * 0.09f;

            GameObject transom = CreatePrimitive(PrimitiveType.Cube, "GardenTransom", houseWindowGlowMaterial, house);
            transom.transform.localPosition = new Vector3(doorX, 1.46f, faceZ + 0.04f);
            transom.transform.localScale = new Vector3(0.56f, 0.2f, 0.06f);

            GameObject awning = CreatePrimitive(PrimitiveType.Cube, "GardenDoorAwning", houseRoofMaterial, house);
            awning.transform.localPosition = new Vector3(doorX, 1.64f, faceZ + 0.18f);
            awning.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            awning.transform.localScale = new Vector3(1.02f, 0.07f, 0.28f);

            GameObject porchLight = CreatePrimitive(PrimitiveType.Sphere, "GardenPorchLight", houseWindowGlowMaterial, house);
            porchLight.transform.localPosition = new Vector3(doorX + 0.42f, 1.58f, faceZ + 0.12f);
            porchLight.transform.localScale = Vector3.one * 0.14f;

            GameObject wreath = CreatePrimitive(PrimitiveType.Sphere, "GardenDoorWreath", houseFoliageMaterial, house);
            wreath.transform.localPosition = new Vector3(doorX, 1.12f, faceZ + 0.1f);
            wreath.transform.localScale = new Vector3(0.36f, 0.36f, 0.1f);

            GameObject mat = CreatePrimitive(PrimitiveType.Cube, "GardenWelcomeMat", houseAccentMaterial, house);
            mat.transform.localPosition = new Vector3(doorX, 0.06f, faceZ + 0.22f);
            mat.transform.localScale = new Vector3(0.68f, 0.02f, 0.32f);
        }

        void CreateRoofDetails(Transform house)
        {
            GameObject ridge = CreatePrimitive(PrimitiveType.Cube, "RoofRidge", houseTrimMaterial, house);
            ridge.transform.localPosition = new Vector3(0f, 3.56f, 0f);
            ridge.transform.localScale = new Vector3(3.2f, 0.08f, 0.14f);

            GameObject dormer = CreatePrimitive(PrimitiveType.Cube, "AtticDormer", houseWallMaterial, house);
            dormer.transform.localPosition = new Vector3(-0.55f, 3.12f, 0.35f);
            dormer.transform.localScale = new Vector3(0.95f, 0.52f, 0.72f);

            GameObject dormerRoof = CreatePrimitive(PrimitiveType.Cube, "AtticDormerRoof", houseRoofMaterial, house);
            dormerRoof.transform.localPosition = new Vector3(-0.55f, 3.48f, 0.38f);
            dormerRoof.transform.localScale = new Vector3(1.08f, 0.12f, 0.82f);
        }

        void CreateGardenFaceTrim(Transform house, float gardenFaceZ)
        {
            for (int i = 0; i < 5; i++)
            {
                float y = 0.55f + i * 0.42f;
                GameObject band = CreatePrimitive(PrimitiveType.Cube, $"SidingBand_{i}", houseTrimMaterial, house);
                band.transform.localPosition = new Vector3(0f, y, gardenFaceZ + 0.03f);
                band.transform.localScale = new Vector3(4.35f, 0.03f, 0.04f);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject corner = CreatePrimitive(PrimitiveType.Cube, side < 0 ? "CornerTrimL" : "CornerTrimR", houseTrimMaterial, house);
                corner.transform.localPosition = new Vector3(side * 2.18f, 1.55f, gardenFaceZ + 0.05f);
                corner.transform.localScale = new Vector3(0.1f, 2.8f, 0.1f);
            }

            GameObject frieze = CreatePrimitive(PrimitiveType.Cube, "GardenFrieze", houseTrimMaterial, house);
            frieze.transform.localPosition = new Vector3(0f, 2.18f, gardenFaceZ + 0.06f);
            frieze.transform.localScale = new Vector3(4.1f, 0.1f, 0.12f);
        }

        void CreateFoundationGardenLedge(Transform house, float gardenFaceZ)
        {
            GameObject ledge = CreatePrimitive(PrimitiveType.Cube, "GardenStoneLedge", houseTrimMaterial, house);
            ledge.transform.localPosition = new Vector3(0f, 0.08f, gardenFaceZ + 0.14f);
            ledge.transform.localScale = new Vector3(4.8f, 0.1f, 0.22f);

            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                GameObject stone = CreatePrimitive(PrimitiveType.Cube, $"LedgeStone_{i}", houseTrimMaterial, house);
                stone.transform.localPosition = new Vector3(Mathf.Lerp(-2.1f, 2.1f, t), 0.03f, gardenFaceZ + 0.22f);
                stone.transform.localScale = new Vector3(0.18f, 0.06f, 0.1f);
                stone.transform.localRotation = Quaternion.Euler(0f, Random.Range(-4f, 4f), 0f);
            }
        }

        void CreateGardenStringLights(Transform house, float gardenFaceZ)
        {
            int lightCount = 11;
            for (int i = 0; i < lightCount; i++)
            {
                float t = i / (float)(lightCount - 1);
                float x = Mathf.Lerp(-1.55f, 1.55f, t);
                float sag = Mathf.Sin(t * Mathf.PI) * 0.08f;
                GameObject bulb = CreatePrimitive(PrimitiveType.Sphere, $"StringLight_{i}", houseWindowGlowMaterial, house);
                bulb.transform.localPosition = new Vector3(x, 2.34f - sag, gardenFaceZ + 0.28f);
                bulb.transform.localScale = Vector3.one * 0.07f;
            }

            GameObject wire = CreatePrimitive(PrimitiveType.Cube, "StringWire", houseTrimMaterial, house);
            wire.transform.localPosition = new Vector3(0f, 2.4f, gardenFaceZ + 0.26f);
            wire.transform.localScale = new Vector3(3.2f, 0.015f, 0.015f);
        }

        void CreatePorchClutter(Transform house, float sideFaceX)
        {
            float wallX = -sideFaceX + 0.04f;

            GameObject wateringCan = CreatePrimitive(PrimitiveType.Cylinder, "WateringCan", houseTrimMaterial, house);
            wateringCan.transform.localPosition = new Vector3(wallX, 0.18f, -0.55f);
            wateringCan.transform.localScale = new Vector3(0.14f, 0.1f, 0.14f);

            CreatePorchPot(house, new Vector3(wallX, 0.22f, 0.45f), 0.3f);
            CreatePorchPot(house, new Vector3(wallX, 0.22f, -0.15f), 0.28f);
        }

        void CreatePorchPot(Transform house, Vector3 localPosition, float scale)
        {
            GameObject pot = CreatePrimitive(PrimitiveType.Cylinder, "PorchPot", houseTrimMaterial, house);
            pot.transform.localPosition = localPosition;
            pot.transform.localScale = new Vector3(0.2f, 0.14f, 0.2f) * scale;

            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f + 20f;
                GameObject leaf = CreatePrimitive(PrimitiveType.Sphere, $"PorchPlant_{i}", houseFoliageMaterial, house);
                leaf.transform.localPosition = localPosition + new Vector3(0f, 0.18f * scale, 0f)
                    + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 0.08f * scale;
                leaf.transform.localScale = Vector3.one * 0.14f * scale;
            }
        }

        void CreateGardenSeat(Transform house, float gardenFaceZ)
        {
            float seatZ = gardenFaceZ + 0.22f;
            GameObject bench = CreatePrimitive(PrimitiveType.Cube, "GardenBenchSeat", houseTrimMaterial, house);
            bench.transform.localPosition = new Vector3(-1.55f, 0.22f, seatZ);
            bench.transform.localScale = new Vector3(0.75f, 0.06f, 0.28f);

            GameObject legL = CreatePrimitive(PrimitiveType.Cube, "BenchLegL", houseTrimMaterial, house);
            legL.transform.localPosition = new Vector3(-1.82f, 0.1f, seatZ);
            legL.transform.localScale = new Vector3(0.06f, 0.2f, 0.24f);

            GameObject legR = CreatePrimitive(PrimitiveType.Cube, "BenchLegR", houseTrimMaterial, house);
            legR.transform.localPosition = new Vector3(-1.28f, 0.1f, seatZ);
            legR.transform.localScale = new Vector3(0.06f, 0.2f, 0.24f);

            GameObject pillow = CreatePrimitive(PrimitiveType.Cube, "BenchPillow", houseAccentMaterial, house);
            pillow.transform.localPosition = new Vector3(-1.62f, 0.28f, seatZ);
            pillow.transform.localScale = new Vector3(0.22f, 0.08f, 0.2f);
        }

        void CreateWindowHerbPots(Transform house, float gardenFaceZ)
        {
            Vector3[] sillPots =
            {
                new(1.25f, 1.12f, gardenFaceZ + 0.18f),
                new(0f, 0.72f, gardenFaceZ + 0.2f),
            };

            for (int i = 0; i < sillPots.Length; i++)
            {
                CreatePorchPot(house, sillPots[i], 0.28f);
            }
        }

        void CreateAtticDetails(Transform house, float gardenFaceZ, float backFaceZ)
        {
            GameObject atticGlow = CreatePrimitive(PrimitiveType.Cube, "AtticWindowGlow", houseWindowGlowMaterial, house);
            atticGlow.transform.localPosition = new Vector3(0f, 2.35f, gardenFaceZ - 0.04f);
            atticGlow.transform.localScale = new Vector3(0.34f, 0.34f, 0.06f);

            GameObject backLight = CreatePrimitive(PrimitiveType.Cube, "BackWindowGlow", houseWindowGlowMaterial, house);
            backLight.transform.localPosition = new Vector3(-0.35f, 1.45f, backFaceZ - 0.02f);
            backLight.transform.localScale = new Vector3(0.38f, 0.38f, 0.05f);

            GameObject satellite = CreatePrimitive(PrimitiveType.Cube, "RoofSatellite", houseTrimMaterial, house);
            satellite.transform.localPosition = new Vector3(0.85f, 3.18f, -0.45f);
            satellite.transform.localRotation = Quaternion.Euler(12f, 25f, 0f);
            satellite.transform.localScale = new Vector3(0.22f, 0.03f, 0.12f);
        }

        void CreateGardenBayWindow(Transform parent, Vector3 localPosition)
        {
            GameObject bay = new("GardenBayWindow");
            bay.transform.SetParent(parent, false);
            bay.transform.localPosition = localPosition;

            GameObject frame = CreatePrimitive(PrimitiveType.Cube, "BayFrame", houseTrimMaterial, bay.transform);
            frame.transform.localPosition = Vector3.zero;
            frame.transform.localScale = new Vector3(1.55f, 1.18f, 0.16f);

            GameObject bayBox = CreatePrimitive(PrimitiveType.Cube, "BayBox", houseWallMaterial, bay.transform);
            bayBox.transform.localPosition = new Vector3(0f, -0.08f, 0.18f);
            bayBox.transform.localScale = new Vector3(1.28f, 0.72f, 0.34f);

            Material glassMat = CreateStylizedLit(
                "GrowHouseGlass",
                new Color(0.55f, 0.78f, 0.92f),
                new Color(0.78f, 0.92f, 1f),
                0.22f);
            GameObject glass = CreatePrimitive(PrimitiveType.Cube, "BayGlass", glassMat, bay.transform);
            glass.transform.localPosition = new Vector3(0f, 0.02f, 0.1f);
            glass.transform.localScale = new Vector3(1.18f, 0.92f, 0.42f);

            GameObject glow = CreatePrimitive(PrimitiveType.Cube, "BayInteriorGlow", houseWindowGlowMaterial, bay.transform);
            glow.transform.localPosition = new Vector3(0f, 0.02f, -0.08f);
            glow.transform.localScale = new Vector3(0.92f, 0.72f, 0.12f);

            GameObject header = CreatePrimitive(PrimitiveType.Cube, "BayHeader", houseTrimMaterial, bay.transform);
            header.transform.localPosition = new Vector3(0f, 0.72f, 0.08f);
            header.transform.localScale = new Vector3(1.72f, 0.14f, 0.22f);

            GameObject sill = CreatePrimitive(PrimitiveType.Cube, "BaySill", houseTrimMaterial, bay.transform);
            sill.transform.localPosition = new Vector3(0f, -0.62f, 0.12f);
            sill.transform.localScale = new Vector3(1.68f, 0.12f, 0.28f);

            GameObject awning = CreatePrimitive(PrimitiveType.Cube, "BayAwning", houseRoofMaterial, bay.transform);
            awning.transform.localPosition = new Vector3(0f, 0.86f, 0.28f);
            awning.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            awning.transform.localScale = new Vector3(1.82f, 0.08f, 0.48f);

            GameObject leftShutter = CreatePrimitive(PrimitiveType.Cube, "BayShutterLeft", houseTrimMaterial, bay.transform);
            leftShutter.transform.localPosition = new Vector3(-0.86f, 0f, 0.04f);
            leftShutter.transform.localScale = new Vector3(0.18f, 1.02f, 0.34f);

            GameObject rightShutter = CreatePrimitive(PrimitiveType.Cube, "BayShutterRight", houseTrimMaterial, bay.transform);
            rightShutter.transform.localPosition = new Vector3(0.86f, 0f, 0.04f);
            rightShutter.transform.localScale = new Vector3(0.18f, 1.02f, 0.34f);

            GameObject curtain = CreatePrimitive(PrimitiveType.Cube, "BayCurtain", houseWindowGlowMaterial, bay.transform);
            curtain.transform.localPosition = new Vector3(0f, 0.02f, -0.02f);
            curtain.transform.localScale = new Vector3(0.95f, 0.75f, 0.08f);
        }

        void CreateHouseWindow(Transform parent, Vector3 localPosition, bool withShutter, float size = 0.74f)
        {
            GameObject frame = CreatePrimitive(PrimitiveType.Cube, "WindowFrame", houseTrimMaterial, parent);
            frame.transform.localPosition = localPosition;
            frame.transform.localScale = new Vector3(size, size, 0.1f);

            GameObject sill = CreatePrimitive(PrimitiveType.Cube, "WindowSill", houseTrimMaterial, parent);
            sill.transform.localPosition = localPosition + new Vector3(0f, -size * 0.56f, 0.04f);
            sill.transform.localScale = new Vector3(size * 1.12f, 0.07f, 0.14f);

            Material glassMat = CreateStylizedLit(
                "GrowHouseGlass",
                new Color(0.55f, 0.78f, 0.92f),
                new Color(0.78f, 0.92f, 1f),
                0.22f);
            GameObject glass = CreatePrimitive(PrimitiveType.Cube, "WindowGlass", glassMat, frame.transform);
            glass.transform.localPosition = Vector3.zero;
            glass.transform.localScale = new Vector3(size * 0.84f, size * 0.84f, 0.4f);

            GameObject curtain = CreatePrimitive(PrimitiveType.Cube, "WindowCurtainGlow", houseWindowGlowMaterial, frame.transform);
            curtain.transform.localPosition = new Vector3(0f, 0f, -0.12f);
            curtain.transform.localScale = new Vector3(size * 0.72f, size * 0.78f, 0.12f);

            if (withShutter)
            {
                GameObject shutterR = CreatePrimitive(PrimitiveType.Cube, "ShutterRight", houseTrimMaterial, frame.transform);
                shutterR.transform.localPosition = new Vector3(size * 0.56f, 0f, -0.1f);
                shutterR.transform.localScale = new Vector3(size * 0.24f, size * 1.12f, 0.35f);

                GameObject shutterL = CreatePrimitive(PrimitiveType.Cube, "ShutterLeft", houseTrimMaterial, frame.transform);
                shutterL.transform.localPosition = new Vector3(-size * 0.56f, 0f, -0.1f);
                shutterL.transform.localScale = new Vector3(size * 0.24f, size * 1.12f, 0.35f);
            }
        }

        void CreatePorchRail(Transform parent, Vector3 localPosition)
        {
            GameObject rail = new("PorchRail");
            rail.transform.SetParent(parent, false);
            rail.transform.localPosition = localPosition;

            GameObject leftPost = CreatePrimitive(PrimitiveType.Cube, "RailPostLeft", houseTrimMaterial, rail.transform);
            leftPost.transform.localPosition = new Vector3(0f, 0.22f, -0.72f);
            leftPost.transform.localScale = new Vector3(0.08f, 0.44f, 0.08f);

            GameObject rightPost = CreatePrimitive(PrimitiveType.Cube, "RailPostRight", houseTrimMaterial, rail.transform);
            rightPost.transform.localPosition = new Vector3(0f, 0.22f, 0.72f);
            rightPost.transform.localScale = new Vector3(0.08f, 0.44f, 0.08f);

            GameObject topRail = CreatePrimitive(PrimitiveType.Cube, "RailTop", houseTrimMaterial, rail.transform);
            topRail.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            topRail.transform.localScale = new Vector3(0.08f, 0.08f, 1.55f);

            for (int i = 0; i < 5; i++)
            {
                float z = Mathf.Lerp(-0.62f, 0.62f, i / 4f);
                GameObject baluster = CreatePrimitive(PrimitiveType.Cube, $"Baluster_{i}", houseTrimMaterial, rail.transform);
                baluster.transform.localPosition = new Vector3(0f, 0.2f, z);
                baluster.transform.localScale = new Vector3(0.04f, 0.36f, 0.04f);
            }
        }

        void CreateFlowerBox(Transform parent, Vector3 localPosition, bool wide = false)
        {
            GameObject box = CreatePrimitive(PrimitiveType.Cube, "FlowerBox", houseTrimMaterial, parent);
            box.transform.localPosition = localPosition;
            box.transform.localScale = wide
                ? new Vector3(1.35f, 0.16f, 0.24f)
                : new Vector3(0.62f, 0.16f, 0.22f);

            Material flowerPink = CreateStylizedLit(
                "GrowFlowersPink",
                new Color(0.92f, 0.42f, 0.58f),
                new Color(1f, 0.55f, 0.68f),
                0.12f);

            int flowerCount = wide ? 9 : 5;
            float span = wide ? 0.58f : 0.38f;
            Material[] flowerMats = { flowerPink, houseFlowerYellowMaterial, houseFlowerPurpleMaterial };
            for (int i = 0; i < flowerCount; i++)
            {
                float t = flowerCount <= 1 ? 0.5f : i / (float)(flowerCount - 1);
                float jitter = Random.Range(-0.04f, 0.04f);
                GameObject flower = CreatePrimitive(PrimitiveType.Sphere, "Flower", flowerMats[i % flowerMats.Length], box.transform);
                flower.transform.localPosition = new Vector3(Mathf.Lerp(-span, span, t) + jitter, 0.55f, jitter * 0.5f);
                flower.transform.localScale = Vector3.one * Random.Range(wide ? 0.16f : 0.18f, wide ? 0.24f : 0.26f);
            }

            int leafCount = wide ? 6 : 3;
            for (int i = 0; i < leafCount; i++)
            {
                float t = i / (float)Mathf.Max(1, leafCount - 1);
                GameObject leaf = CreatePrimitive(PrimitiveType.Sphere, "FlowerLeaf", houseFoliageMaterial, box.transform);
                leaf.transform.localPosition = new Vector3(Mathf.Lerp(-span, span, t), 0.28f, 0.08f);
                leaf.transform.localScale = new Vector3(0.18f, 0.1f, 0.14f);
            }

            for (int i = 0; i < (wide ? 4 : 2); i++)
            {
                GameObject trail = CreatePrimitive(PrimitiveType.Sphere, "TrailingBloom", houseFoliageMaterial, box.transform);
                float side = i % 2 == 0 ? -1f : 1f;
                trail.transform.localPosition = new Vector3(side * span * 0.85f, 0.1f - i * 0.06f, 0.12f + i * 0.04f);
                trail.transform.localScale = Vector3.one * 0.1f;
            }
        }

        void BuildMailbox(Transform parent, Vector3 position, float yaw)
        {
            GameObject mailbox = new("Mailbox");
            mailbox.transform.SetParent(parent, false);
            mailbox.transform.localPosition = position;
            mailbox.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            mailbox.transform.localScale = Vector3.one * propScale;

            Material boxMat = CreateStylizedLit(
                "GrowMailbox",
                new Color(0.28f, 0.42f, 0.62f),
                new Color(0.42f, 0.58f, 0.82f),
                0.12f);

            GrowPropFactory.SpawnPrimitive(
                PrimitiveType.Cube,
                "MailboxPost",
                mailbox.transform,
                woodMaterial,
                new Vector3(0f, 0.48f, 0f),
                Quaternion.identity,
                new Vector3(0.11f, 0.96f, 0.11f));

            GrowPropFactory.SpawnPrimitive(
                PrimitiveType.Cube,
                "MailboxBox",
                mailbox.transform,
                boxMat,
                new Vector3(0f, 1f, 0f),
                Quaternion.identity,
                new Vector3(0.44f, 0.3f, 0.58f));
        }

        void BuildCartoonTree(Transform parent, Vector3 position, float scale, float yaw)
        {
            GameObject tree = new("Tree");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = position;
            tree.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            float trunkHeight = 2.5f * scale;
            float trunkRadius = 0.18f * scale;

            GameObject lowerTrunk = CreatePrimitive(PrimitiveType.Cylinder, "TrunkLower", treeTrunkMaterial, tree.transform);
            lowerTrunk.transform.localPosition = new Vector3(0f, trunkHeight * 0.18f, 0f);
            lowerTrunk.transform.localScale = new Vector3(trunkRadius * 2.4f, trunkHeight * 0.18f, trunkRadius * 2.4f);

            GameObject upperTrunk = CreatePrimitive(PrimitiveType.Cylinder, "TrunkUpper", treeTrunkMaterial, tree.transform);
            upperTrunk.transform.localPosition = new Vector3(0f, trunkHeight * 0.56f, 0f);
            upperTrunk.transform.localScale = new Vector3(trunkRadius * 1.7f, trunkHeight * 0.36f, trunkRadius * 1.7f);

            GameObject collar = CreatePrimitive(PrimitiveType.Cylinder, "TrunkCollar", treeTrunkMaterial, tree.transform);
            collar.transform.localPosition = new Vector3(0f, trunkHeight * 0.9f, 0f);
            collar.transform.localScale = new Vector3(trunkRadius * 2.2f, trunkRadius * 0.6f, trunkRadius * 2.2f);

            float canopyY = trunkHeight + 0.55f * scale;
            float canopySize = 1.35f * scale;

            GameObject mainCanopy = CreatePrimitive(PrimitiveType.Sphere, "CanopyMain", treeLeafMaterial, tree.transform);
            mainCanopy.transform.localPosition = new Vector3(0f, canopyY, 0f);
            mainCanopy.transform.localScale = new Vector3(canopySize * 1.9f, canopySize * 1.35f, canopySize * 1.85f);

            GameObject leftLobe = CreatePrimitive(PrimitiveType.Sphere, "CanopyLeft", treeLeafLightMaterial, tree.transform);
            leftLobe.transform.localPosition = new Vector3(-canopySize * 0.55f, canopyY - canopySize * 0.12f, canopySize * 0.1f);
            leftLobe.transform.localScale = Vector3.one * canopySize * 0.95f;

            GameObject rightLobe = CreatePrimitive(PrimitiveType.Sphere, "CanopyRight", treeLeafLightMaterial, tree.transform);
            rightLobe.transform.localPosition = new Vector3(canopySize * 0.5f, canopyY - canopySize * 0.08f, -canopySize * 0.08f);
            rightLobe.transform.localScale = Vector3.one * canopySize * 0.88f;

            AddCanopyDetail(tree.transform, new Vector3(0f, canopyY + canopySize * 0.35f, canopySize * 0.35f), canopySize * 0.28f, treeLeafLightMaterial);
            AddCanopyDetail(tree.transform, new Vector3(-canopySize * 0.35f, canopyY + canopySize * 0.1f, -canopySize * 0.2f), canopySize * 0.22f, treeLeafMaterial);
            AddCanopyDetail(tree.transform, new Vector3(canopySize * 0.3f, canopyY + canopySize * 0.15f, canopySize * 0.28f), canopySize * 0.2f, treeLeafMaterial);
            AddCanopyDetail(tree.transform, new Vector3(0f, canopyY - canopySize * 0.15f, -canopySize * 0.32f), canopySize * 0.18f, treeLeafLightMaterial);
        }

        void AddCanopyDetail(Transform parent, Vector3 localPosition, float size, Material material)
        {
            GameObject bump = CreatePrimitive(PrimitiveType.Sphere, "CanopyDetail", material, parent);
            bump.transform.localPosition = localPosition;
            bump.transform.localScale = Vector3.one * size;
        }

        void BuildBushCluster(Transform parent, Vector3 position, float scale)
        {
            GameObject bush = new("Bush");
            bush.transform.SetParent(parent, false);
            bush.transform.localPosition = position;

            GrowPropFactory.SpawnPrimitive(
                PrimitiveType.Sphere,
                "BushCore",
                bush.transform,
                treeLeafMaterial,
                new Vector3(0f, 0.28f * scale, 0f),
                Quaternion.identity,
                new Vector3(0.9f, 0.65f, 0.85f) * scale);

            GrowPropFactory.SpawnPrimitive(
                PrimitiveType.Sphere,
                "BushLeft",
                bush.transform,
                treeLeafLightMaterial,
                new Vector3(-0.22f * scale, 0.18f * scale, 0.05f),
                Quaternion.identity,
                Vector3.one * 0.55f * scale);

            GrowPropFactory.SpawnPrimitive(
                PrimitiveType.Sphere,
                "BushRight",
                bush.transform,
                treeLeafLightMaterial,
                new Vector3(0.2f * scale, 0.16f * scale, -0.06f),
                Quaternion.identity,
                Vector3.one * 0.5f * scale);
        }

        static GameObject CreatePrimitive(
            PrimitiveType type,
            string name,
            Material material,
            Transform parent)
        {
            return GrowPropFactory.SpawnPrimitive(
                type,
                name,
                parent,
                material,
                Vector3.zero,
                Quaternion.identity,
                Vector3.one);
        }

        static Material CreateStylizedLit(
            string name,
            Color baseColor,
            Color rimColor,
            float smoothness,
            Texture2D albedo = null,
            Vector2? tiling = null,
            float emissionStrength = 0.16f)
        {
            Material material = GrowShaderLibrary.CreateLitMaterial(name);
            if (material == null)
            {
                return null;
            }

            material.SetColor("_BaseColor", baseColor);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", rimColor * emissionStrength);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

            if (albedo != null)
            {
                material.SetTexture("_BaseMap", albedo);
                Vector2 tile = tiling ?? Vector2.one;
                material.SetTextureScale("_BaseMap", tile);
                material.SetTextureOffset("_BaseMap", Vector2.zero);
            }

            return material;
        }
    }
}