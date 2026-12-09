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
        static readonly HashSet<Tile> infectedUsed = new();

        static void LoadInfectedArt()
        {
            art.Clear(); tiles.Clear(); sizes.Clear(); used.Clear(); infectedUsed.Clear(); theme = "InfectedFields";
            foreach (var pair in new[] {
                ("IfWheat", "CfWheat"), ("IfBadWheat", "CfBadWheat"), ("IfStubble", "CfStubble"), ("IfScarecrow", "CfScarecrow"),
                ("IfBarrel", "CfBarrel"), ("IfCrate", "CfCrate"), ("IfFence", "CfFence"), ("IfBlight", "CfSoil"),
                ("IfCrack", "CfCrack"), ("IfBush", "CemBush"), ("IfSickBush", "CemBush") })
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/" + pair.Item2 + ".asset");
                if (!sprite) throw new InvalidOperationException("Missing existing sprite: " + pair.Item2);
                art[pair.Item1] = sprite;
            }
            var atlas = Texture("01_tILESET_NEcro_and_deco.png");
            Crop("IfGrassA", atlas, 960, 496, 16, 16, true); Crop("IfGrassB", atlas, 976, 496, 16, 16, true);
            foreach (int x in new[] { 512, 544, 576 }) foreach (int y in new[] { 320, 352, 384 }) Crop("IfEarth" + x + "_" + y, atlas, x, y, 16, 16, true);
            var propsAtlas = Texture("SpecialRoomProps.png"); Crop("IfPumpkin", propsAtlas, 32, 48, 16, 16); Crop("IfFungi", propsAtlas, 80, 32, 16, 16);
        }

        static Tile IfTile(string id)
        {
            var tile = Tile(id);
            tile.transform = art[id].pivot.y > 1 ? Matrix4x4.identity : Matrix4x4.Translate(Vector3.down * .5f);
            tile.color = id.StartsWith("IfEarth") ? new Color(.62f, .68f, .70f) : id == "IfSickBush" ? new Color(.72f, .62f, .84f) : Color.white;
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[tile.name] = new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.x)), Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.y)));
            infectedUsed.Add(tile); EditorUtility.SetDirty(tile); return tile;
        }

        static void IfObject(string id, int x, int y, Tilemap target = null)
        {
            var map = target ? target : props; var cell = new Vector3Int(x, y, 0);
            if (map.HasTile(cell)) map = Map("Detail " + id + " " + x + " " + y, map.GetComponent<TilemapRenderer>().sortingOrder + 1);
            Paint(map, cell, IfTile(id));
        }

        static void InfectedLayout()
        {
            for (int x = -12; x < 12; x++) for (int y = -10; y < 14; y++) Paint(floor, new Vector3Int(x, y, 0), IfTile(((x + y) & 1) == 0 ? "IfGrassA" : "IfGrassB"));
            var reference = AssetDatabase.LoadAssetAtPath<GameObject>(Rooms + "/AbandonedCemetery.prefab").transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            foreach (var cell in reference.cellBounds.allPositionsWithin)
            {
                if (!(cell.x <= -12 || cell.x >= 11 || cell.y <= -10 || cell.y >= 13)) continue;
                var sprite = reference.GetSprite(cell); if (!sprite) continue;
                var matrix = reference.GetTransformMatrix(cell); var color = reference.GetColor(cell);
                string key = "IfMasonry_" + sprite.name + "_" + Hash128.Compute(JsonUtility.ToJson(matrix) + JsonUtility.ToJson(color)).ToString().Substring(0, 8);
                if (!tiles.TryGetValue(key, out var tile))
                {
                    string path = Tiles + "/" + key + ".asset"; tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                    if (!tile) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
                    tile.name = key; tile.sprite = sprite; tile.transform = matrix; tile.color = color;
                    tile.flags = TileFlags.LockColor; tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None; tiles[key] = tile; EditorUtility.SetDirty(tile);
                }
                Paint(structures, cell, tile); infectedUsed.Add(tile); sizes[tile.name] = Vector2Int.one;
            }
            var plots = new[] { (-8, 7, 5, 4), (5, 8, 4, 3), (-10, 1, 3, 4), (7, 1, 3, 4), (-2, -1, 5, 3), (0, -3, 5, 3), (-9, -7, 6, 3), (5, -7, 5, 3) };
            var earth = new HashSet<Vector2Int>();
            foreach (var plot in plots) for (int i = 0; i < plot.Item3; i++) for (int j = 0; j < plot.Item4; j++) earth.Add(new Vector2Int(plot.Item1 + i, plot.Item2 + j));
            foreach (var p in earth)
            {
                int x = !earth.Contains(p + Vector2Int.left) ? 512 : !earth.Contains(p + Vector2Int.right) ? 576 : 544;
                int y = !earth.Contains(p + Vector2Int.up) ? 320 : !earth.Contains(p + Vector2Int.down) ? 384 : 352;
                Paint(ground, new Vector3Int(p.x, p.y, 0), IfTile("IfEarth" + x + "_" + y));
            }
            var blight = Map("03 Corner blight", -555); var cracks = Map("03 Corner cracks", -554);
            foreach (var center in new[] { (-10, -7), (9, 10) }) for (int dx = -2; dx <= 2; dx++) for (int dy = -2; dy <= 2; dy++)
            {
                int x = center.Item1 + dx, y = center.Item2 + dy;
                if (x < -11 || x > 10 || y < -9 || y > 12 || dx * dx / 5f + dy * dy / 5f > 1) continue;
                Paint(blight, new Vector3Int(x, y, 0), IfTile("IfBlight"));
            }
            foreach (var p in new[] { (9, 11), (8, 9), (-10, -8), (-9, -6) }) IfObject("IfCrack", p.Item1, p.Item2, cracks);
            var planted = new HashSet<Vector2Int>(); var fences = new HashSet<Vector2Int>();
            for (int n = 0; n < plots.Length; n++)
            {
                var plot = plots[n];
                for (int i = 0; i < plot.Item3; i++) for (int j = 0; j < plot.Item4; j += 2)
                {
                    var p = new Vector2Int(plot.Item1 + i, plot.Item2 + j); if (!planted.Add(p)) continue;
                    bool sick = n == 1 && i >= 2 || n == 6 && i <= 1 || (i + j + n) % 7 == 0;
                    bool cut = !sick && (i + j + n) % 5 == 0;
                    IfObject(sick ? "IfBadWheat" : cut ? "IfStubble" : "IfWheat", p.x, p.y);
                }
                for (int i = 0; i < plot.Item3; i++)
                {
                    var p = new Vector2Int(plot.Item1 + i, plot.Item2 - 1);
                    if (!earth.Contains(p) && fences.Add(p)) IfObject("IfFence", p.x, p.y);
                }
            }
            foreach (var p in new[] { (-6, 10), (7, 10), (-10, 5), (9, 5), (0, 2), (3, -1), (-6, -4), (8, -4), (-5, 3), (4, 3), (-8, -3), (6, -3), (0, 9) }) IfObject("IfScarecrow", p.Item1, p.Item2);
            foreach (var p in new[] { (-2, 9), (3, 9), (-10, -5), (-3, -7), (9, -5) }) IfObject("IfBarrel", p.Item1, p.Item2);
            IfObject("IfCrate", -3, 10); IfObject("IfCrate", 3, 10); IfObject("IfPumpkin", 6, 5); IfObject("IfPumpkin", -6, -6);
            foreach (int side in new[] { -1, 1 })
            {
                bool east = side > 0; int x = east ? 9 : -10, innerX = east ? 8 : -9;
                IfObject(east ? "IfSickBush" : "IfBush", x, 11); IfObject("IfBush", innerX, 10);
                IfObject(east ? "IfBush" : "IfSickBush", x, -9); IfObject("IfBush", innerX, -8);
            }
            IfObject("IfFungi", -11, -7); IfObject("IfFungi", 10, 9);
        }

        public static void BuildInfectedFields()
        {
            if(File.Exists(Rooms+"/InfectedFields.reference.txt")){Debug.Log("Preserving completed InfectedFields visual and manual edits.");return;}
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) throw new InvalidOperationException("Edit Mode only");
            const string path = Rooms + "/InfectedFields.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage && stage.assetPath == path && stage.scene.isDirty)
            { PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, path); File.Copy(path, "Temp/InfectedFieldsBefore/Room-from-open-stage.prefab", true); }
            LoadInfectedArt(); var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var prior = root.transform.Find("Visuals"); if (prior) Object.DestroyImmediate(prior.gameObject);
                var visual = new GameObject("Visuals"); visual.transform.SetParent(root.transform, false);
                gridRoot = new GameObject("Grid", typeof(Grid)).transform; gridRoot.SetParent(visual.transform, false); gridRoot.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
                floor = Map("01 Ground base", -600); ground = Map("02 Crop beds", -570); paths = Map("03 Paths", -550);
                structures = Map("04 Walls", -30); props = Map("05 Crops and field objects", -20); canopy = Map("06 Foreground", 210);
                InfectedLayout();
                foreach (var prop in root.GetComponentsInChildren<RoomDestructible>(true))
                { if (prop.HealthTrack) prop.HealthTrack.enabled = false; if (prop.HealthFill) prop.HealthFill.enabled = false; }
                foreach (var map in visual.GetComponentsInChildren<Tilemap>()) map.CompressBounds(); PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var tile in infectedUsed) AssetDatabase.SaveAssetIfDirty(tile);
            MakePalette("06 InfectedFields", infectedUsed.OrderBy(tile => tile.name).ToArray()); AssetDatabase.SaveAssets(); OpenInfectedView();
        }
        public static void OpenInfectedView()
        {
            const string path = Rooms + "/InfectedFields.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage(); if (stage && stage.scene.isDirty) return;
            if (stage && stage.assetPath == path) StageUtility.GoToMainStage(); PrefabStageUtility.OpenPrefab(path);
            var view = EditorWindow.GetWindow<SceneView>(); view.Show(); view.Focus(); view.in2DMode = true; view.orthographic = true;
            view.pivot = new Vector3(0, 2.5f, 0); view.size = 17; view.drawGizmos = false; view.Repaint(); Selection.activeObject = null;
        }
    }
}
