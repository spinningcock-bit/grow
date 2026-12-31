using UnityEngine;

namespace Grow.Roots
{
    /// <summary>
    /// Short dig-speed snack after winning a root duel.
    /// </summary>
    public class RootVictoryBuff : MonoBehaviour
    {
        [SerializeField] float digSpeedMultiplier = 1.18f;
        [SerializeField] float defaultDuration = 8f;

        float until;

        public bool IsActive => Time.time < until;
        public float SecondsRemaining => Mathf.Max(0f, until - Time.time);
        public float DigMultiplier => IsActive ? digSpeedMultiplier : 1f;

        public void Grant(float duration = -1f)
        {
            float d = duration > 0f ? duration : defaultDuration;
            until = Mathf.Max(until, Time.time + d);
        }
    }
}
