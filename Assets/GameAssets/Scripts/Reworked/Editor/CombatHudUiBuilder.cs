using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Image = UnityEngine.UI.Image;
using Button = UnityEngine.UI.Button;

namespace LittleLich.Reworked.Editor
{
    internal static partial class RemakeUiBuilder
    {
        [MenuItem("Little Lich/Reworked/Apply compact combat UI")]
        public static void UpdateCombatUi()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ReworkArenaBuilder.Root + "/Fonts/ArenaFont.asset");
            displayFont = RemakeUiSkin.DisplayFont(font);
            var healthBar = MakeMinionHealthBar();
            var inventoryPrefab = MakeDetailedInventory();
            PolishHealthBar();
            PolishInventory();
            string path = Folder + "/ArenaHud.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var hud = root.GetComponent<ArenaHud>();
                if (hud.Compact)
                {
                    PolishCards(hud.Compact);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    return;
                }
                var canvas = (RectTransform)root.transform;
                var vitals = (RectTransform)root.transform.Find("Vitals");
                vitals.sizeDelta = new Vector2(274, 122);
                var progress = (RectTransform)root.transform.Find("Progress");
                progress.sizeDelta = new Vector2(278, 115);
                Reposition(hud.Wave.rectTransform, new Vector2(1, 1), new Vector2(-255, -13), new Vector2(190, 29), new Vector2(0, 1));
                Reposition(hud.Enemies.rectTransform, new Vector2(1, 1), new Vector2(-238, -49), new Vector2(111, 24), new Vector2(0, 1));
                Reposition(hud.Incoming.rectTransform, new Vector2(1, 1), new Vector2(-125, -49), new Vector2(111, 24), new Vector2(0, 1));
                Reposition(hud.Army.rectTransform, new Vector2(1, 1), new Vector2(-238, -79), new Vector2(218, 24), new Vector2(0, 1));
                foreach (string child in new[] { "WaveIcon", "IncomingIcon", "CorpsesIcon" })
                    if (progress.Find(child)) progress.Find(child).gameObject.SetActive(false);
                if (progress.Find("EnemiesIcon")) Reposition((RectTransform)progress.Find("EnemiesIcon"), new Vector2(0, 1), new Vector2(14, -49), new Vector2(22, 22));
                if (progress.Find("ArmyIcon")) Reposition((RectTransform)progress.Find("ArmyIcon"), new Vector2(0, 1), new Vector2(14, -79), new Vector2(22, 22));
                var rule = progress.Find("WaveRule");
                Reposition((RectTransform)rule, Center, new Vector2(0, 17), new Vector2(240, 1));
                hud.PauseButton.transform.SetParent(progress, false);
                Reposition((RectTransform)hud.PauseButton.transform, new Vector2(1, 1), new Vector2(-12, -10), new Vector2(35, 31));
                hud.Notice.rectTransform.anchoredPosition = new Vector2(0, -148);
                hud.Notice.rectTransform.sizeDelta = new Vector2(510, 45);
                hud.Notice.fontSizeMax = 19;

                var combatRoot = Full("CompactCombat", canvas);
                var view = combatRoot.gameObject.AddComponent<CombatHudView>();
                hud.Compact = view;
                view.Hud = hud;
                view.ProgressPanel = progress;
                view.WeaponPanel = Frame(combatRoot, "WeaponSummary", "Panel", Vector2.zero, new Vector2(20, 20), new Vector2(300, 128));
                hud.WeaponIcon.transform.SetParent(view.WeaponPanel, false);
                Reposition(hud.WeaponIcon.rectTransform, new Vector2(0, 1), new Vector2(16, -13), new Vector2(30, 30));
                hud.Weapon.transform.SetParent(view.WeaponPanel, false);
                Reposition(hud.Weapon.rectTransform, new Vector2(0, 1), new Vector2(55, -12), new Vector2(226, 32));
                hud.Weapon.font = displayFont; hud.Weapon.fontSizeMax = 24;
                Rule(view.WeaponPanel, "Divider", new Vector2(0, 13), 264);
                Text(view.WeaponPanel, "PrimaryKey", "ui.lmb", new Vector2(-112, -10), new Vector2(43, 29), 16).color = Gold;
                Text(view.WeaponPanel, "SecondaryKey", "ui.rmb", new Vector2(-112, -43), new Vector2(43, 29), 16).color = Gold;
                view.Primary = Text(view.WeaponPanel, "Primary", "", new Vector2(32, -10), new Vector2(220, 30), 17, TextAlignmentOptions.Left);
                view.Secondary = Text(view.WeaponPanel, "Secondary", "", new Vector2(32, -43), new Vector2(220, 30), 17, TextAlignmentOptions.Left);

                view.SummonPanel = Rect("SummonCards", combatRoot, new Vector2(.5f, 0), new Vector2(0, 20), new Vector2(478, 128));
                view.SummonPanel.pivot = new Vector2(.5f, 0);
                view.Names = new TMP_Text[2]; view.ManaCosts = new TMP_Text[2]; view.CorpseCosts = new TMP_Text[2];
                view.States = new TMP_Text[2]; view.Keys = new TMP_Text[2];
                view.Portraits = new Image[2]; view.StateBackgrounds = new Image[2]; view.CardFrames = new Image[2];
                view.SummonButtons = new Button[2];
                for (int i = 0; i < 2; i++)
                {
                    var button = Action(view.SummonPanel, "Summon" + i, "", new Vector2(i == 0 ? -123 : 123, 0), new Vector2(232, 128), skin: "Selected");
                    var card = (RectTransform)button.transform;
                    Object.DestroyImmediate(button.GetComponentInChildren<TMP_Text>().gameObject);
                    view.CardFrames[i] = card.GetComponent<Image>();
                    view.SummonButtons[i] = button;
                    view.Keys[i] = Text(card, "Key", "", new Vector2(-92, 43), new Vector2(29, 30), 19);
                    view.Keys[i].color = Gold;
                    view.Portraits[i] = Icon(card, "Portrait", null, new Vector2(-73, 0), new Vector2(51, 51));
                    view.Names[i] = Text(card, "Name", "", new Vector2(16, 43), new Vector2(167, 29), 21);
                    Icon(card, "ManaIcon", "Drop", new Vector2(-20, 13), new Vector2(18, 18));
                    view.ManaCosts[i] = Text(card, "ManaCost", "", new Vector2(40, 13), new Vector2(112, 24), 17, TextAlignmentOptions.Left);
                    Icon(card, "CorpseIcon", "Skull", new Vector2(-20, -12), new Vector2(18, 18));
                    view.CorpseCosts[i] = Text(card, "CorpseCost", "", new Vector2(40, -12), new Vector2(112, 24), 17, TextAlignmentOptions.Left);
                    view.StateBackgrounds[i] = Box(card, "StateBackground", Center, new Vector2(0, -43), new Vector2(204, 23), new Color(.12f, .32f, .23f)).GetComponent<Image>();
                    view.States[i] = Text(card, "State", "", new Vector2(0, -43), new Vector2(198, 23), 16);
                }
                hud.SummonOne.gameObject.SetActive(false);
                hud.SummonTwo.gameObject.SetActive(false);
                foreach (var icon in hud.SummonIcons) icon.gameObject.SetActive(false);
                hud.SummonOne = view.SummonButtons[0]; hud.SummonTwo = view.SummonButtons[1];
                var corpses = Frame(view.SummonPanel, "NearbyCorpses", "Panel", new Vector2(.5f, 1), new Vector2(0, 33), new Vector2(229, 28));
                corpses.pivot = new Vector2(.5f, 1);
                hud.Corpses.transform.SetParent(corpses, false);
                Reposition(hud.Corpses.rectTransform, Center, new Vector2(10, 0), new Vector2(185, 26));
                Icon(corpses, "Skull", "Skull", new Vector2(-92, 0), new Vector2(18, 18));

                var context = Frame(combatRoot, "Context", "Panel", new Vector2(.5f, .5f), new Vector2(0, -92), new Vector2(408, 35));
                view.ContextPanel = context.gameObject;
                view.Context = Text(context, "Text", "", Vector2.zero, new Vector2(380, 30), 19);
                var healthRoot = Full("MinionHealthBars", canvas);
                healthRoot.SetAsFirstSibling();
                var bars = healthRoot.gameObject.AddComponent<MinionHealthBars>();
                bars.Hud = hud; bars.BarPrefab = healthBar;
                var oldInventory = root.GetComponentInChildren<WeaponInventoryView>(true);
                if (oldInventory) Object.DestroyImmediate(oldInventory.gameObject);
                var inventory = (GameObject)PrefabUtility.InstantiatePrefab(inventoryPrefab, canvas);
                inventory.transform.SetSiblingIndex(hud.Wheel.transform.GetSiblingIndex());
                combatRoot.SetSiblingIndex(inventory.transform.GetSiblingIndex());
                hud.DesktopControls.SetActive(false);
                PolishCards(view);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        static RectTransform MakeMinionHealthBar()
        {
            string path = Folder + "/MinionHealthBar.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<RectTransform>(path);
            if (existing) return existing;
            var root = Box(null, "MinionHealthBar", Center, Vector2.zero, new Vector2(45, 7), new Color(.035f, .045f, .065f));
            var fill = Full("Fill", root);
            fill.offsetMin = new Vector2(2, 2); fill.offsetMax = new Vector2(-2, -2);
            var image = fill.gameObject.AddComponent<Image>();
            image.sprite = RemakeUiSkin.Sprite("Health");
            image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal;
            image.color = new Color(.25f, .95f, .5f); image.raycastTarget = false;
            var saved = PrefabUtility.SaveAsPrefabAsset(root.gameObject, path).GetComponent<RectTransform>();
            Object.DestroyImmediate(root.gameObject);
            return saved;
        }

        static GameObject MakeDetailedInventory()
        {
            string path = Folder + "/WeaponInventory.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing)
            {
                if (existing.GetComponent<WeaponInventoryView>().Slots.Length != 3) WeaponInventorySlotsUpgrade.Apply();
                return existing;
            }
            var root = Full("WeaponInventory", null);
            var view = root.gameObject.AddComponent<WeaponInventoryView>();
            view.Open = Action(root, "Open", "hud.inventoryKey", new Vector2(-20, 20), new Vector2(174, 49), new Vector2(1, 0), textSize: 18);
            var panel = Frame(root, "InventoryPanel", "Panel", new Vector2(1, .5f), new Vector2(-16, 0), new Vector2(410, -32), true);
            panel.anchorMin = new Vector2(1, 0); panel.anchorMax = Vector2.one;
            panel.pivot = new Vector2(1, .5f);
            view.Panel = panel.gameObject;
            view.Title = Heading(panel, "Title", "inventory.title", new Vector2(-28, -43), new Vector2(308, 50), 36);
            Reposition(view.Title.rectTransform, new Vector2(.5f, 1), new Vector2(-22, -20), new Vector2(305, 49));
            view.Close = Action(panel, "Close", "×", new Vector2(-17, -20), new Vector2(38, 38), new Vector2(1, 1));
            view.Close.GetComponentInChildren<LocalizedLabel>().Key = "ui.closeSymbol";
            view.Slots = new Button[3]; view.Sell = new Button[3];
            view.Icons = new Image[3]; view.Names = new TMP_Text[3]; view.SaleLabels = new TMP_Text[3]; view.SlotFrames = new Image[3]; view.SlotKeys = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                view.Slots[i] = Action(panel, "WeaponSlot" + i, "", new Vector2(22 + i * 126, -85), new Vector2(114, 83), new Vector2(0, 1));
                Object.DestroyImmediate(view.Slots[i].GetComponentInChildren<TMP_Text>().gameObject);
                view.Icons[i] = Icon(view.Slots[i].transform, "Icon", null, new Vector2(0, 10), new Vector2(40, 40));
                view.Names[i] = Text(view.Slots[i].transform, "Name", "", new Vector2(0, -24), new Vector2(101, 28), 16);
                view.SlotFrames[i] = view.Slots[i].GetComponent<Image>();
                view.SlotKeys[i] = Text(view.Slots[i].transform, "Key", "", new Vector2(-43, 27), new Vector2(22, 22), 16);
                view.SlotKeys[i].text = (i + 1).ToString(); view.SlotKeys[i].color = Gold;
                view.Sell[i] = Action(panel, "SellSlot" + i, "", new Vector2(0, 64), new Vector2(164, 38), new Vector2(.5f, 0), textSize: 17);
                view.SaleLabels[i] = view.Sell[i].GetComponentInChildren<TMP_Text>();
            }
            view.ReplacementPrompt = Text(panel, "ReplacementPrompt", "", new Vector2(0, -193), new Vector2(356, 48), 18, anchor: new Vector2(.5f, 1));
            view.ReplacementPrompt.color = Gold;
            var scroll = Full("DetailsScroll", panel);
            scroll.offsetMin = new Vector2(22, 130); scroll.offsetMax = new Vector2(-22, -243);
            var scroller = scroll.gameObject.AddComponent<ScrollRect>();
            var viewport = Full("Viewport", scroll);
            var background = viewport.gameObject.AddComponent<Image>();
            background.color = new Color(.1f, .12f, .15f, .25f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", viewport, new Vector2(.5f, 1), Vector2.zero, new Vector2(0, 635));
            content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1);
            scroller.viewport = viewport; scroller.content = content;
            scroller.horizontal = false; scroller.vertical = true; scroller.movementType = ScrollRect.MovementType.Clamped;
            scroller.scrollSensitivity = 30; view.DetailsScroll = scroller;
            view.DetailIcon = Icon(panel, "DetailIcon", null, new Vector2(25, -187), new Vector2(45, 45), new Vector2(0, 1));
            view.DetailName = Text(panel, "DetailName", "", new Vector2(81, -180), new Vector2(305, 35), 27, TextAlignmentOptions.Left, new Vector2(0, 1));
            view.DetailName.font = displayFont;
            view.EquippedState = Text(panel, "EquippedState", "", new Vector2(81, -216), new Vector2(305, 25), 16, TextAlignmentOptions.Left, new Vector2(0, 1));
            view.EquippedState.color = Gold;
            Text(content, "PrimaryTitle", "hud.primaryTitle", new Vector2(12, -10), new Vector2(324, 28), 18, TextAlignmentOptions.Left, new Vector2(0, 1)).color = Gold;
            view.PrimaryDetails = Text(content, "PrimaryDetails", "", new Vector2(12, -45), new Vector2(324, 120), 19, TextAlignmentOptions.TopLeft, new Vector2(0, 1));
            Text(content, "SecondaryTitle", "hud.secondaryTitle", new Vector2(12, -175), new Vector2(324, 28), 18, TextAlignmentOptions.Left, new Vector2(0, 1)).color = Gold;
            view.SecondaryDetails = Text(content, "SecondaryDetails", "", new Vector2(12, -210), new Vector2(324, 120), 19, TextAlignmentOptions.TopLeft, new Vector2(0, 1));
            Text(content, "PassiveTitle", "hud.passiveTitle", new Vector2(12, -340), new Vector2(324, 28), 18, TextAlignmentOptions.Left, new Vector2(0, 1)).color = Gold;
            view.PassiveDetails = Text(content, "Passives", "", new Vector2(12, -375), new Vector2(324, 125), 19, TextAlignmentOptions.TopLeft, new Vector2(0, 1));
            view.Description = Text(content, "Description", "", new Vector2(12, -510), new Vector2(324, 95), 18, TextAlignmentOptions.TopLeft, new Vector2(0, 1));
            view.Description.fontStyle = FontStyles.Italic;
            view.SaleHint = Text(panel, "ScrollHint", "", new Vector2(0, 105), new Vector2(350, 18), 15, anchor: new Vector2(.5f, 0));
            view.SaleHint.color = new Color(.68f, .68f, .67f);
            view.CloseHint = Text(panel, "CloseHint", "hud.closeKey", new Vector2(0, 25), new Vector2(350, 32), 18, anchor: new Vector2(.5f, 0));
            view.Cancel = Action(panel, "Cancel", "reward.decline", new Vector2(0, 24), new Vector2(280, 42), new Vector2(.5f, 0), textSize: 18);
            view.Panel.SetActive(false);
            var saved = PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            Object.DestroyImmediate(root.gameObject);
            return saved;
        }

        static void Reposition(RectTransform rect, Vector2 anchor, Vector2 offset, Vector2 size, Vector2? pivot = null)
        {
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = pivot ?? anchor;
            rect.anchoredPosition = offset; rect.sizeDelta = size;
        }

        static void PolishCards(CombatHudView view)
        {
            for (int i = 0; i < 2; i++)
            {
                var card = view.SummonButtons[i].transform;
                ((RectTransform)card.Find("ManaIcon")).anchoredPosition = new Vector2(-26, 13);
                ((RectTransform)card.Find("CorpseIcon")).anchoredPosition = new Vector2(-26, -12);
                view.ManaCosts[i].rectTransform.anchoredPosition = new Vector2(45, 13);
                view.CorpseCosts[i].rectTransform.anchoredPosition = new Vector2(45, -12);
                view.ManaCosts[i].rectTransform.sizeDelta = view.CorpseCosts[i].rectTransform.sizeDelta = new Vector2(106, 24);
            }
        }

        static void PolishHealthBar()
        {
            string path = Folder + "/MinionHealthBar.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.GetComponent<RectTransform>().sizeDelta = new Vector2(52, 8);
                root.transform.GetChild(0).GetComponent<Image>().sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void PolishInventory()
        {
            string path = Folder + "/WeaponInventory.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view = root.GetComponent<WeaponInventoryView>();
                view.OpenLabel = view.Open.GetComponentInChildren<TMP_Text>();
                view.PrimaryHeading = view.PrimaryDetails.transform.parent.Find("PrimaryTitle").GetComponent<TMP_Text>();
                view.SecondaryHeading = view.SecondaryDetails.transform.parent.Find("SecondaryTitle").GetComponent<TMP_Text>();
                foreach (var text in new[] { view.OpenLabel, view.PrimaryHeading, view.SecondaryHeading, view.CloseHint })
                    if (text.TryGetComponent<LocalizedLabel>(out var localized)) Object.DestroyImmediate(localized);
                var hint = (RectTransform)view.Panel.transform.Find("ScrollHint");
                hint.anchoredPosition = new Vector2(0, 105);
                hint.sizeDelta = new Vector2(350, 18);
                for (int i = 0; i < view.Sell.Length; i++)
                {
                    ((RectTransform)view.Sell[i].transform).anchoredPosition = new Vector2(0, 64);
                    ((RectTransform)view.Sell[i].transform).sizeDelta = new Vector2(164, 38);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
