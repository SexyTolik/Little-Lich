using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    public sealed class UpgradeWindow : MonoBehaviour
    {
        public GameBalance Balance;
        public Button[] BuyButtons;
        public TMP_Text[] Prices, Bonuses;
        public Image[] Cells;
        public Button Close;
        public TMP_Text Souls;
        public event System.Action Purchased;

        void Start()
        {
            for (int i = 0; i < BuyButtons.Length; i++)
            {
                int index = i;
                BuyButtons[i].onClick.AddListener(() => Buy(index));
            }
            Close.onClick.AddListener(() => gameObject.SetActive(false));
        }

        void OnEnable()
        {
            ReworkedText.Changed += Refresh;
            Refresh();
            PrimeTween.Tween.Scale(transform.GetChild(0), .9f, 1f, .22f, PrimeTween.Ease.OutBack, useUnscaledTime: true);
        }

        void OnDisable() => ReworkedText.Changed -= Refresh;

        void Buy(int index)
        {
            var profile = PlayerProfile.Load();
            if (!profile.BuyUpgrade(Balance.MetaUpgrades.Upgrades[index])) return;
            Refresh();
            Purchased?.Invoke();
        }

        public void Refresh()
        {
            if (!Balance || !Balance.MetaUpgrades) return;
            var profile = PlayerProfile.Load();
            Souls.text = profile.Souls.ToString();
            for (int i = 0; i < BuyButtons.Length; i++)
            {
                var upgrade = Balance.MetaUpgrades.Upgrades[i];
                int level = profile.UpgradeLevel(upgrade.Stat);
                bool max = level >= upgrade.MaxLevel;
                Prices[i].text = max ? ReworkedText.Get("upgrade.max") : upgrade.Prices[level].ToString();
                BuyButtons[i].interactable = !max && profile.Souls >= upgrade.Prices[level];
                float bonus = upgrade.Bonus(level);
                bool percent = upgrade.Stat == MetaStat.Damage || upgrade.Stat == MetaStat.Health || upgrade.Stat == MetaStat.Mana || upgrade.Stat == MetaStat.Speed;
                Bonuses[i].text = percent ? "+" + (bonus * 100).ToString("0") + "%" : "+" + bonus.ToString("0.##");
                for (int j = 0; j < 10; j++)
                    Cells[i * 10 + j].color = j < level ? new Color(.59f, .29f, .86f) : new Color(.13f, .15f, .20f);
            }
        }
    }
}
