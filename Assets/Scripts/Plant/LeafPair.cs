using Grow.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.Plant
{
    /// <summary>
    /// Late order so placement runs after StemGrowth applies wind sway in LateUpdate.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class LeafPair : MonoBehaviour
    {
        [SerializeField] float stemHeightFraction = 0.42f;
        [SerializeField] float attachSurfaceMultiplier = 1.02f;
        [SerializeField] float petioleLength = 0.05f;
        // Unit mesh is ~1 long / ~1 wide; keep world scale modest so blades sit on the stem.
        [SerializeField] float leafLength = 0.48f;
        [SerializeField] float leafWidth = 0.26f;
        [SerializeField] float spreadAngle = 38f;
        [SerializeField] float leafPitchFromStem = 48f;
        [SerializeField] float sunlightPerLeafAtFullSize = 0.28f;
        [SerializeField] float maturityStemHeight = 1.4f;
        [SerializeField] int leavesForFullHarvest = 10;
        [SerializeField] float minCanopyEfficiency = 0.45f;
        [SerializeField] float maxPairHarvestPerSecond = 0.48f;

        static bool surfaceViewVisible = true;

        Transform leafLeft;
        Transform leafRight;
        Transform petioleLeft;
        Transform petioleRight;
        Material leafMaterial;
        Material petioleMaterial;
        float currentStemHeight;
        float currentLeafScale = 1f;
        float rustleTimer;
        float leftPhase;
        float rightPhase;
        float fixedHeightFraction = -1f;

        // Cached from last UpdateWithStem so LateUpdate can re-stick after stem sway.
        float cachedStemHeight = 0.2f;
        float cachedWindFactor = 0.35f;
        float cachedStemGirth = 0.06f;
        Transform cachedAxisFrame;
        bool hasStemCache;

        public int LeafCount => 2;

        /// <summary>When set (0-1), this pair sits at a fixed fraction of stem height.</summary>
        public void SetHeightFraction(float fraction)
        {
            fixedHeightFraction = Mathf.Clamp01(fraction);
        }

        public static void SetAllSurfaceViewVisible(bool visible)
        {
            surfaceViewVisible = visible;
            LeafPair[] pairs = FindObjectsByType<LeafPair>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < pairs.Length; i++)
            {
                pairs[i]?.ApplyLeafVisibility();
            }
        }

        void Awake()
        {
            leftPhase = Random.Range(0f, Mathf.PI * 2f);
            rightPhase = leftPhase + Random.Range(1.2f, 2.4f);
            leafMaterial = GrowStylizedMaterials.Leaf;
            petioleMaterial = GrowStylizedMaterials.Stem;
            petioleLeft = CreatePetiole("PetioleLeft");
            petioleRight = CreatePetiole("PetioleRight");
            leafLeft = CreateLeaf("LeafLeft");
            leafRight = CreateLeaf("LeafRight");
        }

        void Start()
        {
            UpdateWithStem(0.2f, PlantWindMotion.GetWindFactor(), 0.06f, transform);
        }

        void LateUpdate()
        {
            if (!hasStemCache || !isActiveAndEnabled)
            {
                return;
            }

            // Re-place after StemGrowth / LateralStemLine LateUpdate sway.
            ApplyStemPlacement(cachedStemHeight, cachedWindFactor, cachedStemGirth, cachedAxisFrame);
        }

        public float GetSunlightPerSecond(float windFactor, float weatherSunFactor, float daySunFactor)
        {
            float maturity = Mathf.Clamp01(currentStemHeight / maturityStemHeight);
            float windPenalty = Mathf.Lerp(1f, 0.68f, Mathf.Clamp01(windFactor));
            float weather = Mathf.Clamp01(weatherSunFactor);
            float daylight = daySunFactor < 0.05f ? 0f : Mathf.Clamp01(daySunFactor);
            float canopyEfficiency = Mathf.Max(
                minCanopyEfficiency,
                Mathf.Clamp01(LeafCount / (float)Mathf.Max(1, leavesForFullHarvest)));

            float perLeaf = sunlightPerLeafAtFullSize * currentLeafScale * maturity * windPenalty * weather * daylight;
            float harvest = LeafCount * perLeaf * canopyEfficiency;
            return Mathf.Min(maxPairHarvestPerSecond, harvest);
        }

        public void UpdateWithStem(float stemHeight, float windFactor, float stemGirth = 0.048f, Transform axisFrame = null)
        {
            if (stemHeight > currentStemHeight + 0.002f)
            {
                rustleTimer = 0.55f;
            }

            rustleTimer = Mathf.Max(0f, rustleTimer - Time.deltaTime);
            currentStemHeight = stemHeight;

            cachedStemHeight = stemHeight;
            cachedWindFactor = windFactor;
            cachedStemGirth = stemGirth;
            cachedAxisFrame = axisFrame;
            hasStemCache = true;

            ApplyStemPlacement(stemHeight, windFactor, stemGirth, axisFrame);
        }

        void ApplyStemPlacement(float stemHeight, float windFactor, float stemGirth, Transform axisFrame)
        {
            float frac = fixedHeightFraction >= 0f ? fixedHeightFraction : stemHeightFraction;
            float heightOnAxis = Mathf.Max(0.1f, stemHeight * frac);
            // Don't place leaves above the tip.
            heightOnAxis = Mathf.Min(heightOnAxis, Mathf.Max(0.08f, stemHeight * 0.96f));

            ResolveAttachPoint(
                axisFrame,
                heightOnAxis,
                windFactor,
                stemGirth,
                out Vector3 stemPoint,
                out Vector3 stemUp,
                out Vector3 stemRight,
                out float worldStemRadius);

            // Modest growth with height — was 1.15–1.75 and looked gigantic.
            float scale = Mathf.Lerp(0.88f, 1.18f, Mathf.Clamp01(stemHeight / 1.8f));
            currentLeafScale = scale;

            float attachRadius = worldStemRadius * attachSurfaceMultiplier;

            float rustle = PlantWindMotion.ComputeRustleBoost(rustleTimer);
            float windSway = 2.2f + windFactor * 6f + rustle * 0.55f;
            float time = Time.time;

            float leftYaw = Mathf.Sin(time * (1.15f + windFactor * 2f) + leftPhase) * windSway;
            float rightYaw = Mathf.Sin(time * (1.35f + windFactor * 2.2f) + rightPhase) * windSway;
            float leftRoll = Mathf.Sin(time * (1.8f + windFactor) + leftPhase + 0.6f) * (1.8f + windFactor * 4.5f);
            float rightRoll = Mathf.Sin(time * (1.6f + windFactor) + rightPhase + 1.1f) * (1.8f + windFactor * 4.5f);

            PlaceSide(
                petioleLeft,
                leafLeft,
                stemPoint,
                -stemRight,
                stemUp,
                attachRadius,
                -spreadAngle + leftYaw,
                leftRoll,
                scale);

            PlaceSide(
                petioleRight,
                leafRight,
                stemPoint,
                stemRight,
                stemUp,
                attachRadius,
                spreadAngle + rightYaw,
                rightRoll,
                scale);
        }

        static void ResolveAttachPoint(
            Transform axisFrame,
            float heightOnAxis,
            float windFactor,
            float stemGirth,
            out Vector3 stemPoint,
            out Vector3 stemUp,
            out Vector3 stemRight,
            out float worldStemRadius)
        {
            StemGrowth mainStem = axisFrame != null ? axisFrame.GetComponent<StemGrowth>() : null;
            ShootBranch shoot = null;
            if (axisFrame != null)
            {
                shoot = axisFrame.GetComponent<ShootBranch>();
                if (shoot == null)
                {
                    shoot = axisFrame.GetComponentInParent<ShootBranch>();
                }
            }

            if (mainStem != null)
            {
                // Same soil + height-scale + sway path the stem tube uses.
                stemPoint = StemAnchor.ComputeOnMainStem(mainStem, heightOnAxis, windFactor);
                stemUp = Vector3.up;
                float yaw = mainStem.transform.eulerAngles.y;
                Vector3 stemForward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                if (stemForward.sqrMagnitude < 0.0001f)
                {
                    stemForward = Vector3.forward;
                }

                stemForward.Normalize();
                stemRight = Vector3.Cross(stemUp, stemForward).normalized;
                float stemScale = Mathf.Max(Mathf.Abs(mainStem.transform.lossyScale.y), 0.001f);
                worldStemRadius = Mathf.Max(0.006f, stemGirth * 0.5f * stemScale);
                return;
            }

            if (shoot != null)
            {
                stemPoint = StemAnchor.ComputeOnParentShoot(shoot, heightOnAxis, windFactor);
                Transform frame = shoot.transform;
                stemUp = frame.up.sqrMagnitude > 0.0001f ? frame.up.normalized : Vector3.up;
                Vector3 forward = Vector3.Cross(stemUp, frame.right);
                if (forward.sqrMagnitude < 0.01f)
                {
                    forward = Vector3.Cross(stemUp, Vector3.forward);
                }

                forward.Normalize();
                stemRight = Vector3.Cross(stemUp, forward).normalized;
                float stemScale = Mathf.Max(
                    Mathf.Abs(frame.lossyScale.x),
                    Mathf.Abs(frame.lossyScale.y),
                    Mathf.Abs(frame.lossyScale.z),
                    0.001f);
                worldStemRadius = Mathf.Max(0.006f, stemGirth * 0.5f * stemScale);
                return;
            }

            // Fallback: free transform axis (should be rare).
            Transform fallback = axisFrame != null ? axisFrame : null;
            if (fallback == null)
            {
                stemPoint = Vector3.zero;
                stemUp = Vector3.up;
                stemRight = Vector3.right;
                worldStemRadius = Mathf.Max(0.006f, stemGirth * 0.5f);
                return;
            }

            ResolveStemBasis(fallback, out stemUp, out stemRight);
            float rise = heightOnAxis;
            float scaleY = Mathf.Max(Mathf.Abs(fallback.lossyScale.y), 0.001f);
            rise *= scaleY;
            int swayId = StemAnchor.ResolveSwayInstanceId(fallback);
            Vector3 sway = PlantWindMotion.ComputeWorldTipSway(swayId, rise, windFactor);
            stemPoint = fallback.position + stemUp * rise + sway;
            worldStemRadius = Mathf.Max(0.006f, stemGirth * 0.5f * scaleY);
        }

        void PlaceSide(
            Transform petiole,
            Transform leaf,
            Vector3 stemPoint,
            Vector3 outward,
            Vector3 stemUp,
            float attachRadius,
            float yaw,
            float roll,
            float scale)
        {
            Vector3 outNorm = outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector3.right;
            Vector3 attachOnSurface = stemPoint + outNorm * attachRadius;

            float petioleWorldLen = petioleLength * scale;
            Vector3 petioleDir = (outNorm + stemUp * 0.12f).normalized;
            Vector3 leafBase = attachOnSurface + petioleDir * petioleWorldLen;

            if (petiole != null)
            {
                Vector3 mid = (attachOnSurface + leafBase) * 0.5f;
                petiole.SetPositionAndRotation(mid, Quaternion.FromToRotation(Vector3.up, petioleDir));
                // Default cylinder is height 2 / radius 0.5 — keep stalks short and thin.
                float radius = 0.01f * scale;
                SetWorldScale(petiole, new Vector3(radius * 2f, petioleWorldLen * 0.5f, radius * 2f));
            }

            Quaternion leafRot = BuildLeafRotation(outNorm, stemUp, yaw, roll, leafPitchFromStem);
            Vector3 worldLeafScale = new Vector3(leafWidth * scale, 0.12f * scale, leafLength * scale);
            ApplyLeafWorld(leaf, leafBase, leafRot, worldLeafScale);
        }

        static void ResolveStemBasis(Transform frame, out Vector3 stemUp, out Vector3 stemRight)
        {
            stemUp = frame.up.sqrMagnitude > 0.0001f ? frame.up.normalized : Vector3.up;
            Vector3 forward = Vector3.Cross(stemUp, Vector3.right);
            if (forward.sqrMagnitude < 0.01f)
            {
                forward = Vector3.Cross(stemUp, Vector3.forward);
            }

            forward.Normalize();
            stemRight = Vector3.Cross(stemUp, forward).normalized;
        }

        static Quaternion BuildLeafRotation(Vector3 outward, Vector3 stemUp, float yaw, float roll, float pitchFromStem)
        {
            Vector3 outNorm = outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector3.right;
            Vector3 upNorm = stemUp.sqrMagnitude > 0.0001f ? stemUp.normalized : Vector3.up;
            Quaternion faceOut = Quaternion.LookRotation(outNorm, upNorm);
            Quaternion pitched = faceOut * Quaternion.Euler(-pitchFromStem, 0f, 0f);
            return pitched * Quaternion.Euler(0f, yaw, roll);
        }

        void ApplyLeafWorld(Transform leaf, Vector3 worldPosition, Quaternion worldRotation, Vector3 worldScale)
        {
            if (leaf == null)
            {
                return;
            }

            leaf.SetPositionAndRotation(worldPosition, worldRotation);
            SetWorldScale(leaf, worldScale);

            MeshRenderer renderer = leaf.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.enabled = surfaceViewVisible;
            }
        }

        static void SetWorldScale(Transform t, Vector3 worldScale)
        {
            Transform parent = t.parent;
            if (parent != null)
            {
                Vector3 parentScale = parent.lossyScale;
                t.localScale = new Vector3(
                    worldScale.x / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
                    worldScale.y / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)),
                    worldScale.z / Mathf.Max(0.001f, Mathf.Abs(parentScale.z)));
            }
            else
            {
                t.localScale = worldScale;
            }
        }

        void ApplyLeafVisibility()
        {
            SetRendererVisible(leafLeft, surfaceViewVisible);
            SetRendererVisible(leafRight, surfaceViewVisible);
            SetRendererVisible(petioleLeft, surfaceViewVisible);
            SetRendererVisible(petioleRight, surfaceViewVisible);
        }

        static void SetRendererVisible(Transform t, bool visible)
        {
            if (t == null)
            {
                return;
            }

            MeshRenderer renderer = t.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.enabled = visible;
            }
        }

        Transform CreatePetiole(string name)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(transform, false);
            Object.Destroy(go.GetComponent<Collider>());
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = petioleMaterial != null ? petioleMaterial : GrowStylizedMaterials.Stem;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            return go.transform;
        }

        Transform CreateLeaf(string name)
        {
            GameObject leafObject = new(name);
            leafObject.transform.SetParent(transform, false);

            // Prefer procedural mesh so size scaling is predictable (art mesh can be tiny).
            Mesh mesh = GrowProceduralMeshes.CreateLeafMesh();
            MeshFilter filter = leafObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = leafObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = leafMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return leafObject.transform;
        }
    }
}
