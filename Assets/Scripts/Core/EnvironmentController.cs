using System;
using Grow.CameraSystem;
using Grow.Plant;
using Grow.World;
using UnityEngine;

namespace Grow.Core
{
    public enum WeatherState
    {
        Clear,
        Cloudy,
        Rain
    }

    public class EnvironmentController : MonoBehaviour
    {
        [Header("Opening weather")]
        [SerializeField] bool randomizeOpeningWeather = true;
        [SerializeField] float rainWaterBonus = 2.8f;
        [SerializeField] float wetSoilMoisture = 0.38f;
        [SerializeField] float drySoilMoisture = 0.1f;

        [Header("Weather cycle")]
        [SerializeField] bool useWeatherCycle = true;
        [SerializeField] float weatherRollInterval = 20f;
        [SerializeField] float weatherRollJitter = 4f;
        [SerializeField, Range(0f, 1f)] float rainRollChance = 0.28f;
        [SerializeField, Range(0f, 1f)] float cloudyRollChance = 0.46f;

        [Header("Sunlight modifiers")]
        [SerializeField] float baseAmbientSunlight = 0.52f;
        [SerializeField, Range(0f, 1f)] float clearSunlightFactor = 0.92f;
        [SerializeField, Range(0f, 1f)] float cloudySunlightFactor = 0.48f;
        [SerializeField, Range(0f, 1f)] float rainSunlightFactor = 0.22f;

        [Header("Wind")]
        [SerializeField] float baseWindSpeed = 4.5f;
        [SerializeField] float windVariation = 3f;
        [SerializeField] float windChangeSpeed = 0.08f;

        [Header("Rain visuals")]
        [SerializeField] int rainParticleCount = 500;
        [SerializeField] float rainAreaSize = 22f;
        [SerializeField] float rainHeight = 14f;
        [SerializeField] float groundCollisionHeight = 0.05f;
        [SerializeField] Color rainColor = new(0.55f, 0.78f, 1f, 0.72f);
        [SerializeField] Color rainColorDim = new(0.45f, 0.68f, 0.95f, 0.35f);

        [SerializeField] PlantCore plant;

        GrowthResourceManager resources;
        DayNightCycle dayNight;
        ParticleSystem rainParticles;
        Transform rainTransform;
        CameraModeController cameraMode;
        float weatherTimer;
        WeatherState weather = WeatherState.Cloudy;
        float windTime;

        public WeatherState Weather => weather;
        public bool IsRaining => weather == WeatherState.Rain;
        public bool IsCloudy => weather == WeatherState.Cloudy;
        public float SunlightWeatherFactor => weather switch
        {
            WeatherState.Rain => rainSunlightFactor,
            WeatherState.Cloudy => cloudySunlightFactor,
            _ => clearSunlightFactor
        };
        public float RainTimeRemaining => IsRaining ? weatherTimer : 0f;
        public event Action<bool> WeatherChanged;
        public float WindSpeed { get; private set; }
        public float WindFactor => Mathf.Clamp01(WindSpeed / 10f);

        void Awake()
        {
            resources = GetComponent<GrowthResourceManager>();
            if (resources == null)
            {
                resources = FindFirstObjectByType<GrowthResourceManager>();
            }

            if (plant == null)
            {
                plant = FindFirstObjectByType<PlantCore>();
            }

            dayNight = FindFirstObjectByType<DayNightCycle>();
            cameraMode = FindFirstObjectByType<CameraModeController>();

            weather = randomizeOpeningWeather ? RollOpeningWeather() : WeatherState.Cloudy;
            weatherTimer = RollWeatherInterval();
            WindSpeed = baseWindSpeed;
            CreateRainGroundCollider();
            CreateRainVisuals();
            resources?.ApplyOpeningLevels(IsRaining, randomize: randomizeOpeningWeather);
            ApplyWeatherState(notify: false);
        }

        void Update()
        {
            windTime += Time.deltaTime * windChangeSpeed;
            float noise = Mathf.PerlinNoise(windTime, 0.35f);
            WindSpeed = baseWindSpeed + (noise - 0.5f) * 2f * windVariation;
            resources?.SetWindFactor(WindFactor);
            if (cameraMode == null)
            {
                cameraMode = FindFirstObjectByType<CameraModeController>();
            }

            UpdateAmbientSunlight();
            UpdateRainPosition();
            UpdateRainVelocity();
            UpdateRainVisibility();
            UpdateWeatherCycle();
        }

        void UpdateRainVelocity()
        {
            if (rainParticles == null || !IsRaining)
            {
                return;
            }

            var velocity = rainParticles.velocityOverLifetime;
            velocity.x = WindSpeed * 0.12f;
            velocity.y = -5.5f - WindFactor * 1.4f;
        }

        void UpdateAmbientSunlight()
        {
            if (resources == null)
            {
                return;
            }

            float dayFactor = dayNight != null ? dayNight.SunElevation01 : 1f;
            // Night still gives a dim ambient glow so the bar doesn't freefall to zero.
            float dayRecharge = dayFactor > 0.05f
                ? Mathf.Pow(dayFactor, 0.35f)
                : Mathf.Lerp(0.22f, 0.05f, Mathf.InverseLerp(0.05f, 0f, dayFactor));
            float ambient = baseAmbientSunlight * dayRecharge * SunlightWeatherFactor;
            resources.SetAmbientSunlightIncome(ambient);
        }

        void UpdateWeatherCycle()
        {
            if (!useWeatherCycle)
            {
                return;
            }

            weatherTimer -= Time.deltaTime;
            if (weatherTimer > 0f)
            {
                return;
            }

            weather = RollNextWeather();
            weatherTimer = RollWeatherInterval();
            ApplyWeatherState();
        }

        WeatherState RollOpeningWeather()
        {
            float roll = UnityEngine.Random.value;
            if (roll < rainRollChance)
            {
                return WeatherState.Rain;
            }

            if (roll < rainRollChance + cloudyRollChance)
            {
                return WeatherState.Cloudy;
            }

            return WeatherState.Clear;
        }

        WeatherState RollNextWeather()
        {
            float roll = UnityEngine.Random.value;
            if (roll < rainRollChance)
            {
                return WeatherState.Rain;
            }

            if (roll < rainRollChance + cloudyRollChance)
            {
                return WeatherState.Cloudy;
            }

            return WeatherState.Clear;
        }

        float RollWeatherInterval()
        {
            return Mathf.Max(8f, weatherRollInterval + UnityEngine.Random.Range(-weatherRollJitter, weatherRollJitter));
        }

        void UpdateRainPosition()
        {
            if (rainTransform == null)
            {
                return;
            }

            Vector3 anchor = plant != null && plant.isActiveAndEnabled
                ? plant.transform.position
                : Vector3.zero;
            rainTransform.position = new Vector3(anchor.x, rainHeight, anchor.z);
        }

        bool ShouldShowRainVisuals()
        {
            if (!IsRaining)
            {
                return false;
            }

            if (cameraMode == null)
            {
                return true;
            }

            if (cameraMode.IsPlacementMode)
            {
                return true;
            }

            return cameraMode.ViewMode == CameraViewMode.Surface;
        }

        void UpdateRainVisibility()
        {
            if (rainTransform == null)
            {
                return;
            }

            bool showRain = ShouldShowRainVisuals();
            if (rainTransform.gameObject.activeSelf != showRain)
            {
                rainTransform.gameObject.SetActive(showRain);
            }

            if (rainParticles == null)
            {
                return;
            }

            if (showRain)
            {
                if (!rainParticles.isPlaying)
                {
                    rainParticles.Play();
                }
            }
            else
            {
                if (rainParticles.isPlaying)
                {
                    rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        void ApplyWeatherState(bool notify = true)
        {
            if (resources != null)
            {
                resources.SetSoilMoistureRate(IsRaining ? wetSoilMoisture : drySoilMoisture);
                resources.SetWaterRegenBonus(IsRaining ? rainWaterBonus : 0f);
            }

            UpdateRainVisibility();

            if (notify)
            {
                WeatherChanged?.Invoke(IsRaining);
            }
        }

        void CreateRainGroundCollider()
        {
            GameObject existing = GameObject.Find("RainGroundCollider");
            if (existing != null)
            {
                return;
            }

            GameObject colliderPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            colliderPlane.name = "RainGroundCollider";
            colliderPlane.transform.position = new Vector3(0f, groundCollisionHeight, 0f);
            colliderPlane.transform.localScale = new Vector3(6f, 1f, 6f);

            Renderer renderer = colliderPlane.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.enabled = false;
            }
        }

        void CreateRainVisuals()
        {
            GameObject existingRain = GameObject.Find("Rain");
            if (existingRain != null)
            {
                Destroy(existingRain);
            }

            GameObject rainObject = new("Rain");
            rainObject.transform.SetParent(null);
            rainTransform = rainObject.transform;
            rainTransform.position = new Vector3(0f, rainHeight, 0f);
            rainTransform.rotation = Quaternion.identity;

            rainParticles = rainObject.AddComponent<ParticleSystem>();
            var main = rainParticles.main;
            main.loop = true;
            main.startLifetime = 2.4f;
            main.startSpeed = 0f;
            // Soft round droplets (not long "fries").
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.11f);
            main.startSize3D = false;
            main.maxParticles = rainParticleCount;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            main.startColor = rainColor;

            var emission = rainParticles.emission;
            emission.rateOverTime = rainParticleCount * 0.28f;

            var colorOverLifetime = rainParticles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient gradient = new();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(rainColor, 0f),
                    new GradientColorKey(rainColor, 0.75f),
                    new GradientColorKey(rainColorDim, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(rainColor.a, 0f),
                    new GradientAlphaKey(rainColor.a * 0.85f, 0.7f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = gradient;

            var shape = rainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(rainAreaSize, 0.05f, rainAreaSize);

            var velocity = rainParticles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = -5.2f;

            var sizeOverLifetime = rainParticles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.65f));

            var collision = rainParticles.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.lifetimeLoss = 1f;
            collision.radiusScale = 0.9f;
            collision.collidesWith = ~0;

            var renderer = rainParticles.GetComponent<ParticleSystemRenderer>();
            // Billboard spheres read as soft drops; stretch was the "french fry" look.
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.lengthScale = 1f;
            renderer.velocityScale = 0f;
            Material rainMaterial = CreateRainMaterial();
            if (rainMaterial != null)
            {
                rainMaterial.SetColor("_BaseColor", rainColor);
                renderer.material = rainMaterial;
            }

            if (IsRaining)
            {
                rainParticles.Play();
            }
        }

        static Material CreateRainMaterial()
        {
            Material material = GrowShaderLibrary.CreateParticlesUnlitMaterial("GrowRain");
            if (material == null)
            {
                material = GrowShaderLibrary.CreateUnlitMaterial("GrowRainFallback");
            }

            if (material == null)
            {
                return null;
            }
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return material;
        }
    }
}