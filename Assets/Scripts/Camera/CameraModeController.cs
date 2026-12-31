using Grow.Core;
using Grow.Input;
using Grow.Plant;
using Grow.Roots;
using Grow.UI;
using Grow.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Grow.CameraSystem
{
    [DefaultExecutionOrder(50)]
    public class CameraModeController : MonoBehaviour
    {
        [SerializeField] Camera targetCamera;
        [SerializeField] GameObject groundSurface;
        [SerializeField] float surfaceFocusHeight = 1.5f;
        [SerializeField] float undergroundFocusHeight = -3.8f;
        [SerializeField] float firstUndergroundDepthBelowSurface = 1.85f;
        [SerializeField] float firstUndergroundPitch = -24f;
        [SerializeField] float firstUndergroundDistance = 6f;
        [SerializeField] float undergroundFollowLag = 0.38f;
        [SerializeField] float manualPanTimeout = 2.75f;
        [SerializeField] float verticalPanSpeed = 6.5f;
        [SerializeField] float depthZoomFactor = 0.32f;
        [SerializeField] float orbitSensitivity = 0.2f;
        [SerializeField] float zoomSensitivity = 2.5f;
        [SerializeField] float panSpeed = 10f;
        [SerializeField] float placementPanSpeed = 2.4f;
        [SerializeField] float placementZoomSensitivity = 1.1f;
        [SerializeField] float minDistance = 0.35f;
        [SerializeField] float maxDistance = 58f;
        // Surface view stays mostly above the soil; slight negative still allowed but underworld is blacked out.
        [SerializeField] float minPitch = -12f;
        [SerializeField] float maxPitch = 80f;
        [SerializeField] float surfaceMinPitch = -8f;
        [SerializeField] float undergroundMinPitch = -40f;
        [SerializeField] float undergroundPitch = 28f;
        [SerializeField] float surfacePitch = 42f;
        [SerializeField] float undergroundDistance = 7f;
        [SerializeField] float surfaceDistance = 26f;

        RootNetwork rootNetwork;
        Transform focus;
        Vector3 placementFocus;
        Vector3 panOffset;
        Vector3 smoothedExploreFocus;
        Vector3 exploreFocusVelocity;
        float manualPanUntil;
        bool exploreFocusInitialized;
        float yaw = 25f;
        float pitch = 18f;
        float distance = 5.5f;
        float placementPitch = 82f;
        // Seed placement starts a bit wider so you can read the garden plot.
        float placementDistance = 7.2f;
        [SerializeField] float placementFocusHeight = 0.1f;
        CameraViewMode viewMode = CameraViewMode.Underground;
        bool placementMode;
        bool hasPrePlacementCamera;
        float prePlacementPitch;
        float prePlacementYaw;
        float prePlacementDistance;
        Vector3 prePlacementPanOffset;
        Vector3 prePlacementExploreFocus;
        bool prePlacementExploreFocusValid;
        CameraViewMode prePlacementViewMode = CameraViewMode.Underground;

        readonly CameraViewState undergroundState = new();
        readonly CameraViewState surfaceState = new();

        Vector3 nudgeFocusPoint;
        float nudgeUntil;
        bool nudgeActive;

        public CameraViewMode ViewMode => viewMode;
        public bool IsPlacementMode => placementMode;
        public Camera ActiveCamera
        {
            get
            {
                EnsureTargetCamera();
                return targetCamera;
            }
        }

        void Awake()
        {
            EnsureTargetCamera();

            if (groundSurface == null)
            {
                GameObject ground = GameObject.Find("Ground");
                if (ground != null)
                {
                    groundSurface = ground;
                }
            }

            if (GetComponent<UndergroundViewMask>() == null)
            {
                gameObject.AddComponent<UndergroundViewMask>();
            }
        }

        void Start()
        {
            if (!placementMode && focus == null)
            {
                PlantCore plant = FindFirstObjectByType<PlantCore>();
                if (plant != null)
                {
                    focus = plant.transform;
                    rootNetwork = plant.RootNetwork;
                }
            }

            if (!placementMode)
            {
                ApplyViewMode(viewMode, true);
            }

            InitializeExploreFocus();
        }

        void InitializeExploreFocus()
        {
            if (focus == null)
            {
                return;
            }

            smoothedExploreFocus = focus.position + Vector3.up * undergroundFocusHeight;
            exploreFocusInitialized = true;
        }

        public void Initialize(Transform plantFocus)
        {
            focus = plantFocus;
            PlantCore plant = plantFocus != null ? plantFocus.GetComponent<PlantCore>() : null;
            rootNetwork = plant != null ? plant.RootNetwork : null;
            if (targetCamera == null)
            {
                targetCamera = GetComponent<Camera>() ?? Camera.main;
            }

            if (!placementMode)
            {
                ApplyViewMode(viewMode, true);
            }

            InitializeExploreFocus();
        }

        public void EnterPlacementMode(Vector3 initialFocus)
        {
            if (!placementMode)
            {
                CapturePrePlacementCamera();
            }

            placementMode = true;
            placementFocus = initialFocus;
            panOffset = Vector3.zero;
            yaw = 0f;
            pitch = placementPitch;
            distance = placementDistance;

            if (groundSurface != null)
            {
                groundSurface.SetActive(true);
            }

            ApplyAboveGroundVisibility(false);
            ApplyStemVisibility(false);
        }

        public void SetPlacementFocus(Vector3 worldPosition)
        {
            placementFocus = worldPosition;
        }

        /// <summary>Brief look toward a world point (root battles, etc.). Soft, optional feel.</summary>
        public void NudgeLookAt(Vector3 worldPoint, float durationSeconds = 1.15f)
        {
            if (placementMode)
            {
                return;
            }

            // Only nudge when the player is underground (where root fights happen).
            if (viewMode != CameraViewMode.Underground)
            {
                return;
            }

            nudgeFocusPoint = worldPoint;
            nudgeUntil = Time.time + Mathf.Max(0.2f, durationSeconds);
            nudgeActive = true;
            manualPanUntil = 0f;
        }

        public void ExitPlacementMode(
            Transform plantFocus,
            CameraViewMode resumeView = CameraViewMode.Surface,
            bool forceView = true,
            bool recenterOnPlant = false)
        {
            placementMode = false;
            focus = plantFocus;
            if (focus == null && PlantCore.Player != null)
            {
                focus = PlantCore.Player.transform;
            }

            PlantCore plant = focus != null ? focus.GetComponent<PlantCore>() : null;
            rootNetwork = plant != null ? plant.RootNetwork : null;
            manualPanUntil = Time.time + manualPanTimeout;
            bool restoredGameplayCamera = false;

            if (forceView)
            {
                panOffset = Vector3.zero;
                yaw = 25f;
                undergroundState.Reset();
                surfaceState.Reset();
                ApplyViewMode(resumeView, true);
            }
            else
            {
                restoredGameplayCamera = RestorePrePlacementCamera(resumeView);
            }

            if (!exploreFocusInitialized)
            {
                InitializeExploreFocus();
            }

            if (recenterOnPlant)
            {
                if (viewMode != CameraViewMode.Underground)
                {
                    ApplyViewMode(CameraViewMode.Underground, true);
                }

                panOffset = Vector3.zero;
                ApplyFirstUndergroundFocus();
            }
            else if (viewMode == CameraViewMode.Underground && (!restoredGameplayCamera && forceView))
            {
                ApplyFirstUndergroundFocus();
            }

            bool surface = viewMode == CameraViewMode.Surface;
            ApplyAboveGroundVisibility(surface);
            ApplyStemVisibility(surface);
        }

        public void ForceExitPlacementMode()
        {
            if (!placementMode)
            {
                return;
            }

            PlantCore active = PlantCore.Player;
            Transform focusTransform = active != null ? active.transform : focus;
            ExitPlacementMode(
                focusTransform,
                hasPrePlacementCamera ? prePlacementViewMode : viewMode,
                forceView: false);
        }

        void CapturePrePlacementCamera()
        {
            hasPrePlacementCamera = true;
            prePlacementPitch = pitch;
            prePlacementYaw = yaw;
            prePlacementDistance = distance;
            prePlacementPanOffset = panOffset;
            prePlacementExploreFocus = smoothedExploreFocus;
            prePlacementExploreFocusValid = exploreFocusInitialized;
            prePlacementViewMode = viewMode;
        }

        bool RestorePrePlacementCamera(CameraViewMode resumeView)
        {
            viewMode = resumeView;
            if (hasPrePlacementCamera)
            {
                pitch = prePlacementPitch;
                yaw = prePlacementYaw;
                distance = prePlacementDistance;
                panOffset = prePlacementPanOffset;
                if (prePlacementExploreFocusValid)
                {
                    smoothedExploreFocus = prePlacementExploreFocus;
                    exploreFocusInitialized = true;
                }

                hasPrePlacementCamera = false;
                return true;
            }

            ApplyViewMode(resumeView, true);
            return false;
        }

        public void SetViewMode(CameraViewMode mode)
        {
            if (viewMode == mode)
            {
                return;
            }

            ApplyViewMode(mode, false);
        }

        void ApplyViewMode(CameraViewMode mode, bool force)
        {
            if (!force && viewMode == mode)
            {
                return;
            }

            if (!placementMode && !force)
            {
                SaveViewState(viewMode);
            }

            viewMode = mode;
            CameraViewState saved = GetViewState(mode);

            if (saved.visited && !force)
            {
                RestoreViewState(saved, mode);
            }
            else
            {
                ApplyFirstVisitView(mode);
            }

            if (!placementMode && force)
            {
                SaveViewState(mode);
            }

            if (groundSurface != null)
            {
                groundSurface.SetActive(true);
            }

            bool surface = mode == CameraViewMode.Surface;
            ApplyAboveGroundVisibility(surface);
            ApplyStemVisibility(surface);
        }

        public void RefreshAboveGroundVisibility()
        {
            bool surface = placementMode || viewMode == CameraViewMode.Surface;
            ApplyAboveGroundVisibility(surface);
            ApplyStemVisibility(surface);
        }

        void ApplyAboveGroundVisibility(bool surface)
        {
            Grow.Plant.AboveGroundVisibility.Apply(surface);
        }

        CameraViewState GetViewState(CameraViewMode mode)
        {
            return mode == CameraViewMode.Underground ? undergroundState : surfaceState;
        }

        void SaveViewState(CameraViewMode mode)
        {
            CameraViewState saved = GetViewState(mode);
            saved.visited = true;
            saved.pitch = pitch;
            saved.yaw = yaw;
            saved.distance = distance;
            saved.panOffset = panOffset;

            if (mode == CameraViewMode.Underground)
            {
                saved.exploreFocus = smoothedExploreFocus;
                saved.hasExploreFocus = exploreFocusInitialized;
            }
        }

        void RestoreViewState(CameraViewState saved, CameraViewMode mode)
        {
            pitch = saved.pitch;
            yaw = saved.yaw;
            distance = saved.distance;
            panOffset = saved.panOffset;
            manualPanUntil = Time.time + manualPanTimeout;
            exploreFocusVelocity = Vector3.zero;

            if (mode == CameraViewMode.Underground && saved.hasExploreFocus)
            {
                smoothedExploreFocus = saved.exploreFocus;
                exploreFocusInitialized = true;
            }
        }

        void ApplyFirstVisitView(CameraViewMode mode)
        {
            panOffset = Vector3.zero;
            manualPanUntil = Time.time + manualPanTimeout;
            exploreFocusVelocity = Vector3.zero;

            if (mode == CameraViewMode.Underground)
            {
                pitch = firstUndergroundPitch;
                distance = firstUndergroundDistance;
                ApplyFirstUndergroundFocus();
                return;
            }

            pitch = surfacePitch;
            distance = surfaceDistance;
        }

        void ApplyFirstUndergroundFocus()
        {
            if (focus == null)
            {
                exploreFocusInitialized = false;
                return;
            }

            if (rootNetwork == null)
            {
                PlantCore plant = focus.GetComponent<PlantCore>();
                rootNetwork = plant != null ? plant.RootNetwork : null;
            }

            float surfaceY = focus.position.y;
            float focusY = surfaceY - firstUndergroundDepthBelowSurface;
            float centerX = focus.position.x;
            float centerZ = focus.position.z;

            if (rootNetwork != null && rootNetwork.HasRoots)
            {
                Vector3 deepestTip = rootNetwork.GetDeepestTipWorldPosition();
                centerX = deepestTip.x;
                centerZ = deepestTip.z;
                focusY = Mathf.Min(focusY, deepestTip.y + 0.4f);
            }

            smoothedExploreFocus = new Vector3(centerX, focusY, centerZ);
            exploreFocusInitialized = true;
        }

        void Update()
        {
            EnsureTargetCamera();
            EnsurePlacementModeIsValid();
        }

        void EnsureTargetCamera()
        {
            if (targetCamera != null)
            {
                return;
            }

            targetCamera = GetComponent<Camera>() ?? Camera.main;
        }

        void EnsurePlacementModeIsValid()
        {
            if (!placementMode)
            {
                return;
            }

            bool shouldBePlacing = false;
            TitleMenuController titleMenu = FindFirstObjectByType<TitleMenuController>();
            if (titleMenu != null && !titleMenu.IsDismissed)
            {
                shouldBePlacing = true;
            }

            SeedPlacementController seedPlacement = FindFirstObjectByType<SeedPlacementController>();
            if (seedPlacement != null && seedPlacement.AwaitingPlacement)
            {
                shouldBePlacing = true;
            }

            SatelliteSeedPlacementController satellitePlacement = FindFirstObjectByType<SatelliteSeedPlacementController>();
            if (satellitePlacement != null && satellitePlacement.IsPlacing)
            {
                shouldBePlacing = true;
            }

            if (!shouldBePlacing)
            {
                ForceExitPlacementMode();
            }
        }

        void ApplyStemVisibility(bool surface)
        {
            // Full pass so player laterals + NPC stems stay hidden underground.
            Grow.Plant.AboveGroundVisibility.Apply(surface);
        }

        void LateUpdate()
        {
            EnsureTargetCamera();
            if (targetCamera == null)
            {
                return;
            }

            EnsureFocus();
            RepairGameplayCameraAngles();
            ProcessCameraInput();
            ApplyCameraTransform();

            // New shoots spawn mid-frame with renderers on — re-hide while underground.
            if (!placementMode && viewMode == CameraViewMode.Underground)
            {
                Grow.Plant.AboveGroundVisibility.Apply(false);
            }
        }

        void EnsureFocus()
        {
            if (focus != null)
            {
                return;
            }

            PlantCore activePlayer = PlantCore.Player;
            if (activePlayer == null)
            {
                activePlayer = FindFirstObjectByType<PlantCore>();
            }

            if (activePlayer == null)
            {
                return;
            }

            focus = activePlayer.transform;
            rootNetwork = activePlayer.RootNetwork;
            if (!exploreFocusInitialized)
            {
                InitializeExploreFocus();
            }
        }

        void RepairGameplayCameraAngles()
        {
            if (placementMode || pitch <= 70f)
            {
                return;
            }

            pitch = viewMode == CameraViewMode.Underground
                ? firstUndergroundPitch
                : surfacePitch;
        }

        void ProcessCameraInput()
        {
            float deltaTime = Time.unscaledDeltaTime;

            if (!placementMode && IsToggleViewPressed())
            {
                SetViewMode(viewMode == CameraViewMode.Underground
                    ? CameraViewMode.Surface
                    : CameraViewMode.Underground);
            }

            if (IsOrbitHeld())
            {
                Vector2 look = ReadLookDelta();
                yaw += look.x * orbitSensitivity;
                pitch -= look.y * orbitSensitivity;
                float pitchMin = placementMode
                    ? minPitch
                    : (viewMode == CameraViewMode.Surface ? surfaceMinPitch : undergroundMinPitch);
                pitch = Mathf.Clamp(pitch, pitchMin, maxPitch);
                if (!placementMode)
                {
                    manualPanUntil = Time.time + manualPanTimeout;
                }
            }

            Vector2 move = ReadMoveDelta();
            if (move.sqrMagnitude > 0.001f)
            {
                Quaternion flatRotation = Quaternion.Euler(0f, yaw, 0f);
                Vector3 right = flatRotation * Vector3.right;
                Vector3 forward = flatRotation * Vector3.forward;
                float moveSpeed = placementMode ? placementPanSpeed : panSpeed;
                panOffset += (right * move.x + forward * move.y) * moveSpeed * deltaTime;
                if (!placementMode)
                {
                    manualPanUntil = Time.time + manualPanTimeout;
                }
            }

            if (!placementMode && viewMode == CameraViewMode.Underground)
            {
                ApplyVerticalPanInput(deltaTime);
            }

            float scroll = ReadScrollDelta();
            if (Mathf.Abs(scroll) > 0.001f)
            {
                float zoomSpeed = placementMode ? placementZoomSensitivity : zoomSensitivity;
                distance -= scroll * zoomSpeed;
                distance = Mathf.Clamp(distance, minDistance, maxDistance);
                if (!placementMode)
                {
                    manualPanUntil = Time.time + manualPanTimeout;
                }
            }
        }

        void ApplyCameraTransform()
        {
            if (!float.IsFinite(pitch) || !float.IsFinite(yaw) || !float.IsFinite(distance))
            {
                pitch = viewMode == CameraViewMode.Underground ? firstUndergroundPitch : surfacePitch;
                yaw = 25f;
                distance = viewMode == CameraViewMode.Underground ? firstUndergroundDistance : surfaceDistance;
            }

            distance = Mathf.Clamp(distance, minDistance, maxDistance);
            Vector3 focusPoint = ResolveFocusPoint();
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 offset = rotation * new Vector3(0f, 0f, -distance);
            targetCamera.transform.SetPositionAndRotation(focusPoint + offset, rotation);
        }

        Vector3 ResolveFocusPoint()
        {
            if (placementMode)
            {
                return placementFocus + Vector3.up * placementFocusHeight + panOffset;
            }

            Vector3 baseFocus;
            if (viewMode == CameraViewMode.Underground)
            {
                baseFocus = ResolveUndergroundFocus() + panOffset;
            }
            else if (focus != null)
            {
                baseFocus = focus.position + Vector3.up * surfaceFocusHeight + panOffset;
            }
            else
            {
                baseFocus = panOffset;
            }

            if (nudgeActive)
            {
                if (Time.time >= nudgeUntil)
                {
                    nudgeActive = false;
                }
                else
                {
                    // Ease toward battle, then ease back as the nudge ends.
                    float blend = Mathf.Sin(Mathf.Clamp01((nudgeUntil - Time.time) / 1.15f) * Mathf.PI) * 0.72f;
                    baseFocus = Vector3.Lerp(baseFocus, nudgeFocusPoint, blend);
                }
            }

            return baseFocus;
        }

        static bool IsToggleViewPressed()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.vKey.wasPressedThisFrame;
        }

        static bool IsOrbitHeld()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return false;
            }

            return mouse.rightButton.isPressed || mouse.middleButton.isPressed;
        }

        static Vector2 ReadLookDelta()
        {
            Mouse mouse = Mouse.current;
            return mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
        }

        static Vector2 ReadMoveDelta()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            float horizontal = 0f;
            if (keyboard.dKey.isPressed)
            {
                horizontal += 1f;
            }

            if (keyboard.aKey.isPressed)
            {
                horizontal -= 1f;
            }

            float vertical = 0f;
            if (keyboard.wKey.isPressed)
            {
                vertical += 1f;
            }

            if (keyboard.sKey.isPressed)
            {
                vertical -= 1f;
            }

            return new Vector2(horizontal, vertical);
        }

        static float ReadScrollDelta()
        {
            Mouse mouse = Mouse.current;
            return mouse != null ? mouse.scroll.ReadValue().y : 0f;
        }

        void ApplyVerticalPanInput(float deltaTime)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.rKey.wasPressedThisFrame)
            {
                panOffset = Vector3.zero;
                manualPanUntil = 0f;
                if (rootNetwork != null && rootNetwork.HasRoots)
                {
                    smoothedExploreFocus = rootNetwork.GetExplorationCameraTarget();
                }
            }

            float vertical = 0f;
            if (keyboard.qKey.isPressed)
            {
                vertical -= 1f;
            }

            if (keyboard.eKey.isPressed)
            {
                vertical += 1f;
            }

            if (Mathf.Abs(vertical) > 0.01f)
            {
                panOffset += Vector3.up * vertical * verticalPanSpeed * deltaTime;
                manualPanUntil = Time.time + manualPanTimeout;
            }
        }

        Vector3 ResolveUndergroundFocus()
        {
            if (focus == null)
            {
                return Vector3.zero;
            }

            if (rootNetwork == null)
            {
                PlantCore plant = focus.GetComponent<PlantCore>();
                rootNetwork = plant != null ? plant.RootNetwork : null;
            }

            if (!exploreFocusInitialized)
            {
                InitializeExploreFocus();
            }

            if (rootNetwork == null || !rootNetwork.HasRoots)
            {
                return focus.position + Vector3.up * undergroundFocusHeight;
            }

            // Do not auto-recenter on roots — that caused early misclicks.
            // Camera stays where the player put it; R still snaps to exploration target.
            exploreFocusVelocity = Vector3.zero;
            return smoothedExploreFocus;
        }

        sealed class CameraViewState
        {
            public bool visited;
            public float pitch;
            public float yaw;
            public float distance;
            public Vector3 panOffset;
            public Vector3 exploreFocus;
            public bool hasExploreFocus;

            public void Reset()
            {
                visited = false;
                panOffset = Vector3.zero;
                exploreFocus = Vector3.zero;
                hasExploreFocus = false;
            }
        }
    }
}