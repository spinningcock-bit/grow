using System.Collections.Generic;
using Grow.Core;
using Grow.Plant;
using UnityEngine;

namespace Grow.Roots
{
    public class RootSegment : MonoBehaviour
    {
        [SerializeField] float revealRadius = 1.8f;
        [SerializeField] float tipHandleWorldRadius = 0.11f;
        [SerializeField] Light revealLight;
        [SerializeField] Renderer segmentRenderer;

        RootNetwork network;
        RootSegment parentSegment;
        readonly List<RootSegment> childBranches = new();
        Transform tipHandle;
        bool isTip;
        float cachedRadius;
        float configuredLength;
        float baseRevealIntensity = 0.75f;
        float tipWigglePhase;
        Vector3 baseWorldPosition;
        Vector3 growAxisWorld = Vector3.down;
        MeshProfile meshProfile;
        bool meshProfileResolved;
        MaterialPropertyBlock tipPropertyBlock;
        RootSquiggleMarks squiggleMarks;

        bool battleDead;

        public float RevealRadius => revealRadius;
        public bool IsTip => isTip;
        public float FullLength => GetWorldLength();
        public float SegmentRadius => cachedRadius;
        public Vector3 GrowAxisWorld => growAxisWorld;
        public Vector3 BaseWorldPosition => baseWorldPosition;
        public Vector3 TipWorldPosition => baseWorldPosition + growAxisWorld * FullLength;
        public RootSegment Parent => parentSegment;
        public RootSegment Child => childBranches.Count > 0 ? childBranches[0] : null;
        public IReadOnlyList<RootSegment> ChildBranches => childBranches;
        public bool IsBattleDead => battleDead;

        public void MarkBattleDead()
        {
            battleDead = true;
            isTip = false;
            KillTipGlow();
        }

        /// <summary>Grey out tip handle / lights so dead roots stop glowing green.</summary>
        public void KillTipGlow()
        {
            if (tipHandle != null)
            {
                Light tipLight = tipHandle.GetComponent<Light>();
                if (tipLight != null)
                {
                    tipLight.color = new Color(0.45f, 0.45f, 0.43f);
                    tipLight.intensity = 0.12f;
                    tipLight.enabled = false;
                }

                Renderer tipRenderer = tipHandle.GetComponent<Renderer>();
                if (tipRenderer != null)
                {
                    tipPropertyBlock ??= new MaterialPropertyBlock();
                    tipRenderer.GetPropertyBlock(tipPropertyBlock);
                    Color grey = new(0.5f, 0.5f, 0.48f, 0.9f);
                    tipPropertyBlock.SetColor("_BaseColor", grey);
                    tipPropertyBlock.SetColor("_EmissionColor", Color.black);
                    tipPropertyBlock.SetFloat("_Pulse", 0f);
                    tipRenderer.SetPropertyBlock(tipPropertyBlock);

                    // Also push into instance materials in case the tip shader ignores the block.
                    Material[] mats = tipRenderer.materials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null)
                        {
                            continue;
                        }

                        if (mats[i].HasProperty("_BaseColor"))
                        {
                            mats[i].SetColor("_BaseColor", grey);
                        }

                        if (mats[i].HasProperty("_Color"))
                        {
                            mats[i].SetColor("_Color", grey);
                        }

                        if (mats[i].HasProperty("_EmissionColor"))
                        {
                            mats[i].SetColor("_EmissionColor", Color.black);
                        }
                    }

                    tipRenderer.materials = mats;
                }
            }

            if (revealLight != null)
            {
                revealLight.color = new Color(0.4f, 0.4f, 0.38f);
                revealLight.intensity = 0.08f;
                revealLight.enabled = false;
            }
        }

        public void RebindNetwork(RootNetwork owner)
        {
            network = owner;
        }

        public void SetParentSegment(RootSegment parent)
        {
            parentSegment = parent;
        }

        public void LinkChild(RootSegment child)
        {
            AttachChild(child);
        }

        public void Configure(RootNetwork owner, RootSegment parent, float length, float radius, Material material)
        {
            network = owner;
            parentSegment = parent;
            cachedRadius = radius;
            configuredLength = length;

            if (segmentRenderer == null)
            {
                segmentRenderer = GetComponentInChildren<Renderer>();
            }

            if (segmentRenderer != null)
            {
                segmentRenderer.sharedMaterial = GrowStylizedMaterials.Root;
            }

            if (revealLight != null)
            {
                revealLight.range = revealRadius * 2f;
                baseRevealIntensity = revealLight.intensity > 0.01f ? revealLight.intensity : baseRevealIntensity;
            }

            tipWigglePhase = GetInstanceID() * 0.011f;
            EnsureSquiggleMarks();
            RefreshSquiggleMarks();
        }

        void Update()
        {
            if (!isTip)
            {
                return;
            }

            AnimateTip();
        }

        public void SetPose(Vector3 worldBase, Vector3 worldGrowAxis, float fullLength)
        {
            baseWorldPosition = worldBase;
            growAxisWorld = worldGrowAxis.sqrMagnitude > 0.0001f ? worldGrowAxis.normalized : Vector3.down;
            transform.rotation = Quaternion.FromToRotation(ResolveMeshProfile().primaryAxis, growAxisWorld);
            ApplyLengthGeometry(fullLength);
            RefreshSquiggleMarks();
        }

        public void SetLengthFromBase(float fullLength)
        {
            ApplyLengthGeometry(fullLength);
            RefreshSquiggleMarks();
        }

        public void RefreshSquiggleMarks()
        {
            EnsureSquiggleMarks();
            if (squiggleMarks == null || network == null)
            {
                return;
            }

            squiggleMarks.RefreshIfSeed(this, network.SquigglePatternSeed);
        }

        void EnsureSquiggleMarks()
        {
            if (squiggleMarks != null)
            {
                return;
            }

            squiggleMarks = GetComponent<RootSquiggleMarks>();
            if (squiggleMarks == null)
            {
                squiggleMarks = gameObject.AddComponent<RootSquiggleMarks>();
            }
        }

        float GetParentScaleY()
        {
            return transform.parent != null ? transform.parent.lossyScale.y : 1f;
        }

        float GetWorldLength()
        {
            MeshProfile profile = ResolveMeshProfile();
            float parentScale = GetParentScaleY();
            float axisScale = GetAxisLocalScale(profile.primaryAxis);
            return axisScale * profile.primaryExtent * parentScale;
        }

        void ApplyLengthGeometry(float fullLength)
        {
            fullLength = Mathf.Max(fullLength, 0.01f);
            MeshProfile profile = ResolveMeshProfile();
            float parentScale = GetParentScaleY();
            float lengthScale = fullLength / (profile.primaryExtent * parentScale);
            float radialScale = cachedRadius / (profile.radialExtent * parentScale);

            Vector3 scale = Vector3.one * radialScale;
            if (profile.primaryAxis == Vector3.up)
            {
                scale.y = lengthScale;
            }
            else if (profile.primaryAxis == Vector3.forward)
            {
                scale.z = lengthScale;
            }
            else
            {
                scale.x = lengthScale;
            }

            transform.localScale = scale;
            transform.position = baseWorldPosition + growAxisWorld * (fullLength * 0.5f);
        }

        float GetAxisLocalScale(Vector3 axis)
        {
            Vector3 scale = transform.localScale;
            if (axis == Vector3.up)
            {
                return scale.y;
            }

            if (axis == Vector3.forward)
            {
                return scale.z;
            }

            return scale.x;
        }

        MeshProfile ResolveMeshProfile()
        {
            if (meshProfileResolved)
            {
                return meshProfile;
            }

            meshProfileResolved = true;
            if (segmentRenderer == null)
            {
                segmentRenderer = GetComponentInChildren<Renderer>();
            }

            MeshFilter meshFilter = segmentRenderer != null
                ? segmentRenderer.GetComponent<MeshFilter>()
                : GetComponent<MeshFilter>();
            if (meshFilter != null && meshFilter.sharedMesh != null)
            {
                Vector3 size = meshFilter.sharedMesh.bounds.size;
                if (size.y >= size.x && size.y >= size.z)
                {
                    meshProfile = new MeshProfile(Vector3.up, size.y, Mathf.Max(size.x, size.z) * 0.5f);
                }
                else if (size.z >= size.x)
                {
                    meshProfile = new MeshProfile(Vector3.forward, size.z, Mathf.Max(size.x, size.y) * 0.5f);
                }
                else
                {
                    meshProfile = new MeshProfile(Vector3.right, size.x, Mathf.Max(size.y, size.z) * 0.5f);
                }

                return meshProfile;
            }

            meshProfile = MeshProfile.CapsuleDefault;
            return meshProfile;
        }

        readonly struct MeshProfile
        {
            public static readonly MeshProfile CapsuleDefault = new(Vector3.up, 2f, 0.5f);

            public readonly Vector3 primaryAxis;
            public readonly float primaryExtent;
            public readonly float radialExtent;

            public MeshProfile(Vector3 primaryAxis, float primaryExtent, float radialExtent)
            {
                this.primaryAxis = primaryAxis;
                this.primaryExtent = Mathf.Max(primaryExtent, 0.001f);
                this.radialExtent = Mathf.Max(radialExtent, 0.001f);
            }
        }

        public void SetAsTip(bool tip)
        {
            isTip = tip;
            if (tip)
            {
                EnsureTipHandle();
            }
            else
            {
                DestroyTipHandle();
            }
        }

        public void RefreshTipHandle()
        {
            if (!isTip || tipHandle == null)
            {
                return;
            }

            tipHandle.position = TipWorldPosition;
        }

        void AnimateTip()
        {
            if (battleDead)
            {
                // Stay dead — no green pulse / glow revive.
                return;
            }

            RefreshTipHandle();

            float windFactor = PlantWindMotion.GetWindFactor();
            float time = Time.time;
            float wiggleYaw = Mathf.Sin(time * 3.1f + tipWigglePhase) * (2.5f + windFactor * 5f);
            float wigglePitch = Mathf.Cos(time * 2.3f + tipWigglePhase + 0.8f) * (1.8f + windFactor * 3f);

            if (tipHandle != null)
            {
                tipHandle.rotation = transform.rotation * Quaternion.Euler(wigglePitch * 0.35f, wiggleYaw, wigglePitch * 0.2f);
                float pulse = 0.9f + 0.14f * Mathf.Sin(time * 4.2f + tipWigglePhase);
                ApplyTipHandleScale(pulse);

                Light tipLight = tipHandle.GetComponent<Light>();
                if (tipLight != null)
                {
                    tipLight.intensity = 1.1f + 0.45f * Mathf.Sin(time * 3.2f + tipWigglePhase);
                }

                Renderer tipRenderer = tipHandle.GetComponent<Renderer>();
                if (tipRenderer != null)
                {
                    tipPropertyBlock ??= new MaterialPropertyBlock();
                    float emitPulse = 1f + 0.35f * Mathf.Sin(time * 3.6f + tipWigglePhase);
                    tipRenderer.GetPropertyBlock(tipPropertyBlock);
                    tipPropertyBlock.SetColor("_BaseColor", new Color(0.45f, 1f, 0.62f, 0.92f));
                    tipPropertyBlock.SetColor("_EmissionColor", new Color(0.45f, 1.25f, 0.7f) * emitPulse);
                    tipPropertyBlock.SetFloat("_Pulse", emitPulse);
                    tipRenderer.SetPropertyBlock(tipPropertyBlock);
                }
            }

            if (revealLight != null && revealLight.enabled)
            {
                float breathe = 0.85f + 0.35f * Mathf.Sin(time * 2.1f + tipWigglePhase);
                revealLight.intensity = baseRevealIntensity * breathe * 1.35f;
                revealLight.color = Color.Lerp(
                    new Color(1f, 0.92f, 0.72f),
                    new Color(0.7f, 1f, 0.8f),
                    0.35f);
            }
        }

        void EnsureTipHandle()
        {
            if (tipHandle != null)
            {
                RefreshTipHandle();
                return;
            }

            GameObject handleObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            handleObject.name = "TipHandle";
            handleObject.transform.SetParent(transform, true);
            ApplyTipHandleScale(1f);

            Collider primitiveCollider = handleObject.GetComponent<Collider>();
            if (primitiveCollider != null)
            {
                Object.Destroy(primitiveCollider);
            }

            SphereCollider collider = handleObject.AddComponent<SphereCollider>();
            collider.isTrigger = false;
            collider.radius = 0.5f;

            Renderer renderer = handleObject.GetComponent<Renderer>();
            Material tipMaterial = GrowStylizedMaterials.RootTip;
            if (tipMaterial != null)
            {
                renderer.sharedMaterial = tipMaterial;
            }

            Light tipLight = handleObject.AddComponent<Light>();
            tipLight.type = LightType.Point;
            tipLight.color = new Color(0.55f, 1f, 0.7f);
            tipLight.intensity = 1.35f;
            tipLight.range = 1.8f;
            tipLight.shadows = LightShadows.None;

            handleObject.AddComponent<RootTipHandle>();
            tipHandle = handleObject.transform;
            RefreshTipHandle();
        }

        void DestroyTipHandle()
        {
            if (tipHandle != null)
            {
                Destroy(tipHandle.gameObject);
                tipHandle = null;
            }
        }

        void ApplyTipHandleScale(float pulse)
        {
            if (tipHandle == null)
            {
                return;
            }

            float parentScale = Mathf.Max(transform.lossyScale.x, 0.001f);
            float diameter = tipHandleWorldRadius * 2f * pulse / parentScale;
            tipHandle.localScale = Vector3.one * diameter;
        }

        public void AttachChild(RootSegment child)
        {
            if (child == null || childBranches.Contains(child))
            {
                return;
            }

            childBranches.Add(child);
            isTip = false;
            DestroyTipHandle();
        }
    }
}
