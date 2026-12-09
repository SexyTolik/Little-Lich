using System.Collections.Generic;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked
{
    public sealed class ArenaHud : MonoBehaviour
    {
        public ArenaSession Session;
        public TMP_FontAsset Font;
        public Canvas Canvas;
        public TMP_Text Vitals, HealthValue, ManaValue, Wave, Enemies, Incoming, Weapon, Army, Corpses, Notice;
        public GameObject TouchControls, DesktopControls, Defeat, Pause, RotateHint, MinionReward;
        public TMP_Text[] SummonLabels, DesktopSummonLabels, DefeatValues;
        public UnityEngine.UI.Image HealthFill, ManaFill, WeaponIcon;
        public UnityEngine.UI.Image[] SummonIcons, DesktopSummonIcons;
        public TMP_Text MinionRewardLabel;
        public UnityEngine.UI.Button Interact, Cast, SummonOne, SummonTwo, PauseButton;
        public UnityEngine.UI.Button Continue, PauseRestart, PauseMenu, DefeatRestart, DefeatMenu;
        public UnityEngine.UI.Button SlotOne, SlotTwo, Decline;
        public UnityEngine.UI.Button EndRun;
        public ArenaTouchStick Stick;
        public TouchAttackButton Attack;
        public ShadowWheelView Wheel;
        public CombatHudView Compact;

        ArenaPlayerInput input;
        StaffEquipment equipment;
        Camera worldCamera;
        float nextRefresh;
        float lastHealth = -1, lastMana = -1;
        int lastSouls = -1, lastWave = -1;
        Tween healthTween, manaTween, soulTween, waveTween;
        Vector3 soulScale, waveScale;
        readonly Dictionary<Transform, (Vector3 Scale, Tween Motion)> popupMotion = new();

        void Start()
        {
            if (!Canvas) return;
            input = Session.Player.GetComponent<ArenaPlayerInput>();
            equipment = Session.Player.GetComponent<StaffEquipment>();
            worldCamera = Camera.main;
            soulScale = Vitals.transform.localScale;
            waveScale = Wave.transform.localScale;
            JuiceButton.Bind(transform, JuiceAudio.On(Session.gameObject));
            Stick.Input = input;
            Attack.Input = input;
            Interact.onClick.AddListener(input.Interact);
            Cast.onClick.AddListener(input.TouchCast);
            SummonOne.onClick.AddListener(() => Session.Summoning.Summon(0));
            SummonTwo.onClick.AddListener(() => Session.Summoning.Summon(1));
            PauseButton.onClick.AddListener(Session.TogglePause);
            if (Continue) Continue.onClick.AddListener(Session.TogglePause);
            if (PauseRestart) PauseRestart.onClick.AddListener(Session.Restart);
            if (DefeatRestart) DefeatRestart.onClick.AddListener(Session.Restart);
            if (PauseMenu) PauseMenu.onClick.AddListener(Session.Menu);
            if (EndRun) EndRun.onClick.AddListener(Session.EndRun);
            if (DefeatMenu) DefeatMenu.onClick.AddListener(Session.Menu);
            SlotOne.onClick.AddListener(() => Session.Shadow.ChooseSlot(0));
            SlotTwo.onClick.AddListener(() => Session.Shadow.ChooseSlot(1));
            Decline.onClick.AddListener(() => Session.Shadow.ChooseSlot(-1));
            Wheel.Bind(Session);
            Session.Changed += Refresh;
            ReworkedText.Changed += Refresh;
            Refresh();
        }

        void Update()
        {
            if (!Canvas || !Session.Shadow) return;
            var stage = Session.Shadow.State;
            if (Wheel.gameObject.activeSelf) Wheel.PlaceCentered();
            bool modal = stage >= ArenaShop.Stage.Open || Session.Paused || Session.Phase == ArenaPhase.Defeated;
            TouchControls.SetActive(input.UsingTouch && !modal);
            RotateHint.SetActive(input.UsingTouch && Screen.height > Screen.width && !modal);
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .12f;
            Refresh();
        }

        void Refresh()
        {
            if (!Session.Shadow) return;
            var hp = Session.Player.Vitals;
            EaseFill(HealthFill, hp.MaxHealth > 0 ? hp.Health / hp.MaxHealth : 0, ref lastHealth, ref healthTween);
            EaseFill(ManaFill, hp.MaxMana > 0 ? hp.Mana / hp.MaxMana : 0, ref lastMana, ref manaTween);
            HealthValue.text = ReworkedText.Format("ui.bar", hp.Health, hp.MaxHealth);
            ManaValue.text = ReworkedText.Format("ui.bar", hp.Mana, hp.MaxMana);
            Vitals.text = Session.Wallet.Coins.ToString();
            Wave.text = Session.Ritual?ReworkedText.Get("ritual.title"):Session.Training ? ReworkedText.Format("tutorial.room",Session.Tutorial.Room+1) : ReworkedText.Format("ui.wave", Session.Waves.Wave);
            if (lastSouls >= 0 && Session.Wallet.Coins > lastSouls)
                Pulse(Vitals.transform, soulScale, ref soulTween);
            if (lastWave >= 0 && Session.Waves.Wave > lastWave)
                Pulse(Wave.transform, waveScale, ref waveTween);
            lastSouls = Session.Wallet.Coins;
            lastWave = Session.Waves.Wave;
            int enemies=Session.Waves.Alive;
            if(Session.Training||Session.Ritual){enemies=0;foreach(var unit in Session.Units)if(unit&&unit.Team==Allegiance.Enemy&&unit.Vitals.Alive)enemies++;}
            Enemies.text = ReworkedText.Format("ui.enemies", enemies);
            int roomPending=Session.Rooms&&Session.Rooms.Current.Environment?Session.Rooms.Current.Environment.RemainingReinforcements:0;
            Incoming.text = Session.Ritual?ReworkedText.Get(Session.Ritual.Boss||Session.Ritual.Completed?"ritual.noReinforcements":"ritual.endless"):ReworkedText.Format("ui.incoming", Session.Waves.Pending+roomPending);
            Weapon.text = ReworkedText.Name(equipment.Current);
            WeaponIcon.sprite = equipment.Current ? equipment.Current.Sprite : null;
            WeaponIcon.enabled = WeaponIcon.sprite;
            Army.text = ReworkedText.Format("ui.army", Session.Summoning.Count, Session.Summoning.Capacity);
            Corpses.text = ReworkedText.Format("ui.corpses", Session.Summoning.NearbyCorpses);
            Notice.gameObject.SetActive(!Session.Training&&!Session.Shadow.IsModal);
            Notice.text = Session.NoticeKey == null ? Session.Message : ReworkedText.Format(Session.NoticeKey, Session.NoticeArguments);
            DesktopControls.SetActive(!Compact && !input.UsingTouch);
            for (int i = 0; i < SummonLabels.Length; i++)
            {
                var icon = ReworkedMenuNavigation.UnitIcon(Session.Summoning.Slots[i]);
                SummonIcons[i].sprite = DesktopSummonIcons[i].sprite = icon;
                SummonIcons[i].enabled = DesktopSummonIcons[i].enabled = icon;
                float remaining = Session.Summoning.Remaining(i);
                SummonLabels[i].text = remaining > 0 ? ReworkedText.Format("ui.seconds", remaining) : (i + 1).ToString();
                string key = i == 0 ? "Q" : "E";
                DesktopSummonLabels[i].text = remaining > 0 ? key + " · " + ReworkedText.Format("ui.seconds", remaining) : key;
            }

            bool defeated = Session.Phase == ArenaPhase.Defeated;
            if(Session.Ritual)
            {
                foreach(var retry in new[]{PauseRestart,DefeatRestart})if(retry)
                {
                    var label=retry.GetComponentInChildren<TMP_Text>();var localized=label?label.GetComponent<LocalizedLabel>():null;if(localized)localized.enabled=false;
                    if(label){label.text=ReworkedText.Get("ritual.retry")+" · "+Session.Balance.Ascension.EntrySouls;label.enableAutoSizing=true;}
                    retry.interactable=!Session.Ritual.Completed&&PlayerProfile.Load().Souls>=Session.Balance.Ascension.EntrySouls;
                }
            }
            bool showDefeat = defeated && (!Session.Effects || !Session.Effects.PlayerDeathGhost);
            bool openingDefeat = showDefeat && !Defeat.activeSelf;
            Show(Defeat, showDefeat);
            Show(Pause, Session.Paused && !defeated);
            if (defeated)
            {
                DefeatValues[0].text = Session.Waves.Wave.ToString();
                DefeatValues[1].text = Session.Kills.ToString();
                DefeatValues[2].text = Session.BankedSouls.ToString();
                if (openingDefeat)
                    for (int i = 0; i < DefeatValues.Length; i++)
                        Reveal(DefeatValues[i].transform, .13f + i * .065f);
            }

            var stage = Session.Shadow.State;
            // The wheel owns its entrance animation, including the backdrop fade.
            bool wheelVisible = !defeated && (stage == ArenaShop.Stage.Open || stage == ArenaShop.Stage.Spinning);
            if (Wheel.gameObject.activeSelf != wheelVisible) Wheel.gameObject.SetActive(wheelVisible);
            if (Wheel.gameObject.activeSelf) Wheel.Refresh();
            Show(MinionReward, !defeated && stage == ArenaShop.Stage.ChoosingSlot);
            if (MinionReward.activeSelf)
                MinionRewardLabel.text = ReworkedText.Format("reward.summary", ReworkedText.Name(Session.Shadow.Sectors[Session.Shadow.Winner].Minion),
                    ReworkedText.Name(Session.Summoning.Slots[0]), ReworkedText.Name(Session.Summoning.Slots[1]));
        }

        static void EaseFill(UnityEngine.UI.Image image, float value, ref float previous, ref Tween animation)
        {
            if (Mathf.Approximately(value, previous)) return;
            if (animation.isAlive) animation.Stop();
            if (previous < 0) image.fillAmount = value;
            else animation = Tween.Custom(image, image.fillAmount, value, .17f,
                (fill, amount) => fill.fillAmount = amount, Ease.OutCubic, useUnscaledTime: true);
            previous = value;
        }

        static void Pulse(Transform target, Vector3 scale, ref Tween animation)
        {
            if (animation.isAlive) animation.Stop();
            target.localScale = scale * 1.21f;
            animation = Tween.Scale(target, scale, .28f, Ease.OutBack, useUnscaledTime: true);
        }

        void Show(GameObject view, bool visible, Transform panel = null)
        {
            if (visible == view.activeSelf) return;
            view.SetActive(visible);
            if (visible) Reveal(panel ? panel : view.transform.Find("Panel"));
        }

        void Reveal(Transform panel, float delay = 0)
        {
            if (!panel) return;
            var scale = panel.localScale;
            if (popupMotion.TryGetValue(panel, out var previous))
            {
                if (previous.Motion.isAlive) previous.Motion.Stop();
                scale = previous.Scale;
            }
            var motion = Tween.Scale(panel, scale * .88f, scale, .26f, Ease.OutBack,
                startDelay: delay, useUnscaledTime: true);
            popupMotion[panel] = (scale, motion);
        }

        void OnDestroy()
        {
            if (Session) Session.Changed -= Refresh;
            ReworkedText.Changed -= Refresh;
        }
    }
}
