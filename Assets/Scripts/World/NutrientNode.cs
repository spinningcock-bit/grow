using Grow.Audio;
using Grow.Core;
using Grow.Plant;
using Grow.UI;
using UnityEngine;

namespace Grow.World
{
    public class NutrientNode : MonoBehaviour
    {
        public enum VisibilityState
        {
            Hidden,
            Hint,
            Revealed,
            Collected
        }

        [SerializeField] float nutrientAmount = 132f;
        [SerializeField] float collectRadius = 0.5f;
        [SerializeField] NutrientType nutrientType = NutrientType.Phosphorus;
        [SerializeField] Renderer nodeRenderer;
        [SerializeField] Light hintLight;
        [SerializeField] bool crystalShape = true;

        VisibilityState state = VisibilityState.Hidden;
        MaterialPropertyBlock propertyBlock;
        MaterialPropertyBlock corePropertyBlock;
        Renderer starCoreRenderer;
        float pulseSeed;
        float spinSeed;
        Vector3 baseLocalScale = Vector3.one * 0.28f;

        Color hintColor = new(1f, 0.97f, 0.82f, 0.18f);
        Color revealedColor = new(1f, 0.99f, 0.92f, 0.42f);
        Color coreHintColor = new(1f, 0.98f, 0.88f, 0.45f);
        Color coreRevealedColor = new(1f, 1f, 0.95f, 0.85f);
        Color emissionTint = Color.white;

        public VisibilityState State => state;
        public float CollectRadius => collectRadius;
        public NutrientType NutrientType => nutrientType;

        public void Initialize(NutrientType type)
        {
            nutrientType = type;
            ApplyNutrientTint();
        }

        void ApplyArtMesh()
        {
            Mesh artMesh = GrowArtLibrary.NutrientMesh;
            if (artMesh == null)
            {
                return;
            }

            MeshFilter filter = GetComponent<MeshFilter>();
            if (filter == null)
            {
                filter = gameObject.AddComponent<MeshFilter>();
            }

            filter.sharedMesh = artMesh;
        }

        public void ApplyStylizedMaterial(Material material)
        {
            if (material == null)
            {
                return;
            }

            EnsureRenderer();
            if (nodeRenderer != null)
            {
                nodeRenderer.sharedMaterial = material;
                ConfigureTransparentGlow(nodeRenderer.sharedMaterial);
            }

            EnsureStarCore();
            if (starCoreRenderer != null)
            {
                starCoreRenderer.sharedMaterial = material;
                ConfigureTransparentGlow(starCoreRenderer.sharedMaterial);
            }
        }

        void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();
            corePropertyBlock = new MaterialPropertyBlock();
            pulseSeed = Random.Range(0f, Mathf.PI * 2f);
            spinSeed = Random.Range(12f, 28f);
            baseLocalScale = transform.localScale.sqrMagnitude > 0.0001f
                ? transform.localScale
                : Vector3.one * 0.28f;
            ApplyArtMesh();
            ApplyCrystalShape();
            ApplyStylizedMaterial(GrowStylizedMaterials.Nutrient);
            EnsureRenderer();
            EnsureStarCore();
            EnsureHintLight();
            ApplyNutrientTint();
            ApplyState(VisibilityState.Hidden);
        }

        void Update()
        {
            if (state == VisibilityState.Hidden || state == VisibilityState.Collected)
            {
                return;
            }

            // Gentle crystal pulse (pre-build-boost look).
            float twinkle = 0.62f + Mathf.Sin(Time.time * (1.1f + pulseSeed * 0.15f) + pulseSeed) * 0.38f;
            float shimmer = 0.88f + Mathf.Sin(Time.time * 2.8f + pulseSeed * 1.7f) * 0.12f;
            float pulse = twinkle * shimmer;

            // Slow crystal tumble.
            transform.Rotate(Vector3.up, spinSeed * Time.deltaTime * 0.35f, Space.World);
            transform.Rotate(Vector3.right, spinSeed * 0.22f * Time.deltaTime, Space.Self);

            float bob = 1f + Mathf.Sin(Time.time * 1.6f + pulseSeed) * 0.05f;
            transform.localScale = baseLocalScale * bob;

            float hintEmission = state == VisibilityState.Hint ? 1.8f : 3.4f;
            float coreEmission = state == VisibilityState.Hint ? 2.6f : 4.8f;
            ApplyGlow(nodeRenderer, propertyBlock, state == VisibilityState.Hint ? hintColor : revealedColor, pulse, hintEmission, emissionTint);
            ApplyGlow(starCoreRenderer, corePropertyBlock, state == VisibilityState.Hint ? coreHintColor : coreRevealedColor, pulse, coreEmission, emissionTint);

            if (hintLight != null)
            {
                hintLight.intensity = (state == VisibilityState.Hint ? 0.55f : 1.05f) * pulse;
                hintLight.range = state == VisibilityState.Hint ? 2.4f : 3.4f;
            }
        }

        void ApplyCrystalShape()
        {
            if (!crystalShape)
            {
                return;
            }

            MeshFilter filter = GetComponent<MeshFilter>();
            if (filter == null)
            {
                filter = gameObject.AddComponent<MeshFilter>();
            }

            // Prefer crystal-looking cube (diamond via rotation) over soft sphere when no art mesh.
            if (filter.sharedMesh == null || GrowArtLibrary.NutrientMesh == null)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                filter.sharedMesh = cube.GetComponent<MeshFilter>().sharedMesh;
                Destroy(cube);

                transform.localRotation = Quaternion.Euler(35f, 45f, 20f);
            }
            else
            {
                transform.localRotation = Quaternion.Euler(25f, Random.Range(0f, 360f), 18f);
            }

            baseLocalScale = transform.localScale.sqrMagnitude > 0.0001f
                ? transform.localScale
                : baseLocalScale;
        }

        void EnsureRenderer()
        {
            if (nodeRenderer == null)
            {
                nodeRenderer = GetComponent<Renderer>();
            }

            if (nodeRenderer != null && nodeRenderer.sharedMaterial != null)
            {
                ConfigureTransparentGlow(nodeRenderer.sharedMaterial);
            }
        }

        void EnsureStarCore()
        {
            if (starCoreRenderer != null)
            {
                return;
            }

            Transform existing = transform.Find("StarCore");
            if (existing != null && existing.TryGetComponent(out starCoreRenderer))
            {
                return;
            }

            GameObject coreObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            coreObject.name = "StarCore";
            coreObject.transform.SetParent(transform, false);
            coreObject.transform.localScale = Vector3.one * 0.42f;
            coreObject.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);

            Collider collider = coreObject.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            starCoreRenderer = coreObject.GetComponent<Renderer>();
            if (starCoreRenderer.sharedMaterial != null)
            {
                ConfigureTransparentGlow(starCoreRenderer.sharedMaterial);
            }
        }

        void EnsureHintLight()
        {
            if (hintLight != null)
            {
                return;
            }

            hintLight = GetComponent<Light>();
            if (hintLight == null)
            {
                hintLight = gameObject.AddComponent<Light>();
            }

            hintLight.type = LightType.Point;
            hintLight.color = new Color(1f, 0.92f, 0.55f);
            hintLight.range = 3.2f;
            hintLight.intensity = 0.8f;
            hintLight.shadows = LightShadows.None;
            hintLight.enabled = false;
        }

        public void SetVisibility(VisibilityState newState)
        {
            if (state == VisibilityState.Collected)
            {
                return;
            }

            if (newState == VisibilityState.Hint && state == VisibilityState.Revealed)
            {
                return;
            }

            if ((int)newState > (int)state)
            {
                ApplyState(newState);
            }
        }

        public void Collect()
        {
            if (state != VisibilityState.Revealed)
            {
                return;
            }

            if (GrowthResourceManager.Instance != null)
            {
                GrowthResourceManager.Instance.AddNutrients(nutrientAmount, nutrientType);
            }

            GrowAudioDirector.Instance?.PlayNutrientCollect();
            GrowRunController.Instance?.NotifyNutrientCollected();
            GrowthPoints.Instance?.RegisterNutrientPickup();
            GrowGrowthVfx.Instance?.PlayNutrientCollect(transform.position, emissionTint);

            RetireCollected();
        }

        public void ConsumeByRival()
        {
            if (state == VisibilityState.Collected)
            {
                return;
            }

            RetireCollected();
        }

        void RetireCollected()
        {
            ApplyState(VisibilityState.Collected);
            NutrientField field = GetComponentInParent<NutrientField>();
            field?.NotifyNodeRemoved();
            // Free lights/meshes so deep AFK digs don't pile thousands of dead gems.
            Destroy(gameObject, 0.05f);
        }

        void ApplyState(VisibilityState newState)
        {
            state = newState;

            bool show = state != VisibilityState.Hidden && state != VisibilityState.Collected;
            if (nodeRenderer != null)
            {
                nodeRenderer.enabled = show;
            }

            if (starCoreRenderer != null)
            {
                starCoreRenderer.enabled = show;
            }

            if (!show)
            {
                if (hintLight != null)
                {
                    hintLight.enabled = false;
                }

                return;
            }

            bool hint = state == VisibilityState.Hint;
            ApplyGlow(nodeRenderer, propertyBlock, hint ? hintColor : revealedColor, 1f, hint ? 1.8f : 3.4f, emissionTint);
            ApplyGlow(starCoreRenderer, corePropertyBlock, hint ? coreHintColor : coreRevealedColor, 1f, hint ? 2.6f : 4.8f, emissionTint);

            if (hintLight != null)
            {
                hintLight.enabled = true;
                hintLight.intensity = hint ? 0.55f : 1.05f;
                hintLight.color = emissionTint;
            }
        }

        void ApplyGlow(Renderer renderer, MaterialPropertyBlock block, Color color, float pulse, float emissionStrength, Color emissionColor)
        {
            if (renderer == null || block == null)
            {
                return;
            }

            Color tinted = color;
            tinted.a *= Mathf.Clamp01(0.55f + pulse * 0.45f);

            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", tinted);
            block.SetColor("_CoreColor", Color.Lerp(Color.white, emissionColor, 0.35f));
            block.SetColor("_Color", tinted);
            block.SetColor("_EmissionColor", emissionColor * emissionStrength * pulse);
            block.SetFloat("_InternalGlow", 0.7f + pulse * 0.55f);
            block.SetFloat("_FresnelBoost", 1.2f + pulse * 0.6f);
            renderer.SetPropertyBlock(block);
        }

        void ApplyNutrientTint()
        {
            Color tint = FlowerSpeciesArt.GetNutrientColor(nutrientType);
            // Brighten toward crystal concept colors (gold / purple / green gems).
            emissionTint = Color.Lerp(tint, Color.white, 0.18f);
            hintColor = new Color(tint.r, tint.g, tint.b, 0.32f);
            revealedColor = new Color(tint.r, tint.g, tint.b, 0.55f);
            coreHintColor = new Color(tint.r, tint.g, tint.b, 0.72f);
            coreRevealedColor = new Color(
                Mathf.Min(1f, tint.r + 0.18f),
                Mathf.Min(1f, tint.g + 0.18f),
                Mathf.Min(1f, tint.b + 0.18f),
                0.92f);

            if (hintLight != null)
            {
                hintLight.color = emissionTint;
            }
        }

        static void ConfigureTransparentGlow(Material material)
        {
            if (material == null)
            {
                return;
            }

            // Crystal shader already handles transparency; only nudge URP Lit fallbacks.
            if (material.shader != null && material.shader.name.StartsWith("Grow/"))
            {
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                return;
            }

            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetFloat("_Smoothness", 0.95f);
            material.SetFloat("_Metallic", 0.15f);
            material.EnableKeyword("_EMISSION");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
    }
}