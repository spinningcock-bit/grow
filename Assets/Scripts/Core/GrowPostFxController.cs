using Grow.CameraSystem;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Grow.Core
{
    /// <summary>
    /// Runtime URP post stack matching the Grow concept art mood:
    /// warm golden surface bloom vs soft underground glow bloom.
    /// </summary>
    [DefaultExecutionOrder(-110)]
    public class GrowPostFxController : MonoBehaviour
    {
        [SerializeField] bool enablePostFx = true;

        Volume volume;
        VolumeProfile profile;
        Bloom bloom;
        ColorAdjustments colorAdjustments;
        Vignette vignette;
        Tonemapping tonemapping;
        WhiteBalance whiteBalance;
        CameraModeController cameraMode;
        bool lastUnderground;
        bool moodInitialized;

        public static GrowPostFxController Instance { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            EnsureVolume();
            EnablePostProcessingOnCameras();
            ApplySurfaceMood();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (profile != null)
            {
                Destroy(profile);
                profile = null;
            }
        }

        void LateUpdate()
        {
            if (!enablePostFx || volume == null)
            {
                return;
            }

            if (cameraMode == null)
            {
                cameraMode = FindFirstObjectByType<CameraModeController>();
            }

            bool underground = cameraMode != null
                && !cameraMode.IsPlacementMode
                && cameraMode.ViewMode == CameraViewMode.Underground;

            if (!moodInitialized || underground != lastUnderground)
            {
                if (underground)
                {
                    ApplyUndergroundMood();
                }
                else
                {
                    ApplySurfaceMood();
                }

                lastUnderground = underground;
                moodInitialized = true;
            }

            EnablePostProcessingOnCameras();
        }

        void EnsureVolume()
        {
            if (volume != null)
            {
                return;
            }

            Transform existing = transform.Find("GrowPostFxVolume");
            GameObject volumeObject = existing != null
                ? existing.gameObject
                : new GameObject("GrowPostFxVolume");
            volumeObject.transform.SetParent(transform, false);

            volume = volumeObject.GetComponent<Volume>();
            if (volume == null)
            {
                volume = volumeObject.AddComponent<Volume>();
            }

            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = enablePostFx ? 1f : 0f;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "GrowRuntimePostFx";
            volume.profile = profile;

            bloom = profile.Add<Bloom>(true);
            colorAdjustments = profile.Add<ColorAdjustments>(true);
            vignette = profile.Add<Vignette>(true);
            tonemapping = profile.Add<Tonemapping>(true);
            whiteBalance = profile.Add<WhiteBalance>(true);

            tonemapping.mode.Override(TonemappingMode.ACES);
        }

        void ApplySurfaceMood()
        {
            if (bloom == null)
            {
                return;
            }

            // Soft golden glow on flowers, leaves, sky highlights.
            bloom.threshold.Override(0.78f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.96f, 0.88f));
            bloom.highQualityFiltering.Override(true);

            colorAdjustments.postExposure.Override(0.12f);
            colorAdjustments.contrast.Override(12f);
            colorAdjustments.saturation.Override(18f);
            colorAdjustments.colorFilter.Override(new Color(1f, 0.97f, 0.92f));
            colorAdjustments.hueShift.Override(0f);

            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.22f, 0.16f, 0.12f));
            vignette.rounded.Override(true);

            whiteBalance.temperature.Override(12f);
            whiteBalance.tint.Override(4f);
        }

        void ApplyUndergroundMood()
        {
            if (bloom == null)
            {
                return;
            }

            // Dark brown mood; dig dust is self-lit so it still pops.
            bloom.threshold.Override(0.6f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.85f));
            bloom.highQualityFiltering.Override(true);

            colorAdjustments.postExposure.Override(0.02f);
            colorAdjustments.contrast.Override(8f);
            colorAdjustments.saturation.Override(6f);
            colorAdjustments.colorFilter.Override(new Color(1f, 0.92f, 0.82f));
            colorAdjustments.hueShift.Override(0f);

            vignette.intensity.Override(0.2f);
            vignette.smoothness.Override(0.42f);
            vignette.color.Override(new Color(0.1f, 0.05f, 0.02f));
            vignette.rounded.Override(true);

            whiteBalance.temperature.Override(8f);
            whiteBalance.tint.Override(0f);
        }

        static void EnablePostProcessingOnCameras()
        {
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera camera = cameras[i];
                if (camera == null)
                {
                    continue;
                }

                camera.allowHDR = true;
                UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
                if (data != null)
                {
                    data.renderPostProcessing = true;
                }
            }
        }
    }
}
