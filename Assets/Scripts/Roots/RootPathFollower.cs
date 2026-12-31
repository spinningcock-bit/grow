using Grow.Core;
using Grow.Plant;
using UnityEngine;

namespace Grow.Roots
{
    public class RootPathFollower : MonoBehaviour
    {
        RootNetwork network;
        RootSegment tipSegment;
        Vector3 growDirection = Vector3.down;
        float growthStartLength;
        float pendingLength;
        bool growthPaused;
        float nextDigVfxTime;
        float straightGrowthAccumulated;
        Vector3 lastStraightDirection = Vector3.down;
        [SerializeField] float maxStraightGrowthBeforeWiggle = 2.2f;
        [SerializeField] float autoWiggleYawMin = 14f;
        [SerializeField] float autoWiggleYawMax = 28f;

        bool battleLocked;
        bool battleDead;
        bool greyBlocked;
        int battleId;

        public RootSegment TipSegment => tipSegment;
        public Vector3 GrowDirection => growDirection;
        public bool IsAiming => growthPaused;
        public bool IsInBattle => battleLocked && !battleDead;
        public bool IsBattleDead => battleDead;
        public bool IsGreyBlocked => greyBlocked;
        public int BattleId => battleId;

        public void EnterBattle(int battleId)
        {
            this.battleId = battleId;
            battleLocked = true;
            growthPaused = true;
        }

        public void ExitBattle()
        {
            // Always clear the lock flag. Dead tips stay growth-paused via battleDead.
            battleLocked = false;
            battleId = 0;
            if (!battleDead)
            {
                growthPaused = false;
                greyBlocked = false;
            }
        }

        public void MarkBattleDead()
        {
            battleDead = true;
            battleLocked = false;
            growthPaused = true;
            battleId = 0;
            tipSegment?.MarkBattleDead();
        }

        public void SetGreyBlocked(bool blocked)
        {
            if (battleDead || battleLocked)
            {
                greyBlocked = false;
                return;
            }

            greyBlocked = blocked;
        }

        public float GetPathLength()
        {
            float total = 0f;
            RootSegment segment = tipSegment;
            while (segment != null)
            {
                total += segment.FullLength;
                segment = segment.Parent;
            }

            return total;
        }

        public void Initialize(RootNetwork owner, RootSegment tip, Vector3 direction)
        {
            network = owner;
            tipSegment = tip;
            growDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.down;
            lastStraightDirection = growDirection;
            straightGrowthAccumulated = 0f;
            growthStartLength = tipSegment.FullLength;
            network.RegisterTip(this);
            BindTipHandle();
        }

        public void ContinueFromFork(RootSegment newTip, Vector3 direction)
        {
            if (newTip == null)
            {
                return;
            }

            tipSegment = newTip;
            growDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : growDirection;
            growthStartLength = newTip.FullLength;
            pendingLength = 0f;
            BindTipHandle();
        }

        void BindTipHandle()
        {
            if (tipSegment == null)
            {
                return;
            }

            RootTipHandle handle = tipSegment.GetComponentInChildren<RootTipHandle>();
            if (handle != null)
            {
                handle.Bind(this);
            }
        }

        public void CommitDirectionChange(Vector3 newDirection)
        {
            if (newDirection.sqrMagnitude < 0.0001f || network == null || tipSegment == null)
            {
                return;
            }

            newDirection = newDirection.normalized;
            if (Vector3.Dot(growDirection, newDirection) > 0.995f)
            {
                growDirection = newDirection;
                return;
            }

            RootSegment frozenParent = tipSegment;
            Vector3 jointWorld = frozenParent.TipWorldPosition;
            frozenParent.SetLengthFromBase(frozenParent.FullLength);
            frozenParent.SetAsTip(false);

            growDirection = newDirection;
            lastStraightDirection = growDirection;
            straightGrowthAccumulated = 0f;
            tipSegment = network.CreateSegmentAt(frozenParent, jointWorld, growDirection);
            growthStartLength = tipSegment.FullLength;
            pendingLength = 0f;
            BindTipHandle();
        }

        public void SetGrowthPaused(bool paused)
        {
            growthPaused = paused;
        }

        void Update()
        {
            GrowRunController run = GrowRunController.Instance;
            if (run != null && !run.AllowsGrowth)
            {
                return;
            }

            if (battleDead
                || battleLocked
                || greyBlocked
                || growthPaused
                || network == null
                || tipSegment == null
                || !tipSegment.IsTip
                || tipSegment.IsBattleDead
                || GrowthResourceManager.Instance == null)
            {
                return;
            }

            PlantCore owner = network != null ? network.GetComponent<PlantCore>() : null;
            if (owner != null && owner.IsDead)
            {
                return;
            }

            float speed;
            if (owner != null && owner.IsWeed)
            {
                // Only slightly faster than the player.
                speed = GetNpcSpeedRelativeToPlayer(1.04f);
                WeedGrowthModifier modifier = owner.GetComponent<WeedGrowthModifier>();
                if (modifier != null)
                {
                    speed *= modifier.GrowthScale;
                }
            }
            else if (owner != null && owner.IsRival)
            {
                // Rival barely faster than player.
                speed = GetNpcSpeedRelativeToPlayer(1.06f);
            }
            else
            {
                speed = GrowthResourceManager.Instance.GetRootGrowthSpeed();
                if (!GrowthResourceManager.Instance.TrySpendForGrowth(Time.deltaTime))
                {
                    return;
                }

                RootVictoryBuff snack = owner != null ? owner.GetComponent<RootVictoryBuff>() : null;
                if (snack != null && snack.IsActive)
                {
                    speed *= snack.DigMultiplier;
                }
            }

            pendingLength += speed * Time.deltaTime;

            // Track long straight runs — auto micro-turn to reset the glowing tip segment (cuts lag).
            float align = Vector3.Dot(growDirection.normalized, lastStraightDirection.normalized);
            if (align > 0.985f)
            {
                straightGrowthAccumulated += speed * Time.deltaTime;
            }
            else
            {
                straightGrowthAccumulated = 0f;
                lastStraightDirection = growDirection;
            }

            if (straightGrowthAccumulated >= maxStraightGrowthBeforeWiggle)
            {
                AutoWiggleDirection();
                straightGrowthAccumulated = 0f;
            }

            if (network.SplitSegmentsWhileGrowing)
            {
                float segmentLength = network.SegmentLength;
                while (pendingLength >= segmentLength)
                {
                    pendingLength -= segmentLength;
                    ExtendWithNewSegment();
                }
            }

            float totalLength = growthStartLength + pendingLength;
            tipSegment.SetLengthFromBase(totalLength);
            tipSegment.RefreshTipHandle();

            // Dirt puffs while the player root digs (skip weeds/rivals for less noise).
            if (owner == null || (!owner.IsWeed && !owner.IsRival))
            {
                TryPlayDigVfx(tipSegment.TipWorldPosition);
            }
        }

        void AutoWiggleDirection()
        {
            float yaw = Random.Range(autoWiggleYawMin, autoWiggleYawMax) * (Random.value < 0.5f ? -1f : 1f);
            float pitch = Random.Range(-8f, 8f);
            Vector3 wiggly = Quaternion.AngleAxis(yaw, Vector3.up) * growDirection;
            Vector3 right = Vector3.Cross(wiggly, Vector3.up);
            if (right.sqrMagnitude < 0.01f)
            {
                right = Vector3.right;
            }

            wiggly = Quaternion.AngleAxis(pitch, right.normalized) * wiggly;
            if (wiggly.y > -0.05f)
            {
                wiggly.y = -0.15f;
            }

            wiggly.Normalize();
            CommitDirectionChange(wiggly);
            lastStraightDirection = growDirection;
        }

        void ExtendWithNewSegment()
        {
            RootSegment completed = tipSegment;
            completed.SetLengthFromBase(completed.FullLength);
            completed.SetAsTip(false);

            Vector3 joint = completed.TipWorldPosition;
            tipSegment = network.CreateSegmentAt(completed, joint, growDirection);
            growthStartLength = tipSegment.FullLength;
            BindTipHandle();
            // New segment tips always get a dig puff (branch/extension).
            nextDigVfxTime = 0f;
            TryPlayDigVfx(joint);
        }

        void TryPlayDigVfx(Vector3 worldPosition)
        {
            GrowGrowthVfx vfx = GrowGrowthVfx.Instance;
            if (vfx == null || Time.time < nextDigVfxTime)
            {
                return;
            }

            nextDigVfxTime = Time.time + vfx.DigCooldown;
            vfx.PlayDig(worldPosition, growDirection);
        }

        static float GetNpcSpeedRelativeToPlayer(float multiplier)
        {
            float playerSpeed = GrowthResourceManager.Instance != null
                ? GrowthResourceManager.Instance.GetRootGrowthSpeed()
                : 0.04f;
            // Low floor so NPCs don't race ahead while the player is resource-starved.
            float floor = 0.016f;
            return Mathf.Max(floor, playerSpeed * multiplier);
        }
    }
}