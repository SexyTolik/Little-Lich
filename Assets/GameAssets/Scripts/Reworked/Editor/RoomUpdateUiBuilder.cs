using System.Linq;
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
        public static void UpdateRoomUi(GameBalance balance)
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ReworkArenaBuilder.Root + "/Fonts/ArenaFont.asset");
            displayFont = RemakeUiSkin.DisplayFont(font);
            EditSettings();
            EditMenu(balance);
            FitUpgrades();
            EditHud();
            EditWheel();
            AssetDatabase.SaveAssets();
        }

        static void EditMenu(GameBalance balance)
        {
            string path = Folder + "/MainMenu.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var menu = root.GetComponent<ReworkedMenuNavigation>();
                if (!root.GetComponent<UiScalePreference>()) root.AddComponent<UiScalePreference>();
                var canvas = root.GetComponent<RectTransform>();
                if (!menu.Upgrades)
                {
                    var home = menu.Home.transform;
                    var lich = AssetDatabase.LoadAllAssetsAtPath("Assets/GameAssets/Reworked/GFX/Sprites/Characters/NPCSheet(0.09)-Sheet.png")
                        .OfType<Sprite>().First(sprite => sprite.name == "ggBlue_f1");
                    var portrait = Icon(home, "LichUpgradePortrait", null, new Vector2(-426, -88), new Vector2(110, 110));
                    portrait.sprite = lich;
                    portrait.enabled = true;
                    menu.OpenUpgrades = Action(home, "OpenUpgrades", "upgrade.title", new Vector2(-426, -188), new Vector2(210, 55));
                    menu.Upgrades = MakeUpgrades(canvas, balance);
                    menu.Upgrades.gameObject.SetActive(false);
                }
                MoveFlag(menu.English, -232, false);
                MoveFlag(menu.Russian, -158, true);
                PrefabUtility.SaveAsPrefabAsset(root, path);

                void MoveFlag(Button old, float x, bool russian)
                {
                    // Replace the nested Settings reference with a root-level language button.
                    var flag = root.transform.Find(russian ? "RussianFlag" : "EnglishFlag");
                    var button = flag ? flag.GetComponent<Button>() :
                        Action(canvas, russian ? "RussianFlag" : "EnglishFlag", "", new Vector2(x, -38), new Vector2(64, 48), new Vector2(1, 1));
                    if (!flag)
                    {
                        var image = Box(button.transform, "Flag", Center, new Vector2(0, 5), new Vector2(35, 21), Color.white);
                        if (russian)
                        {
                            Box(image, "Blue", Center, Vector2.zero, new Vector2(35, 7), new Color(.1f, .25f, .8f));
                            Box(image, "Red", Center, new Vector2(0, -7), new Vector2(35, 7), new Color(.85f, .15f, .2f));
                        }
                        else
                        {
                            image.GetComponent<Image>().color = new Color(.12f, .2f, .48f);
                            Box(image, "WhiteHorizontal", Center, Vector2.zero, new Vector2(35, 7), Color.white);
                            Box(image, "WhiteVertical", Center, Vector2.zero, new Vector2(7, 21), Color.white);
                            Box(image, "RedHorizontal", Center, Vector2.zero, new Vector2(35, 3), new Color(.8f, .1f, .2f));
                            Box(image, "RedVertical", Center, Vector2.zero, new Vector2(3, 21), new Color(.8f, .1f, .2f));
                        }
                        Text(button.transform, "Language", "", new Vector2(0, -14), new Vector2(50, 15), 12).text = russian ? "RU" : "EN";
                    }
                    if (!russian) button.transform.Find("Flag").GetComponent<Image>().color = Color.white;
                    if (russian) menu.Russian = button;
                    else menu.English = button;
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void FitUpgrades()
        {
            string path = Folder + "/Upgrades.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var panel = root.transform.Find("Panel").GetComponent<RectTransform>();
                panel.sizeDelta = new Vector2(930, 560);
                panel.Find("Title").GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 228);
                panel.Find("Souls").GetComponent<RectTransform>().anchoredPosition = new Vector2(350, 228);
                panel.Find("SoulIcon").GetComponent<RectTransform>().anchoredPosition = new Vector2(276, 228);
                for (int i = 0; i < 6; i++)
                    panel.Find("Upgrade" + i).GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 145 - i * 58);
                panel.Find("Close").GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -230);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static UpgradeWindow MakeUpgrades(RectTransform parent, GameBalance balance)
        {
            var root = Full("Upgrades", parent);
            var panel = Modal(root, "upgrade.title", new Vector2(930, 610));
            var view = root.gameObject.AddComponent<UpgradeWindow>();
            view.Balance = balance;
            view.Souls = Text(panel, "Souls", "", new Vector2(350, 252), new Vector2(110, 40), 25);
            Icon(panel, "SoulIcon", "Soul", new Vector2(276, 252), new Vector2(30, 30));
            int count = balance.MetaUpgrades.Upgrades.Length;
            view.BuyButtons = new Button[count];
            view.Prices = new TMP_Text[count];
            view.Bonuses = new TMP_Text[count];
            view.Cells = new Image[count * 10];
            for (int i = 0; i < count; i++)
            {
                float y = count > 6 ? 180 - i * 59 : 160 - i * 67;
                var row = Frame(panel, "Upgrade" + i, "Card", Center, new Vector2(0, y), new Vector2(852, count > 6 ? 52 : 59));
                var definition = balance.MetaUpgrades.Upgrades[i];
                var icon = Icon(row, "Icon", null, new Vector2(-388, 0), new Vector2(30, 30));
                icon.sprite = definition.Icon;
                icon.enabled = true;
                Text(row, "Stat", "upgrade." + definition.Stat, new Vector2(-277, 0), new Vector2(172, 42), 18, TextAlignmentOptions.MidlineLeft);
                for (int j = 0; j < 10; j++)
                    view.Cells[i * 10 + j] = Box(row, "Level" + j, Center, new Vector2(-150 + j * 29, 0),
                        new Vector2(23, 27), new Color(.13f, .15f, .2f)).GetComponent<Image>();
                view.Bonuses[i] = Text(row, "Bonus", "", new Vector2(199, 0), new Vector2(75, 35), 18);
                view.BuyButtons[i] = Action(row, "Buy", "", new Vector2(329, 0), new Vector2(151, 44), skin: "Primary");
                view.Prices[i] = view.BuyButtons[i].GetComponentInChildren<TMP_Text>();
            }
            view.Close = Action(panel, "Close", "menu.back", new Vector2(0, -250), new Vector2(220, 51));
            return Save(root, parent).GetComponent<UpgradeWindow>();
        }

        static void EditSettings()
        {
            string path = Folder + "/Settings.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var panel = root.transform.Find("Panel").GetComponent<RectTransform>();
                var settings = panel.GetComponent<AudioSettingsPanel>();
                if (settings.ScaleSlider) return;
                foreach (string name in new[] { "English", "Russian", "LanguageTitle" })
                {
                    var child = panel.Find(name);
                    if (child) child.gameObject.SetActive(false);
                }
                panel.Find("AudioDivider").gameObject.SetActive(false);
                panel.Find("AudioTitle").GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 123);
                foreach (string name in new[] { "Music", "Effects" })
                {
                    float y = name == "Music" ? 60 : -10;
                    foreach (string suffix in new[] { "Label", "Slider", "Value" })
                        panel.Find(name + suffix).GetComponent<RectTransform>().anchoredPosition =
                            new Vector2(panel.Find(name + suffix).GetComponent<RectTransform>().anchoredPosition.x, y);
                }
                var slider = Object.Instantiate(settings.MusicSlider.gameObject, panel).GetComponent<Slider>();
                slider.name = "ScaleSlider";
                slider.GetComponent<RectTransform>().anchoredPosition = new Vector2(55, -95);
                slider.minValue = 80;
                slider.maxValue = 120;
                slider.value = 100;
                settings.ScaleSlider = slider;
                settings.ScaleValue = Text(panel, "ScaleValue", "", new Vector2(213, -95), new Vector2(66, 32), 20);
                Text(panel, "ScaleLabel", "settings.scale", new Vector2(-159, -95), new Vector2(176, 42), 19, TextAlignmentOptions.MidlineLeft);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void EditWheel()
        {
            string path = Folder + "/ShadowWheel.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view = root.GetComponent<ShadowWheelView>();
                var label = view.NextWave.GetComponentInChildren<LocalizedLabel>();
                label.Key = "menu.back";
                label.GetComponent<TMP_Text>().text = ReworkedText.Get(label.Key);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void EditHud()
        {
            string path = Folder + "/ArenaHud.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var hud = root.GetComponent<ArenaHud>();
                if (!root.GetComponent<UiScalePreference>()) root.AddComponent<UiScalePreference>();
                if (!hud.EndRun)
                {
                    var panel = hud.Pause.transform.Find("Panel").GetComponent<RectTransform>();
                    panel.sizeDelta = new Vector2(568, 465);
                    panel.Find("Title").GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 179);
                    panel.Find("Continue").GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 90);
                    panel.Find("Restart").GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 18);
                    hud.EndRun = Action(panel, "EndRun", "run.end", new Vector2(0, -56), new Vector2(326, 57));
                    panel.Find("Menu").GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -132);
                }
                if (!root.GetComponentInChildren<WeaponInventoryView>(true)) MakeInventory(root.GetComponent<RectTransform>());
                var inventory = root.GetComponentInChildren<WeaponInventoryView>(true);
                if (!hud.Compact)
                {
                    var dropdown = inventory.Panel.GetComponent<RectTransform>();
                    dropdown.anchorMin = dropdown.anchorMax = Vector2.zero;
                    dropdown.pivot = Vector2.zero;
                    dropdown.anchoredPosition = new Vector2(25, 280);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void MakeInventory(RectTransform canvas)
        {
            PrefabUtility.InstantiatePrefab(MakeDetailedInventory(), canvas);
        }
    }
}
