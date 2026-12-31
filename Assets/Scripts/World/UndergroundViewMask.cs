using Grow.CameraSystem;
using Grow.Plant;
using Grow.Roots;
using UnityEngine;

namespace Grow.World
{
    /// <summary>
    /// Surface mode: hide root segments + nutrients only (never above-ground stem/leaves/flowers),
    /// and fill under the soil with solid black.
    /// Underground mode: show roots/nutrients and hide the black underfill.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class UndergroundViewMask : MonoBehaviour
    {
        [SerializeField] string undergroundSoilObjectName = "UndergroundSoil";
        [SerializeField] string groundObjectName = "Ground";
        [SerializeField] float blackUnderfillSize = 400f;
        [SerializeField] float blackUnderfillDepth = 0.08f;
        [SerializeField] Color underfillBlack = new(0.01f, 0.01f, 0.012f, 1f);

        CameraModeController cameraMode;
        GameObject undergroundSoil;
        GameObject blackUnderfill;
        bool lastSurfaceMode = true;
        bool appliedOnce;

        void Awake()
        {
            cameraMode = GetComponent<CameraModeController>();
            if (cameraMode == null)
            {
                cameraMode = FindFirstObjectByType<CameraModeController>();
            }

            undergroundSoil = GameObject.Find(undergroundSoilObjectName);
            EnsureBlackUnderfill();
        }

        void LateUpdate()
        {
            if (cameraMode == null)
            {
                cameraMode = FindFirstObjectByType<CameraModeController>();
            }

            if (cameraMode == null)
            {
                return;
            }

            bool placement = cameraMode.IsPlacementMode;
            bool surfaceMode = placement || cameraMode.ViewMode == CameraViewMode.Surface;

            if (!appliedOnce || surfaceMode != lastSurfaceMode)
            {
                ApplyMode(surfaceMode);
                lastSurfaceMode = surfaceMode;
                appliedOnce = true;
            }
            else
            {
                // New root segments / nutrients can spawn mid-mode — keep visibility correct.
                SetUndergroundGameplayVisible(!surfaceMode);
            }
        }

        void ApplyMode(bool surfaceMode)
        {
            // Transparent soil volume: surface cue only; hide in true underground.
            SetUndergroundSoilVisible(surfaceMode);

            SetUndergroundGameplayVisible(!surfaceMode);

            EnsureBlackUnderfill();
            if (blackUnderfill != null)
            {
                blackUnderfill.SetActive(surfaceMode);
                AlignBlackUnderfill();
            }
        }

        void SetUndergroundSoilVisible(bool visible)
        {
            if (undergroundSoil == null)
            {
                undergroundSoil = GameObject.Find(undergroundSoilObjectName);
            }

            if (undergroundSoil != null && undergroundSoil.activeSelf != visible)
            {
                undergroundSoil.SetActive(visible);
            }
        }

        void SetUndergroundGameplayVisible(bool visible)
        {
            // Only toggle root segments + tip handles — never the whole plant
            // (RootNetwork often lives on the same object as above-ground stem/leaves).
            RootSegment[] segments = FindObjectsByType<RootSegment>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < segments.Length; i++)
            {
                RootSegment segment = segments[i];
                if (segment == null)
                {
                    continue;
                }

                SetHierarchyRenderersAndLights(segment.transform, visible);
            }

            // Orphan tip handles if any sit outside a segment (safety).
            RootTipHandle[] tips = FindObjectsByType<RootTipHandle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < tips.Length; i++)
            {
                RootTipHandle tip = tips[i];
                if (tip == null)
                {
                    continue;
                }

                SetHierarchyRenderersAndLights(tip.transform, visible);
            }

            NutrientNode[] nutrients = FindObjectsByType<NutrientNode>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < nutrients.Length; i++)
            {
                NutrientNode node = nutrients[i];
                if (node == null)
                {
                    continue;
                }

                bool showNode = visible
                    && (node.State == NutrientNode.VisibilityState.Hint
                        || node.State == NutrientNode.VisibilityState.Revealed);
                SetHierarchyRenderersAndLights(node.transform, showNode);
            }
        }

        static void SetHierarchyRenderersAndLights(Transform root, bool visible)
        {
            if (root == null)
            {
                return;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].enabled = visible;
                }
            }

            LineRenderer[] lines = root.GetComponentsInChildren<LineRenderer>(true);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] != null)
                {
                    lines[i].enabled = visible;
                }
            }

            Light[] lights = root.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null)
                {
                    lights[i].enabled = visible;
                }
            }
        }

        void EnsureBlackUnderfill()
        {
            if (blackUnderfill != null)
            {
                return;
            }

            Transform existing = transform.Find("SurfaceBlackUnderfill");
            if (existing != null)
            {
                blackUnderfill = existing.gameObject;
                return;
            }

            GameObject found = GameObject.Find("SurfaceBlackUnderfill");
            if (found != null)
            {
                blackUnderfill = found;
                return;
            }

            blackUnderfill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blackUnderfill.name = "SurfaceBlackUnderfill";
            blackUnderfill.transform.SetParent(null, true);

            Collider col = blackUnderfill.GetComponent<Collider>();
            if (col != null)
            {
                Object.Destroy(col);
            }

            Renderer renderer = blackUnderfill.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material mat = Grow.Core.GrowShaderLibrary.CreateUnlitMaterial("GrowSurfaceUnderfillBlack");
                if (mat != null)
                {
                    mat.SetColor("_BaseColor", underfillBlack);
                    mat.SetColor("_Color", underfillBlack);
                    renderer.sharedMaterial = mat;
                }
                else
                {
                    renderer.material.color = underfillBlack;
                }

                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            AlignBlackUnderfill();
            blackUnderfill.SetActive(false);
        }

        void AlignBlackUnderfill()
        {
            if (blackUnderfill == null)
            {
                return;
            }

            GameObject ground = GameObject.Find(groundObjectName);
            Vector3 center = ground != null ? ground.transform.position : Vector3.zero;
            float groundY = center.y;

            // Sit just under the soil line — must not cover surface plant growth.
            blackUnderfill.transform.position = new Vector3(center.x, groundY - blackUnderfillDepth * 0.5f - 0.05f, center.z);
            blackUnderfill.transform.rotation = Quaternion.identity;
            blackUnderfill.transform.localScale = new Vector3(blackUnderfillSize, blackUnderfillDepth, blackUnderfillSize);
        }
    }
}
