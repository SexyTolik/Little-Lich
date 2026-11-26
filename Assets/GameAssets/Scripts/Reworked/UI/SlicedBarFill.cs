using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class SlicedBarFill : MonoBehaviour
    {
        public Image Background;
        public RectTransform Clip;
        Image image;
        RectTransform rect;

        void OnEnable() => Refresh();
        void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (!Background || !Clip) return;
            if (!image) { image = GetComponent<Image>(); rect = image.rectTransform; }
            // Keep the sliced sprite at full track width; reveal it without stretching its corners.
            float width = Background.rectTransform.rect.width;
            if (!Mathf.Approximately(rect.sizeDelta.x, width)) rect.sizeDelta = new Vector2(width, 0);
            Vector2 edge = new Vector2(image.fillAmount, 1);
            if (Clip.anchorMax != edge) Clip.anchorMax = edge;
            if (!Mathf.Approximately(image.pixelsPerUnitMultiplier, Background.pixelsPerUnitMultiplier))
                image.pixelsPerUnitMultiplier = Background.pixelsPerUnitMultiplier;
        }
    }
}
