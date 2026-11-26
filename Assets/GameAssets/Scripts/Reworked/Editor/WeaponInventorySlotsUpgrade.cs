using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked.Editor
{
    public static class WeaponInventorySlotsUpgrade
    {
        const string Path = "Assets/GameAssets/Reworked/UI/Prefabs/WeaponInventory.prefab";

        [MenuItem("Little Lich/Reworked/Upgrade inventory to three equal slots")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before upgrading the inventory prefab.");
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            bool inStage = stage != null && stage.assetPath == Path;
            var root = inStage ? stage.prefabContentsRoot : PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var view = root.GetComponent<WeaponInventoryView>();
                if (view.Slots.Length == 3) return;
                var panel = view.Panel.transform;
                var oldActive = panel.Find("ActiveWeapon");
                if (!oldActive || view.Slots.Length != 2 || view.Sell.Length != 2)
                    throw new InvalidOperationException("Expected the previous active weapon plus two reserve slots.");
                var oldButtons = view.Slots; var oldIcons = view.Icons; var oldNames = view.Names; var oldSales = view.Sell;
                var firstName = UnityEngine.Object.Instantiate(oldNames[0].gameObject, oldActive).GetComponent<TMP_Text>();
                firstName.name = "Name";
                var firstSale = UnityEngine.Object.Instantiate(oldSales[0].gameObject, oldSales[0].transform.parent).GetComponent<Button>();
                view.Slots = new[] { oldActive.GetComponent<Button>(), oldButtons[0], oldButtons[1] };
                view.Icons = new[] { oldActive.GetComponentsInChildren<Image>(true).First(i => i.transform != oldActive), oldIcons[0], oldIcons[1] };
                view.Names = new[] { firstName, oldNames[0], oldNames[1] };
                view.Sell = new[] { firstSale, oldSales[0], oldSales[1] };
                view.SlotFrames = new Image[3]; view.SaleLabels = new TMP_Text[3]; view.SlotKeys = new TMP_Text[3];
                var frameSprite = oldButtons[0].GetComponent<Image>().sprite;
                for (int i = 0; i < 3; i++)
                {
                    var button = view.Slots[i]; button.name = "WeaponSlot" + i;
                    var rect = button.GetComponent<RectTransform>();
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                    rect.sizeDelta = new Vector2(114, 83); rect.anchoredPosition = new Vector2(22 + i * 126, -85);
                    view.SlotFrames[i] = button.GetComponent<Image>(); view.SlotFrames[i].sprite = frameSprite;
                    view.SlotFrames[i].color = Color.white;
                    var icon = view.Icons[i].rectTransform;
                    icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(.5f, .5f);
                    icon.anchoredPosition = new Vector2(0, 10); icon.sizeDelta = new Vector2(40, 40);
                    var name = view.Names[i].rectTransform;
                    name.anchorMin = name.anchorMax = name.pivot = new Vector2(.5f, .5f);
                    name.anchoredPosition = new Vector2(0, -24); name.sizeDelta = new Vector2(101, 28);
                    var key = new GameObject("Key", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                    key.transform.SetParent(button.transform, false);
                    key.rectTransform.anchorMin = key.rectTransform.anchorMax = key.rectTransform.pivot = new Vector2(.5f, .5f);
                    key.rectTransform.anchoredPosition = new Vector2(-43, 27); key.rectTransform.sizeDelta = new Vector2(22, 22);
                    key.font = view.Names[i].font; key.fontSize = 16; key.alignment = TextAlignmentOptions.Center;
                    key.color = CombatHudView.Gold; key.raycastTarget = false; key.text = (i + 1).ToString();
                    view.SlotKeys[i] = key;
                    view.Sell[i].name = "SellSlot" + i;
                    var sale = view.Sell[i].GetComponent<RectTransform>();
                    sale.anchoredPosition = new Vector2(0, 64);
                    view.SaleLabels[i] = view.Sell[i].GetComponentInChildren<TMP_Text>(true);
                }
                foreach (string name in new[] { "Equip0", "Equip1" })
                    if (panel.Find(name)) UnityEngine.Object.DestroyImmediate(panel.Find(name).gameObject);
                view.SaleHint = panel.Find("ScrollHint").GetComponent<TMP_Text>();
                if (view.SaleHint.TryGetComponent<LocalizedLabel>(out var localized)) UnityEngine.Object.DestroyImmediate(localized);
                PrefabUtility.SaveAsPrefabAsset(root, Path);
            }
            finally { if (!inStage) PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
