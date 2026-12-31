using Grow.Audio;
using Grow.CameraSystem;
using Grow.Core;
using Grow.Plant;
using Grow.Roots;
using Grow.UI;
using Grow.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Grow.Editor
{
    public static class GrowSceneSetup
    {
        [MenuItem("Grow/Wire Scene References (Safe)")]
        public static void WireSceneReferencesSafe()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Grow: Stop Play mode before wiring the scene.");
                return;
            }

            if (EditorApplication.isCompiling)
            {
                Debug.LogWarning("Grow: Wait for scripts to finish compiling, then try again.");
                return;
            }

            GameObject systemsObject = GameObject.Find("GameSystems");
            if (systemsObject == null)
            {
                Debug.LogError("Grow: GameSystems object not found in scene.");
                return;
            }

            ShootGrowthController shootController = systemsObject.GetComponent<ShootGrowthController>();
            if (shootController == null)
            {
                shootController = Undo.AddComponent<ShootGrowthController>(systemsObject);
            }

            GrowAudioDirector audioDirector = systemsObject.GetComponent<GrowAudioDirector>();
            if (audioDirector == null)
            {
                audioDirector = Undo.AddComponent<GrowAudioDirector>(systemsObject);
            }

            WireBootstrap(systemsObject, shootController);
            WireCamera();
            WireShootController(shootController);

            if (audioDirector != null)
            {
                GrowAudioSetup.WireAudioClips();
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Grow] Safe scene wiring complete. Save the scene (Ctrl+S).");
            Debug.Log("[Grow] Note: Environment, sky, audio runtime, and seed placement still auto-start on Play via GameBootstrap.");
        }

        [MenuItem("Grow/Validate Scene Wiring")]
        public static void ValidateSceneWiring()
        {
            LogReference("GameSystems", GameObject.Find("GameSystems"));
            LogReference("Plant", Object.FindFirstObjectByType<PlantCore>());
            LogReference("Main Camera", Object.FindFirstObjectByType<CameraModeController>());
            LogReference("ResourceBarUI", Object.FindFirstObjectByType<ResourceBarUI>());

            GameBootstrap bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            if (bootstrap == null)
            {
                Debug.LogWarning("Grow: GameBootstrap missing.");
                return;
            }

            SerializedObject so = new SerializedObject(bootstrap);
            LogSlot(so, "plant");
            LogSlot(so, "fogOfWar");
            LogSlot(so, "cameraController");
            LogSlot(so, "resourceBar");
            LogSlot(so, "rootGrowthController");
            LogSlot(so, "shootGrowthController");
        }

        static void WireBootstrap(GameObject systemsObject, ShootGrowthController shootController)
        {
            GameBootstrap bootstrap = systemsObject.GetComponent<GameBootstrap>();
            if (bootstrap == null)
            {
                Debug.LogWarning("Grow: GameBootstrap missing on GameSystems.");
                return;
            }

            SerializedObject bootstrapSO = new SerializedObject(bootstrap);
            AssignIfEmpty(bootstrapSO, "plant", Object.FindFirstObjectByType<PlantCore>());
            AssignIfEmpty(bootstrapSO, "fogOfWar", systemsObject.GetComponent<FogOfWarReveal>());
            AssignIfEmpty(bootstrapSO, "cameraController", Object.FindFirstObjectByType<CameraModeController>());
            AssignIfEmpty(bootstrapSO, "resourceBar", Object.FindFirstObjectByType<ResourceBarUI>());
            AssignIfEmpty(bootstrapSO, "rootGrowthController", systemsObject.GetComponent<RootGrowthController>());

            SerializedProperty shootProperty = bootstrapSO.FindProperty("shootGrowthController");
            if (shootProperty != null)
            {
                shootProperty.objectReferenceValue = shootController;
            }

            bootstrapSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bootstrap);
        }

        static void WireCamera()
        {
            CameraModeController cameraMode = Object.FindFirstObjectByType<CameraModeController>();
            if (cameraMode == null)
            {
                return;
            }

            SerializedObject cameraSO = new SerializedObject(cameraMode);
            GameObject ground = GameObject.Find("Ground");
            SerializedProperty groundProperty = cameraSO.FindProperty("groundSurface");
            if (ground != null && groundProperty != null && groundProperty.objectReferenceValue == null)
            {
                groundProperty.objectReferenceValue = ground;
            }

            SerializedProperty targetCameraProperty = cameraSO.FindProperty("targetCamera");
            Camera camera = cameraMode.GetComponent<Camera>();
            if (camera != null && targetCameraProperty != null && targetCameraProperty.objectReferenceValue == null)
            {
                targetCameraProperty.objectReferenceValue = camera;
            }

            cameraSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(cameraMode);
        }

        static void WireShootController(ShootGrowthController shootController)
        {
            if (shootController == null)
            {
                return;
            }

            SerializedObject shootSO = new SerializedObject(shootController);
            SerializedProperty cameraProperty = shootSO.FindProperty("inputCamera");
            Camera mainCamera = Camera.main;
            if (mainCamera != null && cameraProperty != null && cameraProperty.objectReferenceValue == null)
            {
                cameraProperty.objectReferenceValue = mainCamera;
            }

            shootSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(shootController);
        }

        static void AssignIfEmpty(SerializedObject so, string propertyName, Object value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property != null && property.objectReferenceValue == null)
            {
                property.objectReferenceValue = value;
            }
        }

        static void LogReference(string label, Object obj)
        {
            Debug.Log(obj != null ? $"[Grow] OK: {label}" : $"[Grow] MISSING: {label}");
        }

        static void LogSlot(SerializedObject so, string propertyName)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning($"[Grow] MISSING field: {propertyName}");
                return;
            }

            Object value = property.objectReferenceValue;
            Debug.Log(value != null
                ? $"[Grow] OK: GameBootstrap.{propertyName} -> {value.name}"
                : $"[Grow] EMPTY: GameBootstrap.{propertyName}");
        }
    }
}