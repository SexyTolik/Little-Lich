using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    public sealed class CombatHudView : MonoBehaviour
    {
        public ArenaHud Hud;
        public RectTransform WeaponPanel, SummonPanel, ProgressPanel;
        public GameObject ContextPanel;
        public TMP_Text Primary, Secondary, Context;
        public TMP_Text[] Names, ManaCosts, CorpseCosts, States, Keys;
        public Image[] Portraits, StateBackgrounds, CardFrames;
        public Button[] SummonButtons;
        ArenaSession session;
        ArenaPlayerInput input;
        StaffEquipment equipment;
        WeaponInventoryView inventory;
        float nextRefresh;
        TMP_Text primaryKey,secondaryKey;
        public static readonly Color Gold = new Color(.95f, .76f, .42f);
        public static readonly Color Warning = new Color(1, .65f, .35f);
        public static readonly Color Ready = new Color(.4f, 1, .62f);

        void Start()
        {
            session = Hud.Session;
            input = session.Player.GetComponent<ArenaPlayerInput>();
            equipment = session.Player.GetComponent<StaffEquipment>();
            inventory = GetComponentInParent<ArenaHud>().GetComponentInChildren<WeaponInventoryView>(true);
            foreach(var text in WeaponPanel.GetComponentsInChildren<TMP_Text>(true)){if(text.text=="LMB")primaryKey=text;if(text.text=="RMB")secondaryKey=text;}
            ReworkedText.Changed += Refresh;
            equipment.Changed += Refresh;
            Refresh();
        }

        void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .1f;
            Refresh();
        }

        void Refresh()
        {
            if (!session || !session.Summoning) return;
            if(primaryKey)primaryKey.gameObject.SetActive(!input.UsingTouch);if(secondaryKey)secondaryKey.gameObject.SetActive(!input.UsingTouch);
            Primary.text = WeaponInfo.Summary(equipment.Current, session.Player, false);
            Secondary.text = WeaponInfo.Summary(equipment.Current, session.Player, true);
            bool modal = session.Paused || session.Phase == ArenaPhase.Defeated || session.Shadow.IsModal || session.InventoryModal;
            WeaponPanel.gameObject.SetActive(!modal);
            SummonPanel.gameObject.SetActive(!modal);
            // Make room for the thumb stick and attack controls on phones.
            var canvas = (RectTransform)Hud.Canvas.transform;
            float availableWidth = canvas.rect.width - (inventory && inventory.IsOpen ? 442 : 0);
            bool stacked = availableWidth < 820;
            WeaponPanel.anchoredPosition = new Vector2(20, input.UsingTouch ? 208 : stacked ? 192 : 20);
            float center = stacked ? availableWidth * .5f : Mathf.Clamp(availableWidth * .5f, 573, availableWidth - 255);
            SummonPanel.anchoredPosition = new Vector2(center - canvas.rect.width * .5f, input.UsingTouch ? 112 : 20);
            ProgressPanel.anchoredPosition = new Vector2(inventory && inventory.IsOpen ? -442 : -20, -18);
            for (int i = 0; i < 2; i++)
            {
                var definition = session.Summoning.Slots[i];
                var status = session.Summoning.Status(i);
                Names[i].text = ReworkedText.Name(definition);
                ManaCosts[i].text = ReworkedText.Format("info.mana", status.Mana);
                CorpseCosts[i].text = ReworkedText.Format("summon.corpses", status.CorpsesNearby, status.CorpsesRequired);
                ManaCosts[i].gameObject.SetActive(!status.Ready);
                CorpseCosts[i].gameObject.SetActive(!status.Ready);
                Keys[i].text = input.UsingTouch ? (i + 1).ToString() : i == 0 ? "Q" : "E";
                Portraits[i].sprite = ReworkedMenuNavigation.UnitIcon(definition);
                Portraits[i].enabled = Portraits[i].sprite;
                States[i].text = StatusText(status);
                States[i].color = status.Ready ? Ready : Warning;
                StateBackgrounds[i].color = status.Ready ? new Color(.12f, .32f, .23f) : new Color(.23f, .18f, .15f);
                CardFrames[i].color = status.Ready ? Gold : new Color(.65f, .67f, .7f);
                SummonButtons[i].interactable = status.Ready;
            }
            string context = string.Empty;
            if (!modal)
            {
                var portal=session.Rooms?session.Rooms.Portal:null;
                if(portal&&portal.InRange)
                    context=ReworkedText.Get(input.UsingTouch?"context.portalTouch":"context.portal");
                else
                {
                    foreach (var drop in FindObjectsByType<StaffPickup>(FindObjectsSortMode.None))
                    {
                        if (Time.time < drop.AvailableAt || Vector2.Distance(drop.transform.position, session.Player.transform.position) > 1.4f) continue;
                        context = ReworkedText.Format(input.UsingTouch ? "context.pickupTouch" : "context.pickup", ReworkedText.Name(drop.Definition));
                        break;
                    }
                }
            }
            if(input.UsingTouch){var label=Hud.Interact.GetComponentInChildren<TMP_Text>();if(label)label.text=context.Length>0?context:ReworkedText.Get("touch.interact");}
            Context.text = context;
            ContextPanel.SetActive(context.Length > 0);
        }

        string StatusText(SummonStatus status)
        {
            switch (status.Block)
            {
                case SummonBlock.None: return ReworkedText.Get("summon.ready");
                case SummonBlock.Cooldown: return ReworkedText.Format("summon.cooldown", status.Cooldown);
                case SummonBlock.ArmyFull: return ReworkedText.Get("summon.armyFull");
                case SummonBlock.Corpses: return ReworkedText.MissingCorpses(status.CorpsesRequired - status.CorpsesNearby);
                case SummonBlock.Mana: return ReworkedText.Format("summon.missingMana", status.Mana - session.Player.Vitals.Mana);
                default: return ReworkedText.Get("summon.unavailable");
            }
        }

        void OnDestroy()
        {
            ReworkedText.Changed -= Refresh;
            if (equipment) equipment.Changed -= Refresh;
        }
    }
}
