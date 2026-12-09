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
        const string SanctuarySheet = Root + "/GFX/Sprites/Environment/SanctuaryRuins/Sanctuary.png";
        static readonly HashSet<Tile> sanctuaryUsed = new();
        static Tilemap sanctuaryWater, sanctuaryPlants;

        static void LoadSanctuaryArt()
        {
            art.Clear(); tiles.Clear(); sizes.Clear(); used.Clear(); sanctuaryUsed.Clear(); theme = "SanctuaryRuins";
            AssetDatabase.ImportAsset(SanctuarySheet); var importer = (TextureImporter)AssetImporter.GetAtPath(SanctuarySheet);
            importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 16; importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(SanctuarySheet);
            var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false); pixels.LoadImage(File.ReadAllBytes(SanctuarySheet));
            foreach (var region in new[] { ("SrShrine", 0, 0), ("SrColumn", 64, 0), ("SrPurpleCrystal", 0, 64), ("SrBlueCrystal", 64, 64) })
            {
                int minX = 64, minY = 64, maxX = -1, maxY = -1;
                for (int x = 0; x < 64; x++) for (int y = 0; y < 64; y++) if (pixels.GetPixel(region.Item2 + x, 127 - region.Item3 - y).a > .5f)
                { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
                if (maxX < 0) throw new Exception("Empty sanctuary sprite: " + region.Item1);
                Crop(region.Item1, sheet, region.Item2 + minX, region.Item3 + minY, maxX - minX + 1, maxY - minY + 1);
            }
            Object.DestroyImmediate(pixels);
            foreach (var pair in new[] { ("SrPaving", "NecPaving"), ("SrCourtBase", "NecCourtBase"), ("SrBush", "CemBush"), ("SrRubble", "OqRubble"),
                ("SrLily", "SwLily"), ("SrFlowerLily", "SwFlowerLily"), ("SrRipple", "SwRipple"), ("SrReeds", "SwReeds") })
            { var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/" + pair.Item2 + ".asset"); if (!sprite) throw new InvalidOperationException("Missing existing sprite: " + pair.Item2); art[pair.Item1] = sprite; }
            var atlas = Texture("01_tILESET_NEcro_and_deco.png");
            Crop("SrGrassA", atlas, 960, 496, 16, 16, true); Crop("SrGrassB", atlas, 976, 496, 16, 16, true);
            foreach (int x in new[] { 512, 544, 576 })
            {
                foreach (int y in new[] { 192, 224, 256 }) Crop("SrBank" + x + "_" + y, atlas, x, y, 16, 16, true);
                foreach (int y in new[] { 320, 352, 384 }) Crop("SrEarth" + x + "_" + y, atlas, x, y, 16, 16, true);
            }
        }
        static Tile SrTile(string id)
        {
            var tile = Tile(id); tile.transform = id == "SrShrine" ? Matrix4x4.Translate(new Vector3(-.5f, -.5f, 0)) :
                art[id].pivot.y > 1 ? Matrix4x4.identity : Matrix4x4.Translate(Vector3.down * .5f);
            tile.color = id.StartsWith("SrEarth") ? new Color(.62f, .68f, .70f) : id.StartsWith("SrBank") ? new Color(.70f, .86f, .78f) :
                id == "SrCourtBase" ? new Color(.55f, .65f, .64f) : Color.white;
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[tile.name] = new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.x)), Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.y)));
            sanctuaryUsed.Add(tile); EditorUtility.SetDirty(tile); return tile;
        }
        static void SrObject(string id, int x, int y, Tilemap target = null)
        {
            var map = target ? target : props; var cell = new Vector3Int(x, y, 0);
            if (map.HasTile(cell)) map = Map("Detail " + id + " " + x + " " + y, map.GetComponent<TilemapRenderer>().sortingOrder + 1);
            Paint(map, cell, SrTile(id));
        }
        static void SrPool(int x, int y, int width, int height)
        {
            for (int i = 0; i < width; i++) for (int j = 0; j < height; j++)
            {
                int sx = i == 0 ? 512 : i == width - 1 ? 576 : 544, top = j == 0 ? 256 : j == height - 1 ? 192 : 224;
                Paint(sanctuaryWater, new Vector3Int(x + i, y + j, 0), SrTile("SrBank" + sx + "_" + top));
            }
            SrObject("SrReeds", x, y + height - (y > 0 ? 2 : 1)); SrObject("SrReeds", x + width - 1, y);
            SrObject("SrFlowerLily", x + 1, y + 1, sanctuaryPlants); SrObject("SrLily", x + width - 2, y + height - 2, sanctuaryPlants);
            SrObject("SrLily", x + 2, y + height / 2, sanctuaryPlants); SrObject("SrRipple", x + 3, y + 1, sanctuaryPlants);
        }
        static void SanctuaryLayout()
        {
            for (int x = -12; x < 12; x++) for (int y = -10; y < 14; y++) Paint(floor, new Vector3Int(x, y, 0), SrTile(((x + y) & 1) == 0 ? "SrGrassA" : "SrGrassB"));
            var reference = AssetDatabase.LoadAssetAtPath<GameObject>(Rooms + "/AbandonedCemetery.prefab").transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            foreach (var cell in reference.cellBounds.allPositionsWithin)
            {
                if (!(cell.x <= -12 || cell.x >= 11 || cell.y <= -10 || cell.y >= 13)) continue;
                var sprite = reference.GetSprite(cell); if (!sprite) continue; var matrix = reference.GetTransformMatrix(cell); var color = reference.GetColor(cell);
                string key = "SrMasonry_" + sprite.name + "_" + Hash128.Compute(JsonUtility.ToJson(matrix) + JsonUtility.ToJson(color)).ToString().Substring(0, 8);
                if (!tiles.TryGetValue(key, out var tile))
                {
                    string path = Tiles + "/" + key + ".asset"; tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                    if (!tile) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
                    tile.name = key; tile.sprite = sprite; tile.transform = matrix; tile.color = color; tile.flags = TileFlags.LockColor;
                    tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None; tiles[key] = tile; EditorUtility.SetDirty(tile);
                }
                Paint(structures, cell, tile); sanctuaryUsed.Add(tile); sizes[tile.name] = Vector2Int.one;
            }
            sanctuaryWater = Map("03 Water and banks", -565); sanctuaryPlants = Map("03 Water plants", -564);
            SrPool(-10, 7, 6, 5); SrPool(5, 7, 5, 5); SrPool(-10, -7, 6, 6); SrPool(5, -7, 5, 6);
            var approach = new HashSet<Vector2Int>();
            for (int y = -9; y <= -1; y++) for (int x = -1; x <= 0; x++) approach.Add(new Vector2Int(x, y));
            for (int y = 5; y <= 12; y++) for (int x = -1; x <= 0; x++) approach.Add(new Vector2Int(x, y));
            foreach (var p in approach)
            {
                int x = !approach.Contains(p + Vector2Int.left) ? 512 : !approach.Contains(p + Vector2Int.right) ? 576 : 544;
                int y = !approach.Contains(p + Vector2Int.up) ? 320 : !approach.Contains(p + Vector2Int.down) ? 384 : 352;
                Paint(ground, new Vector3Int(p.x, p.y, 0), SrTile("SrEarth" + x + "_" + y));
            }
            var paving = Map("03 Sanctuary paving", -549);
            for (int x = -3; x < 3; x++) for (int y = 0; y < 5; y++)
            { var p = new Vector3Int(x, y, 0); Paint(paths, p, SrTile("SrCourtBase")); Paint(paving, p, SrTile("SrPaving")); }
            SrObject("SrShrine", 0, 1);
            foreach (var p in new[] { (-4, 7), (3, 7), (-5, 2), (4, 2), (-4, -4), (3, -4) })
            { SrObject("SrColumn", p.Item1, p.Item2); SrObject("SrBlueCrystal", p.Item1 + 1, p.Item2 - 1); }
            foreach (var p in new[] { (-2, 6), (1, 6), (-3, -2), (2, -2) }) SrObject("SrPurpleCrystal", p.Item1, p.Item2);
            foreach (int side in new[] { -1, 1 })
            { int x = side < 0 ? -10 : 9, innerX = side < 0 ? -9 : 8; SrObject("SrBush", x, 11); SrObject("SrBush", innerX, 10); SrObject("SrBush", x, -8); SrObject("SrBush", innerX, -9); }
            SrObject("SrRubble", -2, 10); SrObject("SrRubble", 1, -7);
        }
        public static void BuildSanctuary()
        {
            if(File.Exists(Rooms+"/SanctuaryRuins.reference.txt")){Debug.Log("Preserving completed SanctuaryRuins visual and manual edits.");return;}
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) throw new InvalidOperationException("Edit Mode only");
            const string path = Rooms + "/SanctuaryRuins.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage && stage.assetPath == path && stage.scene.isDirty)
            { PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, path); File.Copy(path, "Temp/SanctuaryRuinsBefore/Room-from-open-stage.prefab", true); }
            LoadSanctuaryArt(); var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var prior = root.transform.Find("Visuals"); if (prior) Object.DestroyImmediate(prior.gameObject);
                var visual = new GameObject("Visuals"); visual.transform.SetParent(root.transform, false);
                gridRoot = new GameObject("Grid", typeof(Grid)).transform; gridRoot.SetParent(visual.transform, false); gridRoot.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
                floor = Map("01 Ground base", -600); ground = Map("02 Sanctuary approach", -570); paths = Map("03 Court base", -550);
                structures = Map("04 Stone perimeter", -30); props = Map("05 Shrine and crystals", -20); canopy = Map("06 Foreground", 210);
                SanctuaryLayout(); var environment = root.GetComponent<RoomEnvironment>();
                if (environment && environment.AuraRing) { var color = environment.AuraRing.color; color.a = 0; environment.AuraRing.color = color; }
                foreach (var prop in root.GetComponentsInChildren<RoomDestructible>(true))
                { if (prop.HealthTrack) prop.HealthTrack.enabled = false; if (prop.HealthFill) prop.HealthFill.enabled = false; }
                foreach (var map in visual.GetComponentsInChildren<Tilemap>()) map.CompressBounds(); PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var tile in sanctuaryUsed) AssetDatabase.SaveAssetIfDirty(tile);
            MakePalette("10 SanctuaryRuins", sanctuaryUsed.OrderBy(tile => tile.name).ToArray()); AssetDatabase.SaveAssets(); OpenSanctuaryView();
        }
        public static void OpenSanctuaryView()
        {
            const string path = Rooms + "/SanctuaryRuins.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage(); if (stage && stage.scene.isDirty) return;
            if (stage && stage.assetPath == path) StageUtility.GoToMainStage(); PrefabStageUtility.OpenPrefab(path);
            var view = EditorWindow.GetWindow<SceneView>(); view.Show(); view.Focus(); view.in2DMode = true; view.orthographic = true;
            view.pivot = new Vector3(0, 2.5f, 0); view.size = 17; view.drawGizmos = false; view.Repaint(); Selection.activeObject = null;
        }
    }
}
