using Grow.Core;
using Grow.Roots;
using UnityEngine;

namespace Grow.Plant
{
    public class PlantCore : MonoBehaviour
    {
        [SerializeField] PlantRole role = PlantRole.Player;
        [SerializeField] RootNetwork rootNetwork;
        [SerializeField] StemGrowth stemGrowth;
        [SerializeField] Transform aboveGroundRoot;

        public static PlantCore Player { get; private set; }

        public PlantRole Role => role;
        public bool IsPlayer => role == PlantRole.Player;
        public bool IsWeed => role == PlantRole.Weed;
        public bool IsRival => role == PlantRole.Rival;
        public bool IsDead { get; private set; }

        public void MarkDead()
        {
            IsDead = true;
        }
        public RootNetwork RootNetwork
        {
            get
            {
                if (rootNetwork == null)
                {
                    rootNetwork = GetComponent<RootNetwork>();
                }

                return rootNetwork;
            }
        }

        public StemGrowth Stem
        {
            get
            {
                if (stemGrowth == null)
                {
                    // Prefer the original "Stem" object — never a later NpcStem_* lateral.
                    StemGrowth[] all = GetComponentsInChildren<StemGrowth>(true);
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (all[i] != null && all[i].gameObject.name == "Stem")
                        {
                            stemGrowth = all[i];
                            break;
                        }
                    }

                    if (stemGrowth == null && all.Length > 0)
                    {
                        stemGrowth = all[0];
                    }
                }

                return stemGrowth;
            }
        }

        public Transform AboveGroundRoot => aboveGroundRoot != null ? aboveGroundRoot : transform;

        void Awake()
        {
            if (rootNetwork == null)
            {
                rootNetwork = GetComponent<RootNetwork>();
            }

            if (stemGrowth == null)
            {
                stemGrowth = GetComponentInChildren<StemGrowth>(true);
            }
        }

        public void SetRole(PlantRole value)
        {
            role = value;
            RegisterPlayer();
        }

        public void ConfigureAboveGround(Transform aboveRoot, StemGrowth stem)
        {
            aboveGroundRoot = aboveRoot != null ? aboveRoot : transform;
            stemGrowth = stem;
        }

        void OnEnable()
        {
            RegisterPlayer();
        }

        void OnDisable()
        {
            if (Player == this)
            {
                Player = null;
            }
        }

        void RegisterPlayer()
        {
            if (role != PlantRole.Player)
            {
                return;
            }

            if (PlayerPlantRegistry.Instance != null)
            {
                PlayerPlantRegistry.Instance.Register(this, setAsActive: false);
            }
            else if (Player == null)
            {
                SetActivePlayer(this);
            }
        }

        public static void SetActivePlayer(PlantCore plant)
        {
            if (plant != null && !plant.IsPlayer)
            {
                return;
            }

            Player = plant;
        }

        void Reset()
        {
            rootNetwork = GetComponent<RootNetwork>();
            stemGrowth = GetComponentInChildren<StemGrowth>();
        }
    }
}