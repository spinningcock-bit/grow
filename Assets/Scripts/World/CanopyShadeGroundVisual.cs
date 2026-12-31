using Grow.CameraSystem;
using Grow.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.World
{
    /// <summary>
    /// Ground shadow disc that follows sun direction under a canopy caster.
    /// </summary>
    public class CanopyShadeGroundVisual : MonoBehaviour
    {
        const float PlaneWorldSize = 10f;

        [SerializeField] float radiusPerHeight = 0.44f;
        [SerializeField] float baseRadius = 0.38f;
        [SerializeField] float shadowOffsetScale = 0.38f;
        [SerializeField] float maxAlpha = 0.28f;
        [SerializeField] float groundLift = 0.025f;

        Transform shadeDisc;
        Material shadeMaterial;
        DayNightCycle dayNight;
        CameraModeController cameraMode;
        float canopyHeight = 1f;

        public void Initialize(float startingHeight)
        {
            canopyHeight = Mathf.Max(0.2f, startingHeight);
            dayNight = FindFirstObjectByType<DayNightCycle>();
            BuildDisc();
            RefreshVisual();
        }

        public void SetCanopyHeight(float height)
        {
            canopyHeight = Mathf.Max(0.2f, height);
        }

        void LateUpdate()
        {
            RefreshVisual();
        }

        void BuildDisc()
        {
            if (shadeDisc != null)
            {
                return;
            }

            GameObject discObject = GameObject.CreatePrimitive(PrimitiveType.Plane);
            discObject.name = "CanopyGroundShade";
            discObject.transform.SetParent(transform, false);
            Object.Destroy(discObject.GetComponent<Collider>());
            shadeDisc = discObject.transform;

            shadeMaterial = GrowShaderLibrary.CreateUnlitMaterial("CanopyGroundShade");
            if (shadeMaterial != null)
            {
                ConfigureTransparent(shadeMaterial);
            }

            Renderer renderer = discObject.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = shadeMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        static void ConfigureTransparent(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = (int)RenderQueue.Transparent + 1;
        }

        void RefreshVisual()
        {
            if (shadeDisc == null)
            {
                return;
            }

            if (dayNight == null)
            {
                dayNight = FindFirstObjectByType<DayNightCycle>();
            }

            if (cameraMode == null)
            {
                cameraMode = FindFirstObjectByType<CameraModeController>();
            }

            float sunElevation = dayNight != null ? dayNight.SunElevation01 : 1f;
            bool surfaceView = cameraMode == null || cameraMode.ViewMode == CameraViewMode.Surface;
            bool visible = surfaceView && canopyHeight > 0.4f && sunElevation > 0.05f;
            shadeDisc.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            float radius = baseRadius + canopyHeight * radiusPerHeight;
            Vector3 shadowDir = dayNight != null
                ? dayNight.GetGroundShadowDirection(transform.position)
                : Vector3.forward;
            Vector3 offset = shadowDir * radius * shadowOffsetScale;
            shadeDisc.position = transform.position + offset + Vector3.up * groundLift;
            shadeDisc.localScale = new Vector3(
                radius * 2.1f / PlaneWorldSize,
                1f,
                radius * 1.85f / PlaneWorldSize);

            if (shadeMaterial != null)
            {
                float alpha = maxAlpha * sunElevation * Mathf.Clamp01(canopyHeight / 2.8f);
                Color color = new Color(0.12f, 0.14f, 0.18f, alpha);
                shadeMaterial.SetColor("_BaseColor", color);
            }
        }
    }
}