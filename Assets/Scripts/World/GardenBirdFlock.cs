using System.Collections;
using UnityEngine;

namespace Grow.World
{
    /// <summary>
    /// Occasionally sends a small flock of birds gliding past the neighborhood house.
    /// </summary>
    public class GardenBirdFlock : MonoBehaviour
    {
        [SerializeField] float minInterval = 38f;
        [SerializeField] float maxInterval = 82f;
        [SerializeField] float flightDuration = 9f;
        [SerializeField] int birdsPerFlock = 3;

        Vector3 flockCenter;
        float pathRadius;
        float heightBoost;
        Material birdMaterial;
        float timer;
        bool flying;

        public void Configure(Vector3 localCenter, float scale, Material material)
        {
            float scaleFactor = scale / 4.5f;
            flockCenter = localCenter + new Vector3(0f, 7.5f * scaleFactor, 0f);
            pathRadius = 16f * scaleFactor;
            heightBoost = 3.5f * scaleFactor;
            birdMaterial = material;
            timer = Random.Range(12f, 28f);
        }

        void Update()
        {
            if (flying)
            {
                return;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                StartCoroutine(FlyFlockOnce());
                timer = Random.Range(minInterval, maxInterval);
            }
        }

        IEnumerator FlyFlockOnce()
        {
            flying = true;

            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector3 start = flockCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * pathRadius;
            Vector3 end = flockCenter - new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * pathRadius;
            float yaw = Mathf.Atan2(end.x - start.x, end.z - start.z) * Mathf.Rad2Deg;

            GameObject flockRoot = new("BirdFlock");
            flockRoot.transform.SetParent(transform, false);

            Transform[] birds = new Transform[birdsPerFlock];
            Vector3[] offsets =
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(-0.22f, 0.05f, -0.18f),
                new Vector3(0.22f, 0.03f, -0.18f),
            };

            for (int i = 0; i < birdsPerFlock; i++)
            {
                GameObject bird = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bird.name = $"Bird_{i}";
                bird.transform.SetParent(flockRoot.transform, false);
                bird.transform.localScale = new Vector3(0.14f, 0.05f, 0.22f);
                bird.transform.localPosition = offsets[i % offsets.Length];

                Collider collider = bird.GetComponent<Collider>();
                if (collider != null)
                {
                    Destroy(collider);
                }

                Renderer renderer = bird.GetComponent<Renderer>();
                if (renderer != null && birdMaterial != null)
                {
                    renderer.sharedMaterial = birdMaterial;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }

                birds[i] = bird.transform;
            }

            float elapsed = 0f;
            while (elapsed < flightDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flightDuration);
                float arc = Mathf.Sin(t * Mathf.PI) * heightBoost;
                Vector3 pos = Vector3.Lerp(start, end, t) + Vector3.up * arc;
                flockRoot.transform.localPosition = pos;
                flockRoot.transform.localRotation = Quaternion.Euler(
                    Mathf.Sin(t * Mathf.PI * 4f) * 6f,
                    yaw,
                    0f);

                float wing = Mathf.Sin(Time.time * 18f) * 12f;
                for (int i = 0; i < birds.Length; i++)
                {
                    if (birds[i] == null)
                    {
                        continue;
                    }

                    birds[i].localRotation = Quaternion.Euler(wing, 0f, 0f);
                }

                yield return null;
            }

            Destroy(flockRoot);
            flying = false;
        }
    }
}