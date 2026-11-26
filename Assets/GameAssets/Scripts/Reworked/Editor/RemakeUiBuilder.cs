using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;

namespace LittleLich.Reworked.Editor
{
    internal static partial class RemakeUiBuilder
    {
        internal const string Folder = ReworkArenaBuilder.Root + "/UI/Prefabs";
        static readonly Color Ink = new Color(.048f, .06f, .085f, .98f);
        static readonly Color Paper = new Color(.91f, .89f, .82f);
        static readonly Color Gold = new Color(.95f, .76f, .42f);
        static readonly Color Edge = new Color(.32f, .28f, .21f);
        static readonly Vector2 Center = new Vector2(.5f, .5f);
        static TMP_FontAsset font, displayFont;

        [MenuItem("Little Lich/Reworked/Regenerate UI prefabs")]
        public static void RebuildPresentation()
        {
            AssetDatabase.Refresh();
            RemakeUiSkin.Import();
            var assets = ReworkArenaBuilder.Root;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assets + "/Fonts/ArenaFont.asset");
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(assets + "/Balance/GameBalance.asset");
            MakeArena(bodyFont);
            MakeMenu(bodyFont, balance);
            UpdateRoomUi(balance);
            UpdateCombatUi();
            AssetDatabase.SaveAssets();
            ReworkVerification.Run();
        }

        internal static ArenaHud MakeArena(TMP_FontAsset useFont)
        {
            font = useFont;
            displayFont = RemakeUiSkin.DisplayFont(font);
            var root = MakeCanvas("ArenaHud");
            var hud = root.gameObject.AddComponent<ArenaHud>();
            hud.Font = font;
            hud.Canvas = root.GetComponent<Canvas>();
            var topLeft = new Vector2(0, 1);
            var topRight = new Vector2(1, 1);
            var vitals = Frame(root, "Vitals", "Panel", topLeft, new Vector2(20, -18), new Vector2(274, 164));
            (hud.HealthFill, hud.HealthValue) = VitalBar(vitals, "Health", "Heart", -27);
            (hud.ManaFill, hud.ManaValue) = VitalBar(vitals, "Mana", "Drop", -63);
            Icon(vitals, "SoulsIcon", "Soul", new Vector2(18, -87), new Vector2(26, 26), topLeft);
            hud.Vitals = Text(vitals, "Values", "", new Vector2(55, -87), new Vector2(191, 26), 22, TextAlignmentOptions.Left, topLeft);
            hud.WeaponIcon = Icon(vitals, "WeaponIcon", null, new Vector2(18, -122), new Vector2(27, 27), topLeft);
            hud.Weapon = Text(vitals, "Weapon", "", new Vector2(55, -122), new Vector2(200, 27), 18, TextAlignmentOptions.Left, topLeft);
            hud.Weapon.color = Gold;

            var progress = Frame(root, "Progress", "Panel", topRight, new Vector2(-20, -18), new Vector2(213, 172));
            hud.Wave = HudRow(progress, "Wave", "Sword", -13, 22);
            hud.Wave.color = Gold;
            Rule(progress, "WaveRule", new Vector2(0, 39), 168);
            hud.Enemies = HudRow(progress, "Enemies", "Skull", -48, 17);
            hud.Incoming = HudRow(progress, "Incoming", "Wave", -77, 17);
            hud.Army = HudRow(progress, "Army", "Group", -106, 17);
            hud.Corpses = HudRow(progress, "Corpses", "Skull", -135, 17);

            hud.PauseButton = Action(root, "PauseButton", "", new Vector2(0, -19), new Vector2(62, 48), new Vector2(.5f, 1), "Pause");
            hud.Notice = Text(root, "Notice", "", new Vector2(0, -78), new Vector2(645, 56), 22, anchor: new Vector2(.5f, 1));
            hud.Notice.color = Gold;
            hud.Notice.fontStyle = FontStyles.Bold;
            var controls = Frame(root, "DesktopControls", "Panel", new Vector2(.5f, 0), new Vector2(0, 18), new Vector2(765, 92));
            hud.DesktopControls = controls.gameObject;
            ControlHint(controls, "Movement", "Move", "WASD", -301);
            ControlHint(controls, "AttackHint", "Sword", "ui.mouse", -185);
            ControlHint(controls, "SummonHint", "Group", "ui.summon", 179);
            ControlHint(controls, "InteractHint", "Hand", "ui.interact", 302);
            hud.DesktopSummonLabels = new TMP_Text[2];
            hud.DesktopSummonIcons = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var slot = Frame(controls, "DesktopSlot" + (i + 1), "Selected", Center, new Vector2(i == 0 ? -55 : 55, 11), new Vector2(97, 104));
                hud.DesktopSummonIcons[i] = Icon(slot, "Portrait", null, new Vector2(0, 12), new Vector2(50, 50));
                hud.DesktopSummonLabels[i] = Text(slot, "Key", "", new Vector2(0, -34), new Vector2(86, 25), 20);
                hud.DesktopSummonLabels[i].color = Gold;
            }
            hud.RotateHint = Text(root, "RotateHint", "hud.rotate", new Vector2(0, 226), new Vector2(580, 55), 24, anchor: new Vector2(.5f, 0)).gameObject;

            var touch = MakeTouch(root);
            hud.TouchControls = touch.gameObject;
            hud.Stick = touch.GetComponentInChildren<ArenaTouchStick>(true);
            hud.Attack = touch.GetComponentInChildren<TouchAttackButton>(true);
            hud.Cast = Find<Button>(touch, "Cast");
            hud.Interact = Find<Button>(touch, "Interact");
            hud.SummonOne = Find<Button>(touch, "SummonOne");
            hud.SummonTwo = Find<Button>(touch, "SummonTwo");
            hud.SummonLabels = new[] { hud.SummonOne.GetComponentInChildren<TMP_Text>(), hud.SummonTwo.GetComponentInChildren<TMP_Text>() };
            hud.SummonIcons = new[] { Find<Image>(touch, "TouchSlotOneIcon"), Find<Image>(touch, "TouchSlotTwoIcon") };

            hud.Wheel = MakeWheel(root).GetComponent<ShadowWheelView>();
            var reward = MakeReward(root);
            hud.MinionReward = reward.gameObject;
            hud.MinionRewardLabel = Find<TMP_Text>(reward, "RewardSummary");
            hud.SlotOne = Find<Button>(reward, "SlotOne");
            hud.SlotTwo = Find<Button>(reward, "SlotTwo");
            hud.Decline = Find<Button>(reward, "Decline");

            var pause = MakeRunModal(root, "Pause", "pause.title", true);
            hud.Pause = pause.gameObject;
            hud.Continue = Find<Button>(pause, "Continue");
            hud.PauseRestart = Find<Button>(pause, "Restart");
            hud.PauseMenu = Find<Button>(pause, "Menu");
            var defeat = MakeRunModal(root, "Defeat", "death.title", false);
            hud.Defeat = defeat.gameObject;
            hud.DefeatValues = new[] { Find<TMP_Text>(defeat, "WaveValue"), Find<TMP_Text>(defeat, "KillsValue"), Find<TMP_Text>(defeat, "SoulsValue") };
            hud.DefeatRestart = Find<Button>(defeat, "Restart");
            hud.DefeatMenu = Find<Button>(defeat, "Menu");

            foreach (var panel in new[] { hud.TouchControls, hud.RotateHint, hud.Wheel.gameObject, hud.MinionReward, hud.Pause, hud.Defeat })
                panel.SetActive(false);
            return Save(root, null).GetComponent<ArenaHud>();
        }

        static (Image Fill, TMP_Text Value) VitalBar(RectTransform parent, string name, string symbol, float y)
        {
            var topLeft = new Vector2(0, 1);
            Icon(parent, name + "Icon", symbol, new Vector2(18, y + 5), new Vector2(26, 26), topLeft);
            var track = Frame(parent, name + "Track", "BarTrack", topLeft, new Vector2(54, y), new Vector2(197, 20));
            var fill = Full("Fill", track);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var image = fill.gameObject.AddComponent<Image>();
            image.sprite = RemakeUiSkin.Sprite(name);
            image.type = Image.Type.Sliced;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.raycastTarget = false;
            VitalBarLayoutUpgrade.Configure(image, track.GetComponent<Image>());
            var value = Text(track, name + "Value", "", Vector2.zero, new Vector2(190, 21), 16);
            value.fontStyle = FontStyles.Bold;
            return (image, value);
        }

        static TMP_Text HudRow(Transform parent, string name, string icon, float y, int size)
        {
            var topLeft = new Vector2(0, 1);
            Icon(parent, name + "Icon", icon, new Vector2(14, y), new Vector2(22, 22), topLeft);
            return Text(parent, name, "", new Vector2(46, y), new Vector2(150, 25), size, TextAlignmentOptions.Left, topLeft);
        }

        static void ControlHint(Transform parent, string name, string icon, string text, float x)
        {
            Icon(parent, name + "Icon", icon, new Vector2(x, 12), new Vector2(30, 30));
            var label = Text(parent, name, text == "WASD" ? "" : text, new Vector2(x, -23), new Vector2(117, 25), 16);
            if (text == "WASD") label.text = text;
        }

        static RectTransform MakeTouch(RectTransform parent)
        {
            var root = Full("TouchControls", parent);
            var stick = Frame(root, "MovementStick", "Panel", Vector2.zero, new Vector2(34, 32), new Vector2(166, 166), true);
            stick.pivot = Center;
            stick.anchoredPosition += stick.sizeDelta * .5f;
            stick.GetComponent<Image>().color = new Color(1, 1, 1, .83f);
            var grip = Frame(stick, "Grip", "Equipped", Center, Vector2.zero, new Vector2(66, 66));
            Icon(grip, "MoveIcon", "Move", Vector2.zero, new Vector2(36, 36));
            stick.gameObject.AddComponent<ArenaTouchStick>().Handle = grip;

            var bottomRight = new Vector2(1, 0);
            Action(root, "Attack", "touch.attack", new Vector2(-24, 28), new Vector2(132, 76), bottomRight, "Sword", "Primary", 18)
                .gameObject.AddComponent<TouchAttackButton>();
            Action(root, "Cast", "touch.cast", new Vector2(-166, 28), new Vector2(156, 76), bottomRight, "Drop", textSize: 18);
            Action(root, "Interact", "touch.interact", new Vector2(-24, 116), new Vector2(140, 70), bottomRight, "Hand", textSize: 17);
            var one = Action(root, "SummonOne", "", new Vector2(-174, 116), new Vector2(76, 70), bottomRight, skin: "Selected");
            var two = Action(root, "SummonTwo", "", new Vector2(-260, 116), new Vector2(76, 70), bottomRight, skin: "Selected");
            TouchSlot(one, "TouchSlotOneIcon");
            TouchSlot(two, "TouchSlotTwoIcon");
            return Save(root, parent);
        }

        static void TouchSlot(Button button, string iconName)
        {
            Icon(button.transform, iconName, null, new Vector2(0, 8), new Vector2(38, 38));
            var label = button.GetComponentInChildren<TMP_Text>();
            label.rectTransform.anchoredPosition = new Vector2(0, -22);
            label.rectTransform.sizeDelta = new Vector2(64, 19);
            label.fontSizeMax = 15;
            label.fontSizeMin = 11;
            label.color = Gold;
        }

        static RectTransform MakeWheel(RectTransform parent)
        {
            var root = Full("ShadowWheel", parent);
            root.gameObject.AddComponent<Image>().color = new Color(.02f, .025f, .04f, .37f);
            var view = root.gameObject.AddComponent<ShadowWheelView>();
            view.Panel = Frame(root, "WheelPanel", "Panel", Center, Vector2.zero, new Vector2(476, 411), true);
            Heading(view.Panel, "Title", "shadow.title", new Vector2(0, 172), new Vector2(438, 40), 34);
            view.Disk = Rect("Disk", view.Panel, Center, new Vector2(0, 6), new Vector2(252, 252));
            var white = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var colors = new[] { new Color(.25f,.41f,.34f), new Color(.32f,.26f,.45f), new Color(.28f,.35f,.49f), new Color(.45f,.31f,.22f) };
            view.SectorLabels = new TMP_Text[4];
            var sectors = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                var wedge = Rect("Sector" + (i + 1), view.Disk, Center, Vector2.zero, view.Disk.sizeDelta);
                wedge.localRotation = Quaternion.Euler(0, 0, 45 + i * 90);
                var image = wedge.gameObject.AddComponent<Image>();
                image.sprite = white;
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Radial360;
                image.fillOrigin = (int)Image.Origin360.Top;
                image.fillClockwise = true;
                image.fillAmount = .25f;
                image.color = colors[i];
                image.raycastTarget = false;
                sectors[i] = wedge;
            }
            for (int i = 0; i < sectors.Length; i++)
            {
                var direction = Quaternion.Euler(0, 0, i * 90) * Vector3.up;
                view.SectorLabels[i] = Text(view.Disk, "Reward" + (i + 1), "", direction * 74, new Vector2(87, 60), 17);
            }
            var marker = Text(view.Panel, "Pointer", "", new Vector2(0, 133), new Vector2(42, 34), 29);
            marker.text = "▼";
            marker.color = Gold;
            view.Spin = Action(view.Panel, "Spin", "", new Vector2(-110, -163), new Vector2(200, 58), skin: "Primary");
            view.SpinLabel = view.Spin.GetComponentInChildren<TMP_Text>();
            view.NextWave = Action(view.Panel, "NextWave", "shadow.next", new Vector2(110, -163), new Vector2(200, 58));
            return Save(root, parent);
        }

        static RectTransform MakeReward(RectTransform parent)
        {
            var root = Full("MinionReward", parent);
            var panel = Modal(root, "reward.title", new Vector2(650, 335));
            Text(panel, "RewardSummary", "", new Vector2(0, 9), new Vector2(590, 108), 25);
            Action(panel, "SlotOne", "reward.slot1", new Vector2(-172, -99), new Vector2(153, 60));
            Action(panel, "SlotTwo", "reward.slot2", new Vector2(0, -99), new Vector2(153, 60));
            Action(panel, "Decline", "reward.decline", new Vector2(172, -99), new Vector2(153, 60));
            return Save(root, parent);
        }

        static RectTransform MakeRunModal(RectTransform parent, string name, string title, bool pause)
        {
            var root = Full(name, parent);
            if (pause)
            {
                var pausePanel = Modal(root, title, new Vector2(568, 371));
                Action(pausePanel, "Continue", "pause.resume", new Vector2(0, 55), new Vector2(326, 57), icon: "Play", skin: "Primary");
                Action(pausePanel, "Restart", "run.restart", new Vector2(0, -40), new Vector2(326, 57), icon: "Retry");
                Action(pausePanel, "Menu", "run.menu", new Vector2(0, -114), new Vector2(326, 57), icon: "Home");
                return Save(root, parent);
            }

            root.gameObject.AddComponent<Image>().color = new Color(.024f, .014f, .027f, .83f);
            var panel = Frame(root, "Panel", "Defeat", Center, Vector2.zero, new Vector2(650, 430), true);
            var ember = new Color(1, .37f, .3f);
            Ornament(panel, 158, "FallenCrest", ember);
            Heading(panel, "Title", title, new Vector2(0, 100), new Vector2(570, 55), 46, color: ember);
            Rule(panel, "TopRule", new Vector2(0, 65), 538, new Color(.55f, .26f, .21f));
            Rule(panel, "BottomRule", new Vector2(0, -63), 538, new Color(.55f, .26f, .21f));
            Stat("WaveValue", "Wave", "ui.defeatWave", -176);
            Stat("KillsValue", "Skull", "ui.defeatKills", 0);
            Stat("SoulsValue", "Soul", "ui.defeatSouls", 176);
            Box(panel, "LeftDivider", Center, new Vector2(-88, 0), new Vector2(1, 77), Edge);
            Box(panel, "RightDivider", Center, new Vector2(88, 0), new Vector2(1, 77), Edge);
            Action(panel, "Restart", "run.restart", new Vector2(0, -112), new Vector2(476, 60), icon: "Retry", skin: "Primary", textSize: 25);
            Action(panel, "Menu", "run.menu", new Vector2(0, -179), new Vector2(476, 55), icon: "Home", textSize: 23);
            return Save(root, parent);

            void Stat(string name, string icon, string key, float x)
            {
                Icon(panel, name + "Icon", icon, new Vector2(x, 37), new Vector2(34, 34));
                Text(panel, name + "Label", key, new Vector2(x, 4), new Vector2(156, 23), 16).fontStyle = FontStyles.UpperCase;
                Text(panel, name, "", new Vector2(x, -33), new Vector2(152, 42), 34).fontStyle = FontStyles.Bold;
            }
        }

        internal static ReworkedMenuNavigation MakeMenu(TMP_FontAsset useFont, GameBalance balance)
        {
            font = useFont;
            displayFont = RemakeUiSkin.DisplayFont(font);
            var root = MakeCanvas("MainMenu");
            var menu = root.gameObject.AddComponent<ReworkedMenuNavigation>();
            menu.Balance = balance;
            menu.CardPrefab = MakeCard();
            menu.ShopCardPrefab = MakeShopCard();
            menu.EquippedButton = RemakeUiSkin.Sprite("Equipped");
            menu.MinionManaIcon = RemakeUiSkin.Sprite("Drop");
            menu.MinionCorpsesIcon = RemakeUiSkin.Sprite("Skull");

            var backdrop = Full("Backdrop", root);
            var backdropImage = backdrop.gameObject.AddComponent<Image>();
            backdropImage.sprite = RemakeUiSkin.Sprite("MenuBackdrop");
            backdropImage.color = backdropImage.sprite ? Color.white : Ink;
            backdropImage.raycastTarget = false;
            if (backdropImage.sprite)
            {
                var aspect = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectRatio = backdropImage.sprite.rect.width / backdropImage.sprite.rect.height;
                aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            }
            var home = Full("Home", root);
            menu.Home = home.gameObject;
            var stack = Rect("HomeContent", home, Center, new Vector2(75, -13), new Vector2(720, 515));
            Ornament(stack, 205, "Crest", Gold);
            Heading(stack, "GameTitle", "menu.title", new Vector2(0, 119), new Vector2(705, 126), 101);
            var tagline = Heading(stack, "Tagline", "menu.tagline", new Vector2(0, 46), new Vector2(560, 48), 33);
            tagline.fontStyle = FontStyles.Italic | FontStyles.Bold;
            Rule(stack, "TaglineLeft", new Vector2(-315, 46), 67);
            Rule(stack, "TaglineRight", new Vector2(315, 46), 67);
            var loadout = Frame(stack, "StartingLoadout", "Panel", Center, new Vector2(0, -35), new Vector2(395, 76));
            menu.LoadoutIcons = new[]
            {
                Icon(loadout, "StartingWeapon", null, new Vector2(-124, 0), new Vector2(51, 51)),
                Icon(loadout, "FirstMinion", null, new Vector2(2, 0), new Vector2(50, 50)),
                Icon(loadout, "SecondMinion", null, new Vector2(123, 0), new Vector2(50, 50))
            };
            foreach (var icon in menu.LoadoutIcons) icon.enabled = true;
            Box(loadout, "WeaponDivider", Center, new Vector2(-63, 0), new Vector2(1, 45), Edge);
            Box(loadout, "MinionDivider", Center, new Vector2(63, 0), new Vector2(1, 45), Edge);
            menu.Play = Action(stack, "Play", "menu.play", new Vector2(0, -132), new Vector2(462, 82), icon: "Play", skin: "Primary", textSize: 41, heading: true);
            menu.OpenBestiary = Action(stack, "Bestiary", "menu.bestiary", new Vector2(-239, -233), new Vector2(222, 62), icon: "Book", textSize: 22);
            menu.OpenShop = Action(stack, "Shop", "menu.shopShort", new Vector2(0, -233), new Vector2(222, 62), icon: "Group", textSize: 22);
            menu.OpenSettings = Action(stack, "Settings", "menu.settings", new Vector2(239, -233), new Vector2(222, 62), icon: "Gear", textSize: 22);

            var bestiary = MakeCatalog(root, "Bestiary", "menu.bestiary", false);
            menu.Bestiary = bestiary.gameObject;
            menu.BestiaryScroll = bestiary.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
            menu.BestiaryContent = menu.BestiaryScroll.content;
            menu.BestiaryBack = Find<Button>(bestiary, "Back");
            var shop = MakeCatalog(root, "LoadoutShop", "menu.shop", true);
            menu.Shop = shop.gameObject;
            menu.ShopScroll = shop.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
            menu.ShopContent = menu.ShopScroll.content;
            menu.ShopBack = Find<Button>(shop, "Back");

            var settings = Full("Settings", root);
            var panel = Modal(settings, "settings.language", new Vector2(570, 329));
            Action(panel, "English", "settings.english", new Vector2(-121, 16), new Vector2(215, 64));
            Action(panel, "Russian", "settings.russian", new Vector2(121, 16), new Vector2(215, 64));
            Action(panel, "Back", "menu.back", new Vector2(0, -97), new Vector2(200, 54), icon: "Back");
            ConfigureAudioSettings(panel);
            settings = Save(settings, root);
            menu.Settings = settings.gameObject;
            menu.English = Find<Button>(settings, "English");
            menu.Russian = Find<Button>(settings, "Russian");
            menu.SettingsBack = Find<Button>(settings, "Back");

            var bank = Frame(root, "SoulBank", "Panel", new Vector2(1, 1), new Vector2(-46, -39), new Vector2(143, 53));
            Icon(bank, "Soul", "Soul", new Vector2(-42, 0), new Vector2(32, 32));
            menu.Storage = Text(bank, "Storage", "", new Vector2(16, 0), new Vector2(82, 41), 26);
            menu.Storage.fontStyle = FontStyles.Bold;

            menu.Bestiary.SetActive(false);
            menu.Shop.SetActive(false);
            menu.Settings.SetActive(false);
            return Save(root, null).GetComponent<ReworkedMenuNavigation>();
        }

        [MenuItem("Little Lich/Reworked/Update audio settings prefab")]
        public static void UpdateAudioSettings()
        {
            const string path = Folder + "/Settings.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var panel = root.transform.Find("Panel").GetComponent<RectTransform>();
                font = Find<Button>(panel, "English").GetComponentInChildren<TMP_Text>(true).font;
                ConfigureAudioSettings(panel);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void ConfigureAudioSettings(RectTransform panel)
        {
            if (panel.GetComponent<AudioSettingsPanel>()) return;
            panel.sizeDelta = new Vector2(594, 508);
            var title = Find<TMP_Text>(panel, "Title");
            title.rectTransform.anchoredPosition = new Vector2(0, 193);
            title.GetComponent<LocalizedLabel>().Key = "menu.settings";
            title.text = ReworkedText.Get("menu.settings");
            Text(panel, "LanguageTitle", "settings.language", new Vector2(0, 138), new Vector2(480, 32), 23).color = Gold;
            Find<Button>(panel, "English").GetComponent<RectTransform>().anchoredPosition = new Vector2(-121, 89);
            Find<Button>(panel, "Russian").GetComponent<RectTransform>().anchoredPosition = new Vector2(121, 89);
            Find<Button>(panel, "Back").GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -184);
            Rule(panel, "AudioDivider", new Vector2(0, 44), 498);
            Text(panel, "AudioTitle", "settings.audio", new Vector2(0, 15), new Vector2(500, 36), 25).color = Gold;

            var controls = panel.gameObject.AddComponent<AudioSettingsPanel>();
            controls.MusicSlider = VolumeSlider("Music", "settings.music", -37, out var musicValue);
            controls.EffectsSlider = VolumeSlider("Effects", "settings.effects", -101, out var effectsValue);
            controls.MusicValue = musicValue;
            controls.EffectsValue = effectsValue;

            Slider VolumeSlider(string name, string key, float y, out TMP_Text value)
            {
                Text(panel, name + "Label", key, new Vector2(-159, y), new Vector2(176, 34), 19, TextAlignmentOptions.MidlineLeft);
                value = Text(panel, name + "Value", "", new Vector2(213, y), new Vector2(66, 32), 20);
                value.color = Gold;
                var area = Box(panel, name + "Slider", Center, new Vector2(55, y), new Vector2(243, 50), Color.clear, true);
                var track = Frame(area, "Track", "Panel", Center, Vector2.zero, new Vector2(243, 19));
                var fillArea = Full("FillArea", track);
                fillArea.offsetMin = new Vector2(11, 3);
                fillArea.offsetMax = new Vector2(-11, -3);
                var fill = Full("Fill", fillArea);
                fill.gameObject.AddComponent<Image>().color = new Color(.27f, .61f, .51f);
                fill.GetComponent<Image>().raycastTarget = false;
                var handles = Full("Handles", area);
                handles.offsetMin = new Vector2(11, 10);
                handles.offsetMax = new Vector2(-11, -10);
                var handle = Frame(handles, "Handle", "Equipped", Center, Vector2.zero, new Vector2(22, 0));
                var slider = area.gameObject.AddComponent<Slider>();
                slider.fillRect = fill;
                slider.handleRect = handle;
                slider.targetGraphic = handle.GetComponent<Image>();
                slider.maxValue = 100;
                slider.wholeNumbers = true;
                slider.value = 100;
                return slider;
            }
        }

        static RectTransform MakeCatalog(RectTransform parent, string name, string title, bool shop)
        {
            var root = Full(name, parent);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(.023f, .028f, .044f, .84f);
            var panel = Full("CatalogPanel", root);
            panel.offsetMin = new Vector2(22, 20);
            panel.offsetMax = new Vector2(-22, -20);
            ApplyFrame(panel.gameObject.AddComponent<Image>(), "Panel");
            var header = Rect("Header", panel, new Vector2(.5f, 1), new Vector2(0, -15), new Vector2(670, 83));
            Icon(header, "HeaderIcon", shop ? "Group" : "Book", new Vector2(shop ? -235 : -172, 0), new Vector2(37, 37));
            Heading(header, "Heading", title, new Vector2(10, 0), new Vector2(410, 55), 43);
            Rule(header, "HeadingRule", new Vector2(0, -36), 442);
            Action(panel, "Back", "", new Vector2(23, -20), new Vector2(65, 55), new Vector2(0, 1), "Back");

            var scroll = Full("ScrollView", panel);
            scroll.offsetMin = new Vector2(21, 21);
            scroll.offsetMax = new Vector2(-22, -102);
            var scrollRect = scroll.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scrollRect.horizontal = false;
            var viewport = Full("Viewport", scroll);
            viewport.offsetMax = new Vector2(-23, 0);
            viewport.gameObject.AddComponent<Image>().color = Ink;
            viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            var content = Rect("Content", viewport, new Vector2(.5f, 1), Vector2.zero, Vector2.zero);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            if (shop)
            {
                var grid = content.gameObject.AddComponent<GridLayoutGroup>();
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 3;
                grid.cellSize = new Vector2(342, 407);
                grid.spacing = new Vector2(15, 14);
                grid.padding = new RectOffset(0, 0, 4, 9);
                grid.childAlignment = TextAnchor.UpperCenter;
            }
            else
            {
                var list = content.gameObject.AddComponent<VerticalLayoutGroup>();
                list.childControlWidth = list.childControlHeight = true;
                list.childForceExpandWidth = true;
                list.childForceExpandHeight = false;
                list.spacing = 9;
                list.padding = new RectOffset(2, 2, 2, 8);
            }
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 51;
            var track = Rect("Scrollbar", scroll, new Vector2(1, .5f), Vector2.zero, Vector2.zero);
            track.anchorMin = new Vector2(1, 0);
            track.anchorMax = Vector2.one;
            track.offsetMin = new Vector2(-12, 1);
            track.offsetMax = new Vector2(-3, -1);
            track.gameObject.AddComponent<Image>().color = new Color(.09f, .11f, .15f);
            var sliding = Full("SlidingArea", track);
            var handle = Full("Handle", sliding).gameObject.AddComponent<Image>();
            handle.color = new Color(.67f, .61f, .53f);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollRect.verticalScrollbar = scrollbar;
            return Save(root, parent);
        }

        static CatalogCard MakeCard()
        {
            var root = Frame(null, "CatalogCard", "Card", Center, Vector2.zero, new Vector2(1148, 105));
            root.gameObject.AddComponent<LayoutElement>().preferredHeight = 105;
            var card = root.gameObject.AddComponent<CatalogCard>();
            card.Icon = Icon(root, "Icon", null, new Vector2(24, 0), new Vector2(71, 71), new Vector2(0, .5f));
            card.Title = Text(root, "Name", "", new Vector2(117, -11), new Vector2(340, 31), 24, TextAlignmentOptions.Left, new Vector2(0, 1));
            card.Title.color = Gold;
            card.Title.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            card.Details = Text(root, "Details", "", new Vector2(117, -43), new Vector2(336, 53), 18, TextAlignmentOptions.TopLeft, new Vector2(0, 1));

            var stats = Rect("Stats", root, new Vector2(1, .5f), new Vector2(-19, 0), new Vector2(658, 58));
            Box(stats, "Divider", new Vector2(0, .5f), Vector2.zero, new Vector2(1, 57), Edge);
            AddStats(card, stats, new[] { "Heart", "Sword", "Wing", "Aim", "Wave", "Soul" }, 102, 25);
            return Save(root, null).GetComponent<CatalogCard>();
        }

        static CatalogCard MakeShopCard()
        {
            var root = Frame(null, "LoadoutCard", "Card", Center, Vector2.zero, new Vector2(342, 407));
            var card = root.gameObject.AddComponent<CatalogCard>();
            var selected = Full("SelectedFrame", root);
            card.SelectionFrame = selected.gameObject.AddComponent<Image>();
            ApplyFrame(card.SelectionFrame, "Selected");
            card.SelectionFrame.enabled = false;
            card.Icon = Icon(root, "Icon", null, new Vector2(0, 125), new Vector2(93, 93));
            card.Title = Text(root, "Name", "", new Vector2(0, 59), new Vector2(300, 35), 24);
            card.Title.color = Gold;
            card.Title.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            Rule(root, "PortraitRule", new Vector2(0, 35), 289);
            card.Details = Text(root, "Details", "", new Vector2(0, 4), new Vector2(286, 51), 17);
            var stats = Rect("Stats", root, Center, new Vector2(0, -45), new Vector2(283, 33));
            AddStats(card, stats, new[] { "Drop", "Skull", "Time" }, 90, 20);
            Rule(root, "ActionRule", new Vector2(0, -74), 289);
            card.FirstAction = Action(root, "FirstAction", "", new Vector2(0, -113), new Vector2(276, 48), textSize: 21);
            card.SecondAction = Action(root, "SecondAction", "", new Vector2(0, -169), new Vector2(276, 48), textSize: 21);
            card.FirstLabel = card.FirstAction.GetComponentInChildren<TMP_Text>();
            card.SecondLabel = card.SecondAction.GetComponentInChildren<TMP_Text>();
            return Save(root, null).GetComponent<CatalogCard>();
        }

        static void AddStats(CatalogCard card, RectTransform parent, string[] names, int cellWidth, int size)
        {
            card.Stats = new TMP_Text[names.Length];
            card.StatIcons = new Image[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                float x = (i - (names.Length - 1) * .5f) * cellWidth;
                var cell = Rect("Stat" + i, parent, Center, new Vector2(x, 0), new Vector2(cellWidth, 40));
                card.StatIcons[i] = Icon(cell, "Symbol", names[i], new Vector2(-cellWidth * .27f, 0), new Vector2(size + 4, size + 4));
                card.Stats[i] = Text(cell, "Value", "", new Vector2(cellWidth * .22f, 0), new Vector2(cellWidth * .52f, 32), size, TextAlignmentOptions.Left);
            }
        }

        static RectTransform MakeCanvas(string name)
        {
            var root = Rect(name, null, Center, Vector2.zero, Vector2.zero);
            root.gameObject.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            root.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            return root;
        }

        internal static void AddEventSystem()
        {
            var module = Object.FindFirstObjectByType<InputSystemUIInputModule>();
            if (!module)
                module = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule))
                    .GetComponent<InputSystemUIInputModule>();
            const string inputPath = "Assets/GameAssets/Scripts/Reworked/InputHandler/PlayerInputActions.inputactions";
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(inputPath);
            var references = AssetDatabase.LoadAllAssetsAtPath(inputPath).OfType<InputActionReference>().ToArray();
            var serialized = new SerializedObject(module);
            serialized.FindProperty("m_ActionsAsset").objectReferenceValue = actions;
            Bind("Point", "Point");
            Bind("Move", "Navigate");
            Bind("Submit", "Submit");
            Bind("Cancel", "Cancel");
            Bind("LeftClick", "Click");
            Bind("MiddleClick", "MiddleClick");
            Bind("RightClick", "RightClick");
            Bind("ScrollWheel", "ScrollWheel");
            Bind("TrackedDevicePosition", "TrackedDevicePosition");
            Bind("TrackedDeviceOrientation", "TrackedDeviceOrientation");
            serialized.ApplyModifiedPropertiesWithoutUndo();

            void Bind(string field, string name)
            {
                var action = actions.FindAction("UI/" + name, true);
                serialized.FindProperty("m_" + field + "Action").objectReferenceValue =
                    references.First(reference => reference.action == action);
            }
        }

        static RectTransform Modal(RectTransform root, string key, Vector2 size)
        {
            root.gameObject.AddComponent<Image>().color = new Color(.018f, .024f, .04f, .79f);
            var panel = Frame(root, "Panel", "Panel", Center, Vector2.zero, size, true);
            Heading(panel, "Title", key, new Vector2(0, size.y * .5f - 53), new Vector2(size.x - 36, 61), 42);
            return panel;
        }

        static Button Action(Transform parent, string name, string key, Vector2 offset, Vector2 size, Vector2? anchor = null,
            string icon = null, string skin = "Button", int textSize = 22, bool heading = false)
        {
            var rect = Frame(parent, name, skin, anchor ?? Center, offset, size, true);
            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.2f, 1.17f, 1.09f);
            colors.pressedColor = new Color(.71f, .8f, .77f);
            colors.disabledColor = new Color(.61f, .62f, .65f);
            button.colors = colors;
            button.targetGraphic = rect.GetComponent<Image>();
            float iconSize = Mathf.Min(heading ? 42 : 31, size.y - 17);
            bool compact = icon != null && size.x <= 240;
            if (key.Length > 0 || icon == null)
            {
                float reserve = icon == null ? 0 : compact ? iconSize + 14 : 46;
                var label = Text(rect, "Label", key, new Vector2(reserve * .5f, 0), size - new Vector2(16 + reserve, 8), textSize);
                if (heading) label.font = displayFont;
                label.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
                if (skin == "Primary") label.color = Gold;
            }
            if (icon != null)
            {
                float x = key.Length == 0 ? 0 : compact ? (iconSize - size.x) * .5f + 10 : -size.x * (heading ? .27f : .34f);
                Icon(rect, "ButtonIcon", icon, new Vector2(x, 0), new Vector2(iconSize, iconSize));
            }
            return button;
        }

        static TMP_Text Heading(Transform parent, string name, string key, Vector2 offset, Vector2 size, int fontSize, Color? color = null)
        {
            var label = Text(parent, name, key, offset, size, fontSize);
            label.font = displayFont;
            label.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            label.color = color ?? Gold;
            return label;
        }

        static void Ornament(Transform parent, float y, string crest, Color color)
        {
            Icon(parent, "Crest", crest, new Vector2(0, y), new Vector2(66, 66));
            Rule(parent, "LeftCrestRule", new Vector2(-120, y), 153, color * .66f);
            Rule(parent, "RightCrestRule", new Vector2(120, y), 153, color * .66f);
            Box(parent, "LeftDiamond", Center, new Vector2(-46, y), new Vector2(8, 8), color).localRotation = Quaternion.Euler(0, 0, 45);
            Box(parent, "RightDiamond", Center, new Vector2(46, y), new Vector2(8, 8), color).localRotation = Quaternion.Euler(0, 0, 45);
        }

        static void Rule(Transform parent, string name, Vector2 offset, float width, Color? color = null) =>
            Box(parent, name, Center, offset, new Vector2(width, 1), color ?? Edge);

        static Image Icon(Transform parent, string name, string spriteName, Vector2 offset, Vector2 size, Vector2? anchor = null)
        {
            var rect = Rect(name, parent, anchor ?? Center, offset, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = spriteName == null ? null : RemakeUiSkin.Sprite(spriteName);
            image.enabled = image.sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        static RectTransform Frame(Transform parent, string name, string skin, Vector2 anchor, Vector2 offset, Vector2 size, bool raycast = false)
        {
            var rect = Rect(name, parent, anchor, offset, size);
            ApplyFrame(rect.gameObject.AddComponent<Image>(), skin);
            rect.GetComponent<Image>().raycastTarget = raycast;
            return rect;
        }

        static void ApplyFrame(Image image, string skin)
        {
            image.sprite = RemakeUiSkin.Sprite(skin);
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
        }

        static TMP_Text Text(Transform parent, string name, string key, Vector2 offset, Vector2 size, float fontSize,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, Vector2? anchor = null)
        {
            var rect = Rect(name, parent, anchor ?? Center, offset, size);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontSizeMin = fontSize * .68f;
            text.fontSizeMax = fontSize;
            text.enableAutoSizing = true;
            text.alignment = alignment;
            text.color = Paper;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            if (key.Length > 0) BindLabel(text, key);
            return text;
        }

        static void BindLabel(TMP_Text label, string key)
        {
            label.text = ReworkedText.Get(key);
            label.gameObject.AddComponent<LocalizedLabel>().Key = key;
        }

        static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, Color color, bool raycast = false)
        {
            var rect = Rect(name, parent, anchor, offset, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return rect;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.pivot = rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            return rect;
        }

        static RectTransform Full(string name, Transform parent)
        {
            var rect = Rect(name, parent, Center, Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return rect;
        }

        static T Find<T>(Transform root, string name) where T : Component =>
            root.GetComponentsInChildren<T>(true).Single(component => component.name == name);

        static RectTransform Save(RectTransform root, Transform parent)
        {
            string path = Folder + "/" + root.name + ".prefab";
            if (parent) root.SetParent(null, false);
            var asset = PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            Object.DestroyImmediate(root.gameObject);
            if (!parent) return asset.GetComponent<RectTransform>();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            return instance.GetComponent<RectTransform>();
        }
    }
}
