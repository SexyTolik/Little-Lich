using TMPro;
using UnityEngine;
using PrimeTween;

namespace LittleLich.Reworked
{
    public sealed class ShadowWheelView : MonoBehaviour
    {
        public RectTransform Panel, Disk;
        public TMP_Text[] SectorLabels;
        public UnityEngine.UI.Button Spin, NextWave;
        public TMP_Text SpinLabel;
        [Min(0.01f)] public float AppearanceSeconds = .35f;
        [Range(.5f, 1f)] public float AppearanceScale = .86f;
        ArenaSession session;
        CanvasGroup appearance;
        Vector3 restingScale;
        Tween fadeMotion, scaleMotion;

        void Awake()
        {
            restingScale = Panel.localScale;
            appearance = GetComponent<CanvasGroup>();
            if (!appearance) appearance = gameObject.AddComponent<CanvasGroup>();
        }

        void OnEnable()
        {
            // The reward pauses gameplay, so its entrance uses real time.
            appearance.alpha = 0;
            Panel.localScale = restingScale * AppearanceScale;
            fadeMotion = Tween.Alpha(appearance, 1, AppearanceSeconds, Ease.OutCubic, useUnscaledTime: true);
            scaleMotion = Tween.Scale(Panel, restingScale, AppearanceSeconds, Ease.OutBack, useUnscaledTime: true);
        }

        void OnDisable()
        {
            if (fadeMotion.isAlive) fadeMotion.Stop();
            if (scaleMotion.isAlive) scaleMotion.Stop();
            if (appearance) appearance.alpha = 1;
            if (Panel) Panel.localScale = restingScale;
        }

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
            Spin.interactable = open && shadow.Sectors.Count == 4 && !shadow.FreeUsed;
            NextWave.interactable = open;
            SpinLabel.text = ReworkedText.Get("wheel.free");
            for (int i = 0; i < SectorLabels.Length; i++)
            {
                if (i >= shadow.Sectors.Count) { SectorLabels[i].text = "—"; continue; }
                var reward = shadow.Sectors[i];
                string name = reward.Name;
                SectorLabels[i].text = name + "\n25%";
            }
        }

        public void PlaceCentered()
        {
            Panel.anchorMin=Panel.anchorMax=new Vector2(.5f,.5f);Panel.pivot=new Vector2(.5f,.5f);
            Panel.anchoredPosition=Vector2.zero;
            float angle = session.Shadow.Rotation;
            Disk.localRotation = Quaternion.Euler(0, 0, angle);
            foreach (var sector in SectorLabels)
                sector.rectTransform.localRotation = Quaternion.Euler(0, 0, -angle);
        }
    }
}
