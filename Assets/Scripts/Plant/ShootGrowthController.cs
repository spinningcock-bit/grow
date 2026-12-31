using Grow.Audio;
using Grow.CameraSystem;
using Grow.Core;
using Grow.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Grow.Plant
{
    public class ShootGrowthController : MonoBehaviour
    {
        [SerializeField] Camera inputCamera;
        [SerializeField] LayerMask shootTipMask = ~0;
        [SerializeField] float splitOrbScale = 0.3f;
        [SerializeField] float splitOrbOffset = 0.45f;
        [SerializeField] float aimSphereRadius = 1.4f;
        [SerializeField] float arrowLength = 1.6f;

        PlantShootGrowth shootGrowth;
        CameraModeController cameraMode;
        ShootBranch hoveredShoot;
        ShootBranch hoveredSplitShoot;
        ShootBranch hoveredRedirectShoot;
        ShootBranch selectedShoot;
        Transform splitOrb;
        Material splitOrbMaterial;
        Transform redirectOrb;
        Material redirectOrbMaterial;
        LineRenderer aimLine;
        Transform aimBall;
        Vector3 aimDirection = Vector3.up;
        bool isAiming;

        public void Initialize(PlantShootGrowth growth)
        {
            shootGrowth = growth;
            if (inputCamera == null)
            {
                inputCamera = Camera.main;
            }

            cameraMode = FindFirstObjectByType<CameraModeController>();
            CreateSplitOrb();
            CreateRedirectOrb();
            CreateAimGizmo();
        }

        void CreateSplitOrb()
        {
            GameObject splitObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            splitObject.name = "ShootSplitOrb";
            splitObject.transform.SetParent(transform, false);
            splitObject.transform.localScale = Vector3.one * splitOrbScale;
            Object.Destroy(splitObject.GetComponent<Collider>());

            Renderer splitRenderer = splitObject.GetComponent<Renderer>();
            splitOrbMaterial = GrowShaderLibrary.CreateLitMaterial("GrowShootSplitOrb");
            if (splitOrbMaterial != null)
            {
                splitOrbMaterial.SetColor("_BaseColor", new Color(0.55f, 0.95f, 0.42f, 0.95f));
                splitOrbMaterial.EnableKeyword("_EMISSION");
                splitOrbMaterial.SetColor("_EmissionColor", new Color(0.45f, 0.9f, 0.3f));
                splitRenderer.sharedMaterial = splitOrbMaterial;
            }
            splitOrb = splitObject.transform;
            splitOrb.gameObject.SetActive(false);
        }

        void CreateRedirectOrb()
        {
            GameObject orbObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orbObject.name = "ShootRedirectOrb";
            orbObject.transform.SetParent(transform, false);
            orbObject.transform.localScale = Vector3.one * (splitOrbScale * 0.92f);
            Object.Destroy(orbObject.GetComponent<Collider>());

            Renderer renderer = orbObject.GetComponent<Renderer>();
            redirectOrbMaterial = GrowShaderLibrary.CreateLitMaterial("GrowShootRedirectOrb");
            if (redirectOrbMaterial != null)
            {
                // Amber — distinct from green split orb.
                redirectOrbMaterial.SetColor("_BaseColor", new Color(1f, 0.78f, 0.28f, 0.95f));
                redirectOrbMaterial.EnableKeyword("_EMISSION");
                redirectOrbMaterial.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.2f) * 1.1f);
                renderer.sharedMaterial = redirectOrbMaterial;
            }

            redirectOrb = orbObject.transform;
            redirectOrb.gameObject.SetActive(false);
        }

        void CreateAimGizmo()
        {
            GameObject lineObject = new("ShootAimLine");
            lineObject.transform.SetParent(transform, false);
            aimLine = lineObject.AddComponent<LineRenderer>();
            aimLine.positionCount = 2;
            aimLine.startWidth = 0.05f;
            aimLine.endWidth = 0.1f;
            Material aimMaterial = GrowShaderLibrary.CreateUnlitMaterial("GrowShootAim");
            if (aimMaterial != null)
            {
                aimLine.material = aimMaterial;
            }
            aimLine.startColor = new Color(0.55f, 1f, 0.42f, 0.95f);
            aimLine.endColor = new Color(0.9f, 1f, 0.55f, 1f);
            aimLine.enabled = false;

            GameObject ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballObject.name = "ShootAimBall";
            ballObject.transform.SetParent(transform, false);
            ballObject.transform.localScale = Vector3.one * 0.22f;
            Object.Destroy(ballObject.GetComponent<Collider>());
            Renderer renderer = ballObject.GetComponent<Renderer>();
            Material aimBallMaterial = GrowShaderLibrary.CreateLitMaterial("GrowShootAimBall");
            if (aimBallMaterial != null)
            {
                aimBallMaterial.SetColor("_BaseColor", new Color(0.55f, 1f, 0.45f, 1f));
                aimBallMaterial.SetColor("_EmissionColor", new Color(0.45f, 0.9f, 0.35f));
                aimBallMaterial.EnableKeyword("_EMISSION");
                renderer.material = aimBallMaterial;
            }
            aimBall = ballObject.transform;
            aimBall.gameObject.SetActive(false);
        }

        void Update()
        {
            GrowRunController run = GrowRunController.Instance;
            if (run != null && !run.AllowsGrowth)
            {
                HideSplitOrb();
                HideRedirectOrb();
                EndAim();
                return;
            }

            if (shootGrowth == null || inputCamera == null || GrowInputReader.Instance == null)
            {
                return;
            }

            GrowInputReader input = GrowInputReader.Instance;
            bool shiftHeld = input.ShiftHeld;
            bool capsHeld = input.CapsHeld;
            bool zHeld = input.RedirectHeld;
            bool surface = cameraMode != null && cameraMode.ViewMode == CameraViewMode.Surface;

            // Caps Lock is reserved for flowering a stem — don't steal those clicks.
            if (capsHeld)
            {
                HideSplitOrb();
                HideRedirectOrb();
                if (isAiming)
                {
                    EndAim();
                }

                return;
            }

            if (surface && !isAiming)
            {
                hoveredShoot = RaycastShootTip(input.PointerPosition);
            }
            else if (!isAiming)
            {
                hoveredShoot = null;
            }

            if (shiftHeld && surface && !isAiming)
            {
                HideRedirectOrb();
                UpdateSplitHover(input.PointerPosition);

                if (input.ClickPressedThisFrame && !IsPointerOverUI())
                {
                    TryShootSplit();
                }
            }
            else
            {
                HideSplitOrb();
            }

            // Hold Z: show redirect option on a lateral tip, click-drag to aim (1 GP).
            // Does not reshape existing stem mesh — only future growth direction via tip rotation.
            if (zHeld && surface && !shiftHeld && !isAiming)
            {
                UpdateRedirectHover(input.PointerPosition);

                if (input.ClickPressedThisFrame && !IsPointerOverUI())
                {
                    TryBeginAim(input.PointerPosition);
                }
            }
            else if (!isAiming)
            {
                HideRedirectOrb();
            }

            if (isAiming)
            {
                if (!zHeld)
                {
                    CancelAim();
                }
                else if (input.ClickHeld)
                {
                    UpdateAim(input.PointerPosition);
                }
                else if (input.ClickReleasedThisFrame)
                {
                    ConfirmAim();
                }

                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    CancelAim();
                }
            }

            if (surface && !isAiming && !shiftHeld && !zHeld
                && Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame
                && hoveredShoot != null && CanControlShoot(hoveredShoot))
            {
                TryToggleGrowth(hoveredShoot);
            }
        }

        void UpdateSplitHover(Vector2 screenPosition)
        {
            hoveredSplitShoot = RaycastShootTip(screenPosition);
            if (hoveredSplitShoot == null || !shootGrowth.CanBranch(hoveredSplitShoot))
            {
                HideSplitOrb();
                return;
            }

            int branchDepth = shootGrowth.GetBranchDepth(hoveredSplitShoot);
            GrowthPoints gp = GrowthPoints.Instance;
            int gpCost = gp != null ? gp.GetShootSplitCost(branchDepth) : 0;
            if (gp != null && !gp.CanAfford(gpCost))
            {
                HideSplitOrb();
                return;
            }

            GrowthResourceManager resources = GrowthResourceManager.Instance;
            if (resources != null && !resources.CanAffordShootBranch(branchDepth))
            {
                HideSplitOrb();
                return;
            }

            BranchPlacement placement = shootGrowth.PeekBranchPlacement(hoveredSplitShoot);
            Vector3 tip = placement.ForkWorld.sqrMagnitude > 0.0001f
                ? placement.ForkWorld
                : hoveredSplitShoot.GetTipWorldPosition();
            Vector3 branchDirection = placement.GrowDirection.sqrMagnitude > 0.0001f
                ? placement.GrowDirection
                : shootGrowth.GetUpwardBranchDirection(hoveredSplitShoot);
            splitOrb.position = tip + branchDirection * splitOrbOffset;
            splitOrb.gameObject.SetActive(true);

            float pulse = 0.82f + Mathf.Sin(Time.time * 4f) * 0.18f;
            splitOrb.localScale = Vector3.one * splitOrbScale * pulse;
            if (splitOrbMaterial != null)
            {
                splitOrbMaterial.SetColor("_EmissionColor", new Color(0.5f, 1f, 0.35f) * pulse * 1.5f);
            }
        }

        void TryShootSplit()
        {
            if (hoveredSplitShoot == null || !shootGrowth.CanBranch(hoveredSplitShoot))
            {
                return;
            }

            FocusPlantFromBranch(hoveredSplitShoot);

            int branchDepth = shootGrowth.GetBranchDepth(hoveredSplitShoot);
            GrowthPoints gp = GrowthPoints.Instance;
            GrowthResourceManager resources = GrowthResourceManager.Instance;
            int gpCost = gp != null ? gp.GetShootSplitCost(branchDepth) : 0;

            if (gp == null || !gp.TrySpend(gpCost))
            {
                return;
            }

            if (resources == null || !resources.TrySpendForShootBranch(branchDepth))
            {
                gp.Refund(gpCost);
                return;
            }

            ShootBranch branch = shootGrowth.TryBranch(hoveredSplitShoot);
            if (branch == null)
            {
                gp.Refund(gpCost);
                resources.RefundShootBranch(branchDepth);
            }
            else
            {
                HideSplitOrb();
            }
        }

        void UpdateRedirectHover(Vector2 screenPosition)
        {
            hoveredRedirectShoot = RaycastShootTip(screenPosition);
            // Main stalk is vertical-only; redirect applies to lateral shoots (not external main tip).
            if (!CanControlShoot(hoveredRedirectShoot) || hoveredRedirectShoot.UsesExternalGrowth)
            {
                HideRedirectOrb();
                return;
            }

            GrowthPoints gp = GrowthPoints.Instance;
            if (gp == null || !gp.CanAfford(gp.CostShootRedirect))
            {
                HideRedirectOrb();
                return;
            }

            Vector3 tip = hoveredRedirectShoot.GetTipWorldPosition();
            Vector3 dir = hoveredRedirectShoot.GetGrowDirection();
            redirectOrb.position = tip + dir * (splitOrbOffset * 0.85f);
            redirectOrb.gameObject.SetActive(true);

            float pulse = 0.82f + Mathf.Sin(Time.time * 4.5f) * 0.18f;
            redirectOrb.localScale = Vector3.one * splitOrbScale * pulse;
            if (redirectOrbMaterial != null)
            {
                redirectOrbMaterial.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.22f) * pulse * 1.4f);
            }
        }

        void TryBeginAim(Vector2 screenPosition)
        {
            ShootBranch branch = RaycastShootTip(screenPosition);
            if (!CanControlShoot(branch) || branch.UsesExternalGrowth)
            {
                return;
            }

            GrowthPoints gp = GrowthPoints.Instance;
            if (gp == null || !gp.CanAfford(gp.CostShootRedirect))
            {
                return;
            }

            FocusPlantFromBranch(branch); // also rebinds shootGrowth for multi-plant
            selectedShoot = branch;
            selectedShoot.SetGrowthPaused(true);
            aimDirection = selectedShoot.GetGrowDirection();
            isAiming = true;
            HideSplitOrb();
            HideRedirectOrb();
            ShowAimGizmo(true);
            UpdateAimVisuals();
        }

        void UpdateAim(Vector2 screenPosition)
        {
            if (selectedShoot == null)
            {
                return;
            }

            Vector3 tip = selectedShoot.GetTipWorldPosition();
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
                        return ClampToSurfaceGrowth(direction.normalized);
                    }
                }
            }

            Plane cameraPlane = new Plane(inputCamera.transform.forward, tipPosition);
            if (cameraPlane.Raycast(ray, out float planeDistance))
            {
                Vector3 direction = ray.GetPoint(planeDistance) - tipPosition;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    return ClampToSurfaceGrowth(direction.normalized);
                }
            }

            return selectedShoot != null ? ClampToSurfaceGrowth(selectedShoot.GetGrowDirection()) : Vector3.up;
        }

        static Vector3 ClampToSurfaceGrowth(Vector3 direction)
        {
            if (direction.y < 0.12f)
            {
                direction.y = 0.35f;
            }

            return direction.normalized;
        }

        void UpdateAimVisuals()
        {
            if (selectedShoot == null)
            {
                return;
            }

            Vector3 tip = selectedShoot.GetTipWorldPosition();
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
            if (selectedShoot != null)
            {
                GrowthPoints gp = GrowthPoints.Instance;
                if (gp != null && gp.TrySpend(gp.CostShootRedirect))
                {
                    selectedShoot.CommitGrowDirection(aimDirection);
                    GrowAudioDirector.Instance?.PlayRustleForGrowth(selectedShoot.CurrentHeight);
                }
            }

            EndAim();
        }

        void CancelAim()
        {
            EndAim();
        }

        void EndAim()
        {
            if (selectedShoot != null)
            {
                selectedShoot.SetGrowthPaused(false);
            }

            selectedShoot = null;
            isAiming = false;
            ShowAimGizmo(false);
        }

        void TryToggleGrowth(ShootBranch branch)
        {
            GrowthPoints gp = GrowthPoints.Instance;
            if (gp == null || !gp.TrySpend(gp.CostShootToggle))
            {
                return;
            }

            branch.SetGrowthPaused(!branch.GrowthPaused);
        }

        static bool CanControlShoot(ShootBranch branch) =>
            branch != null && branch.CanGrow && !branch.UsesExternalGrowth;

        void FocusPlantFromBranch(ShootBranch branch)
        {
            if (branch == null)
            {
                return;
            }

            PlantCore plant = branch.GetComponentInParent<PlantCore>();
            if (plant == null || !plant.IsPlayer)
            {
                return;
            }

            PlayerPlantRegistry.Instance?.SetActivePlant(plant);
            PlantShootGrowth growth = plant.GetComponentInChildren<PlantShootGrowth>(true);
            if (growth != null)
            {
                shootGrowth = growth;
            }
        }

        void HideSplitOrb()
        {
            hoveredSplitShoot = null;
            if (splitOrb != null)
            {
                splitOrb.gameObject.SetActive(false);
            }
        }

        void HideRedirectOrb()
        {
            hoveredRedirectShoot = null;
            if (redirectOrb != null)
            {
                redirectOrb.gameObject.SetActive(false);
            }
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

        static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        ShootBranch RaycastShootTip(Vector2 screenPosition)
        {
            Ray ray = inputCamera.ScreenPointToRay(screenPosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 200f, shootTipMask);
            float closestDistance = float.MaxValue;
            ShootBranch closestBranch = null;

            foreach (RaycastHit hit in hits)
            {
                ShootTipHandle handle = hit.collider.GetComponent<ShootTipHandle>();
                if (handle == null)
                {
                    continue;
                }

                ShootBranch branch = handle.GetBranch();
                if (branch == null || hit.distance >= closestDistance)
                {
                    continue;
                }

                closestDistance = hit.distance;
                closestBranch = branch;
            }

            return closestBranch;
        }
    }
}