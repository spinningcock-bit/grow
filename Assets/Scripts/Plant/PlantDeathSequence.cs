using Grow.Core;
using Grow.Roots;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// When a plant can no longer live (all roots dead, collapse, etc.): stop growth,
    /// grey out above + below ground like battle-dead roots, then despawn after 5 days.
    /// </summary>
    public class PlantDeathSequence : MonoBehaviour
    {
        static readonly Color DeathGrey = new(0.36f, 0.36f, 0.34f, 1f);
        static readonly Color DeathCharcoal = new(0.22f, 0.22f, 0.2f, 1f);

        PlantCore plant;
        bool active;
        float deadAtTime;
        float fadeDays = RootBattleCombat.GreyFadeDays;

        public bool IsActive => active;

        /// <summary>Begin death if not already dead. Safe to call multiple times.</summary>
        public static void Kill(PlantCore plant, string reason = "unknown")
        {
            if (plant == null)
            {
                return;
            }

            PlantDeathSequence seq = plant.GetComponent<PlantDeathSequence>();
            if (seq != null && seq.active)
            {
                return;
            }

            if (seq == null)
            {
                seq = plant.gameObject.AddComponent<PlantDeathSequence>();
            }

            seq.Begin(reason, alreadyMarked: plant.IsDead);
        }

        void Begin(string reason, bool alreadyMarked)
        {
            if (active)
            {
                return;
            }

            active = true;
            plant = GetComponent<PlantCore>();
            deadAtTime = Time.time;
            fadeDays = RootBattleCombat.GreyFadeDays;

            if (!alreadyMarked)
            {
                plant?.MarkDead();
            }

            GreyEntirePlant();
            Debug.Log($"[Grow:PlantDeath] {plant?.Role} died — reason={reason}", this);

            if (plant != null && plant.IsPlayer)
            {
                GrowRunController.Instance?.NotifyPlantKilledByWorld(reason);
            }
        }

        void Update()
        {
            if (!active)
            {
                return;
            }

            float daySeconds = RootBattleCombat.DaySeconds;
            float days = (Time.time - deadAtTime) / daySeconds;

            // Near the end of the 5 days, dim everything before despawn.
            if (days >= fadeDays - 0.5f)
            {
                float endFade = Mathf.InverseLerp(fadeDays - 0.5f, fadeDays, days);
                Color c = Color.Lerp(DeathGrey, DeathCharcoal, Mathf.Clamp01(endFade));
                c.a = Mathf.Lerp(1f, 0.1f, Mathf.Clamp01(endFade));
                ApplyColorToAllRenderers(c);
            }

            if (days >= fadeDays)
            {
                Destroy(gameObject);
            }
        }

        void GreyEntirePlant()
        {
            // Above-ground stems, leaves, blooms.
            Transform above = plant != null ? plant.AboveGroundRoot : transform;
            if (above != null)
            {
                ApplyColorToHierarchy(above, DeathGrey);
            }

            // All roots (including any still-living tips — extinction kills the plant).
            RootNetwork network = plant != null ? plant.RootNetwork : GetComponent<RootNetwork>();
            if (network == null)
            {
                return;
            }

            var tips = network.ActiveTips;
            for (int i = 0; i < tips.Count; i++)
            {
                RootPathFollower tip = tips[i];
                if (tip != null && !tip.IsBattleDead)
                {
                    tip.MarkBattleDead();
                }
            }

            var segments = network.Segments;
            for (int i = 0; i < segments.Count; i++)
            {
                RootSegment seg = segments[i];
                if (seg == null)
                {
                    continue;
                }

                if (!seg.IsBattleDead)
                {
                    seg.MarkBattleDead();
                }

                ApplyColorToHierarchy(seg.transform, DeathGrey);
                seg.KillTipGlow();
            }
        }

        static void ApplyColorToHierarchy(Transform root, Color color)
        {
            if (root == null)
            {
                return;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                ApplyColorToRenderer(renderers[i], color);
            }

            LineRenderer[] lines = root.GetComponentsInChildren<LineRenderer>(true);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] == null)
                {
                    continue;
                }

                lines[i].startColor = color;
                lines[i].endColor = Color.Lerp(color, Color.black, 0.2f);
            }
        }

        void ApplyColorToAllRenderers(Color color)
        {
            ApplyColorToHierarchy(transform, color);
        }

        static void ApplyColorToRenderer(Renderer r, Color color)
        {
            if (r == null)
            {
                return;
            }

            Material[] mats = r.materials;
            for (int m = 0; m < mats.Length; m++)
            {
                Material mat = mats[m];
                if (mat == null)
                {
                    continue;
                }

                if (mat.HasProperty("_BaseColor"))
                {
                    Color c = color;
                    if (mat.HasProperty("_BaseColor"))
                    {
                        Color existing = mat.GetColor("_BaseColor");
                        c.a = existing.a * color.a;
                    }

                    mat.SetColor("_BaseColor", c);
                }

                if (mat.HasProperty("_Color"))
                {
                    mat.SetColor("_Color", color);
                }

                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", color * 0.04f);
                }
            }

            r.materials = mats;
        }
    }
}
