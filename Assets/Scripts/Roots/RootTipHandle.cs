using UnityEngine;

namespace Grow.Roots
{
    public class RootTipHandle : MonoBehaviour
    {
        RootPathFollower follower;

        public void Bind(RootPathFollower owner)
        {
            follower = owner;
        }

        public RootPathFollower GetFollower()
        {
            if (follower != null)
            {
                return follower;
            }

            return GetComponentInParent<RootPathFollower>();
        }
    }
}