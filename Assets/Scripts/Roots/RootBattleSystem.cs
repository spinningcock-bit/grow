using System.Collections.Generic;
using Grow.Audio;
using Grow.CameraSystem;
using Grow.Core;
using Grow.Plant;
using Grow.UI;
using UnityEngine;

namespace Grow.Roots
{
    /// <summary>
    /// Root-vs-root duels: contact freezes growth, trade hits, loser greys out and blocks space.
    /// </summary>
    [DefaultExecutionOrder(-15)]
    public class RootBattleSystem : MonoBehaviour
    {
        public static RootBattleSystem Instance { get; private set; }

        [SerializeField] float contactScanInterval = 0.12f;
        [SerializeField] float engagementPulseSpeed = 5.5f;

        float nextScanTime;
        readonly List<Battle> battles = new();
        readonly List<DeadRoot> deadRoots = new();
        readonly List<RootPathFollower> tipScratch = new();
        readonly List<RootNetwork> networkScratch = new();
        Material greyMaterial;
        CameraModeController cameraMode;
        int firstBattleHintShown;

        sealed class Battle
        {
            public RootPathFollower A;
            public RootPathFollower B;
            public PlantCore PlantA;
            public PlantCore PlantB;
            public float HpA;
            public float HpB;
            public float MaxHpA;
            public float MaxHpB;
            public float AtkA;
            public float AtkB;
            public float DefA;
            public float DefB;
            public float IntervalA;
            public float IntervalB;
            public float NextHitA;
            public float NextHitB;
            public LineRenderer Beam;
            public float Age;
            public Vector3 ContactPoint;
            public RootNetwork NetA;
            public RootNetwork NetB;
            public bool InvolvesPlayer;
        }

        sealed class DeadRoot
        {
            public RootPathFollower Tip;
            public RootSegment[] Segments;
            public float DeadAtTime;
            public float FadeDays;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            cameraMode = FindFirstObjectByType<CameraModeController>();
            EnsureGreyMaterial();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            GrowRunController run = GrowRunController.Instance;
            // Only pause battles when a run exists and has ended / plant dead.
            if (run != null && !run.AllowsGrowth)
            {
                return;
            }

            // Ensure we exist even if bootstrap order was odd.
            if (Instance == null)
            {
                Instance = this;
            }

            if (Time.time >= nextScanTime)
            {
                nextScanTime = Time.time + contactScanInterval;
                ScanForContacts();
                ScanGreyBlocks();
            }

            TickBattles();
            TickDeadFades();
        }

        void EnsureGreyMaterial()
        {
            if (greyMaterial != null)
            {
                return;
            }

            greyMaterial = GrowShaderLibrary.CreateLitMaterial("GrowRootBattleGrey");
            if (greyMaterial == null)
            {
                // Prefer Resources material so player builds keep URP Lit.
                Material lit = Resources.Load<Material>("GrowMaterials/Lit");
                greyMaterial = lit != null
                    ? new Material(lit)
                    : new Material(Shader.Find("Universal Render Pipeline/Lit")
                        ?? Shader.Find("Sprites/Default"));
            }

            if (greyMaterial != null)
            {
                Color grey = new(0.42f, 0.42f, 0.4f, 1f);
                if (greyMaterial.HasProperty("_BaseColor"))
                {
                    greyMaterial.SetColor("_BaseColor", grey);
                }

                if (greyMaterial.HasProperty("_Color"))
                {
                    greyMaterial.SetColor("_Color", grey);
                }

                if (greyMaterial.HasProperty("_EmissionColor"))
                {
                    greyMaterial.SetColor("_EmissionColor", grey * 0.05f);
                }
            }
        }

        void CollectLivingTips(List<RootPathFollower> into)
        {
            into.Clear();
            CollectNetworks(networkScratch);
            for (int n = 0; n < networkScratch.Count; n++)
            {
                RootNetwork network = networkScratch[n];
                IReadOnlyList<RootPathFollower> tips = network.ActiveTips;
                for (int i = 0; i < tips.Count; i++)
                {
                    RootPathFollower tip = tips[i];
                    if (tip == null || tip.TipSegment == null || tip.IsBattleDead || tip.TipSegment.IsBattleDead)
                    {
                        continue;
                    }

                    into.Add(tip);
                }
            }
        }

        void CollectNetworks(List<RootNetwork> into)
        {
            into.Clear();
            RootNetwork[] networks = FindObjectsByType<RootNetwork>(FindObjectsSortMode.None);
            for (int n = 0; n < networks.Length; n++)
            {
                RootNetwork network = networks[n];
                if (network == null || !network.HasRoots)
                {
                    continue;
                }

                PlantCore plant = network.GetComponent<PlantCore>()
                    ?? network.GetComponentInParent<PlantCore>();
                if (plant != null && plant.IsDead)
                {
                    continue;
                }

                into.Add(network);
            }
        }

        void ScanForContacts()
        {
            // Multiple fights allowed at once — each free tip can lock into its own duel.
            // Contact = any segment on tip A's path near any segment on tip B's path.
            RecoverOrphanedBattleLocks();
            CollectLivingTips(tipScratch);
            for (int i = 0; i < tipScratch.Count; i++)
            {
                RootPathFollower tipA = tipScratch[i];
                if (tipA == null || tipA.IsInBattle || tipA.IsBattleDead || tipA.TipSegment == null)
                {
                    continue;
                }

                PlantCore plantA = ResolvePlant(tipA);

                for (int j = i + 1; j < tipScratch.Count; j++)
                {
                    RootPathFollower tipB = tipScratch[j];
                    if (tipB == null || tipB.IsInBattle || tipB.IsBattleDead || tipB.TipSegment == null)
                    {
                        continue;
                    }

                    // Tip may have entered a fight earlier this scan.
                    if (tipA.IsInBattle)
                    {
                        break;
                    }

                    PlantCore plantB = ResolvePlant(tipB);
                    if (SameOwner(plantA, plantB, tipA, tipB))
                    {
                        continue;
                    }

                    if (!TryFindPathContact(tipA, tipB, out Vector3 contactPoint))
                    {
                        continue;
                    }

                    BeginBattle(tipA, tipB, plantA, plantB, contactPoint);
                }
            }
        }

        /// <summary>
        /// Tips left battleLocked after a cleanup path that skipped ExitBattle can never
        /// re-engage. Free any living tip that claims to be in a fight but isn't in the list.
        /// </summary>
        void RecoverOrphanedBattleLocks()
        {
            CollectLivingTips(tipScratch);
            for (int i = 0; i < tipScratch.Count; i++)
            {
                RootPathFollower tip = tipScratch[i];
                if (tip == null || !tip.IsInBattle)
                {
                    continue;
                }

                bool listed = false;
                for (int b = 0; b < battles.Count; b++)
                {
                    Battle battle = battles[b];
                    if (battle != null && (battle.A == tip || battle.B == tip))
                    {
                        listed = true;
                        break;
                    }
                }

                if (!listed)
                {
                    Debug.LogWarning(
                        $"[Grow:RootRage] Recovered orphaned battle lock on tip {tip.name} — was stuck after a prior fight.");
                    tip.ExitBattle();
                }
            }
        }

        /// <summary>True if any segment on tipA's path is near any segment on tipB's path.</summary>
        static bool TryFindPathContact(RootPathFollower tipA, RootPathFollower tipB, out Vector3 contactPoint)
        {
            contactPoint = Vector3.zero;
            float best = float.MaxValue;
            float threshold = RootBattleCombat.ContactDistance;
            bool found = false;

            RootSegment sa = tipA.TipSegment;
            while (sa != null)
            {
                if (sa.IsBattleDead)
                {
                    sa = sa.Parent;
                    continue;
                }

                Vector3 a0 = sa.BaseWorldPosition;
                Vector3 a1 = sa.TipWorldPosition;
                float radA = Mathf.Max(0.04f, sa.SegmentRadius);

                RootSegment sb = tipB.TipSegment;
                while (sb != null)
                {
                    if (!sb.IsBattleDead)
                    {
                        Vector3 b0 = sb.BaseWorldPosition;
                        Vector3 b1 = sb.TipWorldPosition;
                        float radB = Mathf.Max(0.04f, sb.SegmentRadius);
                        float limit = threshold + radA + radB;
                        float dist = DistanceSegmentToSegment(a0, a1, b0, b1, out Vector3 pa, out Vector3 pb);
                        if (dist <= limit && dist < best)
                        {
                            best = dist;
                            contactPoint = (pa + pb) * 0.5f;
                            found = true;
                        }
                    }

                    sb = sb.Parent;
                }

                sa = sa.Parent;
            }

            return found;
        }

        static bool TryFindSegmentContact(
            IReadOnlyList<RootSegment> segsA,
            IReadOnlyList<RootSegment> segsB,
            out RootSegment hitA,
            out RootSegment hitB,
            out Vector3 contactPoint)
        {
            hitA = null;
            hitB = null;
            contactPoint = Vector3.zero;
            float best = float.MaxValue;
            float threshold = RootBattleCombat.ContactDistance;

            for (int a = 0; a < segsA.Count; a++)
            {
                RootSegment sa = segsA[a];
                if (sa == null || sa.IsBattleDead)
                {
                    continue;
                }

                Vector3 a0 = sa.BaseWorldPosition;
                Vector3 a1 = sa.TipWorldPosition;
                float radA = Mathf.Max(0.04f, sa.SegmentRadius);

                for (int b = 0; b < segsB.Count; b++)
                {
                    RootSegment sb = segsB[b];
                    if (sb == null || sb.IsBattleDead)
                    {
                        continue;
                    }

                    Vector3 b0 = sb.BaseWorldPosition;
                    Vector3 b1 = sb.TipWorldPosition;
                    float radB = Mathf.Max(0.04f, sb.SegmentRadius);
                    float limit = threshold + radA + radB;

                    float dist = DistanceSegmentToSegment(a0, a1, b0, b1, out Vector3 pa, out Vector3 pb);
                    if (dist > limit || dist >= best)
                    {
                        continue;
                    }

                    best = dist;
                    hitA = sa;
                    hitB = sb;
                    contactPoint = (pa + pb) * 0.5f;
                }
            }

            return hitA != null && hitB != null;
        }

        static float DistanceSegmentToSegment(
            Vector3 a0,
            Vector3 a1,
            Vector3 b0,
            Vector3 b1,
            out Vector3 closestA,
            out Vector3 closestB)
        {
            // Robust segment–segment closest points (Ericson / Real-Time Collision Detection style).
            Vector3 d1 = a1 - a0;
            Vector3 d2 = b1 - b0;
            Vector3 r = a0 - b0;
            float a = Vector3.Dot(d1, d1);
            float e = Vector3.Dot(d2, d2);
            float f = Vector3.Dot(d2, r);
            float s;
            float t;

            if (a <= 1e-8f && e <= 1e-8f)
            {
                closestA = a0;
                closestB = b0;
                return Vector3.Distance(a0, b0);
            }

            if (a <= 1e-8f)
            {
                s = 0f;
                t = Mathf.Clamp01(f / e);
            }
            else
            {
                float c = Vector3.Dot(d1, r);
                if (e <= 1e-8f)
                {
                    t = 0f;
                    s = Mathf.Clamp01(-c / a);
                }
                else
                {
                    float b = Vector3.Dot(d1, d2);
                    float denom = a * e - b * b;
                    s = denom != 0f ? Mathf.Clamp01((b * f - c * e) / denom) : 0f;
                    t = (b * s + f) / e;
                    if (t < 0f)
                    {
                        t = 0f;
                        s = Mathf.Clamp01(-c / a);
                    }
                    else if (t > 1f)
                    {
                        t = 1f;
                        s = Mathf.Clamp01((b - c) / a);
                    }
                }
            }

            closestA = a0 + d1 * s;
            closestB = b0 + d2 * t;
            return Vector3.Distance(closestA, closestB);
        }

        static RootPathFollower FindTipForSegment(RootNetwork network, RootSegment hitSegment, Vector3 contactPoint)
        {
            if (network == null)
            {
                return null;
            }

            RootPathFollower best = null;
            float bestDist = float.MaxValue;
            IReadOnlyList<RootPathFollower> tips = network.ActiveTips;

            for (int i = 0; i < tips.Count; i++)
            {
                RootPathFollower tip = tips[i];
                if (tip == null || tip.IsBattleDead || tip.TipSegment == null)
                {
                    continue;
                }

                bool onPath = false;
                RootSegment walk = tip.TipSegment;
                while (walk != null)
                {
                    if (walk == hitSegment)
                    {
                        onPath = true;
                        break;
                    }

                    walk = walk.Parent;
                }

                float dist = Vector3.Distance(tip.TipSegment.TipWorldPosition, contactPoint);
                // Prefer tips whose path owns the hit segment; else closest tip.
                float score = onPath ? dist * 0.25f : dist + 10f;
                if (score < bestDist)
                {
                    bestDist = score;
                    best = tip;
                }
            }

            return best;
        }

        void ScanGreyBlocks()
        {
            // Living tips that press into a grey dead enemy root get locked until they pull away / re-aim.
            CollectLivingTips(tipScratch);
            for (int i = 0; i < tipScratch.Count; i++)
            {
                RootPathFollower tip = tipScratch[i];
                if (tip.IsInBattle || tip.IsBattleDead)
                {
                    tip.SetGreyBlocked(false);
                    continue;
                }

                bool blocked = false;
                Vector3 p = tip.TipSegment.TipWorldPosition;
                PlantCore plant = ResolvePlant(tip);

                for (int d = 0; d < deadRoots.Count; d++)
                {
                    DeadRoot dead = deadRoots[d];
                    if (dead?.Segments == null)
                    {
                        continue;
                    }

                    PlantCore deadPlant = dead.Tip != null ? ResolvePlant(dead.Tip) : null;
                    if (SameOwner(plant, deadPlant, tip, dead.Tip))
                    {
                        continue;
                    }

                    for (int s = 0; s < dead.Segments.Length; s++)
                    {
                        RootSegment seg = dead.Segments[s];
                        if (seg == null)
                        {
                            continue;
                        }

                        if (DistancePointToSegment(p, seg.BaseWorldPosition, seg.TipWorldPosition)
                            <= RootBattleCombat.GreyBlockDistance)
                        {
                            blocked = true;
                            break;
                        }
                    }

                    if (blocked)
                    {
                        break;
                    }
                }

                tip.SetGreyBlocked(blocked);
            }
        }

        static float DistancePointToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 0.0001f)
            {
                return Vector3.Distance(point, a);
            }

            float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / len2);
            return Vector3.Distance(point, a + ab * t);
        }

        static PlantCore ResolvePlant(RootPathFollower tip)
        {
            if (tip == null)
            {
                return null;
            }

            return tip.GetComponentInParent<PlantCore>();
        }

        static bool SameOwner(PlantCore a, PlantCore b, RootPathFollower fa, RootPathFollower fb)
        {
            if (a != null && b != null)
            {
                if (a == b)
                {
                    return true;
                }

                // Player garden plants don't fight each other.
                if (a.IsPlayer && b.IsPlayer)
                {
                    return true;
                }

                return false;
            }

            // Fallback: same network object.
            RootNetwork na = fa != null ? fa.GetComponentInParent<RootNetwork>() : null;
            RootNetwork nb = fb != null ? fb.GetComponentInParent<RootNetwork>() : null;
            return na != null && na == nb;
        }

        void BeginBattle(
            RootPathFollower a,
            RootPathFollower b,
            PlantCore plantA,
            PlantCore plantB,
            Vector3 contactPoint)
        {
            RootBattleCombat.Stats statsA = RootBattleCombat.BuildStats(a, plantA);
            RootBattleCombat.Stats statsB = RootBattleCombat.BuildStats(b, plantB);

            float stagger = Random.Range(0.15f, 0.55f);
            bool involvesPlayer = (plantA != null && plantA.IsPlayer) || (plantB != null && plantB.IsPlayer);

            Battle battle = new()
            {
                A = a,
                B = b,
                PlantA = plantA,
                PlantB = plantB,
                HpA = statsA.Health,
                HpB = statsB.Health,
                MaxHpA = statsA.Health,
                MaxHpB = statsB.Health,
                AtkA = statsA.Attack,
                AtkB = statsB.Attack,
                DefA = statsA.Defense,
                DefB = statsB.Defense,
                IntervalA = statsA.AttackInterval,
                IntervalB = statsB.AttackInterval,
                NextHitA = Time.time + stagger,
                NextHitB = Time.time + stagger * 0.7f + 0.2f,
                Beam = CreateEngagementBeam(),
                Age = 0f,
                ContactPoint = contactPoint,
                NetA = a.GetComponentInParent<RootNetwork>(),
                NetB = b.GetComponentInParent<RootNetwork>(),
                InvolvesPlayer = involvesPlayer
            };

            a.EnterBattle(battleId: battles.Count + 1);
            b.EnterBattle(battleId: battles.Count + 1);
            battles.Add(battle);

            Vector3 mid = contactPoint.sqrMagnitude > 0.001f
                ? contactPoint
                : (a.TipSegment.TipWorldPosition + b.TipSegment.TipWorldPosition) * 0.5f;

            // Camera nudge + battle music only when the player is in the fight.
            if (involvesPlayer)
            {
                GrowAudioDirector.Instance?.NotifyRootBattleStarted();
                cameraMode ??= FindFirstObjectByType<CameraModeController>();
                cameraMode?.NudgeLookAt(mid, 1.15f);

                if (firstBattleHintShown == 0)
                {
                    firstBattleHintShown = 1;
                    GrowRunController.Instance?.NotifyPlacementBlocked(
                        "Root rage! Contested roots fight — stronger plant wins.");
                }
            }

            string nameA = plantA != null ? plantA.Role.ToString() : "Root";
            string nameB = plantB != null ? plantB.Role.ToString() : "Root";
            Debug.Log($"[Grow:RootRage] Battle started — {nameA} vs {nameB} at {mid} (player={involvesPlayer})");
        }

        LineRenderer CreateEngagementBeam()
        {
            GameObject go = new("RootBattleBeam");
            go.transform.SetParent(transform, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.startWidth = 0.035f;
            line.endWidth = 0.02f;
            line.numCapVertices = 4;
            line.useWorldSpace = true;
            Material mat = GrowShaderLibrary.CreateUnlitMaterial("GrowRootBattleBeam");
            if (mat != null)
            {
                mat.SetColor("_BaseColor", new Color(1f, 0.45f, 0.25f, 0.9f));
                mat.SetColor("_Color", new Color(1f, 0.45f, 0.25f, 0.9f));
                line.sharedMaterial = mat;
            }

            line.startColor = new Color(1f, 0.55f, 0.2f, 0.95f);
            line.endColor = new Color(1f, 0.25f, 0.15f, 0.85f);
            return line;
        }

        void TickBattles()
        {
            for (int i = battles.Count - 1; i >= 0; i--)
            {
                Battle battle = battles[i];
                if (battle.A == null || battle.B == null
                    || battle.A.TipSegment == null || battle.B.TipSegment == null
                    || battle.A.IsBattleDead || battle.B.IsBattleDead)
                {
                    // Always unlock any still-living tip — this path used to skip ExitBattle
                    // and left winners permanently battleLocked (no future root fights).
                    Debug.Log("[Grow:RootRage] Battle aborted (tip missing/dead) — unlocking survivors.");
                    EndBattleCleanup(battle, winner: null, loser: null);
                    battles.RemoveAt(i);
                    continue;
                }

                battle.Age += Time.deltaTime;
                Vector3 posA = battle.A.TipSegment.TipWorldPosition;
                Vector3 posB = battle.B.TipSegment.TipWorldPosition;

                // Refresh contact spark if paths still overlap; otherwise keep last contact point.
                // Tips are growth-locked during the duel, so fights run to a KO (no flaky separation cancel).
                Vector3 hitPoint = battle.ContactPoint;
                if (TryFindPathContact(battle.A, battle.B, out Vector3 refreshed))
                {
                    battle.ContactPoint = refreshed;
                    hitPoint = refreshed;
                }

                if (battle.Beam != null)
                {
                    float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * engagementPulseSpeed);
                    battle.Beam.startWidth = 0.05f * pulse;
                    battle.Beam.endWidth = 0.03f * pulse;
                    // Short spark beam centered on the real contact — not the free-moving tips.
                    Vector3 along = (posB - posA).normalized;
                    if (along.sqrMagnitude < 0.01f)
                    {
                        along = Vector3.right;
                    }

                    battle.Beam.SetPosition(0, hitPoint - along * 0.12f);
                    battle.Beam.SetPosition(1, hitPoint + along * 0.12f);
                }

                if (Time.time >= battle.NextHitA)
                {
                    ResolveSwing(
                        attackerAtk: battle.AtkA,
                        defenderDef: battle.DefB,
                        hitPoint,
                        damageToPlayer: battle.PlantB != null && battle.PlantB.IsPlayer,
                        playPlayerAudio: battle.InvolvesPlayer,
                        onHit: dmg =>
                        {
                            battle.HpB -= dmg;
                            OnHitPlant(battle.PlantB);
                        });
                    battle.NextHitA = Time.time + battle.IntervalA;
                }

                if (Time.time >= battle.NextHitB)
                {
                    ResolveSwing(
                        attackerAtk: battle.AtkB,
                        defenderDef: battle.DefA,
                        hitPoint + Vector3.up * 0.04f,
                        damageToPlayer: battle.PlantA != null && battle.PlantA.IsPlayer,
                        playPlayerAudio: battle.InvolvesPlayer,
                        onHit: dmg =>
                        {
                            battle.HpA -= dmg;
                            OnHitPlant(battle.PlantA);
                        });
                    battle.NextHitB = Time.time + battle.IntervalB;
                }

                if (battle.HpA <= 0f || battle.HpB <= 0f)
                {
                    bool aDead = battle.HpA <= 0f;
                    bool bDead = battle.HpB <= 0f;
                    if (aDead && bDead)
                    {
                        // Simultaneous: slightly lower HP loses, else A loses (arbitrary).
                        aDead = battle.HpA <= battle.HpB;
                        bDead = !aDead;
                    }

                    RootPathFollower winner = aDead ? battle.B : battle.A;
                    RootPathFollower loser = aDead ? battle.A : battle.B;
                    PlantCore winnerPlant = aDead ? battle.PlantB : battle.PlantA;
                    string winName = winnerPlant != null ? winnerPlant.Role.ToString() : "Root";
                    string loseName = (aDead ? battle.PlantA : battle.PlantB) != null
                        ? (aDead ? battle.PlantA : battle.PlantB).Role.ToString()
                        : "Root";
                    Debug.Log($"[Grow:RootRage] Battle over — {winName} beat {loseName}");
                    ResolveVictory(winner, loser, winnerPlant);
                    EndBattleCleanup(battle, winner, loser);
                    battles.RemoveAt(i);
                }
            }
        }

        void OnHitPlant(PlantCore plant)
        {
            if (plant == null)
            {
                return;
            }

            // Budding flower dies if the plant's roots are attacked.
            if (RootBattleCombat.IsBuddingFlower(plant))
            {
                PlantFloweringSystem flowering = plant.GetComponentInChildren<PlantFloweringSystem>(true);
                flowering?.KillBudFromRootBattle();
            }
        }

        void ResolveVictory(RootPathFollower winner, RootPathFollower loser, PlantCore winnerPlant)
        {
            if (loser != null)
            {
                MarkDead(loser);
            }

            // Winner unlock is handled in EndBattleCleanup so every end path is consistent.

            if (winnerPlant != null && winnerPlant.IsPlayer)
            {
                RootVictoryBuff buff = winnerPlant.GetComponent<RootVictoryBuff>();
                if (buff == null)
                {
                    buff = winnerPlant.gameObject.AddComponent<RootVictoryBuff>();
                }

                buff.Grant();
            }
        }

        void MarkDead(RootPathFollower tip)
        {
            if (tip == null)
            {
                return;
            }

            tip.MarkBattleDead();
            RootNetwork network = tip.GetComponentInParent<RootNetwork>();
            List<RootSegment> path = new();
            RootSegment seg = tip.TipSegment;
            // Only grey segments exclusive to this tip — don't grey shared forks used by living siblings.
            while (seg != null)
            {
                if (network != null && SegmentUsedByOtherLivingTip(seg, tip, network))
                {
                    break;
                }

                path.Add(seg);
                ApplyGreyDeathVisual(seg, instantDark: true);
                seg = seg.Parent;
            }

            // Always force the tip segment itself, even if path logic skipped.
            if (tip.TipSegment != null && !path.Contains(tip.TipSegment))
            {
                path.Insert(0, tip.TipSegment);
                ApplyGreyDeathVisual(tip.TipSegment, instantDark: true);
            }

            deadRoots.Add(new DeadRoot
            {
                Tip = tip,
                Segments = path.ToArray(),
                DeadAtTime = Time.time,
                FadeDays = RootBattleCombat.GreyFadeDays
            });

            // No living tips left → whole plant dies (grey above+below, despawn after 5 days).
            PlantCore owner = ResolvePlant(tip);
            if (owner != null && network != null && !network.HasLivingTips())
            {
                PlantDeathSequence.Kill(owner, "all_roots_dead");
            }
        }

        static bool SegmentUsedByOtherLivingTip(RootSegment segment, RootPathFollower loser, RootNetwork network)
        {
            IReadOnlyList<RootPathFollower> tips = network.ActiveTips;
            for (int i = 0; i < tips.Count; i++)
            {
                RootPathFollower other = tips[i];
                if (other == null || other == loser || other.IsBattleDead)
                {
                    continue;
                }

                RootSegment walk = other.TipSegment;
                while (walk != null)
                {
                    if (walk == segment)
                    {
                        return true;
                    }

                    walk = walk.Parent;
                }
            }

            return false;
        }

        void ApplyGreyDeathVisual(RootSegment segment, bool instantDark)
        {
            if (segment == null)
            {
                return;
            }

            EnsureGreyMaterial();
            // Ashen death — a bit lighter so it still reads underground.
            Color deathColor = instantDark
                ? new Color(0.38f, 0.38f, 0.36f, 1f)
                : new Color(0.58f, 0.58f, 0.55f, 1f);

            Renderer[] renderers = segment.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    continue;
                }

                // Instance materials so squiggle / multi-mesh roots all go grey.
                Material[] mats = r.materials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null)
                    {
                        if (greyMaterial != null)
                        {
                            mats[m] = new Material(greyMaterial);
                            mat = mats[m];
                        }
                        else
                        {
                            continue;
                        }
                    }

                    if (mat.HasProperty("_BaseColor"))
                    {
                        mat.SetColor("_BaseColor", deathColor);
                    }

                    if (mat.HasProperty("_Color"))
                    {
                        mat.SetColor("_Color", deathColor);
                    }

                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.SetColor("_EmissionColor", deathColor * 0.04f);
                    }
                }

                r.materials = mats;
            }

            segment.MarkBattleDead();
            segment.KillTipGlow();
        }

        void EndBattleCleanup(Battle battle, RootPathFollower winner, RootPathFollower loser)
        {
            if (battle.Beam != null)
            {
                Destroy(battle.Beam.gameObject);
                battle.Beam = null;
            }

            // Always free living combatants so they can dig and re-engage later.
            // Loser is MarkBattleDead (already unlocked); winner / draw survivors need ExitBattle.
            UnlockIfLiving(battle.A, loser);
            UnlockIfLiving(battle.B, loser);
            // Explicit winner arg covers cases where A/B refs were cleared oddly.
            if (winner != null && winner != battle.A && winner != battle.B)
            {
                UnlockIfLiving(winner, loser);
            }

            if (battle.InvolvesPlayer)
            {
                GrowAudioDirector.Instance?.NotifyRootBattleEnded();
            }
        }

        static void UnlockIfLiving(RootPathFollower tip, RootPathFollower loser)
        {
            if (tip == null || tip == loser || tip.IsBattleDead)
            {
                return;
            }

            tip.ExitBattle();
        }

        void TickDeadFades()
        {
            float daySeconds = RootBattleCombat.DaySeconds;

            for (int i = deadRoots.Count - 1; i >= 0; i--)
            {
                DeadRoot dead = deadRoots[i];
                float age = Time.time - dead.DeadAtTime;
                float days = age / daySeconds;
                if (days < dead.FadeDays)
                {
                    // Quick death snap (pale grey → medium charcoal) — keep readable.
                    float deathSnap = Mathf.Clamp01(age / 0.45f);
                    Color c = Color.Lerp(
                        new Color(0.72f, 0.72f, 0.7f, 1f),
                        new Color(0.34f, 0.34f, 0.32f, 1f),
                        deathSnap);

                    // Near the end of the 5 days, fade out alpha before destroy.
                    float endFade = Mathf.InverseLerp(dead.FadeDays - 0.5f, dead.FadeDays, days);
                    c.a = Mathf.Lerp(1f, 0.2f, Mathf.Clamp01(endFade));

                    if (dead.Segments != null)
                    {
                        for (int s = 0; s < dead.Segments.Length; s++)
                        {
                            RootSegment seg = dead.Segments[s];
                            if (seg == null)
                            {
                                continue;
                            }

                            Renderer[] renderers = seg.GetComponentsInChildren<Renderer>(true);
                            for (int r = 0; r < renderers.Length; r++)
                            {
                                if (renderers[r] == null)
                                {
                                    continue;
                                }

                                Material[] mats = renderers[r].materials;
                                for (int m = 0; m < mats.Length; m++)
                                {
                                    Material mat = mats[m];
                                    if (mat == null)
                                    {
                                        continue;
                                    }

                                    if (mat.HasProperty("_BaseColor"))
                                    {
                                        mat.SetColor("_BaseColor", c);
                                    }

                                    if (mat.HasProperty("_Color"))
                                    {
                                        mat.SetColor("_Color", c);
                                    }
                                }

                                renderers[r].materials = mats;
                            }
                        }
                    }

                    continue;
                }

                // Remove after 5 days — free the space.
                if (dead.Segments != null)
                {
                    for (int s = 0; s < dead.Segments.Length; s++)
                    {
                        if (dead.Segments[s] != null)
                        {
                            Destroy(dead.Segments[s].gameObject);
                        }
                    }
                }

                deadRoots.RemoveAt(i);
            }
        }

        static void ResolveSwing(
            float attackerAtk,
            float defenderDef,
            Vector3 hitPoint,
            bool damageToPlayer,
            bool playPlayerAudio,
            System.Action<float> onHit)
        {
            if (!RootBattleCombat.RollHit(attackerAtk, defenderDef))
            {
                if (playPlayerAudio)
                {
                    RootBattleDamageFloater.SpawnMiss(hitPoint);
                }

                return;
            }

            float dmg = RootBattleCombat.ComputeDamage(attackerAtk, defenderDef);
            if (playPlayerAudio)
            {
                // Player deals damage → bushy rustle; player takes damage → womp.
                if (damageToPlayer)
                {
                    GrowAudioDirector.Instance?.PlayRootBattleHit();
                }
                else
                {
                    GrowAudioDirector.Instance?.PlayRootBattleAttack();
                }

                SpawnDamageNumber(hitPoint, dmg, damageToPlayer);
            }

            onHit?.Invoke(dmg);
        }

        static void SpawnDamageNumber(Vector3 world, float damage, bool damageToPlayer)
        {
            RootBattleDamageFloater.Spawn(world, Mathf.Max(1, Mathf.RoundToInt(damage)), damageToPlayer);
        }
    }
}
