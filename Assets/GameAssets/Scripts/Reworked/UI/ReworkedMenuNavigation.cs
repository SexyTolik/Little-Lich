using System;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    public sealed class ReworkedMenuNavigation : MonoBehaviour
    {
        enum Page { Home, Bestiary, Shop, Settings }

        public GameBalance Balance;
        public CatalogCard CardPrefab, ShopCardPrefab;
        public Transform BestiaryContent, ShopContent;
        public GameObject Home, Bestiary, Shop, Settings;
        public TMP_Text Storage;
        public UnityEngine.UI.Image[] LoadoutIcons;
        public Sprite EquippedButton, MinionManaIcon, MinionCorpsesIcon;
        public UnityEngine.UI.Button Play, OpenBestiary, OpenShop, OpenSettings;
        public Button WeaponTab, SummonTab;
        bool minionsTab;
        public UnityEngine.UI.Button BestiaryBack, ShopBack, SettingsBack, English, Russian;
        public UnityEngine.UI.ScrollRect BestiaryScroll, ShopScroll;
        public UpgradeWindow Upgrades;
        public UnityEngine.UI.Button OpenUpgrades;
        PlayerProfile profile;
        Page page;
        JuiceAudio feedbackAudio;
        Tween pageEntrance;

        void Start()
        {
            if (!Balance) return;
            profile = PlayerProfile.Load();
            feedbackAudio = JuiceAudio.On(gameObject);
            feedbackAudio.Volume = Balance.Feedback == null ? JuiceSettings.Default.SoundVolume : Balance.Feedback.SoundVolume;
            JuiceButton.Bind(transform, feedbackAudio);
            Play.onClick.AddListener(LaunchArena);
            if(WeaponTab)WeaponTab.onClick.AddListener(()=>ShowLoadoutType(false));
            if(SummonTab)SummonTab.onClick.AddListener(()=>ShowLoadoutType(true));
            OpenBestiary.onClick.AddListener(() => Open(Page.Bestiary));
            OpenShop.onClick.AddListener(() => Open(Page.Shop));
            OpenSettings.onClick.AddListener(() => Open(Page.Settings));
            if (Upgrades)
            {
                OpenUpgrades.onClick.AddListener(() => { Upgrades.gameObject.SetActive(true); Upgrades.Refresh(); });
                Upgrades.Purchased += () => { profile = PlayerProfile.Load(); Refresh(); };
            }
            BestiaryBack.onClick.AddListener(() => Open(Page.Home));
            ShopBack.onClick.AddListener(() => Open(Page.Home));
            SettingsBack.onClick.AddListener(() => Open(Page.Home));
            English.onClick.AddListener(() => ReworkedText.SelectLocale("en"));
            Russian.onClick.AddListener(() => ReworkedText.SelectLocale("ru"));
            ReworkedText.Changed += Refresh;
            PlayerProfile.ProgressReset += ReloadProfile;
            Open(Page.Home);
            if(!profile.TutorialCompleted&&!RunLaunch.ReturningFromReplay)LaunchArena();
            RunLaunch.ReturningFromReplay=false;
        }

        void Open(Page next)
        {
            page = next;
            Home.SetActive(page == Page.Home);
            Bestiary.SetActive(page == Page.Bestiary);
            Shop.SetActive(page == Page.Shop);
            Settings.SetActive(page == Page.Settings);
            var screen = page == Page.Bestiary ? Bestiary : page == Page.Shop ? Shop : page == Page.Settings ? Settings : Home;
            if (pageEntrance.isAlive) pageEntrance.Complete();
            var group = screen.GetComponent<CanvasGroup>();
            if (!group) group = screen.AddComponent<CanvasGroup>();
            pageEntrance = Tween.Alpha(group, .38f, 1f, .2f, Ease.OutCubic, useUnscaledTime: true);
            Refresh();
            if (page == Page.Shop) ShopScroll.verticalNormalizedPosition = 1;
            if (page == Page.Bestiary) BestiaryScroll.verticalNormalizedPosition = 1;
        }

        void Refresh()
        {
            Storage.text = profile.Souls.ToString();
            LoadoutIcons[0].sprite = profile.StartingWeapon(Balance).Sprite;
            LoadoutIcons[1].sprite = UnitIcon(profile.StartingMinion(Balance, 0));
            LoadoutIcons[2].sprite = UnitIcon(profile.StartingMinion(Balance, 1));
            if (page == Page.Bestiary) FillBestiary();
            if (page == Page.Shop) FillShop();
        }

        void FillBestiary()
        {
            Clear(BestiaryContent);
            foreach (var entry in Balance.Enemies)
            {
                var unit = entry.Unit;
                if (!unit) continue;
                var card = MakeCard(BestiaryContent, UnitIcon(unit), ReworkedText.Name(unit));
                card.Details.text = ReworkedText.Get("unit." + unit.Id + ".desc");
                SetStats(card, unit.Health, unit.Damage, unit.Speed, unit.Range, entry.FirstWave, entry.Souls);
            }
            foreach (var entry in Balance.Minions)
            {
                var unit = entry.Unit;
                if (!unit) continue;
                var card = MakeCard(BestiaryContent, UnitIcon(unit), ReworkedText.Name(unit));
                card.Details.text = ReworkedText.Get("unit." + unit.Id + ".desc");
                SetStats(card, unit.Health, unit.Damage, unit.Speed, unit.Range, unit.ManaCost, unit.CorpseCost);
                card.StatIcons[4].sprite = MinionManaIcon;
                card.StatIcons[5].sprite = MinionCorpsesIcon;
            }
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)BestiaryContent);
        }

        void ShowLoadoutType(bool summons){minionsTab=summons;FillShop();ShopScroll.verticalNormalizedPosition=1;}

        void FillShop()
        {
            Clear(ShopContent);
            if(!minionsTab)foreach (var weapon in Balance.Weapons)
            {
                if (!weapon) continue;
                var card = MakeCard(ShopContent, weapon.Sprite, ReworkedText.Name(weapon));
                card.Details.text = ReworkedText.Get("loadout.weapon") + "\n" + ReworkedText.Get("weapon." + weapon.Id + ".desc");
                foreach (var icon in card.StatIcons) icon.transform.parent.gameObject.SetActive(false);
                if (profile.Owns(Balance, weapon))
                {
                    bool equipped = profile.StartingWeapon(Balance) == weapon;
                    card.SelectionFrame.enabled = equipped;
                    ActionButton(card.FirstAction, card.FirstLabel, ReworkedText.Get(equipped ? "shop.equipped" : "shop.equip"), !equipped,
                        () => { profile.Weapon = weapon.Id; SaveSelection(); });
                    if (equipped) StyleEquipped(card.FirstAction);
                }
                else Buy(card, weapon.Price, () => profile.Buy(weapon.Id, weapon.Price, profile.PurchasedWeapons));
            }

            if(minionsTab)foreach (var entry in Balance.Minions)
            {
                var unit = entry.Unit;
                if (!unit) continue;
                var card = MakeCard(ShopContent, UnitIcon(unit), ReworkedText.Name(unit));
                card.Details.text = ReworkedText.Get("loadout.summon") + "\n" + ReworkedText.Get("unit." + unit.Id + ".desc");
                SetStats(card, unit.ManaCost, unit.CorpseCost, unit.SummonCooldown);
                if (profile.Owns(Balance, unit))
                {
                    card.SelectionFrame.enabled = profile.StartingMinion(Balance, 0) == unit || profile.StartingMinion(Balance, 1) == unit;
                    EquipMinion(card.FirstAction, card.FirstLabel, unit, 0);
                    EquipMinion(card.SecondAction, card.SecondLabel, unit, 1);
                }
                else Buy(card, entry.Price, () => profile.Buy(unit.Id, entry.Price, profile.PurchasedMinions));
            }
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)ShopContent);
        }

        void EquipMinion(UnityEngine.UI.Button button, TMP_Text label, UnitDefinition unit, int slot)
        {
            bool equipped = profile.StartingMinion(Balance, slot) == unit;
            ActionButton(button, label, ReworkedText.Format(equipped ? "ui.slotSelected" : "ui.slotAdd", slot + 1), !equipped, () =>
            {
                if (slot == 0) profile.SlotOne = unit.Id;
                else profile.SlotTwo = unit.Id;
                SaveSelection();
            });
            if (equipped) StyleEquipped(button);
        }

        void StyleEquipped(UnityEngine.UI.Button button)
        {
            button.image.sprite = EquippedButton;
            var colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
        }

        static void SetStats(CatalogCard card, params float[] values)
        {
            for (int i = 0; i < values.Length; i++)
                card.Stats[i].text = ReworkedText.Format("ui.number", values[i]);
        }

        void Buy(CatalogCard card, int price, Func<bool> purchase)
        {
            ActionButton(card.FirstAction, card.FirstLabel, ReworkedText.Format("shop.buy", price), profile.Souls >= price,
                () => { if (purchase()) Refresh(); });
        }

        void SaveSelection() { profile.Save(); Refresh(); }

        static void ActionButton(UnityEngine.UI.Button button, TMP_Text label, string text, bool active, Action action)
        {
            button.gameObject.SetActive(true);
            button.interactable = active;
            label.text = text;
            button.onClick.AddListener(() => action());
        }

        public static Sprite UnitIcon(UnitDefinition unit)
        {
            if (!unit) return null;
            var actor = unit.Prefab ? unit.Prefab.GetComponent<UnitActor>() : null;
            return actor && actor.Graphics && actor.Graphics.sprite ? actor.Graphics.sprite : unit.Icon;
        }

        CatalogCard MakeCard(Transform parent, Sprite icon, string title)
        {
            var card = Instantiate(parent == ShopContent ? ShopCardPrefab : CardPrefab, parent);
            JuiceButton.Bind(card.transform, feedbackAudio);
            card.Icon.sprite = icon;
            card.Icon.enabled = icon;
            card.Title.text = title;
            if (card.FirstAction) card.FirstAction.gameObject.SetActive(false);
            if (card.SecondAction) card.SecondAction.gameObject.SetActive(false);
            return card;
        }

        static void Clear(Transform content)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var child = content.GetChild(i).gameObject;
                child.SetActive(false);
                child.transform.SetParent(null, false);
                Destroy(child);
            }
        }

        public void LaunchArena()
        {
            Time.timeScale = 1;
            SceneManager.LoadScene("ReworkedArena");
        }
        public void LaunchRitual(){RunLaunch.BeginRitual(Balance);}

        void ReloadProfile()
        {
            profile = PlayerProfile.Load();
            if (Upgrades) Upgrades.Refresh();
            Refresh();
        }

        void OnDestroy()
        {
            ReworkedText.Changed -= Refresh;
            PlayerProfile.ProgressReset -= ReloadProfile;
        }
    }
}
