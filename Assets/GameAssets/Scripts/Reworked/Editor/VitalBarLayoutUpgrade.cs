using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

namespace LittleLich.Reworked.Editor
{
    public static class VitalBarLayoutUpgrade
    {
        const string Path = "Assets/GameAssets/Reworked/UI/Prefabs/ArenaHud.prefab";

        [MenuItem("Little Lich/Reworked/Fit health and mana fills to tracks")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before changing the HUD prefab.");
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            bool inStage = stage != null && stage.assetPath == Path;
            var root = inStage ? stage.prefabContentsRoot : PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var hud = root.GetComponent<ArenaHud>();
                foreach (var fill in new[] { hud.HealthFill, hud.ManaFill })
                {
                    var fitted = fill.GetComponent<SlicedBarFill>();
                    var background = fitted && fitted.Background ? fitted.Background : fill.transform.parent.GetComponent<Image>();
                    Configure(fill, background);
                }
                PrefabUtility.SaveAsPrefabAsset(root, Path);
            }
            finally { if (!inStage) PrefabUtility.UnloadPrefabContents(root); }
        }

        internal static void Configure(Image fill, Image background)
        {
            MatchBorder(fill.sprite, background.sprite.border);
            background.type = Image.Type.Sliced;
            var track = background.rectTransform;
            var clip = track.Find("FillClip") as RectTransform;
            if (!clip)
            {
                clip = new GameObject("FillClip", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
                clip.gameObject.layer = track.gameObject.layer;
                clip.SetParent(track, false);
                clip.SetSiblingIndex(fill.transform.GetSiblingIndex());
            }
            clip.anchorMin = Vector2.zero; clip.anchorMax = Vector2.one; clip.pivot = new Vector2(0, .5f);
            clip.offsetMin = clip.offsetMax = Vector2.zero;
            fill.rectTransform.SetParent(clip, false);
            var rect = fill.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, .5f);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(track.rect.width, 0);
            rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
            fill.type = Image.Type.Sliced; fill.preserveAspect = false; fill.raycastTarget = false;
            fill.pixelsPerUnitMultiplier = background.pixelsPerUnitMultiplier;
            var fitted = fill.GetComponent<SlicedBarFill>();
            if (!fitted) fitted = fill.gameObject.AddComponent<SlicedBarFill>();
            fitted.Background = background; fitted.Clip = clip; fitted.Refresh();
        }

        static void MatchBorder(Sprite sprite, Vector4 border)
        {
            if (sprite.border == border) return;
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
            var factory = new SpriteDataProviderFactories(); factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) throw new InvalidOperationException("No sprite data provider for " + sprite.name);
            provider.InitSpriteEditorDataProvider();
            var rects = provider.GetSpriteRects();
            var target = rects.FirstOrDefault(r => r.name == sprite.name);
            if (target == null) throw new InvalidOperationException("Sprite rectangle not found: " + sprite.name);
            target.border = border;
            // Existing sprite IDs, rectangles and pivots stay intact, including Multiple imports.
            provider.SetSpriteRects(rects); provider.Apply(); importer.SaveAndReimport();
        }
    }
}
