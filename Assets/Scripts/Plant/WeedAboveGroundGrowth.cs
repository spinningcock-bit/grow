using Grow.Core;
using Grow.Roots;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Scruffy weed stem above soil — fed by root growth so every weed shows a clear surface plant.
    /// </summary>
    public class WeedAboveGroundGrowth : MonoBehaviour
    {
        [SerializeField] float rootCreditMultiplier = 0.16f;
        [SerializeField] float maxStemHeight = 1.15f;

        PlantCore plant;
        RootNetwork rootNetwork;
        StemGrowth stem;
        float lastTotalRootLength;

        public void Build()
        {
            plant = GetComponentInParent<PlantCore>();
            rootNetwork = plant != null ? plant.RootNetwork : GetComponentInParent<RootNetwork>();
            stem = GetComponentInChildren<StemGrowth>(true);

            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            if (stem != null)
            {
                stem.transform.localPosition = Vector3.zero;
                stem.SetMaxHeight(maxStemHeight);
                stem.ConfigureGrowthPhases(0.28f, 0.03f, 0.09f, 0.4f);
                stem.SetEffectiveShootSpeed(0.04f);
                stem.ResetAtSoil();
                // Immediate sprout so weeds are visible as soon as the player looks up.
                stem.AddGrowthCredit(0.35f);
                stem.SetHeight(0.18f);
            }

            lastTotalRootLength = rootNetwork != null ? rootNetwork.TotalRootLength : 0f;
            BuildLeafPuffs();
        }

        void Update()
        {
            if (plant != null && plant.IsDead)
            {
                return;
            }

            // Pin this weed's surface host to its own root origin (not other plants).
            if (plant != null)
            {
                Vector3 p = plant.transform.position;
                p.y = 0f;
                plant.transform.position = p;
            }

            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            if (stem != null)
            {
                stem.transform.localPosition = Vector3.zero;
                stem.transform.localRotation = Quaternion.identity;
            }

            DistributeRootCredit();
        }

        void DistributeRootCredit()
        {
            if (rootNetwork == null || stem == null)
            {
                return;
            }

            float totalLength = rootNetwork.TotalRootLength;
            float delta = Mathf.Max(0f, totalLength - lastTotalRootLength);
            lastTotalRootLength = totalLength;
            if (delta <= 0f || !stem.CanAcceptGrowthCredit)
            {
                return;
            }

            stem.AddGrowthCredit(delta * rootCreditMultiplier);
        }

        void BuildLeafPuffs()
        {
            Color leaf = new(0.4f, 0.7f, 0.26f);
            Material mat = GrowShaderLibrary.CreateLitMaterial("WeedLeaf");
            if (mat != null)
            {
                mat.SetColor("_BaseColor", leaf);
                mat.SetColor("_EmissionColor", leaf * 0.12f);
                mat.EnableKeyword("_EMISSION");
            }

            for (int i = 0; i < 3; i++)
            {
                float yaw = i * 120f + 15f;
                GameObject leafObj = GrowPropFactory.SpawnPrimitive(
                    PrimitiveType.Cube,
                    $"WeedLeaf_{i}",
                    transform,
                    mat,
                    new Vector3(0f, 0.22f + i * 0.04f, 0.04f),
                    Quaternion.Euler(28f, yaw, 0f),
                    new Vector3(0.08f, 0.02f, 0.14f));
                if (leafObj != null)
                {
                    leafObj.transform.localPosition =
                        Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.2f + i * 0.05f, 0.06f);
                }
            }
        }
    }
}
