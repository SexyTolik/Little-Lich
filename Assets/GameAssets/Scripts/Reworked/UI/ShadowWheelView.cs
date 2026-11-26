using TMPro;
using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class ShadowWheelView : MonoBehaviour
    {
        public RectTransform Panel, Disk;
        public TMP_Text[] SectorLabels;
        public UnityEngine.UI.Button Spin, NextWave;
        public TMP_Text SpinLabel;
        ArenaSession session;

        public void Bind(ArenaSession arena)
        {
            session = arena;
            Spin.onClick.AddListener(session.Shadow.Spin);
            NextWave.onClick.AddListener(session.Shadow.Skip);
        }

        public void Refresh()
        {
            var shadow = session.Shadow;
            bool open = shadow.State == ArenaShop.Stage.Open;
            Spin.interactable = open && shadow.Sectors.Count == 4 && session.Wallet.Coins >= shadow.Price;
            NextWave.interactable = open;
            SpinLabel.text = ReworkedText.Format("shadow.spin", shadow.Price);
            for (int i = 0; i < SectorLabels.Length; i++)
            {
                if (i >= shadow.Sectors.Count) { SectorLabels[i].text = "—"; continue; }
                var reward = shadow.Sectors[i];
                string name = reward.Weapon ? ReworkedText.Name(reward.Weapon) :
                    reward.Minion ? ReworkedText.Name(reward.Minion) : "—";
                SectorLabels[i].text = name + "\n25%";
            }
        }

        public void PlaceAbove(Camera camera, Canvas canvas, Vector3 merchant)
        {
            var root = (RectTransform)canvas.transform;
            var screen = camera.WorldToScreenPoint(merchant + Vector3.up * 1.2f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var anchor);
            var bounds = root.rect;
            float halfWidth = Panel.rect.width * .5f;
            float halfHeight = Panel.rect.height * .5f;
            Panel.anchoredPosition = new Vector2(
                Mathf.Clamp(anchor.x, bounds.xMin + halfWidth + 8, bounds.xMax - halfWidth - 8),
                Mathf.Clamp(anchor.y + halfHeight, bounds.yMin + halfHeight + 8, bounds.yMax - halfHeight - 8));
            float angle = session.Shadow.Rotation;
            Disk.localRotation = Quaternion.Euler(0, 0, angle);
            foreach (var sector in SectorLabels)
                sector.rectTransform.localRotation = Quaternion.Euler(0, 0, -angle);
        }
    }
}
