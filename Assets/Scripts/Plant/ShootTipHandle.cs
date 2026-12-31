using UnityEngine;

namespace Grow.Plant
{
    public class ShootTipHandle : MonoBehaviour
    {
        ShootBranch branch;

        public void Bind(ShootBranch owner)
        {
            branch = owner;
        }

        public ShootBranch GetBranch()
        {
            if (branch != null)
            {
                return branch;
            }

            return GetComponentInParent<ShootBranch>();
        }
    }
}