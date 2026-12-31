using Grow.Roots;
using Grow.World;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Auto-feeds rival stem from root growth and builds a simple species-colored bloom.
    /// </summary>
    public class RivalAboveGroundGrowth : MonoBehaviour
    {
        [SerializeField] float rootCreditMultiplier = 0.2f;
        [SerializeField] float bloomRadius = 0.22f;

        PlantCore plant;
        RootNetwork rootNetwork;
        StemGrowth stem;
        Transform bloom;
        CanopyShadeGroundVisual groundShade;
        float lastTotalRootLength;

        public bool IsActivelyGrowing => stem != null && stem.IsActivelyGrowing;
        public float CanopyHeight => stem != null ? stem.CurrentHeight : 0f;

        public void Build(FlowerSpeciesDefinition species)
        {
            plant = GetComponentInParent<PlantCore>();
            rootNetwork = plant != null ? plant.RootNetwork : GetComponentInParent<RootNetwork>();
            stem = GetComponentInChildren<StemGrowth>(true);

            if (stem == null)
            {
                stem = gameObject.AddComponent<StemGrowth>();
            }

            // Keep above-ground host pinned to soil line on the plant.
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            if (stem != null)
            {
                stem.transform.localPosition = Vector3.zero;
            }

            if (species != null)
            {
                stem.ApplySpecies(species);
                stem.ConfigureGrowthPhases(0.38f, 0.04f, 0.11f, 0.42f);
            }

            stem.ResetAtSoil();
            BuildBloom(species);
            groundShade = gameObject.GetComponent<CanopyShadeGroundVisual>();
            if (groundShade == null)
            {
                groundShade = gameObject.AddComponent<CanopyShadeGroundVisual>();
            }

            groundShade.Initialize(CanopyHeight);
            lastTotalRootLength = rootNetwork != null ? rootNetwork.TotalRootLength : 0f;
        }

        void Update()
        {
            if (plant != null && plant.IsDead)
            {
                return;
            }

            NpcPlantController npc = plant != null ? plant.GetComponent<NpcPlantController>() : null;
            bool collapsing = npc != null && npc.IsCollapsing;

            // Keep rival plant + above-ground locked to THIS plant's root origin only.
            if (plant != null)
            {
                Vector3 p = plant.transform.position;
                p.y = 0f;
                plant.transform.position = p;
            }

            transform.localPosition = Vector3.zero;
            if (!collapsing)
            {
                transform.localRotation = Quaternion.identity;
            }

            // Only pin the main stem. Extra laterals (NpcStem_*) keep their crown offsets.
            if (stem != null && IsMainStem(stem))
            {
                stem.transform.localPosition = Vector3.zero;
                if (!collapsing)
                {
                    stem.transform.localRotation = Quaternion.identity;
                }
            }

            if (!collapsing)
            {
                DistributeRootCredit();
            }

            UpdateBloomPosition();
            groundShade?.SetCanopyHeight(CanopyHeight);
        }

        void DistributeRootCredit()
        {
            if (plant != null && plant.IsDead)
            {
                return;
            }

            if (rootNetwork == null || stem == null)
            {
                return;
            }

            float totalLength = rootNetwork.TotalRootLength;
            float delta = Mathf.Max(0f, totalLength - lastTotalRootLength);
            lastTotalRootLength = totalLength;

            if (delta <= 0f)
            {
                return;
            }

            // Main stem keeps the bulk of root credit; laterals are fed by NpcPlantController.
            if (stem.CanAcceptGrowthCredit)
            {
                // Slightly less than full when extras exist so the plant branches look balanced.
                NpcPlantController npc = plant != null ? plant.GetComponent<NpcPlantController>() : null;
                float share = npc != null && npc.ExtraStemCount > 0 ? 0.78f : 1f;
                stem.AddGrowthCredit(delta * rootCreditMultiplier * share);
            }
        }

        float bloomHeightOffset;

        void BuildBloom(FlowerSpeciesDefinition species)
        {
            if (bloom != null)
            {
                Destroy(bloom.gameObject);
            }

            FlowerBloomBuilder.BloomBuildResult built = FlowerBloomBuilder.Build(
                transform,
                species,
                bloomRadius,
                "RivalBloom");
            bloom = built.Root;
            bloomHeightOffset = built.HeightOffset;
        }

        void UpdateBloomPosition()
        {
            if (bloom == null || stem == null)
            {
                return;
            }

            Vector3 tip = stem.GetTipWorldPosition();
            bloom.position = tip + Vector3.up * bloomHeightOffset;
            float wind = PlantWindMotion.GetWindFactor();
            float sway = Mathf.Sin(Time.time * 0.7f + GetInstanceID()) * 4f * wind;
            bloom.rotation = Quaternion.Euler(sway * 0.4f, sway * 0.25f, sway * 0.15f);
        }

        static bool IsMainStem(StemGrowth candidate)
        {
            if (candidate == null)
            {
                return false;
            }

            // Extra NPC stems are named NpcStem_*; main is "Stem".
            string n = candidate.gameObject.name;
            return !n.StartsWith("NpcStem", System.StringComparison.Ordinal);
        }

    }
}