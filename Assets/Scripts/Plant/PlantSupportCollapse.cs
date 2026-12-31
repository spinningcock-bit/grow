using System.Collections.Generic;
using Grow.Core;
using Grow.Roots;
using Grow.World;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Shared by player and NPCs: if a plant gets too tall for its branch support,
    /// it bends over, then dies after about one in-game day.
    /// </summary>
    [DefaultExecutionOrder(-15)]
    public class PlantSupportCollapse : MonoBehaviour
    {
        [SerializeField] float minCollapseHeight = 2.05f;
        [SerializeField] float speciesHeightFraction = 0.48f;
        [SerializeField] float extraHeightPerBranch = 0.55f;
        [SerializeField] float collapseBendSeconds = 7f;
        [SerializeField] float deathAfterCollapseDays = 1f;

        PlantCore plant;
        Transform aboveGround;
        FlowerSpeciesDefinition species;
        bool collapsing;
        bool dead;
        float collapseTimer;
        float deathTimer;
        float collapseBend;

        public bool IsCollapsing => collapsing;
        public bool IsDead => dead;

        public void Initialize(PlantCore plantCore, FlowerSpeciesDefinition flowerSpecies)
        {
            plant = plantCore;
            species = flowerSpecies;
            aboveGround = plant != null ? plant.AboveGroundRoot : transform;
        }

        void Awake()
        {
            if (plant == null)
            {
                plant = GetComponent<PlantCore>();
            }

            if (aboveGround == null && plant != null)
            {
                aboveGround = plant.AboveGroundRoot;
            }
        }

        void Update()
        {
            GrowRunController run = GrowRunController.Instance;
            if (run != null && !run.AllowsGrowth)
            {
                return;
            }

            if (dead)
            {
                return;
            }

            if (collapsing)
            {
                TickCollapse();
                return;
            }

            if (GetTallestStemHeight() >= GetMaxSupportHeight())
            {
                BeginCollapse();
            }
        }

        float GetMaxSupportHeight()
        {
            float speciesMax = species != null ? species.maxStemHeight : 4.2f;
            float baseLimit = Mathf.Max(minCollapseHeight, speciesMax * speciesHeightFraction);
            int branches = CountSupportBranches();
            // First stem doesn't add bonus; each extra stem/branch raises the safe height.
            int extra = Mathf.Max(0, branches - 1);
            return baseLimit + extra * extraHeightPerBranch;
        }

        int CountSupportBranches()
        {
            int count = 0;
            PlantShootGrowth shoot = plant != null ? plant.GetComponentInChildren<PlantShootGrowth>(true) : null;
            if (shoot != null)
            {
                count = Mathf.Max(count, shoot.ShootCount);
            }

            StemGrowth[] stems = GetComponentsInChildren<StemGrowth>(true);
            count = Mathf.Max(count, stems != null ? stems.Length : 0);

            NpcPlantController npc = GetComponent<NpcPlantController>();
            // Npc main + extras already in StemGrowth count.
            return Mathf.Max(1, count);
        }

        float GetTallestStemHeight()
        {
            float tallest = 0f;
            StemGrowth[] stems = GetComponentsInChildren<StemGrowth>(true);
            for (int i = 0; i < stems.Length; i++)
            {
                if (stems[i] != null)
                {
                    tallest = Mathf.Max(tallest, stems[i].CurrentHeight);
                }
            }

            PlantShootGrowth shoot = plant != null ? plant.GetComponentInChildren<PlantShootGrowth>(true) : null;
            if (shoot?.MainStem != null)
            {
                tallest = Mathf.Max(tallest, shoot.MainStem.CurrentHeight);
            }

            return tallest;
        }

        void BeginCollapse()
        {
            collapsing = true;
            collapseTimer = 0f;
            deathTimer = 0f;
            collapseBend = 0f;
        }

        void TickCollapse()
        {
            collapseTimer += Time.deltaTime;
            float bendT = Mathf.Clamp01(collapseTimer / Mathf.Max(0.5f, collapseBendSeconds));
            collapseBend = Mathf.Lerp(0f, 82f, bendT * bendT);

            if (aboveGround != null)
            {
                float yaw = aboveGround.localEulerAngles.y;
                aboveGround.localRotation = Quaternion.Euler(collapseBend, yaw, collapseBend * 0.12f);
            }

            if (bendT < 1f)
            {
                return;
            }

            float daySeconds = 90f;
            deathTimer += Time.deltaTime;
            if (deathTimer >= daySeconds * deathAfterCollapseDays)
            {
                Die();
            }
        }

        void Die()
        {
            if (dead)
            {
                return;
            }

            dead = true;
            // Shared grey + 5-day despawn path (same as root extinction).
            PlantDeathSequence.Kill(plant != null ? plant : GetComponent<PlantCore>(), "support_collapse");
        }
    }
}
