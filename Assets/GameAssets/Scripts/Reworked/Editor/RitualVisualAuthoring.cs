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
        const string RitualSheet = Root + "/GFX/Sprites/Environment/RitualCircle/Ritual.png";
        static readonly HashSet<Tile> ritualUsed = new();
        static Tilemap ritualReference;

        static void LoadRitualArt()
        {
            art.Clear(); tiles.Clear(); sizes.Clear(); used.Clear(); ritualUsed.Clear(); theme = "RitualCircle";
            AssetDatabase.ImportAsset(RitualSheet); var importer = (TextureImporter)AssetImporter.GetAtPath(RitualSheet);
            importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 16; importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(RitualSheet);
            var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false); pixels.LoadImage(File.ReadAllBytes(RitualSheet));
            foreach (var region in new[] { ("RcSigil", 0, 128, true), ("RcAltar", 128, 64, false) })
            {
                int minX = region.Item3, minY = 128, maxX = -1, maxY = -1;
                for (int x = 0; x < region.Item3; x++) for (int y = 0; y < 128; y++) if (pixels.GetPixel(region.Item2 + x, 127 - y).a > .5f)
                { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
                if (maxX < 0) throw new Exception("Empty ritual sprite: " + region.Item1);
                Crop(region.Item1, sheet, region.Item2 + minX, minY, maxX - minX + 1, maxY - minY + 1, region.Item4);
            }
            Object.DestroyImmediate(pixels);
            foreach (var pair in new[] { ("RcBrazier", "DtBrazier"), ("RcBanner", "DtBanner"), ("RcNorthBanner", "DtBanner"),
                ("RcPaving", "NecPaving"), ("RcCourtBase", "NecCourtBase"), ("RcPier", "FortPier"), ("RcBush", "CemBush"), ("RcRubble", "OqRubble"), ("RcChips", "OqChips") })
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/" + pair.Item2 + ".asset");
                if (!sprite) throw new InvalidOperationException("Missing existing sprite: " + pair.Item2);
                art[pair.Item1] = sprite;
            }
            var atlas = Texture("01_tILESET_NEcro_and_deco.png");
            Crop("RcGrassA", atlas, 960, 496, 16, 16, true); Crop("RcGrassB", atlas, 976, 496, 16, 16, true);
            foreach (int x in new[] { 512, 544, 576 }) foreach (int y in new[] { 320, 352, 384 }) Crop("RcEarth" + x + "_" + y, atlas, x, y, 16, 16, true);
        }

        static Tile RcTile(string id)
        {
            var tile = Tile(id);
            tile.transform = id == "RcSigil" || id == "RcAltar" || id == "RcNorthBanner" ? Matrix4x4.Translate(new Vector3(-.5f, -.5f, 0)) :
                art[id].pivot.y > 1 ? Matrix4x4.identity : Matrix4x4.Translate(Vector3.down * .5f);
            tile.color = id.StartsWith("RcEarth") ? new Color(.62f, .68f, .70f) : id == "RcCourtBase" ? new Color(.55f, .65f, .64f) : Color.white;
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[tile.name] = new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.x)), Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.y)));
            ritualUsed.Add(tile); EditorUtility.SetDirty(tile); return tile;
        }
        static void RcObject(string id, int x, int y, Tilemap target = null)
        {
            var map = target ? target : props; var cell = new Vector3Int(x, y, 0);
            if (map.HasTile(cell)) map = Map("Detail " + id + " " + x + " " + y, map.GetComponent<TilemapRenderer>().sortingOrder + 1);
            Paint(map, cell, RcTile(id));
        }
        static void RcCopyWall(Vector3Int source, Vector3Int destination, bool mirror = false)
        {
            var sprite = ritualReference.GetSprite(source); if (!sprite) return;
            var matrix = ritualReference.GetTransformMatrix(source); var color = ritualReference.GetColor(source);
            if (mirror) matrix = Matrix4x4.Scale(new Vector3(-1, 1, 1)) * matrix;
            string key = "RcMasonry_" + sprite.name + "_" + Hash128.Compute(JsonUtility.ToJson(matrix) + JsonUtility.ToJson(color)).ToString().Substring(0, 8);
            if (!tiles.TryGetValue(key, out var tile))
            {
                string path = Tiles + "/" + key + ".asset"; tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (!tile) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
                tile.name = key; tile.sprite = sprite; tile.transform = matrix; tile.color = color; tile.flags = TileFlags.LockColor;
                tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None; tiles[key] = tile; EditorUtility.SetDirty(tile);
            }
            Paint(structures, destination, tile); ritualUsed.Add(tile); sizes[tile.name] = Vector2Int.one;
        }
        static void RitualLayout()
        {
            for (int x = -12; x < 12; x++) for (int y = -10; y < 14; y++) Paint(floor, new Vector3Int(x, y, 0), RcTile(((x + y) & 1) == 0 ? "RcGrassA" : "RcGrassB"));
            foreach (var cell in ritualReference.cellBounds.allPositionsWithin)
                if (cell.x <= -12 || cell.x >= 11 || cell.y <= -10 || cell.y >= 13) RcCopyWall(cell, cell);
            var approach = new HashSet<Vector2Int>(); for (int y = -9; y < -2; y++) for (int x = -1; x <= 0; x++) approach.Add(new Vector2Int(x, y));
            foreach (var p in approach)
            {
                int x = !approach.Contains(p + Vector2Int.left) ? 512 : !approach.Contains(p + Vector2Int.right) ? 576 : 544;
                int y = !approach.Contains(p + Vector2Int.up) ? 320 : !approach.Contains(p + Vector2Int.down) ? 384 : 352;
                Paint(ground, new Vector3Int(p.x, p.y, 0), RcTile("RcEarth" + x + "_" + y));
            }
            var court = new HashSet<Vector2Int>();
            for (int x = -4; x < 4; x++) for (int y = -2; y < 7; y++) court.Add(new Vector2Int(x, y));
            for (int x = -5; x < 5; x++) for (int y = 0; y < 5; y++) court.Add(new Vector2Int(x, y));
            var paving = Map("03 Ritual court paving", -549); var circle = Map("03 Crimson ritual circle", -548);
            foreach (var cell in court)
            { var p = new Vector3Int(cell.x, cell.y, 0); Paint(paths, p, RcTile("RcCourtBase")); Paint(paving, p, RcTile("RcPaving")); }
            RcObject("RcSigil", 0, 2, circle); RcObject("RcAltar", 0, 1);
            foreach (var p in new[] { (-4, -1), (3, -1), (-4, 5), (3, 5) }) RcObject("RcBrazier", p.Item1, p.Item2);
            foreach (var corner in new[] { (-10, 8, false), (6, 8, true), (-10, -7, false), (6, -7, true) })
            {
                for (int ix = 0; ix < 4; ix++) for (int iy = 0; iy < 3; iy++)
                    RcCopyWall(new Vector3Int(ix == 0 ? -10 : ix == 3 ? -7 : -9, -6 + iy, 0), new Vector3Int(corner.Item1 + (corner.Item3 ? 3 - ix : ix), corner.Item2 + iy, 0), corner.Item3);
                RcObject("RcPier", corner.Item1 + (corner.Item3 ? 3 : 0), corner.Item2 + 2, structures);
                RcObject("RcRubble", corner.Item1 + 2, corner.Item2 - 1);
            }
            RcObject("RcBanner", -7, 4); RcObject("RcBanner", 6, 4); RcObject("RcNorthBanner", 0, 9);
            foreach (int side in new[] { -1, 1 })
            { int x = side < 0 ? -10 : 9, innerX = side < 0 ? -9 : 8; RcObject("RcBush", x, 10); RcObject("RcBush", innerX, 11); RcObject("RcBush", x, -8); RcObject("RcBush", innerX, -9); }
            RcObject("RcChips", -7, -3); RcObject("RcChips", 7, 1);
        }
        public static void BuildRitualCircle()
        {
            if(File.Exists(Rooms+"/RitualCircle.reference.txt")){Debug.Log("Preserving completed RitualCircle visual and manual edits.");return;}
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) throw new InvalidOperationException("Edit Mode only");
            const string path = Rooms + "/RitualCircle.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage && stage.assetPath == path && stage.scene.isDirty)
            { PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, path); File.Copy(path, "Temp/RitualCircleBefore/Room-from-open-stage.prefab", true); }
            LoadRitualArt(); ritualReference = AssetDatabase.LoadAssetAtPath<GameObject>(Rooms + "/AbandonedCemetery.prefab").transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var prior = root.transform.Find("Visuals"); if (prior) Object.DestroyImmediate(prior.gameObject);
                var visual = new GameObject("Visuals"); visual.transform.SetParent(root.transform, false);
                gridRoot = new GameObject("Grid", typeof(Grid)).transform; gridRoot.SetParent(visual.transform, false); gridRoot.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
                floor = Map("01 Ground base", -600); ground = Map("02 Southern approach", -570); paths = Map("03 Court base", -550);
                structures = Map("04 Walls and corner ruins", -30); props = Map("05 Altar and ritual objects", -20); canopy = Map("06 Foreground", 210);
                RitualLayout(); var environment = root.GetComponent<RoomEnvironment>();
                if (environment && environment.AuraRing) { var color = environment.AuraRing.color; color.a = 0; environment.AuraRing.color = color; }
                foreach (var map in visual.GetComponentsInChildren<Tilemap>()) map.CompressBounds(); PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var tile in ritualUsed) AssetDatabase.SaveAssetIfDirty(tile);
            MakePalette("07 RitualCircle", ritualUsed.OrderBy(tile => tile.name).ToArray()); AssetDatabase.SaveAssets(); OpenRitualView();
        }
        public static void OpenRitualView()
        {
            const string path = Rooms + "/RitualCircle.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage(); if (stage && stage.scene.isDirty) return;
            if (stage && stage.assetPath == path) StageUtility.GoToMainStage(); PrefabStageUtility.OpenPrefab(path);
            var view = EditorWindow.GetWindow<SceneView>(); view.Show(); view.Focus(); view.in2DMode = true; view.orthographic = true;
            view.pivot = new Vector3(0, 2.5f, 0); view.size = 17; view.drawGizmos = false; view.Repaint(); Selection.activeObject = null;
        }
    }
}
