using UnityEngine;

namespace Grow.Plant
{
    public class AboveGroundToggle : MonoBehaviour
    {
        [SerializeField] GameObject[] aboveGroundObjects;

        bool visible;

        public bool IsVisible => visible;

        public void Configure(GameObject aboveGround)
        {
            aboveGroundObjects = aboveGround != null ? new[] { aboveGround } : null;
        }

        public void SetVisible(bool show)
        {
            visible = show;
            if (aboveGroundObjects == null)
            {
                return;
            }

            foreach (GameObject obj in aboveGroundObjects)
            {
                if (obj == null)
                {
                    continue;
                }

                // Keep above-ground simulation alive while underground; only hide visuals.
                if (!obj.activeSelf)
                {
                    obj.SetActive(true);
                }

                SetRenderersVisible(obj.transform, show);
            }
        }

        static void SetRenderersVisible(Transform root, bool show)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].enabled = show;
                }
            }

            LineRenderer[] lines = root.GetComponentsInChildren<LineRenderer>(true);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] != null)
                {
                    lines[i].enabled = show;
                }
            }
        }
    }
}