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
        static readonly HashSet<Tile> overgrownUsed = new();
        static Tilemap overgrownReference, overgrownMoss;

        static void LoadOvergrownArt()
        {
            art.Clear(); tiles.Clear(); sizes.Clear(); used.Clear(); overgrownUsed.Clear(); theme = "OvergrownRuins";
            foreach (var pair in new[] { ("OrArch", "CemArch"), ("OrBush", "CemBush"), ("OrStones", "CemStones"),
                ("OrColumn", "DtColumn"), ("OrBrokenColumn", "DtBrokenColumn"), ("OrPier", "FortPier"),
                ("OrRubble", "OqRubble"), ("OrChips", "OqChips"), ("OrWeeds", "SwGrass"), ("OrFungi", "IfFungi") })
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/" + pair.Item2 + ".asset");
                if (!sprite) throw new InvalidOperationException("Missing existing sprite: " + pair.Item2);
                art[pair.Item1] = sprite;
            }
            var atlas = Texture("01_tILESET_NEcro_and_deco.png");
            Crop("OrGrassA", atlas, 960, 496, 16, 16, true); Crop("OrGrassB", atlas, 976, 496, 16, 16, true);
            Crop("OrMoss", atlas, 960, 496, 16, 16, true);
            Crop("OrMossB", atlas, 976, 496, 16, 16, true);
            foreach (int x in new[] { 512, 544, 576 }) foreach (int y in new[] { 320, 352, 384 }) Crop("OrEarth" + x + "_" + y, atlas, x, y, 16, 16, true);
            Crop("OrLowBush", Texture("SpecialRoomProps.png"), 16, 32, 16, 16);
        }

        static Tile OrTile(string id)
        {
            var tile = Tile(id); tile.transform = art[id].pivot.y > 1 ? Matrix4x4.identity : Matrix4x4.Translate(Vector3.down * .5f);
            tile.color = id.StartsWith("OrEarth") ? new Color(.62f, .68f, .70f) : id.StartsWith("OrMoss") ? new Color(.80f, .95f, .80f) : id == "OrWeeds" ? new Color(.70f, .95f, .80f) : Color.white;
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[tile.name] = new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.x)), Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.y)));
            overgrownUsed.Add(tile); EditorUtility.SetDirty(tile); return tile;
        }

        static void OrObject(string id, int x, int y, Tilemap target = null)
        {
            var map = target ? target : props; var cell = new Vector3Int(x, y, 0);
            var tile = OrTile(id); if (map.GetTile(cell) == tile) return;
            if (map.HasTile(cell)) map = Map("Detail " + id + " " + x + " " + y, map.GetComponent<TilemapRenderer>().sortingOrder + 1);
            Paint(map, cell, tile);
        }

        static void OrCopyWall(Vector3Int source, Vector3Int destination, bool mirror = false, bool mossy = false)
        {
            var sprite = overgrownReference.GetSprite(source); if (!sprite) return;
            var matrix = overgrownReference.GetTransformMatrix(source); var color = overgrownReference.GetColor(source);
            if (mirror) matrix = Matrix4x4.Scale(new Vector3(-1, 1, 1)) * matrix;
            if (mossy) color *= new Color(.85f, .95f, .87f);
            string key = "OrMasonry_" + sprite.name + "_" + Hash128.Compute(JsonUtility.ToJson(matrix) + JsonUtility.ToJson(color)).ToString().Substring(0, 8);
            if (!tiles.TryGetValue(key, out var tile))
            {
                string path = Tiles + "/" + key + ".asset"; tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (!tile) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
                tile.name = key; tile.sprite = sprite; tile.transform = matrix; tile.color = color; tile.flags = TileFlags.LockColor;
                tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None; tiles[key] = tile; EditorUtility.SetDirty(tile);
            }
            Paint(structures, destination, tile); overgrownUsed.Add(tile); sizes[tile.name] = Vector2Int.one;
        }

        static void OrMossPatch(int cx, int cy, int rx, int ry)
        {
            for (int dx = -rx; dx <= rx; dx++) for (int dy = -ry; dy <= ry; dy++)
                if (dx * dx / (float)(rx * rx + 1) + dy * dy / (float)(ry * ry + 1) <= 1 && cx + dx > -12 && cx + dx < 11 && cy + dy > -10 && cy + dy < 13)
                    Paint(overgrownMoss, new Vector3Int(cx + dx, cy + dy, 0), OrTile(((cx + dx + cy + dy) & 1) == 0 ? "OrMoss" : "OrMossB"));
        }

        static void OrRuin(int x, int y, bool mirror = false)
        {
            OrMossPatch(x + 1, y + 1, 3, 2);
            for (int ix = 0; ix < 4; ix++) for (int iy = 0; iy < 3; iy++)
            {
                var source = new Vector3Int(ix == 0 ? -10 : ix == 3 ? -7 : -9, -6 + iy, 0);
                OrCopyWall(source, new Vector3Int(x + (mirror ? 3 - ix : ix), y + 2 + iy, 0), mirror, true);
            }
            OrObject("OrPier", x + (mirror ? 4 : -1), y + 1, structures); OrObject("OrArch", x + 1, y, structures);
            OrObject("OrBush", x - 1, y); OrObject("OrBush", x + 3, y + 2); OrObject("OrLowBush", x + 4, y + 1);
            OrObject("OrRubble", x + 3, y - 1); OrObject("OrChips", x + 2, y - 1);
            OrObject("OrWeeds", x, y - 1); OrObject("OrWeeds", x + (mirror ? 4 : -1), y + 3);
        }

        static void OvergrownLayout()
        {
            for (int x = -12; x < 12; x++) for (int y = -10; y < 14; y++) Paint(floor, new Vector3Int(x, y, 0), OrTile(((x + y) & 1) == 0 ? "OrGrassA" : "OrGrassB"));
            foreach (var cell in overgrownReference.cellBounds.allPositionsWithin)
                if (cell.x <= -12 || cell.x >= 11 || cell.y <= -10 || cell.y >= 13) OrCopyWall(cell, cell);
            var earth = new HashSet<Vector2Int>();
            foreach (var center in new[] { (-6, 7), (5, 2), (-3, -4) })
                for (int dx = -4; dx <= 4; dx++) for (int dy = -3; dy <= 3; dy++)
                    if (dx * dx / 17f + dy * dy / 10f <= 1) earth.Add(new Vector2Int(center.Item1 + dx, center.Item2 + dy));
            foreach (var p in earth)
            {
                int x = !earth.Contains(p + Vector2Int.left) ? 512 : !earth.Contains(p + Vector2Int.right) ? 576 : 544;
                int y = !earth.Contains(p + Vector2Int.up) ? 320 : !earth.Contains(p + Vector2Int.down) ? 384 : 352;
                Paint(ground, new Vector3Int(p.x, p.y, 0), OrTile("OrEarth" + x + "_" + y));
            }
            overgrownMoss = Map("03 Moss and forest floor", -560);
            OrRuin(-8, 6); OrRuin(3, 1, true); OrRuin(-5, -5);
            foreach (int side in new[] { -1, 1 })
            {
                int x = side < 0 ? -10 : 9, innerX = side < 0 ? -9 : 8;
                foreach (int y in new[] { -5, 0, 5 })
                { OrMossPatch(x, y, 1, 2); OrObject("OrBush", x, y); OrObject("OrBush", innerX, y + 1); OrObject("OrLowBush", innerX, y - 1); }
                OrMossPatch(x, 10, 1, 2); OrMossPatch(x, -8, 1, 1);
                OrObject("OrBush", x, 11); OrObject("OrBush", innerX, 10);
                OrObject("OrBush", x, -8); OrObject("OrBush", innerX, -9);
            }
            OrObject("OrColumn", 6, 8); OrObject("OrColumn", -7, 0); OrObject("OrBrokenColumn", 5, -5);
            OrObject("OrStones", -3, 8); OrObject("OrStones", 2, -3);
            OrObject("OrBush", -6, 5); OrObject("OrBush", 7, 3); OrObject("OrBush", 8, 4);
            OrObject("OrBush", -2, -6); OrObject("OrBush", -1, -5);
            OrObject("OrFungi", -8, -3); OrObject("OrFungi", -7, -3);
        }

        public static void BuildOvergrownRuins()
        {
            if(File.Exists(Rooms+"/OvergrownRuins.reference.txt")){Debug.Log("Preserving completed OvergrownRuins visual and manual edits.");return;}
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) throw new InvalidOperationException("Edit Mode only");
            const string path = Rooms + "/OvergrownRuins.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage && stage.assetPath == path && stage.scene.isDirty)
            { PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, path); File.Copy(path, "Temp/OvergrownRuinsBefore/Room-from-open-stage.prefab", true); }
            LoadOvergrownArt(); overgrownReference = AssetDatabase.LoadAssetAtPath<GameObject>(Rooms + "/AbandonedCemetery.prefab").transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var prior = root.transform.Find("Visuals"); if (prior) Object.DestroyImmediate(prior.gameObject);
                var visual = new GameObject("Visuals"); visual.transform.SetParent(root.transform, false);
                gridRoot = new GameObject("Grid", typeof(Grid)).transform; gridRoot.SetParent(visual.transform, false); gridRoot.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
                floor = Map("01 Ground base", -600); ground = Map("02 Earth clearings", -570); paths = Map("03 Paths", -550);
                structures = Map("04 Walls and arches", -30); props = Map("05 Ruin objects and growth", -20); canopy = Map("06 Foreground", 210);
                OvergrownLayout();
                foreach (var prop in root.GetComponentsInChildren<RoomDestructible>(true))
                { if (prop.HealthTrack) prop.HealthTrack.enabled = false; if (prop.HealthFill) prop.HealthFill.enabled = false; }
                foreach (var map in visual.GetComponentsInChildren<Tilemap>()) map.CompressBounds(); PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var tile in overgrownUsed) AssetDatabase.SaveAssetIfDirty(tile);
            MakePalette("01 OvergrownRuins", overgrownUsed.OrderBy(tile => tile.name).ToArray()); AssetDatabase.SaveAssets(); OpenOvergrownView();
        }
        public static void OpenOvergrownView()
        {
            const string path = Rooms + "/OvergrownRuins.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage(); if (stage && stage.scene.isDirty) return;
            if (stage && stage.assetPath == path) StageUtility.GoToMainStage(); PrefabStageUtility.OpenPrefab(path);
            var view = EditorWindow.GetWindow<SceneView>(); view.Show(); view.Focus(); view.in2DMode = true; view.orthographic = true;
            view.pivot = new Vector3(0, 2.5f, 0); view.size = 17; view.drawGizmos = false; view.Repaint(); Selection.activeObject = null;
        }
    }
}
