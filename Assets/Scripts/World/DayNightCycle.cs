using System.Collections.Generic;
using Grow.CameraSystem;
using Grow.Core;
using Grow.Plant;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.World
{
    public class DayNightCycle : MonoBehaviour
    {
        [Header("Cycle")]
        [SerializeField] float dayLengthSeconds = 90f;
        [SerializeField] float startTimeOfDay = 0.32f;

        [Header("Sky")]
        [SerializeField] float skyRadius = 175f;
        // Warmer concept-art sky (golden hour friendly).
        [SerializeField] Color dayZenith = new(0.28f, 0.52f, 0.82f);
        [SerializeField] Color dayHorizon = new(0.72f, 0.82f, 0.92f);
        [SerializeField] Color nightZenith = new(0.04f, 0.06f, 0.14f);
        [SerializeField] Color nightHorizon = new(0.1f, 0.12f, 0.2f);
        [SerializeField] Color sunsetTint = new(1f, 0.58f, 0.32f);
        [SerializeField] Color overcastTint = new(0.55f, 0.58f, 0.62f);

        [Header("Clouds")]
        [SerializeField] int cloudClusterCount = 9;
        [SerializeField] float cloudAltitude = 42f;
        [SerializeField] float cloudOrbitRadius = 72f;
        [SerializeField] float cloudDriftSpeed = 1.1f;
        [SerializeField] float cloudScaleMultiplier = 1.75f;
        [SerializeField] Color cloudColorDay = new(0.94f, 0.96f, 0.99f, 0.62f);
        [SerializeField] Color cloudColorOvercast = new(0.62f, 0.66f, 0.72f, 0.78f);
        [SerializeField] Color cloudColorNight = new(0.2f, 0.24f, 0.32f, 0.44f);

        [Header("Celestial bodies")]
        [SerializeField] float sunOrbitRadius = 115f;
        [SerializeField] float sunVisualScale = 10.5f;
        [SerializeField] float moonVisualScale = 7.2f;
        [SerializeField] float celestialGlowScale = 1.55f;
        [SerializeField] float maxSunIntensity = 1.15f;
        [SerializeField] float maxMoonIntensity = 0.22f;

        [Header("Underground atmosphere")]
        // Darker brown dirt cavern.
        [SerializeField] Color undergroundFogColor = new(0.2f, 0.12f, 0.07f);
        [SerializeField] float undergroundFogDensity = 0.034f;
        [SerializeField] Color undergroundAmbient = new(0.32f, 0.22f, 0.14f);

        [Header("Surface atmosphere")]
        [SerializeField] float surfaceFogDensity = 0.009f;
        [SerializeField] Color surfaceFogColor = new(0.44f, 0.52f, 0.46f);

        [SerializeField] PlantCore plant;

        Transform skyRoot;
        Transform cloudRoot;
        Transform sunVisual;
        Transform moonVisual;
        Light sunLight;
        Light moonLight;
        Material skyMaterial;
        Material cloudMaterial;
        Texture2D skyGradient;
        readonly List<CloudCluster> cloudClusters = new();
        CameraModeController cameraMode;
        SeedPlacementController seedPlacement;
        EnvironmentController environment;

        float timeOfDay;
        float cloudDriftAngle;

        struct CloudCluster
        {
            public Transform Root;
            public Renderer[] Renderers;
            public float OrbitAngle;
            public float BobPhase;
        }

        public float TimeOfDay => timeOfDay;
        public float SunElevation01 => Mathf.Clamp01(GetSunElevation());

        /// <summary>World-space direction sunlight travels (sky toward ground).</summary>
        public Vector3 GetSunlightDirection(Vector3 worldPosition)
        {
            if (sunLight != null && sunLight.enabled && sunLight.transform.forward.sqrMagnitude > 0.01f)
            {
                return sunLight.transform.forward.normalized;
            }

            Vector3 anchor = GetWorldAnchor();
            Vector3 sunOffset = GetCelestialOffset(sunOrbitRadius);
            Vector3 toGround = (anchor - (anchor + sunOffset)).normalized;
            if (toGround.sqrMagnitude < 0.01f)
            {
                return Vector3.down;
            }

            return toGround;
        }

        public Vector3 GetGroundShadowDirection(Vector3 worldPosition)
        {
            Vector3 lightDir = GetSunlightDirection(worldPosition);
            Vector3 shadow = new Vector3(-lightDir.x, 0f, -lightDir.z);
            if (shadow.sqrMagnitude < 0.0001f)
            {
                return Vector3.forward;
            }

            return shadow.normalized;
        }

        void Awake()
        {
            if (plant == null)
            {
                plant = FindFirstObjectByType<PlantCore>();
            }

            cameraMode = FindFirstObjectByType<CameraModeController>();
            seedPlacement = FindFirstObjectByType<SeedPlacementController>();
            environment = FindFirstObjectByType<EnvironmentController>();
            timeOfDay = Mathf.Repeat(startTimeOfDay, 1f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;

            CreateSkyDome();
            CreateClouds();
            SetupLights();
            CreateCelestialBodies();
            ApplyAtmosphere();
        }

        void Update()
        {
            AdvanceTime();
            UpdateAnchorPosition();
            UpdateSunAndMoon();
            UpdateSkyGradient();
            UpdateClouds();
            ApplyAtmosphere();
        }

        void AdvanceTime()
        {
            if (dayLengthSeconds <= 0f)
            {
                return;
            }

            timeOfDay = Mathf.Repeat(timeOfDay + Time.deltaTime / dayLengthSeconds, 1f);
        }

        void UpdateAnchorPosition()
        {
            Vector3 anchor = GetWorldAnchor();
            if (skyRoot != null)
            {
                skyRoot.position = anchor;
            }
        }

        Vector3 GetWorldAnchor()
        {
            if (plant != null && plant.isActiveAndEnabled)
            {
                return plant.transform.position;
            }

            PlayerPlantRegistry registry = PlayerPlantRegistry.Instance;
            if (registry != null && registry.Plants.Count > 0)
            {
                return registry.GardenAnchor;
            }

            if (seedPlacement != null && seedPlacement.AwaitingPlacement)
            {
                return Vector3.zero;
            }

            return Vector3.zero;
        }

        float GetSunOrbitAngle()
        {
            return (timeOfDay - 0.25f) * 360f;
        }

        float GetSunElevation()
        {
            float radians = GetSunOrbitAngle() * Mathf.Deg2Rad;
            return Mathf.Sin(radians);
        }

        Vector3 GetCelestialOffset(float radius)
        {
            float radians = GetSunOrbitAngle() * Mathf.Deg2Rad;
            float tilt = 22f * Mathf.Deg2Rad;
            return new Vector3(
                Mathf.Cos(radians) * radius * Mathf.Cos(tilt),
                Mathf.Sin(radians) * radius,
                Mathf.Cos(radians) * radius * Mathf.Sin(tilt));
        }

        void UpdateSunAndMoon()
        {
            Vector3 anchor = GetWorldAnchor();
            float elevation = GetSunElevation();
            Vector3 sunOffset = GetCelestialOffset(sunOrbitRadius);
            Vector3 sunPosition = anchor + sunOffset;
            Vector3 moonPosition = anchor - sunOffset;

            if (sunLight != null)
            {
                sunLight.transform.position = sunPosition;
                sunLight.transform.LookAt(anchor);
                sunLight.intensity = Mathf.Clamp01(elevation) * maxSunIntensity + 0.03f;
                sunLight.enabled = elevation > -0.08f;
            }

            if (moonLight != null)
            {
                moonLight.transform.position = moonPosition;
                moonLight.transform.LookAt(anchor);
                moonLight.intensity = Mathf.Clamp01(-elevation) * maxMoonIntensity;
                moonLight.enabled = elevation < 0.08f;
            }

            if (sunVisual != null)
            {
                sunVisual.position = sunPosition;
                bool visible = elevation > -0.05f;
                sunVisual.gameObject.SetActive(visible);
                if (visible)
                {
                    sunVisual.LookAt(anchor);
                }
            }

            if (moonVisual != null)
            {
                moonVisual.position = moonPosition;
                bool visible = elevation < 0.05f;
                moonVisual.gameObject.SetActive(visible);
                if (visible)
                {
                    moonVisual.LookAt(anchor);
                }
            }
        }

        void UpdateSkyGradient()
        {
            if (skyGradient == null)
            {
                return;
            }

            float elevation = GetSunElevation();
            float dayBlend = Mathf.Clamp01(elevation * 1.35f + 0.12f);
            float sunsetBlend = Mathf.Clamp01(1f - Mathf.Abs(elevation) * 3.2f) * Mathf.Clamp01(0.55f - Mathf.Abs(timeOfDay - 0.25f) * 4f)
                + Mathf.Clamp01(1f - Mathf.Abs(elevation) * 3.2f) * Mathf.Clamp01(0.55f - Mathf.Abs(timeOfDay - 0.75f) * 4f);
            float overcastBlend = environment != null && (environment.IsRaining || environment.IsCloudy) ? 0.72f : 0.18f;

            for (int y = 0; y < skyGradient.height; y++)
            {
                float t = y / (float)(skyGradient.height - 1);
                Color zenith = Color.Lerp(nightZenith, dayZenith, dayBlend);
                Color horizon = Color.Lerp(nightHorizon, dayHorizon, dayBlend);
                Color color = Color.Lerp(horizon, zenith, Mathf.Pow(t, 0.5f));
                color = Color.Lerp(color, sunsetTint, sunsetBlend * (1f - t) * 0.55f);
                color = Color.Lerp(color, overcastTint, overcastBlend * Mathf.Lerp(0.35f, 1f, t));
                skyGradient.SetPixel(0, y, color);
            }

            skyGradient.Apply();
        }

        void ApplyAtmosphere()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            bool placement = (cameraMode != null && cameraMode.IsPlacementMode)
                || (seedPlacement != null && seedPlacement.AwaitingPlacement);
            bool underground = !placement && cameraMode != null && cameraMode.ViewMode == CameraViewMode.Underground;

            if (underground)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = undergroundFogColor;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogDensity = undergroundFogDensity;
                RenderSettings.fogColor = undergroundFogColor;
                RenderSettings.ambientLight = undergroundAmbient;
                SetSkyVisible(false, showClouds: false);
                if (sunLight != null)
                {
                    sunLight.enabled = true;
                    // Dim warm fill — soil stays dark brown, particles still catch light.
                    sunLight.intensity = 0.12f;
                    sunLight.color = new Color(1f, 0.84f, 0.65f);
                }

                if (moonLight != null)
                {
                    moonLight.enabled = false;
                }

                return;
            }

            Color horizon = SampleSkyHorizonColor();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = horizon;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = placement ? 0.002f : surfaceFogDensity;
            RenderSettings.fogColor = Color.Lerp(surfaceFogColor, horizon, 0.65f);
            Color ambient = Color.Lerp(horizon, dayZenith, 0.35f);
            Color foliageAmbient = new(0.34f, 0.44f, 0.32f);
            float nightBias = 1f - SunElevation01;
            ambient = Color.Lerp(ambient, foliageAmbient, nightBias * 0.38f);
            RenderSettings.ambientLight = ambient * (0.45f + SunElevation01 * 0.35f);
            SetSkyVisible(true, showClouds: true);
        }

        Color SampleSkyHorizonColor()
        {
            if (skyGradient == null)
            {
                return dayHorizon;
            }

            return skyGradient.GetPixel(0, 0);
        }

        void SetSkyVisible(bool visible, bool showClouds)
        {
            if (skyRoot != null)
            {
                skyRoot.gameObject.SetActive(visible);
            }

            if (cloudRoot != null)
            {
                cloudRoot.gameObject.SetActive(visible && showClouds);
            }

            if (sunVisual != null && visible)
            {
                sunVisual.gameObject.SetActive(GetSunElevation() > -0.05f);
            }
            else if (sunVisual != null)
            {
                sunVisual.gameObject.SetActive(false);
            }

            if (moonVisual != null && visible)
            {
                moonVisual.gameObject.SetActive(GetSunElevation() < 0.05f);
            }
            else if (moonVisual != null)
            {
                moonVisual.gameObject.SetActive(false);
            }
        }

        void CreateClouds()
        {
            cloudMaterial = CreateCloudMaterial();
            cloudRoot = new GameObject("CloudLayer").transform;
            cloudRoot.SetParent(skyRoot, false);

            for (int i = 0; i < cloudClusterCount; i++)
            {
                float orbitAngle = i * (360f / cloudClusterCount) + Random.Range(-14f, 14f);
                float radius = cloudOrbitRadius + Random.Range(-10f, 14f);
                float altitude = cloudAltitude + Random.Range(-6f, 8f);
                cloudClusters.Add(CreateCloudCluster(orbitAngle, radius, altitude));
            }
        }

        CloudCluster CreateCloudCluster(float orbitAngle, float radius, float altitude)
        {
            GameObject cluster = new($"Cloud_{orbitAngle:0}");
            cluster.transform.SetParent(cloudRoot, false);

            int puffCount = Random.Range(3, 6);
            var renderers = new List<Renderer>(puffCount);
            for (int i = 0; i < puffCount; i++)
            {
                GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name = $"Puff_{i}";
                puff.transform.SetParent(cluster.transform, false);
                float scale = cloudScaleMultiplier;
                puff.transform.localPosition = new Vector3(
                    Random.Range(-7f, 7f) * scale,
                    Random.Range(-1.6f, 2.1f) * scale,
                    Random.Range(-3.5f, 3.5f) * scale);
                puff.transform.localScale = new Vector3(
                    Random.Range(10f, 18f) * scale,
                    Random.Range(1.6f, 3.2f) * scale,
                    Random.Range(5f, 9f) * scale);

                Collider collider = puff.GetComponent<Collider>();
                if (collider != null)
                {
                    Destroy(collider);
                }

                Renderer renderer = puff.GetComponent<Renderer>();
                if (cloudMaterial != null)
                {
                    renderer.sharedMaterial = cloudMaterial;
                }

                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderers.Add(renderer);
            }

            float radians = orbitAngle * Mathf.Deg2Rad;
            cluster.transform.localPosition = new Vector3(
                Mathf.Cos(radians) * radius,
                altitude,
                Mathf.Sin(radians) * radius);

            return new CloudCluster
            {
                Root = cluster.transform,
                Renderers = renderers.ToArray(),
                OrbitAngle = orbitAngle,
                BobPhase = Random.Range(0f, Mathf.PI * 2f)
            };
        }

        void UpdateClouds()
        {
            if (cloudRoot == null || cloudClusters.Count == 0)
            {
                return;
            }

            cloudDriftAngle += Time.deltaTime * cloudDriftSpeed;
            float dayBlend = SunElevation01;
            bool raining = environment != null && environment.IsRaining;
            Color cloudColor = Color.Lerp(cloudColorNight, cloudColorDay, dayBlend);
            if (raining)
            {
                cloudColor = Color.Lerp(cloudColor, cloudColorOvercast, 0.82f);
            }

            if (cloudMaterial != null)
            {
                cloudMaterial.SetColor("_BaseColor", cloudColor);
            }

            for (int i = 0; i < cloudClusters.Count; i++)
            {
                CloudCluster cluster = cloudClusters[i];
                if (cluster.Root == null)
                {
                    continue;
                }

                float angle = cluster.OrbitAngle + cloudDriftAngle + i * 4f;
                float radians = angle * Mathf.Deg2Rad;
                float bob = Mathf.Sin(Time.time * 0.2f + cluster.BobPhase) * 0.8f;
                float radius = cloudOrbitRadius + Mathf.Sin(cluster.BobPhase + Time.time * 0.11f) * 6f;
                cluster.Root.localPosition = new Vector3(
                    Mathf.Cos(radians) * radius,
                    cloudAltitude + bob,
                    Mathf.Sin(radians) * radius);
            }
        }

        static Material CreateCloudMaterial()
        {
            Material material = GrowShaderLibrary.CreateUnlitMaterial("GrowClouds");
            if (material == null)
            {
                return null;
            }
            material.SetColor("_BaseColor", new Color(0.92f, 0.94f, 0.97f, 0.52f));
            material.SetFloat("_Surface", 1f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = (int)RenderQueue.Transparent + 10;
            return material;
        }

        void CreateSkyDome()
        {
            skyRoot = new GameObject("SkyDome").transform;
            skyRoot.SetParent(transform, false);

            GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "SkySphere";
            dome.transform.SetParent(skyRoot, false);
            dome.transform.localScale = Vector3.one * skyRadius * 2f;

            Collider collider = dome.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            skyGradient = new Texture2D(1, 128, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            skyMaterial = GrowShaderLibrary.CreateUnlitMaterial("GrowSky");
            if (skyMaterial == null)
            {
                return;
            }
            skyMaterial.SetTexture("_BaseMap", skyGradient);
            skyMaterial.SetColor("_BaseColor", Color.white);
            skyMaterial.SetInt("_Cull", (int)CullMode.Front);
            skyMaterial.SetInt("_ZWrite", 0);
            skyMaterial.renderQueue = (int)RenderQueue.Background;

            Renderer renderer = dome.GetComponent<Renderer>();
            renderer.sharedMaterial = skyMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void SetupLights()
        {
            sunLight = FindOrCreateLight("Sun", LightType.Directional, new Color(1f, 0.96f, 0.86f));
            moonLight = FindOrCreateLight("Moon", LightType.Directional, new Color(0.72f, 0.82f, 1f));
            moonLight.shadows = LightShadows.None;
        }

        Light FindOrCreateLight(string lightName, LightType type, Color color)
        {
            GameObject existing = GameObject.Find(lightName);
            Light light;
            if (existing != null && existing.TryGetComponent(out light))
            {
                light.type = type;
                light.color = color;
                return light;
            }

            GameObject lightObject = new(lightName);
            light = lightObject.AddComponent<Light>();
            light.type = type;
            light.color = color;
            return light;
        }

        void CreateCelestialBodies()
        {
            sunVisual = CreateCelestialBody(
                "SunVisual",
                new Color(1f, 0.95f, 0.55f),
                new Color(1f, 0.82f, 0.2f),
                sunVisualScale);

            moonVisual = CreateCelestialBody(
                "MoonVisual",
                new Color(0.88f, 0.92f, 1f),
                new Color(0.45f, 0.55f, 0.85f),
                moonVisualScale);
        }

        Transform CreateCelestialBody(string name, Color baseColor, Color emission, float scale)
        {
            GameObject host = new(name);
            host.transform.SetParent(transform, false);

            GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.name = name + "Glow";
            glow.transform.SetParent(host.transform, false);
            glow.transform.localScale = Vector3.one * scale * celestialGlowScale;
            DestroyCollider(glow);

            Material glowMaterial = GrowShaderLibrary.CreateUnlitMaterial(name + "Glow");
            if (glowMaterial != null)
            {
                Color glowColor = Color.Lerp(baseColor, emission, 0.55f);
                glowColor.a = name.Contains("Moon") ? 0.22f : 0.34f;
                glowMaterial.SetColor("_BaseColor", glowColor);
                ConfigureCelestialGlowMaterial(glowMaterial);
                glow.GetComponent<Renderer>().sharedMaterial = glowMaterial;
            }

            glow.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            glow.GetComponent<Renderer>().receiveShadows = false;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = name + "Core";
            body.transform.SetParent(host.transform, false);
            body.transform.localScale = Vector3.one * scale;
            DestroyCollider(body);

            Material material = GrowShaderLibrary.CreateLitMaterial(name);
            if (material != null)
            {
                material.SetColor("_BaseColor", baseColor);
                material.SetColor("_EmissionColor", emission * 1.35f);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                body.GetComponent<Renderer>().sharedMaterial = material;
            }

            body.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            body.GetComponent<Renderer>().receiveShadows = false;

            if (name.Contains("Moon"))
            {
                AddMoonCraters(host.transform, scale);
            }
            else
            {
                AddSunRays(host.transform, scale);
            }

            return host.transform;
        }

        static void DestroyCollider(GameObject obj)
        {
            Collider collider = obj.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }
        }

        static void ConfigureCelestialGlowMaterial(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        void AddSunRays(Transform parent, float scale)
        {
            Material rayMaterial = GrowShaderLibrary.CreateUnlitMaterial("GrowSunRays");
            if (rayMaterial == null)
            {
                return;
            }

            rayMaterial.SetColor("_BaseColor", new Color(1f, 0.92f, 0.45f, 0.42f));
            ConfigureCelestialGlowMaterial(rayMaterial);

            for (int i = 0; i < 8; i++)
            {
                GameObject ray = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ray.name = $"SunRay_{i}";
                ray.transform.SetParent(parent, false);
                ray.transform.localRotation = Quaternion.Euler(0f, i * 45f, 0f);
                ray.transform.localPosition = Vector3.forward * scale * 0.42f;
                ray.transform.localScale = new Vector3(scale * 0.08f, scale * 0.08f, scale * 0.75f);
                DestroyCollider(ray);
                Renderer renderer = ray.GetComponent<Renderer>();
                renderer.sharedMaterial = rayMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        void AddMoonCraters(Transform parent, float scale)
        {
            Material craterMaterial = GrowShaderLibrary.CreateLitMaterial("GrowMoonCrater");
            if (craterMaterial == null)
            {
                return;
            }

            craterMaterial.SetColor("_BaseColor", new Color(0.62f, 0.68f, 0.82f));
            craterMaterial.SetColor("_EmissionColor", new Color(0.18f, 0.22f, 0.32f));
            craterMaterial.EnableKeyword("_EMISSION");

            Vector3[] craterOffsets =
            {
                new(-0.18f, 0.12f, 0.42f),
                new(0.22f, -0.08f, 0.38f),
                new(-0.05f, -0.2f, 0.44f),
            };

            float[] craterSizes = { 0.18f, 0.14f, 0.11f };
            for (int i = 0; i < craterOffsets.Length; i++)
            {
                GameObject crater = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crater.name = $"MoonCrater_{i}";
                crater.transform.SetParent(parent, false);
                crater.transform.localPosition = craterOffsets[i] * scale;
                crater.transform.localScale = Vector3.one * craterSizes[i] * scale;
                DestroyCollider(crater);
                Renderer renderer = crater.GetComponent<Renderer>();
                renderer.sharedMaterial = craterMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
    }
}