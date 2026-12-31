using Grow.Audio;
using Grow.CameraSystem;
using Grow.Core;
using Grow.Input;
using Grow.Plant;
using Grow.Roots;
using Grow.UI;
using Grow.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Grow.Editor
{
    [InitializeOnLoad]
    public static class GrowPrototypeSetup
    {
        const string ScenePath = "Assets/Scenes/Subsoil.unity";
        const string InputActionsPath = "Assets/Input/GrowInputActions.inputactions";

        static GrowPrototypeSetup()
        {
            EditorApplication.delayCall += TryAutoSetup;
        }

        static void TryAutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                EditorApplication.delayCall += TryAutoSetup;
                return;
            }

            if (System.IO.File.Exists(ScenePath))
            {
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath) == null)
            {
                EditorApplication.delayCall += TryAutoSetup;
                return;
            }

            SetupSubsoilScene();
        }

        [MenuItem("Grow/Setup Subsoil Scene")]
        public static void SetupSubsoilScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material groundMaterial = CreateColorMaterial("GroundSoil", new Color(0.46f, 0.3f, 0.14f));
            Material undergroundMaterial = CreateTransparentMaterial("UndergroundSoil", new Color(0.34f, 0.2f, 0.1f, 0.42f));
            Material soilMaterial = undergroundMaterial;
            Material rootMaterial = CreateColorMaterial("Root", new Color(0.78f, 0.55f, 0.2f));
            Material stemMaterial = CreateColorMaterial("Stem", new Color(0.2f, 0.55f, 0.18f));
            Material nutrientMaterial = CreateColorMaterial("Nutrient", new Color(0.95f, 0.75f, 0.2f));
            rootMaterial.EnableKeyword("_EMISSION");
            nutrientMaterial.EnableKeyword("_EMISSION");

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;

            GameObject soilVolume = GameObject.CreatePrimitive(PrimitiveType.Cube);
            soilVolume.name = "UndergroundSoil";
            soilVolume.transform.position = new Vector3(0f, -3f, 0f);
            soilVolume.transform.localScale = new Vector3(40f, 6f, 40f);
            Object.DestroyImmediate(soilVolume.GetComponent<Collider>());
            soilVolume.GetComponent<Renderer>().sharedMaterial = soilMaterial;

            GameObject systems = new("GameSystems");
            systems.AddComponent<GrowthResourceManager>();
            systems.AddComponent<EnvironmentController>();
            systems.AddComponent<PlantGrowthSystems>();
            systems.AddComponent<WorldSurfaceVisuals>();
            systems.AddComponent<DayNightCycle>();
            systems.AddComponent<GrowAudioDirector>();
            systems.AddComponent<TitleMenuController>();
            FogOfWarReveal fog = systems.AddComponent<FogOfWarReveal>();
            RootGrowthController growthController = systems.AddComponent<RootGrowthController>();
            ShootGrowthController shootGrowthController = systems.AddComponent<ShootGrowthController>();
            GameBootstrap bootstrap = systems.AddComponent<GameBootstrap>();

            GrowInputReader inputReader = systems.AddComponent<GrowInputReader>();
            InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            SerializedObject inputSO = new SerializedObject(inputReader);
            inputSO.FindProperty("inputActions").objectReferenceValue = inputActions;
            inputSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject plantObject = new("Plant");
            plantObject.transform.localScale = Vector3.one * 2f;
            PlantCore plant = plantObject.AddComponent<PlantCore>();
            RootNetwork rootNetwork = plantObject.AddComponent<RootNetwork>();
            SerializedObject networkSO = new SerializedObject(rootNetwork);
            networkSO.FindProperty("rootMaterial").objectReferenceValue = rootMaterial;
            networkSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject aboveGround = new("AboveGround");
            aboveGround.transform.SetParent(plantObject.transform, false);

            GameObject stemObject = new("Stem");
            stemObject.transform.SetParent(aboveGround.transform, false);
            LineRenderer stemLine = stemObject.AddComponent<LineRenderer>();
            stemLine.material = stemMaterial;
            stemLine.startWidth = 0.08f;
            stemLine.endWidth = 0.05f;
            stemLine.positionCount = 2;
            StemLineVisual.Configure(stemLine, worldSpace: true);
            StemGrowth stemGrowth = stemObject.AddComponent<StemGrowth>();

            AboveGroundToggle aboveToggle = plantObject.AddComponent<AboveGroundToggle>();
            SerializedObject toggleSO = new SerializedObject(aboveToggle);
            toggleSO.FindProperty("aboveGroundObjects").arraySize = 1;
            toggleSO.FindProperty("aboveGroundObjects").GetArrayElementAtIndex(0).objectReferenceValue = aboveGround;
            toggleSO.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject plantSO = new SerializedObject(plant);
            plantSO.FindProperty("rootNetwork").objectReferenceValue = rootNetwork;
            plantSO.FindProperty("stemGrowth").objectReferenceValue = stemGrowth;
            plantSO.FindProperty("aboveGroundRoot").objectReferenceValue = aboveGround.transform;
            plantSO.ApplyModifiedPropertiesWithoutUndo();

            rootNetwork.BuildStartingRoots();

            GameObject nutrientsParent = new("Nutrients");
            nutrientsParent.transform.localScale = Vector3.one * 2f;
            Vector3[] nutrientPositions =
            {
                new(2.5f, -1.2f, 1.8f),
                new(-2.2f, -2f, -1.5f),
                new(0.8f, -2.8f, -2.6f),
                new(-1.4f, -1.5f, 2.4f),
                new(3f, -3f, -0.5f)
            };

            foreach (Vector3 position in nutrientPositions)
            {
                GameObject nutrient = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                nutrient.name = "NutrientNode";
                nutrient.transform.SetParent(nutrientsParent.transform, false);
                nutrient.transform.position = position;
                nutrient.transform.localScale = Vector3.one * 0.55f;
                Object.DestroyImmediate(nutrient.GetComponent<Collider>());
                nutrient.GetComponent<Renderer>().sharedMaterial = nutrientMaterial;

                Light hint = nutrient.AddComponent<Light>();
                hint.type = LightType.Point;
                hint.range = 2f;
                hint.intensity = 0.1f;
                hint.enabled = false;
                hint.color = new Color(1f, 0.8f, 0.2f);

                nutrient.AddComponent<NutrientNode>();
            }

            GameObject cameraObject = new("Main Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.34f, 0.42f, 0.52f);
            cameraObject.AddComponent<AudioListener>();
            CameraModeController cameraController = cameraObject.AddComponent<CameraModeController>();
            SerializedObject cameraSO = new SerializedObject(cameraController);
            cameraSO.FindProperty("groundSurface").objectReferenceValue = ground;
            cameraSO.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject growthSO = new SerializedObject(growthController);
            growthSO.FindProperty("inputCamera").objectReferenceValue = camera;
            growthSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject canvasObject = new("UI");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.localScale = Vector3.one;
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;

            CanvasScaler canvasScaler = canvasObject.AddComponent<CanvasScaler>();
            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasScaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            canvasObject.AddComponent<GrowHudUI>();

            Image sunlightFill = CreateBar(canvasObject.transform, "SunlightBar", new Vector2(20f, -20f), new Color(1f, 0.85f, 0.2f));
            Image waterFill = CreateBar(canvasObject.transform, "WaterBar", new Vector2(20f, -50f), new Color(0.3f, 0.65f, 1f));
            Image nutrientsFill = CreateBar(canvasObject.transform, "NutrientsBar", new Vector2(20f, -80f), new Color(0.95f, 0.55f, 0.15f));

            ResourceBarUI resourceBar = canvasObject.AddComponent<ResourceBarUI>();
            SerializedObject barSO = new SerializedObject(resourceBar);
            barSO.FindProperty("sunlightFill").objectReferenceValue = sunlightFill;
            barSO.FindProperty("waterFill").objectReferenceValue = waterFill;
            barSO.FindProperty("nutrientsFill").objectReferenceValue = nutrientsFill;
            barSO.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject bootstrapSO = new SerializedObject(bootstrap);
            bootstrapSO.FindProperty("plant").objectReferenceValue = plant;
            bootstrapSO.FindProperty("fogOfWar").objectReferenceValue = fog;
            bootstrapSO.FindProperty("cameraController").objectReferenceValue = cameraController;
            bootstrapSO.FindProperty("resourceBar").objectReferenceValue = resourceBar;
            bootstrapSO.FindProperty("rootGrowthController").objectReferenceValue = growthController;
            bootstrapSO.FindProperty("shootGrowthController").objectReferenceValue = shootGrowthController;
            bootstrapSO.ApplyModifiedPropertiesWithoutUndo();

            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1f;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.transform.rotation = Quaternion.Euler(35f, 25f, 0f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.OpenScene(ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            GrowAudioSetup.WireAudioClips();
            Debug.Log("[Grow] Subsoil scene created and opened. Press Play to test. Left drag = root direction, Right drag = orbit, V = underground view, Tab = above-ground toggle.");
        }

        static Material CreateColorMaterial(string name, Color color)
        {
            Material material = new(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name;
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            return material;
        }

        static Material CreateTransparentMaterial(string name, Color color)
        {
            Material material = CreateColorMaterial(name, color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return material;
        }

        static Image CreateBar(Transform parent, string name, Vector2 anchoredPosition, Color color)
        {
            GameObject barBackground = new(name + "_Background");
            barBackground.transform.SetParent(parent, false);
            RectTransform bgRect = barBackground.AddComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 1f);
            bgRect.anchorMax = new Vector2(0f, 1f);
            bgRect.pivot = new Vector2(0f, 1f);
            bgRect.sizeDelta = new Vector2(220f, 18f);
            bgRect.anchoredPosition = anchoredPosition;
            Image bgImage = barBackground.AddComponent<Image>();
            bgImage.color = new Color(0f, 0f, 0f, 0.55f);

            GameObject barFill = new(name + "_Fill");
            barFill.transform.SetParent(barBackground.transform, false);
            RectTransform fillRect = barFill.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            Image fillImage = barFill.AddComponent<Image>();
            fillImage.color = color;
            Texture2D texture = Texture2D.whiteTexture;
            fillImage.sprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0f, 0.5f), 4f);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 0.5f;
            fillImage.raycastTarget = false;
            return fillImage;
        }
    }
}