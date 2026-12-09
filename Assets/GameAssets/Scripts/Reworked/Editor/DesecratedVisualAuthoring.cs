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
        static readonly HashSet<Tile> desecratedUsed = new();
        static Tilemap desecratedReference;

        static void LoadDesecratedArt()
        {
            art.Clear(); tiles.Clear(); sizes.Clear(); used.Clear(); desecratedUsed.Clear(); theme = "DesecratedCemetery";
            foreach (var pair in new[] {
                ("DcAltar", "CemAltar"), ("DcArch", "CemArch"), ("DcGrave", "CemGrave"), ("DcBrokenGrave", "CemBrokenGrave"),
                ("DcFlame", "CemFlame"), ("DcBush", "CemBush"), ("DcStones", "CemStones"), ("DcGate", "NecGate"),
                ("DcDeadTree", "SwDeadTree"), ("DcRoots", "SwRoots"), ("DcBrokenColumn", "DtBrokenColumn"),
                ("DcBlight", "CfSoil"), ("DcCrack", "CfCrack"), ("DcPlinth", "NecCourtBase") })
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/" + pair.Item2 + ".asset");
                if (!sprite) throw new InvalidOperationException("Missing existing sprite: " + pair.Item2);
                art[pair.Item1] = sprite;
            }
            var atlas = Texture("01_tILESET_NEcro_and_deco.png");
            Crop("DcGrassA", atlas, 960, 496, 16, 16, true); Crop("DcGrassB", atlas, 976, 496, 16, 16, true);
            foreach (int x in new[] { 512, 544, 576 }) foreach (int y in new[] { 320, 352, 384 }) Crop("DcEarth" + x + "_" + y, atlas, x, y, 16, 16, true);
        }

        static Tile DcTile(string id)
        {
            var tile = Tile(id);
            tile.transform = id == "DcAltar" || id == "DcGate" ? Matrix4x4.Translate(new Vector3(-.5f, -.5f, 0)) :
                art[id].pivot.y > 1 ? Matrix4x4.identity : Matrix4x4.Translate(Vector3.down * .5f);
            tile.color = id.StartsWith("DcEarth") ? new Color(.62f, .68f, .70f) : id == "DcPlinth" ? new Color(.55f, .65f, .64f) : Color.white;
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[tile.name] = new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.x)), Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.y)));
            desecratedUsed.Add(tile); EditorUtility.SetDirty(tile); return tile;
        }

        static void DcObject(string id, int x, int y, Tilemap target = null)
        {
            var map = target ? target : props; var cell = new Vector3Int(x, y, 0);
            if (map.HasTile(cell)) map = Map("Detail " + id + " " + x + " " + y, map.GetComponent<TilemapRenderer>().sortingOrder + 1);
            Paint(map, cell, DcTile(id));
        }

        static void DcCopyWall(Vector3Int source, Vector3Int destination, bool mirror = false)
        {
            var sprite = desecratedReference.GetSprite(source); if (!sprite) return;
            var matrix = desecratedReference.GetTransformMatrix(source); var color = desecratedReference.GetColor(source);
            if (mirror) matrix = Matrix4x4.Scale(new Vector3(-1, 1, 1)) * matrix;
            string key = "DcMasonry_" + sprite.name + "_" + Hash128.Compute(JsonUtility.ToJson(matrix) + JsonUtility.ToJson(color)).ToString().Substring(0, 8);
            if (!tiles.TryGetValue(key, out var tile))
            {
                string path = Tiles + "/" + key + ".asset"; tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (!tile) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
                tile.name = key; tile.sprite = sprite; tile.transform = matrix; tile.color = color;
                tile.flags = TileFlags.LockColor; tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None; tiles[key] = tile; EditorUtility.SetDirty(tile);
            }
            Paint(structures, destination, tile); desecratedUsed.Add(tile); sizes[tile.name] = Vector2Int.one;
        }

        static void DcEarth(HashSet<Vector2Int> cells)
        {
            foreach (var p in cells)
            {
                int x = !cells.Contains(p + Vector2Int.left) ? 512 : !cells.Contains(p + Vector2Int.right) ? 576 : 544;
                int y = !cells.Contains(p + Vector2Int.up) ? 320 : !cells.Contains(p + Vector2Int.down) ? 384 : 352;
                Paint(ground, new Vector3Int(p.x, p.y, 0), DcTile("DcEarth" + x + "_" + y));
            }
        }

        static void DcGraveGroup(int x, int y)
        {
            var earth = new HashSet<Vector2Int>();
            for (int dx = -3; dx <= 3; dx++) for (int dy = -2; dy <= 2; dy++)
                if (dx * dx / 10f + dy * dy / 5f <= 1) earth.Add(new Vector2Int(x + 1 + dx, y + 1 + dy));
            DcEarth(earth); DcObject("DcGrave", x, y); DcObject("DcGrave", x + 2, y + 1);
            DcObject("DcBrokenGrave", x + 1, y - 1); DcObject("DcGrave", x + 3, y - 1);
            DcObject("DcStones", x + 2, y - 2); DcObject("DcBush", x - 1, y - 1);
        }

        static void DesecratedLayout()
        {
            for (int x = -12; x < 12; x++) for (int y = -10; y < 14; y++) Paint(floor, new Vector3Int(x, y, 0), DcTile(((x + y) & 1) == 0 ? "DcGrassA" : "DcGrassB"));
            foreach (var cell in desecratedReference.cellBounds.allPositionsWithin)
                if (cell.x <= -12 || cell.x >= 11 || cell.y <= -10 || cell.y >= 13) DcCopyWall(cell, cell);
            var approach = new HashSet<Vector2Int>(); for (int y = -9; y <= 9; y++) for (int x = -1; x <= 0; x++) approach.Add(new Vector2Int(x, y)); DcEarth(approach);
            var blight = Map("03 Blighted earth", -555); var cracks = Map("03 Corruption cracks", -554);
            for (int x = -4; x < 4; x++) for (int y = -1; y <= 5; y++)
                if ((x + .5f) * (x + .5f) / 16f + (y - 2f) * (y - 2f) / 10f <= 1) Paint(blight, new Vector3Int(x, y, 0), DcTile("DcBlight"));
            foreach (var p in new[] { (-3, 3), (2, 3), (-2, 0), (1, 4) }) DcObject("DcCrack", p.Item1, p.Item2, cracks);
            for (int x = -1; x <= 0; x++) for (int y = 1; y <= 2; y++) Paint(paths, new Vector3Int(x, y, 0), DcTile("DcPlinth"));
            DcObject("DcAltar", 0, 1); DcObject("DcFlame", -3, 1); DcObject("DcFlame", 2, 1);
            DcGraveGroup(-9, 4); DcGraveGroup(6, 4); DcGraveGroup(-9, -4); DcGraveGroup(6, -4);
            DcObject("DcBrokenGrave", -2, 7); DcObject("DcGrave", 1, 7);
            var trees = Map("04 Dead trees behind ruins", -31);
            foreach (int side in new[] { -1, 1 })
            {
                int x = side < 0 ? -10 : 9;
                DcObject("DcArch", x, 7, structures); DcObject("DcDeadTree", x, 9, trees); DcObject("DcDeadTree", x, -8, trees);
                DcObject("DcBush", side < 0 ? -8 : 7, 10); DcObject("DcBush", side < 0 ? -8 : 7, -9);
                DcObject("DcRoots", x, -1); DcObject("DcBrokenColumn", side < 0 ? -5 : 5, -7);
            }
            for (int ix = 0; ix < 3; ix++) for (int iy = 0; iy < 3; iy++)
            {
                var source = new Vector3Int(ix == 0 ? -10 : ix == 2 ? -7 : -9, -6 + iy, 0);
                DcCopyWall(source, new Vector3Int(-5 + ix, 9 + iy, 0)); DcCopyWall(source, new Vector3Int(4 - ix, 9 + iy, 0), true);
            }
            DcObject("DcGate", 0, 9, structures);
        }

        public static void BuildDesecratedCemetery()
        {
            if(File.Exists(Rooms+"/DesecratedCemetery.reference.txt")){Debug.Log("Preserving completed DesecratedCemetery visual and manual edits.");return;}
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) throw new InvalidOperationException("Edit Mode only");
            const string path = Rooms + "/DesecratedCemetery.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage && stage.assetPath == path && stage.scene.isDirty)
            { PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, path); File.Copy(path, "Temp/DesecratedCemeteryBefore/Room-from-open-stage.prefab", true); }
            LoadDesecratedArt(); desecratedReference = AssetDatabase.LoadAssetAtPath<GameObject>(Rooms + "/AbandonedCemetery.prefab").transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var prior = root.transform.Find("Visuals"); if (prior) Object.DestroyImmediate(prior.gameObject);
                var visual = new GameObject("Visuals"); visual.transform.SetParent(root.transform, false);
                gridRoot = new GameObject("Grid", typeof(Grid)).transform; gridRoot.SetParent(visual.transform, false); gridRoot.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
                floor = Map("01 Ground base", -600); ground = Map("02 Earth and grave plots", -570); paths = Map("03 Altar foundation", -550);
                structures = Map("04 Walls and ruins", -30); props = Map("05 Cemetery objects", -20); canopy = Map("06 Foreground", 210);
                DesecratedLayout(); foreach (var map in visual.GetComponentsInChildren<Tilemap>()) map.CompressBounds(); PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var tile in desecratedUsed) AssetDatabase.SaveAssetIfDirty(tile);
            MakePalette("05 DesecratedCemetery", desecratedUsed.OrderBy(tile => tile.name).ToArray()); AssetDatabase.SaveAssets(); OpenDesecratedView();
        }
        public static void OpenDesecratedView()
        {
            const string path = Rooms + "/DesecratedCemetery.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage(); if (stage && stage.scene.isDirty) return;
            if (stage && stage.assetPath == path) StageUtility.GoToMainStage(); PrefabStageUtility.OpenPrefab(path);
            var view = EditorWindow.GetWindow<SceneView>(); view.Show(); view.Focus(); view.in2DMode = true; view.orthographic = true;
            view.pivot = new Vector3(0, 2.5f, 0); view.size = 17; view.drawGizmos = false; view.Repaint(); Selection.activeObject = null;
        }
    }
}
