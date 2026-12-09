using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace LittleLich.Reworked.Editor
{
    public static partial class RoomTilemapAuthoring
    {
        const string QuarrySheet = Root + "/GFX/Sprites/Environment/OldQuarry/Quarry.png";
        static readonly HashSet<Tile> quarryUsed = new();

        static void LoadQuarryArt()
        {
            art.Clear(); tiles.Clear(); sizes.Clear(); used.Clear(); quarryUsed.Clear(); theme = "OldQuarry";
            AssetDatabase.ImportAsset(QuarrySheet); var importer = (TextureImporter)AssetImporter.GetAtPath(QuarrySheet);
            importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 16; importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(QuarrySheet);
            var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false); pixels.LoadImage(File.ReadAllBytes(QuarrySheet));
            string[] names = { "OqTallRock", "OqSplitRock", "OqCutStone", "OqOreRock", "OqRubble", "OqSmallRock", "OqChips" };
            for (int i = 0; i < names.Length; i++)
            {
                int left = i % 4 * 32, top = i / 4 * 64, minX = 32, minY = 64, maxX = -1, maxY = -1;
                for (int x = 0; x < 32; x++) for (int y = 0; y < 64; y++) if (pixels.GetPixel(left + x, 127 - top - y).a > .5f)
                { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
                if (maxX < 0) throw new Exception("Empty quarry sprite: " + names[i]);
                Crop(names[i], sheet, left + minX, top + minY, maxX - minX + 1, maxY - minY + 1);
            }
            Object.DestroyImmediate(pixels); Crop("OqBedrock", sheet, 104, 100, 16, 16, true);
            foreach (var pair in new[] { ("OqColumn", "DtColumn"), ("OqPier", "FortPier"), ("OqRetaining", "CemBrick"), ("OqCrate", "CfCrate"), ("OqBarrel", "CfBarrel"), ("OqBush", "CemBush") })
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/" + pair.Item2 + ".asset");
                if (!sprite) throw new InvalidOperationException("Missing existing sprite: " + pair.Item2);
                art[pair.Item1] = sprite;
            }
            var atlas = Texture("01_tILESET_NEcro_and_deco.png");
            Crop("OqGrassA", atlas, 960, 496, 16, 16, true); Crop("OqGrassB", atlas, 976, 496, 16, 16, true);
            foreach (int x in new[] { 512, 544, 576 }) foreach (int y in new[] { 320, 352, 384 }) Crop("OqEarth" + x + "_" + y, atlas, x, y, 16, 16, true);
        }

        static Tile OqTile(string id)
        {
            var tile = Tile(id); tile.transform = art[id].pivot.y > 1 ? Matrix4x4.identity : Matrix4x4.Translate(Vector3.down * .5f);
            tile.color = id.StartsWith("OqEarth") ? new Color(.62f, .68f, .70f) : Color.white;
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[tile.name] = new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.x)), Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.y)));
            quarryUsed.Add(tile); EditorUtility.SetDirty(tile); return tile;
        }

        static void OqObject(string id, int x, int y, Tilemap target = null)
        {
            var map = target ? target : props; var cell = new Vector3Int(x, y, 0);
            if (map.HasTile(cell)) map = Map("Detail " + id + " " + x + " " + y, map.GetComponent<TilemapRenderer>().sortingOrder + 1);
            Paint(map, cell, OqTile(id));
        }

        static void OqBed(int x, int y, int width, int height)
        {
            for (int i = 0; i < width; i++) for (int j = 0; j < height; j++) Paint(paths, new Vector3Int(x + i, y + j, 0), OqTile("OqBedrock"));
            for (int i = 0; i < width; i++) Paint(structures, new Vector3Int(x + i, y - 1, 0), OqTile("OqRetaining"));
        }

        static void QuarryLayout()
        {
            for (int x = -12; x < 12; x++) for (int y = -10; y < 14; y++) Paint(floor, new Vector3Int(x, y, 0), OqTile(((x + y) & 1) == 0 ? "OqGrassA" : "OqGrassB"));
            var reference = AssetDatabase.LoadAssetAtPath<GameObject>(Rooms + "/AbandonedCemetery.prefab").transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            foreach (var cell in reference.cellBounds.allPositionsWithin)
            {
                if (!(cell.x <= -12 || cell.x >= 11 || cell.y <= -10 || cell.y >= 13)) continue;
                var sprite = reference.GetSprite(cell); if (!sprite) continue;
                var matrix = reference.GetTransformMatrix(cell); var color = reference.GetColor(cell);
                string key = "OqMasonry_" + sprite.name + "_" + Hash128.Compute(JsonUtility.ToJson(matrix) + JsonUtility.ToJson(color)).ToString().Substring(0, 8);
                if (!tiles.TryGetValue(key, out var tile))
                {
                    string path = Tiles + "/" + key + ".asset"; tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                    if (!tile) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
                    tile.name = key; tile.sprite = sprite; tile.transform = matrix; tile.color = color; tile.flags = TileFlags.LockColor;
                    tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None; tiles[key] = tile; EditorUtility.SetDirty(tile);
                }
                Paint(structures, cell, tile); quarryUsed.Add(tile); sizes[tile.name] = Vector2Int.one;
            }
            var earth = new HashSet<Vector2Int>();
            for (int dx = -3; dx <= 3; dx++) for (int dy = -5; dy <= 5; dy++)
                if (dx * dx / 10f + dy * dy / 26f <= 1) earth.Add(new Vector2Int(-1 + dx, 1 + dy));
            foreach (var p in earth)
            {
                int x = !earth.Contains(p + Vector2Int.left) ? 512 : !earth.Contains(p + Vector2Int.right) ? 576 : 544;
                int y = !earth.Contains(p + Vector2Int.up) ? 320 : !earth.Contains(p + Vector2Int.down) ? 384 : 352;
                Paint(ground, new Vector3Int(p.x, p.y, 0), OqTile("OqEarth" + x + "_" + y));
            }
            OqBed(-10, 5, 5, 4); OqBed(4, 9, 6, 3); OqBed(7, 0, 3, 5); OqBed(-10, -8, 6, 3); OqBed(3, -7, 4, 4);
            for (int i = 0; i < 3; i++)
            {
                OqObject(i == 1 ? "OqSplitRock" : "OqTallRock", -10 + i * 2, 6);
                OqObject(i == 2 ? "OqOreRock" : "OqTallRock", -10 + i * 2, 8);
                OqObject(i == 2 ? "OqOreRock" : i == 1 ? "OqSplitRock" : "OqTallRock", 4 + i * 2, 10);
                OqObject(i == 1 ? "OqSplitRock" : "OqTallRock", -10 + i * 2, -8);
                OqObject("OqCutStone", -10 + i * 2, -6);
            }
            OqObject("OqTallRock", 7, 1); OqObject("OqOreRock", 7, 3);
            foreach (int x in new[] { 3, 5 }) foreach (int y in new[] { -7, -5 }) OqObject(x == 5 && y == -5 ? "OqOreRock" : y == -7 ? "OqSplitRock" : "OqTallRock", x, y);
            foreach (var p in new[] { (-6, 5), (9, 7), (9, 0), (9, 3), (6, -7), (6, -5) }) OqObject("OqPier", p.Item1, p.Item2, structures);
            foreach (var p in new[] { (-2, 5), (1, 3), (-1, -1) }) OqObject("OqColumn", p.Item1, p.Item2);
            foreach (var p in new[] { (-8, 10), (6, 7), (-8, -4), (8, -8), (4, 1) })
            { OqObject("OqCrate", p.Item1, p.Item2); OqObject("OqCrate", p.Item1 + 1, p.Item2); }
            var scattered = new[] { (-7, 2), (-4, 10), (1, 10), (7, 5), (-7, -2), (2, -3), (0, -7), (8, -3) };
            for (int i = 0; i < scattered.Length; i++)
            { var p = scattered[i]; OqObject(i % 3 == 0 ? "OqRubble" : "OqSmallRock", p.Item1, p.Item2); OqObject("OqChips", p.Item1 + 1, p.Item2 - 1); }
            OqObject("OqBarrel", -9, -3); OqObject("OqBarrel", 8, 6);
            foreach (var p in new[] { (-10, 11), (-9, 10), (9, 11), (9, 10), (-10, -6), (-8, -8), (8, -7), (9, -8) }) OqObject("OqBush", p.Item1, p.Item2);
        }

        public static void BuildQuarry()
        {
            if(File.Exists(Rooms+"/OldQuarry.reference.txt")){Debug.Log("Preserving completed OldQuarry visual and manual edits.");return;}
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) throw new InvalidOperationException("Edit Mode only");
            const string path = Rooms + "/OldQuarry.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage && stage.assetPath == path && stage.scene.isDirty)
            { PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, path); File.Copy(path, "Temp/OldQuarryBefore/Room-from-open-stage.prefab", true); }
            LoadQuarryArt(); var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var prior = root.transform.Find("Visuals"); if (prior) Object.DestroyImmediate(prior.gameObject);
                var visual = new GameObject("Visuals"); visual.transform.SetParent(root.transform, false);
                gridRoot = new GameObject("Grid", typeof(Grid)).transform; gridRoot.SetParent(visual.transform, false); gridRoot.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
                floor = Map("01 Ground base", -600); ground = Map("02 Working yard earth", -570); paths = Map("03 Quarry bedrock", -550);
                structures = Map("04 Walls and retaining masonry", -30); props = Map("05 Boulders and quarry objects", -20); canopy = Map("06 Foreground", 210);
                QuarryLayout(); foreach (var map in visual.GetComponentsInChildren<Tilemap>()) map.CompressBounds(); PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var tile in quarryUsed) AssetDatabase.SaveAssetIfDirty(tile);
            MakePalette("12 OldQuarry", quarryUsed.OrderBy(tile => tile.name).ToArray()); AssetDatabase.SaveAssets(); OpenQuarryView();
        }
        public static void OpenQuarryView()
        {
            const string path = Rooms + "/OldQuarry.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage(); if (stage && stage.scene.isDirty) return;
            if (stage && stage.assetPath == path) StageUtility.GoToMainStage(); PrefabStageUtility.OpenPrefab(path);
            var view = EditorWindow.GetWindow<SceneView>(); view.Show(); view.Focus(); view.in2DMode = true; view.orthographic = true;
            view.pivot = new Vector3(0, 2.5f, 0); view.size = 17; view.drawGizmos = false; view.Repaint(); Selection.activeObject = null;
        }
    }
}
