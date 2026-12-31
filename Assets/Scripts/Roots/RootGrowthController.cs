using System.Collections.Generic;
using Grow.Audio;
using Grow.CameraSystem;
using Grow.Core;
using Grow.Input;
using Grow.Plant;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Grow.Roots
{
    public class RootGrowthController : MonoBehaviour
    {
        [SerializeField] Camera inputCamera;
        [SerializeField] LayerMask rootTipMask = ~0;
        [SerializeField] float aimSphereRadius = 1.4f;
        [SerializeField] float arrowLength = 1.6f;
        [SerializeField] float splitOrbScale = 0.34f;
        [SerializeField] float splitOrbOffset = 0.55f;

        RootNetwork network;
        CameraModeController cameraMode;
        RootPathFollower selectedTip;
        RootPathFollower hoveredSplitTip;
        LineRenderer aimLine;
        Transform aimBall;
        Transform splitOrb;
        Material splitOrbMaterial;
        Vector3 aimDirection = Vector3.down;
        bool isAiming;

        public void Initialize(RootNetwork rootNetwork)
        {
            network = rootNetwork;
            if (inputCamera == null)
            {
                inputCamera = Camera.main;
            }

            cameraMode = FindFirstObjectByType<CameraModeController>();
            if (cameraMode != null && cameraMode.ActiveCamera != null)
            {
                inputCamera = cameraMode.ActiveCamera;
            }

            DestroyExistingAimGizmo();
            CreateAimGizmo();
        }

        void DestroyExistingAimGizmo()
        {
            Transform existing = transform.Find("RootAimGizmo");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            aimLine = null;
            aimBall = null;
            splitOrb = null;
            splitOrbMaterial = null;
        }

        void CreateAimGizmo()
        {
            GameObject gizmoRoot = new("RootAimGizmo");
            gizmoRoot.transform.SetParent(transform, false);

            GameObject lineObject = new("AimLine");
            lineObject.transform.SetParent(gizmoRoot.transform, false);
            aimLine = lineObject.AddComponent<LineRenderer>();
            aimLine.positionCount = 2;
            aimLine.startWidth = 0.05f;
            aimLine.endWidth = 0.1f;
            Material aimMaterial = GrowShaderLibrary.CreateUnlitMaterial("GrowRootAim");
            if (aimMaterial != null)
            {
                aimLine.material = aimMaterial;
            }
            aimLine.startColor = new Color(0.4f, 1f, 0.45f, 0.95f);
            aimLine.endColor = new Color(0.9f, 1f, 0.5f, 1f);
            aimLine.enabled = false;

            GameObject ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballObject.name = "AimBall";
            ballObject.transform.SetParent(gizmoRoot.transform, false);
            ballObject.transform.localScale = Vector3.one * 0.13f;
            Object.Destroy(ballObject.GetComponent<Collider>());
            Renderer renderer = ballObject.GetComponent<Renderer>();
            Material aimBallMaterial = GrowShaderLibrary.CreateLitMaterial("GrowAimBall");
            if (aimBallMaterial != null)
            {
                aimBallMaterial.SetColor("_BaseColor", new Color(0.36f, 0.78f, 0.34f, 0.92f));
                aimBallMaterial.SetColor("_EmissionColor", new Color(0.28f, 0.62f, 0.24f) * 0.4f);
                aimBallMaterial.EnableKeyword("_EMISSION");
                renderer.material = aimBallMaterial;
            }
            aimBall = ballObject.transform;
            aimBall.gameObject.SetActive(false);

            GameObject splitObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            splitObject.name = "SplitOrb";
            splitObject.transform.SetParent(gizmoRoot.transform, false);
            splitObject.transform.localScale = Vector3.one * splitOrbScale;
            Object.Destroy(splitObject.GetComponent<Collider>());

            Renderer splitRenderer = splitObject.GetComponent<Renderer>();
            splitOrbMaterial = GrowShaderLibrary.CreateLitMaterial("GrowRootSplitOrb");
            if (splitOrbMaterial != null)
            {
                splitOrbMaterial.SetColor("_BaseColor", new Color(0.45f, 0.72f, 1f, 0.95f));
                splitOrbMaterial.EnableKeyword("_EMISSION");
                splitOrbMaterial.SetColor("_EmissionColor", new Color(0.55f, 0.78f, 1f) + new Color(1f, 0.82f, 0.25f) * 0.55f);
                splitRenderer.sharedMaterial = splitOrbMaterial;
            }
            splitOrb = splitObject.transform;
            splitOrb.gameObject.SetActive(false);
        }

        void Update()
        {
            GrowRunController run = GrowRunController.Instance;
            if (run != null && !run.AllowsGrowth)
            {
                return;
            }

            if (cameraMode == null)
            {
                cameraMode = FindFirstObjectByType<CameraModeController>();
            }

            if (cameraMode != null && cameraMode.ActiveCamera != null)
            {
                inputCamera = cameraMode.ActiveCamera;
            }

            if (network == null || inputCamera == null || GrowInputReader.Instance == null)
            {
                return;
            }

            GrowInputReader input = GrowInputReader.Instance;
            bool shiftHeld = input.ShiftHeld;
            bool underground = cameraMode == null || cameraMode.ViewMode == CameraViewMode.Underground;

            if (shiftHeld && underground && !isAiming)
            {
                UpdateSplitHover(input.PointerPosition);

                if (input.ClickPressedThisFrame && !IsPointerOverUI())
                {
                    TryHorizontalSplit();
                }
            }
            else
            {
                HideSplitOrb();
            }

            if (!shiftHeld && input.ClickPressedThisFrame && !IsPointerOverUI())
            {
                TryBeginAim(input.PointerPosition);
            }

            if (isAiming)
            {
                if (input.ClickHeld)
                {
                    UpdateAim(input.PointerPosition);
                }

                if (input.ClickReleasedThisFrame)
                {
                    ConfirmAim();
                }

                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    CancelAim();
                }
            }
        }

        void UpdateSplitHover(Vector2 screenPosition)
        {
            hoveredSplitTip = RaycastRootTip(screenPosition);
            if (hoveredSplitTip == null || !OwnsFollower(hoveredSplitTip) || !network.CanBranch(hoveredSplitTip))
            {
                HideSplitOrb();
                return;
            }

            GrowthPoints gp = GrowthPoints.Instance;
            if (gp != null && !gp.CanAfford(gp.CostRootSplit))
            {
                HideSplitOrb();
                return;
            }

            Vector3 tip = hoveredSplitTip.TipSegment.TipWorldPosition;
            Vector3 branchDirection = network.GetHorizontalBranchDirection(hoveredSplitTip);
            splitOrb.position = tip + branchDirection * splitOrbOffset;
            splitOrb.gameObject.SetActive(true);

            float pulse = 0.8f + Mathf.Sin(Time.time * 4f) * 0.2f;
            splitOrb.localScale = Vector3.one * splitOrbScale * pulse;
            if (splitOrbMaterial != null)
            {
                splitOrbMaterial.SetColor("_EmissionColor", (new Color(0.5f, 0.75f, 1f) + new Color(1f, 0.85f, 0.2f) * 0.6f) * pulse * 1.4f);
            }
        }

        void TryHorizontalSplit()
        {
            if (hoveredSplitTip == null || !network.CanBranch(hoveredSplitTip))
            {
                return;
            }

            GrowthPoints gp = GrowthPoints.Instance;
            if (gp == null || !gp.TrySpend(gp.CostRootSplit))
            {
                return;
            }

            RootPathFollower split = network.TryHorizontalBranch(hoveredSplitTip);
            if (split == null)
            {
                gp.Refund(gp.CostRootSplit);
            }
            else
            {
                HideSplitOrb();
            }
        }

        void HideSplitOrb()
        {
            hoveredSplitTip = null;
            if (splitOrb != null)
            {
                splitOrb.gameObject.SetActive(false);
            }
        }

        static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        void TryBeginAim(Vector2 screenPosition)
        {
            RootPathFollower follower = RaycastRootTip(screenPosition);
            if (follower == null || !TryFocusPlayerFollower(follower))
            {
                return;
            }

            network.SetGrowingFollower(follower);
            selectedTip = follower;
            selectedTip.SetGrowthPaused(true);
            aimDirection = selectedTip.GrowDirection;
            isAiming = true;
            HideSplitOrb();
            ShowAimGizmo(true);
            UpdateAimVisuals();
        }

        /// <summary>
        /// Accept any player plant tip, switch network, and focus that plant for the HUD.
        /// </summary>
        bool TryFocusPlayerFollower(RootPathFollower follower)
        {
            if (follower == null)
            {
                return false;
            }

            PlantCore plant = follower.GetComponentInParent<PlantCore>();
            if (plant == null || !plant.IsPlayer || plant.IsDead)
            {
                return false;
            }

            RootNetwork plantNetwork = plant.RootNetwork;
            if (plantNetwork == null)
            {
                return false;
            }

            IReadOnlyList<RootPathFollower> tips = plantNetwork.ActiveTips;
            bool found = false;
            for (int i = 0; i < tips.Count; i++)
            {
                if (tips[i] == follower)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                return false;
            }

            network = plantNetwork;
            PlayerPlantRegistry.Instance?.SetActivePlant(plant);
            return true;
        }

        bool OwnsFollower(RootPathFollower follower) => TryFocusPlayerFollower(follower);

        RootPathFollower RaycastRootTip(Vector2 screenPosition)
        {
            if (inputCamera == null)
            {
                return null;
            }

            Ray ray = inputCamera.ScreenPointToRay(screenPosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 200f, rootTipMask);
            float closestDistance = float.MaxValue;
            RootPathFollower closestFollower = null;

            foreach (RaycastHit hit in hits)
            {
                RootTipHandle handle = hit.collider.GetComponent<RootTipHandle>();
                if (handle == null)
                {
                    continue;
                }

                RootPathFollower follower = handle.GetFollower();
                if (follower == null || hit.distance >= closestDistance)
                {
                    continue;
                }

                closestDistance = hit.distance;
                closestFollower = follower;
            }

            return closestFollower;
        }

        void UpdateAim(Vector2 screenPosition)
        {
            if (selectedTip == null)
            {
                return;
            }

            Vector3 tip = selectedTip.TipSegment.TipWorldPosition;
            aimDirection = GetDirectionFromScreen(tip, screenPosition);
            UpdateAimVisuals();
        }

        Vector3 GetDirectionFromScreen(Vector3 tipPosition, Vector2 screenPosition)
        {
            Ray ray = inputCamera.ScreenPointToRay(screenPosition);
            Vector3 originToRay = ray.origin - tipPosition;

            float a = Vector3.Dot(ray.direction, ray.direction);
            float b = 2f * Vector3.Dot(ray.direction, originToRay);
            float c = Vector3.Dot(originToRay, originToRay) - aimSphereRadius * aimSphereRadius;
            float discriminant = b * b - 4f * a * c;

            if (discriminant >= 0f)
            {
                float sqrt = Mathf.Sqrt(discriminant);
                float t1 = (-b - sqrt) / (2f * a);
                float t2 = (-b + sqrt) / (2f * a);
                float t = t1 > 0.05f ? t1 : t2;
                if (t > 0.05f)
                {
                    Vector3 pointOnSphere = ray.GetPoint(t);
                    Vector3 direction = pointOnSphere - tipPosition;
                    if (direction.sqrMagnitude > 0.0001f)
                    {
                        // Free aim: any direction (down, sideways, or up toward surface).
                        return direction.normalized;
                    }
                }
            }

            Plane cameraPlane = new Plane(inputCamera.transform.forward, tipPosition);
            if (cameraPlane.Raycast(ray, out float planeDistance))
            {
                Vector3 direction = ray.GetPoint(planeDistance) - tipPosition;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    return direction.normalized;
                }
            }

            return selectedTip != null ? selectedTip.GrowDirection.normalized : Vector3.down;
        }

        void UpdateAimVisuals()
        {
            if (selectedTip == null)
            {
                return;
            }

            Vector3 tip = selectedTip.TipSegment.TipWorldPosition;
            Vector3 end = tip + aimDirection * arrowLength;

            if (aimLine != null)
            {
                aimLine.SetPosition(0, tip);
                aimLine.SetPosition(1, end);
            }

            if (aimBall != null)
            {
                aimBall.position = end;
            }
        }

        void ConfirmAim()
        {
            if (selectedTip != null)
            {
                network.SetGrowingFollower(selectedTip);
                selectedTip.CommitDirectionChange(aimDirection);
                selectedTip.SetGrowthPaused(false);
                GrowAudioDirector.Instance?.PlayDig();
            }

            EndAim();
        }

        void CancelAim()
        {
            EndAim();
        }

        void EndAim()
        {
            if (selectedTip != null)
            {
                selectedTip.SetGrowthPaused(false);
            }

            selectedTip = null;
            isAiming = false;
            ShowAimGizmo(false);
        }

        void ShowAimGizmo(bool show)
        {
            if (aimLine != null)
            {
                aimLine.enabled = show;
            }

            if (aimBall != null)
            {
                aimBall.gameObject.SetActive(show);
            }
        }
    }
}