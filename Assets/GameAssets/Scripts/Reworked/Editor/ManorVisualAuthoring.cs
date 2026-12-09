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
        const string ManorArt = Root + "/GFX/Sprites/Environment/RuinedManor/";
        static readonly HashSet<Tile> manorUsed = new();
        static float manorDoorOffset, manorBase;

        static Texture2D ManorTexture(string filename)
        {
            string path = ManorArt + filename; AssetDatabase.ImportAsset(path); var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 16; importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static void ManorCrop(string id, Texture2D sheet, int left, int top, int width, int height)
        {
            var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false); pixels.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sheet)));
            int minX = width, minY = height, maxX = -1, maxY = -1;
            for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) if (pixels.GetPixel(left + x, sheet.height - 1 - top - y).a > .5f)
            { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
            Object.DestroyImmediate(pixels); if (maxX < 0) throw new Exception("Empty manor sprite: " + id);
            Crop(id, sheet, left + minX, top + minY, maxX - minX + 1, maxY - minY + 1);
        }
        static void LoadManorArt()
        {
            art.Clear(); tiles.Clear(); sizes.Clear(); used.Clear(); manorUsed.Clear(); theme = "RuinedManor";
            var building = ManorTexture("Manor.png"); var garden = ManorTexture("Garden.png");
            ManorCrop("RmManor", building, 0, 0, 288, 120); ManorCrop("RmStatue", building, 0, 120, 48, 72);
            ManorCrop("RmHedge", garden, 32, 100, 32, 28); ManorCrop("RmFlowers", garden, 64, 100, 28, 28); ManorCrop("RmBench", garden, 92, 100, 36, 28);
            manorDoorOffset = (art["RmManor"].rect.center.x - building.width * .5f) / 16f;
            manorBase = Mathf.Floor((12.5f - art["RmManor"].bounds.size.y) * 16f) / 16f;
            foreach (var pair in new[] { ("RmBush", "CemBush"), ("RmPaving", "NecPaving"), ("RmCourtBase", "NecCourtBase"),
                ("RmTorch", "NecAmberBrazier"), ("RmLily", "SwLily"), ("RmFlowerLily", "SwFlowerLily"), ("RmRipple", "SwRipple"), ("RmReeds", "SwReeds") })
            { var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/" + pair.Item2 + ".asset"); if (!sprite) throw new InvalidOperationException("Missing existing sprite: " + pair.Item2); art[pair.Item1] = sprite; }
            var atlas = Texture("01_tILESET_NEcro_and_deco.png");
            Crop("RmGrassA", atlas, 960, 496, 16, 16, true); Crop("RmGrassB", atlas, 976, 496, 16, 16, true);
            Crop("RmWater", atlas, 544, 224, 16, 16, true); Crop("RmGardenFloor", atlas, 960, 496, 16, 16, true);
            art["RmRim"] = art["RmCourtBase"]; art["RmPlinth"] = art["RmCourtBase"];
            foreach (int x in new[] { 512, 544, 576 }) foreach (int y in new[] { 320, 352, 384 }) Crop("RmEarth" + x + "_" + y, atlas, x, y, 16, 16, true);
        }
        static Tile RmTile(string id)
        {
            var tile = Tile(id);
            tile.transform = id == "RmManor" ? Matrix4x4.Translate(new Vector3(-.5f + manorDoorOffset, -.5f + manorBase - 8, 0)) :
                id == "RmStatue" ? Matrix4x4.Translate(new Vector3(-.5f, -.5f, 0)) : art[id].pivot.y > 1 ? Matrix4x4.identity : Matrix4x4.Translate(Vector3.down * .5f);
            tile.color = id.StartsWith("RmEarth") ? new Color(.62f, .68f, .70f) : id == "RmCourtBase" ? new Color(.55f, .65f, .64f) :
                id == "RmWater" ? new Color(.55f, .70f, .53f) : id == "RmGardenFloor" ? new Color(.80f, .95f, .80f) :
                id == "RmRim" || id == "RmPlinth" ? new Color(.72f, .83f, .80f) : Color.white;
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[tile.name] = new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.x)), Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.y)));
            manorUsed.Add(tile); EditorUtility.SetDirty(tile); return tile;
        }
        static void RmObject(string id, int x, int y, Tilemap target = null)
        {
            var map = target ? target : props; var cell = new Vector3Int(x, y, 0);
            if (map.HasTile(cell)) map = Map("Detail " + id + " " + x + " " + y, map.GetComponent<TilemapRenderer>().sortingOrder + 1);
            Paint(map, cell, RmTile(id));
        }
        static void ManorGarden(int x, int y, bool east)
        {
            var beds = Map("03 Garden bed " + x + " " + y, -560);
            for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) Paint(beds, new Vector3Int(x + i, y + j, 0), RmTile("RmGardenFloor"));
            for (int i = 0; i < 5; i++) { RmObject("RmHedge", x + i, y); RmObject("RmHedge", x + i, y + 2); }
            RmObject("RmHedge", x + (east ? 4 : 0), y + 1); RmObject("RmFlowers", x + 2, y + 1);
        }
        static void ManorLayout()
        {
            for (int x = -12; x < 12; x++) for (int y = -10; y < 14; y++) Paint(floor, new Vector3Int(x, y, 0), RmTile(((x + y) & 1) == 0 ? "RmGrassA" : "RmGrassB"));
            var reference = AssetDatabase.LoadAssetAtPath<GameObject>(Rooms + "/AbandonedCemetery.prefab").transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            foreach (var cell in reference.cellBounds.allPositionsWithin)
            {
                if (!(cell.x <= -12 || cell.x >= 11 || cell.y <= -10 || cell.y >= 13)) continue;
                var sprite = reference.GetSprite(cell); if (!sprite) continue; var matrix = reference.GetTransformMatrix(cell); var color = reference.GetColor(cell);
                string key = "RmMasonry_" + sprite.name + "_" + Hash128.Compute(JsonUtility.ToJson(matrix) + JsonUtility.ToJson(color)).ToString().Substring(0, 8);
                if (!tiles.TryGetValue(key, out var tile))
                {
                    string path = Tiles + "/" + key + ".asset"; tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                    if (!tile) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
                    tile.name = key; tile.sprite = sprite; tile.transform = matrix; tile.color = color; tile.flags = TileFlags.LockColor;
                    tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None; tiles[key] = tile; EditorUtility.SetDirty(tile);
                }
                Paint(structures, cell, tile); manorUsed.Add(tile); sizes[tile.name] = Vector2Int.one;
            }
            var approach = new HashSet<Vector2Int>();
            for (int y = -9; y <= 8; y++) for (int x = -1; x <= 0; x++) approach.Add(new Vector2Int(x, y));
            for (int x = -10; x < 10; x++) for (int y = 1; y <= 2; y++) approach.Add(new Vector2Int(x, y));
            foreach (var p in approach)
            {
                int x = !approach.Contains(p + Vector2Int.left) ? 512 : !approach.Contains(p + Vector2Int.right) ? 576 : 544;
                int y = !approach.Contains(p + Vector2Int.up) ? 320 : !approach.Contains(p + Vector2Int.down) ? 384 : 352;
                Paint(ground, new Vector3Int(p.x, p.y, 0), RmTile("RmEarth" + x + "_" + y));
            }
            var paving = Map("03 Fountain court paving", -549); var basin = Map("03 Fountain basin", -545); var plants = Map("03 Water plants", -544); var island = Map("03 Statue foundation", -543);
            for (int x = -4; x < 4; x++) for (int y = -1; y < 6; y++)
            { if (x >= -3 && x <= 2 && y >= 0 && y <= 4) continue; var p = new Vector3Int(x, y, 0); Paint(paths, p, RmTile("RmCourtBase")); Paint(paving, p, RmTile("RmPaving")); }
            for (int x = -3; x <= 2; x++) for (int y = 0; y <= 4; y++) Paint(basin, new Vector3Int(x, y, 0), RmTile(x == -3 || x == 2 || y == 0 || y == 4 ? "RmRim" : "RmWater"));
            for (int x = -1; x <= 0; x++) Paint(island, new Vector3Int(x, 1, 0), RmTile("RmPlinth"));
            RmObject("RmStatue", 0, 1); RmObject("RmFlowerLily", -2, 1, plants); RmObject("RmLily", 1, 3, plants);
            RmObject("RmRipple", -2, 2, plants); RmObject("RmRipple", 1, 1, plants); RmObject("RmReeds", -3, 4);
            RmObject("RmManor", 0, 8, structures);
            ManorGarden(-9, 3, false); ManorGarden(5, 3, true); ManorGarden(-9, -6, false); ManorGarden(5, -6, true);
            foreach (int y in new[] { 4, -5 }) { RmObject("RmTorch", -5, y); RmObject("RmTorch", 4, y); }
            foreach (int y in new[] { 2, -3 }) { RmObject("RmBench", -11, y); RmObject("RmBench", 9, y); }
            foreach (int side in new[] { -1, 1 })
            { int x = side < 0 ? -10 : 9, innerX = side < 0 ? -9 : 8; RmObject("RmBush", x, 11); RmObject("RmBush", innerX, 10); RmObject("RmBush", x, -8); RmObject("RmBush", innerX, -9); }
        }
        public static void BuildManor()
        {
            if(File.Exists(Rooms+"/RuinedManor.reference.txt")){Debug.Log("Preserving completed RuinedManor visual and manual edits.");return;}
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) throw new InvalidOperationException("Edit Mode only");
            const string path = Rooms + "/RuinedManor.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage && stage.assetPath == path && stage.scene.isDirty)
            { PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, path); File.Copy(path, "Temp/RuinedManorBefore/Room-from-open-stage.prefab", true); }
            LoadManorArt(); var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var prior = root.transform.Find("Visuals"); if (prior) Object.DestroyImmediate(prior.gameObject);
                var visual = new GameObject("Visuals"); visual.transform.SetParent(root.transform, false);
                gridRoot = new GameObject("Grid", typeof(Grid)).transform; gridRoot.SetParent(visual.transform, false); gridRoot.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
                floor = Map("01 Ground base", -600); ground = Map("02 Garden paths", -570); paths = Map("03 Court base", -550);
                structures = Map("04 Manor and perimeter", -30); props = Map("05 Garden objects", -20); canopy = Map("06 Foreground", 210);
                ManorLayout(); foreach (var map in visual.GetComponentsInChildren<Tilemap>()) map.CompressBounds(); PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var tile in manorUsed) AssetDatabase.SaveAssetIfDirty(tile);
            MakePalette("08 RuinedManor", manorUsed.OrderBy(tile => tile.name).ToArray()); AssetDatabase.SaveAssets(); OpenManorView();
        }
        public static void OpenManorView()
        {
            const string path = Rooms + "/RuinedManor.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage(); if (stage && stage.scene.isDirty) return;
            if (stage && stage.assetPath == path) StageUtility.GoToMainStage(); PrefabStageUtility.OpenPrefab(path);
            var view = EditorWindow.GetWindow<SceneView>(); view.Show(); view.Focus(); view.in2DMode = true; view.orthographic = true;
            view.pivot = new Vector3(0, 2.5f, 0); view.size = 17; view.drawGizmos = false; view.Repaint(); Selection.activeObject = null;
        }
    }
}
