using UnityEngine;
using UnityEngine.UI;

namespace GILES
{
    [RequireComponent(typeof(RectTransform))]
    public class pb_SelectionHighlight : MonoBehaviour
    {
        public Color glowColor = new Color(0f, 0.75f, 1f, 0.8f);
        public float glowThickness = 5f;

        private Outline outline;

        void Awake()
        {
            // Add an Outline directly to the target element
            Graphic graphic = GetComponent<Graphic>();
            if (graphic == null)
            {
                Debug.LogWarning("pb_SelectionHighlight requires a Graphic (Image/Text) component!");
                return;
            }

            outline = gameObject.AddComponent<Outline>();
            outline.effectColor = glowColor;
            outline.effectDistance = new Vector2(glowThickness, glowThickness);
            outline.useGraphicAlpha = false;
        }

        public void SetActive(bool active)
        {
            if (outline != null)
                outline.enabled = active;
        }

        void OnDestroy()
        {
            if (outline != null)
                Destroy(outline);
        }
    }
}
