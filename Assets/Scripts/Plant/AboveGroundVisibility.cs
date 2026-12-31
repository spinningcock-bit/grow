using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Global surface/underground visibility for all above-ground plant visuals
    /// (player laterals, rival stems, leaves, blooms).
    /// </summary>
    public static class AboveGroundVisibility
    {
        public static bool SurfaceVisible { get; private set; } = true;

        public static void Apply(bool surface)
        {
            SurfaceVisible = surface;

            AboveGroundToggle[] toggles = Object.FindObjectsByType<AboveGroundToggle>(FindObjectsSortMode.None);
            for (int i = 0; i < toggles.Length; i++)
            {
                toggles[i]?.SetVisible(surface);
            }

            StemGrowth[] stems = Object.FindObjectsByType<StemGrowth>(FindObjectsSortMode.None);
            for (int i = 0; i < stems.Length; i++)
            {
                stems[i]?.SetSurfaceViewVisible(surface);
            }

            LateralStemLine[] laterals = Object.FindObjectsByType<LateralStemLine>(FindObjectsSortMode.None);
            for (int i = 0; i < laterals.Length; i++)
            {
                laterals[i]?.SetSurfaceViewVisible(surface);
            }

            LeafPair.SetAllSurfaceViewVisible(surface);

            // Catch blooms / new laterals under each plant's above-ground root.
            PlantCore[] plants = Object.FindObjectsByType<PlantCore>(FindObjectsSortMode.None);
            for (int i = 0; i < plants.Length; i++)
            {
                PlantCore plant = plants[i];
                if (plant == null)
                {
                    continue;
                }

                Transform above = plant.AboveGroundRoot;
                if (above == null)
                {
                    continue;
                }

                // Weeds and rivals both use a dedicated AboveGround host now.
                if (above == plant.transform)
                {
                    continue;
                }

                SetRenderersInHierarchy(above, surface);
            }
        }

        public static void SetRenderersInHierarchy(Transform root, bool visible)
        {
            if (root == null)
            {
                return;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].enabled = visible;
                }
            }

            LineRenderer[] lines = root.GetComponentsInChildren<LineRenderer>(true);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] != null)
                {
                    lines[i].enabled = visible;
                }
            }
        }
    }
}
