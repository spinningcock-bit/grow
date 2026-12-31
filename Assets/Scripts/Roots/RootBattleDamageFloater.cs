using Grow.CameraSystem;
using Grow.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Grow.Roots
{
    /// <summary>
    /// Floating damage number at a root-hit contact.
    /// Red = damage to the enemy; white = damage to the player.
    /// </summary>
    public class RootBattleDamageFloater : MonoBehaviour
    {
        [SerializeField] float lifetime = 1.05f;
        [SerializeField] float riseSpeed = 0.7f;

        Text label;
        Outline outline;
        Shadow shadow;
        float age;
        Color baseColor;
        Vector3 worldPos;
        Camera cam;
        bool damageToPlayer;
        float sparkPhase;

        public static void Spawn(Vector3 worldPosition, int amount, bool damageToPlayer)
        {
            Canvas canvas = GrowGameplayCanvas.GetCanvas();
            if (canvas == null)
            {
                return;
            }

            GameObject go = new("RootDmg");
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetAsLastSibling();
            RootBattleDamageFloater floater = go.AddComponent<RootBattleDamageFloater>();
            floater.Init(worldPosition, amount.ToString(), damageToPlayer, false);
        }

        public static void SpawnMiss(Vector3 worldPosition)
        {
            Canvas canvas = GrowGameplayCanvas.GetCanvas();
            if (canvas == null)
            {
                return;
            }

            GameObject go = new("RootMiss");
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetAsLastSibling();
            RootBattleDamageFloater floater = go.AddComponent<RootBattleDamageFloater>();
            floater.Init(worldPosition, "MISS", false, true);
        }

        void Init(Vector3 world, string textValue, bool toPlayer, bool isMiss)
        {
            damageToPlayer = toPlayer;
            worldPos = world;
            age = 0f;
            sparkPhase = Random.Range(0f, Mathf.PI * 2f);

            CameraModeController mode = FindFirstObjectByType<CameraModeController>();
            cam = mode != null && mode.ActiveCamera != null ? mode.ActiveCamera : Camera.main;

            RectTransform rect = gameObject.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(160f, 64f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            label = gameObject.AddComponent<Text>();
            label.font = GrowUiChrome.MenuFont();
            label.fontSize = isMiss ? 28 : 42;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            // Red = enemy takes the hit; white = you take the hit; soft grey = miss.
            if (isMiss)
            {
                baseColor = new Color(0.78f, 0.8f, 0.82f, 1f);
            }
            else
            {
                baseColor = damageToPlayer
                    ? new Color(1f, 1f, 1f, 1f)
                    : new Color(1f, 0.22f, 0.18f, 1f);
            }

            label.color = baseColor;
            label.text = textValue;
            label.raycastTarget = false;

            outline = gameObject.AddComponent<Outline>();
            if (isMiss)
            {
                outline.effectColor = new Color(0.2f, 0.22f, 0.25f, 0.85f);
            }
            else
            {
                outline.effectColor = damageToPlayer
                    ? new Color(0.15f, 0.15f, 0.2f, 0.9f)
                    : new Color(0.45f, 0.05f, 0.02f, 0.95f);
            }

            outline.effectDistance = new Vector2(2.4f, -2.4f);

            shadow = gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            shadow.effectDistance = new Vector2(0f, -3f);

            UpdateScreenPos();
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            worldPos += Vector3.up * (riseSpeed * Time.unscaledDeltaTime);
            // Tiny sparkle wobble.
            worldPos += new Vector3(
                Mathf.Sin(Time.unscaledTime * 18f + sparkPhase) * 0.012f,
                Mathf.Abs(Mathf.Sin(Time.unscaledTime * 22f + sparkPhase)) * 0.01f,
                Mathf.Cos(Time.unscaledTime * 16f + sparkPhase) * 0.012f);

            UpdateScreenPos();

            float t = age / lifetime;
            if (label != null)
            {
                // Pop in, sparkle brightness, then fade.
                float pop = t < 0.15f ? Mathf.SmoothStep(0.7f, 1.2f, t / 0.15f) : Mathf.Lerp(1.15f, 0.9f, (t - 0.15f) / 0.85f);
                float spark = 0.75f + 0.25f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 24f + sparkPhase));
                Color c = baseColor * spark;
                if (!damageToPlayer)
                {
                    // Extra red sparkle flashes for enemy hits.
                    c = Color.Lerp(baseColor, new Color(1f, 0.85f, 0.35f, 1f), (spark - 0.75f) * 1.4f);
                }
                else
                {
                    c = Color.Lerp(baseColor, new Color(0.85f, 0.9f, 1f, 1f), (spark - 0.75f));
                }

                c.a = 1f - Mathf.Clamp01((t - 0.35f) / 0.65f);
                label.color = c;
                label.fontSize = Mathf.RoundToInt(42f * pop);

                if (outline != null)
                {
                    Color oc = outline.effectColor;
                    oc.a = c.a * 0.95f;
                    outline.effectColor = oc;
                }
            }

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }

        void UpdateScreenPos()
        {
            if (cam == null)
            {
                CameraModeController mode = FindFirstObjectByType<CameraModeController>();
                cam = mode != null && mode.ActiveCamera != null ? mode.ActiveCamera : Camera.main;
            }

            if (cam == null)
            {
                return;
            }

            Vector3 screen = cam.WorldToScreenPoint(worldPos);
            if (screen.z < 0.05f)
            {
                if (label != null)
                {
                    label.enabled = false;
                }

                return;
            }

            if (label != null)
            {
                label.enabled = true;
            }

            RectTransform rect = transform as RectTransform;
            if (rect != null)
            {
                rect.position = screen;
            }
        }
    }
}
