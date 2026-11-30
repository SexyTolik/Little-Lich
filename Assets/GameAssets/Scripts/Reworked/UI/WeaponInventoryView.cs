using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    public sealed class WeaponInventoryView : MonoBehaviour
    {
        public Button Open, Close, Cancel;
        public GameObject Panel;
        public Button[] Slots, Sell;
        public Image[] Icons, SlotFrames;
        public TMP_Text[] Names, SaleLabels;
        public TMP_Text[] SlotKeys;
        public TMP_Text SaleHint;
        public TMP_Text Title, DetailName, EquippedState, PrimaryDetails, SecondaryDetails, PassiveDetails, Description;
        public Image DetailIcon;
        public ScrollRect DetailsScroll;
        public TMP_Text ReplacementPrompt, CloseHint;
        public TMP_Text OpenLabel, PrimaryHeading, SecondaryHeading;
        InventoryRunBuffsView buffTabs;
        StaffEquipment equipment;
        ArenaHud hud;
        UnitActor player;
        int selected;
        float nextRefresh;
        public bool IsOpen => Panel && Panel.activeSelf;

        void Start()
        {
            hud = GetComponentInParent<ArenaHud>();
            player = hud.Session.Player;
            equipment = player.GetComponent<StaffEquipment>();
            buffTabs=GetComponent<InventoryRunBuffsView>();
            selected = equipment.EquippedSlot;
            equipment.Changed += OnEquipmentChanged;
            ReworkedText.Changed += Refresh;
            Open.onClick.AddListener(Toggle);
            Close.onClick.AddListener(ClosePanel);
            Cancel.onClick.AddListener(() => { equipment.ReplaceSlot(-1); ClosePanel(); });
            for (int i = 0; i < Slots.Length; i++)
            {
                int slot = i;
                Slots[i].onClick.AddListener(() =>
                {
                    if (equipment.HasPendingWeapon) equipment.ReplaceSlot(slot);
                    else equipment.SelectSlot(slot);
                    selected = slot;
                    Refresh();
                    ResetScroll();
                });
                Sell[i].onClick.AddListener(() => equipment.SellSlot(slot));
            }
            JuiceButton.Bind(transform, JuiceAudio.On(hud.Session.gameObject));
            Refresh();
        }

        public void Toggle()
        {
            if (!equipment || !player.Vitals.Alive || hud.Session.Paused || hud.Session.Shadow.IsModal) return;
            if (IsOpen) ClosePanel();
            else { if(buffTabs)buffTabs.ShowWeapons();selected = equipment.EquippedSlot; Panel.SetActive(true); Refresh(); ResetScroll(); hud.Session.Tutorial?.InventoryOpened(); }
        }

        public void ClosePanel()
        {
            if (equipment && equipment.HasPendingWeapon) equipment.ReplaceSlot(-1);
            Panel.SetActive(false);
        }

        void ResetScroll() { if (DetailsScroll) DetailsScroll.verticalNormalizedPosition = 1; }

        void OnEquipmentChanged()
        {
            selected = equipment.EquippedSlot;
            Refresh();
            ResetScroll();
        }

        void Refresh()
        {
            if (!equipment) return;
            bool replacing = equipment.HasPendingWeapon;
            bool touch = player.GetComponent<ArenaPlayerInput>().UsingTouch;
            if (OpenLabel) OpenLabel.text = ReworkedText.Get(touch ? "inventory.title" : "hud.inventoryKey");
            if (PrimaryHeading) PrimaryHeading.text = ReworkedText.Get(touch ? "hud.primaryTouchTitle" : "hud.primaryTitle");
            if (SecondaryHeading) SecondaryHeading.text = ReworkedText.Get(touch ? "hud.secondaryTouchTitle" : "hud.secondaryTitle");
            CloseHint.text = ReworkedText.Get(touch ? "menu.back" : "hud.closeKey");
            if (replacing) Panel.SetActive(true);
            Title.text = ReworkedText.Get("inventory.title");
            ReplacementPrompt.gameObject.SetActive(replacing);
            ReplacementPrompt.text = replacing ? ReworkedText.Format(equipment.PendingReward ? "inventory.rewardReplace" : "inventory.replace", ReworkedText.Name(equipment.PendingDefinition)) : string.Empty;
            Cancel.gameObject.SetActive(replacing);
            CloseHint.gameObject.SetActive(!replacing);
            for (int i = 0; i < Slots.Length; i++)
            {
                var weapon = equipment.Slots[i];
                Icons[i].sprite = weapon ? weapon.Sprite : null;
                Icons[i].enabled = Icons[i].sprite;
                Names[i].text = weapon ? ReworkedText.Name(weapon) : ReworkedText.Get("inventory.empty");
                Sell[i].gameObject.SetActive(!replacing && weapon && selected == i);
                Sell[i].interactable = equipment.CanSellSlot(i);
                SlotFrames[i].color = weapon && equipment.EquippedSlot == i ? CombatHudView.Gold : Color.white;
                if (SlotKeys != null && i < SlotKeys.Length && SlotKeys[i]) SlotKeys[i].text = (i + 1).ToString();
                SaleLabels[i].text = ReworkedText.Format("inventory.sell", equipment.SalePrice(i));
            }
            var shown = replacing ? equipment.PendingDefinition : equipment.Slots[selected];
            if (SaleHint) SaleHint.text = ReworkedText.Get(!replacing && shown && equipment.WeaponCount == 1 ? "inventory.lastWeapon" : "hud.scroll");
            DetailName.text = shown ? ReworkedText.Name(shown) : ReworkedText.Get("inventory.empty");
            DetailName.gameObject.SetActive(!replacing);
            DetailIcon.gameObject.SetActive(!replacing);
            EquippedState.gameObject.SetActive(!replacing && shown);
            EquippedState.text = ReworkedText.Get(replacing ? "inventory.pickup" : selected == equipment.EquippedSlot ? "inventory.equipped" : "inventory.stored");
            DetailIcon.sprite = shown ? shown.Sprite : null;
            DetailIcon.enabled = DetailIcon.sprite;
            PrimaryDetails.text = WeaponInfo.Details(shown, player, false);
            SecondaryDetails.text = WeaponInfo.Details(shown, player, true);
            PassiveDetails.text = WeaponInfo.Passives(shown);
            Description.text = shown ? ReworkedText.Get("weapon." + shown.Id + ".desc") : string.Empty;
        }

        void Update()
        {
            if (!equipment) return;
            if (Keyboard.current?.iKey.wasPressedThisFrame == true) Toggle();
            bool alive = player.Vitals.Alive;
            Open.gameObject.SetActive(alive && !hud.Session.Paused && !hud.Session.Shadow.IsModal && !hud.Session.InventoryModal);
            if (!alive || (hud.Session.Paused && !equipment.HasPendingWeapon) || hud.Session.Shadow.IsModal) Panel.SetActive(false);
            if (IsOpen && Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .15f; Refresh(); }
            var canvas = GetComponentInParent<Canvas>().GetComponent<RectTransform>();
            var dropdown = Panel.GetComponent<RectTransform>();
            dropdown.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(410, canvas.rect.width - 32));
            Open.GetComponent<RectTransform>().anchoredPosition = new Vector2(-20, player.GetComponent<ArenaPlayerInput>().UsingTouch ? 244 : 20);
            if (!IsOpen && Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .15f; Refresh(); }
        }

        void OnDestroy()
        {
            if (equipment) equipment.Changed -= OnEquipmentChanged;
            ReworkedText.Changed -= Refresh;
        }
    }
}
