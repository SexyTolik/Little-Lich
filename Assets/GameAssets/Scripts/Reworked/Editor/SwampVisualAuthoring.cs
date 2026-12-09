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
        const string SwampSheet = Root + "/GFX/Sprites/Environment/CursedSwamp/Swamp.png";
        static readonly HashSet<Tile> swampUsed = new();
        static Tilemap swampWater, swampPads, swampRipples;

        static void LoadSwampArt()
        {
            Directory.CreateDirectory(Slices); Directory.CreateDirectory(Tiles);
            art.Clear(); tiles.Clear(); sizes.Clear(); used.Clear(); swampUsed.Clear(); theme = "CursedSwamp";
            AssetDatabase.ImportAsset(SwampSheet);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SwampSheet);
            importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None; importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(SwampSheet);
            var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false); pixels.LoadImage(File.ReadAllBytes(SwampSheet));
            string[] names = { "SwReeds", "SwFlowerLily", "SwDeadTree", "SwRoots", "SwStatue", "SwLily", "SwGrass", "SwRipple" };
            for (int i = 0; i < names.Length; i++)
            {
                int left = i % 4 * 32, top = i / 4 * 64, minX = 32, minY = 64, maxX = -1, maxY = -1;
                for (int x = 0; x < 32; x++) for (int y = 0; y < 64; y++)
                    if (pixels.GetPixel(left + x, 127 - top - y).a > .5f)
                    { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
                if (maxX < 0) throw new Exception("Empty swamp sprite: " + names[i]);
                Crop(names[i], sheet, left + minX, top + minY, maxX - minX + 1, maxY - minY + 1, i == 1 || i == 3 || i == 5 || i == 7);
            }
            Object.DestroyImmediate(pixels);
            var atlas = Texture("01_tILESET_NEcro_and_deco.png");
            Crop("SwGrassA", atlas, 960, 496, 16, 16, true); Crop("SwGrassB", atlas, 976, 496, 16, 16, true);
            foreach (int x in new[] { 512, 544, 576 })
            {
                foreach (int y in new[] { 192, 224, 256 }) Crop("SwBank" + x + "_" + y, atlas, x, y, 16, 16, true);
                foreach (int y in new[] { 320, 352, 384 }) Crop("SwEarth" + x + "_" + y, atlas, x, y, 16, 16, true);
            }
            art["SwBush"] = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/CemBush.asset");
            art["SwStones"] = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/CemStones.asset");
        }

        static Tile SwTile(string id)
        {
            var tile = Tile(id);
            tile.transform = id == "SwStatue" ? Matrix4x4.Translate(new Vector3(-.5f, -.5f, 0)) :
                art[id].pivot.y > 1 ? Matrix4x4.identity : Matrix4x4.Translate(Vector3.down * .5f);
            tile.color = id.StartsWith("SwBank") ? new Color(.55f, .70f, .53f) :
                id.StartsWith("SwEarth") ? new Color(.62f, .68f, .70f) : Color.white;
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[tile.name] = new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.x)), Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.y)));
            swampUsed.Add(tile); EditorUtility.SetDirty(tile); return tile;
        }

        static void SwObject(string id, int x, int y, Tilemap target = null)
        {
            var map = target ? target : props; var cell = new Vector3Int(x, y, 0);
            if (map.HasTile(cell)) map = Map("Detail " + id + " " + x + " " + y, map.GetComponent<TilemapRenderer>().sortingOrder + 1);
            Paint(map, cell, SwTile(id));
        }

        static void SwEarth(HashSet<Vector2Int> cells)
        {
            foreach (var p in cells)
            {
                int x = !cells.Contains(p + Vector2Int.left) ? 512 : !cells.Contains(p + Vector2Int.right) ? 576 : 544;
                int y = !cells.Contains(p + Vector2Int.up) ? 320 : !cells.Contains(p + Vector2Int.down) ? 384 : 352;
                Paint(ground, new Vector3Int(p.x, p.y, 0), SwTile("SwEarth" + x + "_" + y));
            }
        }

        static void SwPool(int x, int y, int width, int height)
        {
            for (int i = 0; i < width; i++) for (int j = 0; j < height; j++)
            {
                int sx = i == 0 ? 512 : i == width - 1 ? 576 : 544;
                int top = j == 0 ? 256 : j == height - 1 ? 192 : 224;
                Paint(swampWater, new Vector3Int(x + i, y + j, 0), SwTile("SwBank" + sx + "_" + top));
            }
            foreach (var p in new[] { (x, y + height - 1), (x + width - 1, y), (x + width - 1, y + height - 2), (x + 1, y - 1) })
                SwObject("SwReeds", p.Item1, p.Item2);
            SwObject("SwFlowerLily", x + 1, y + 1, swampPads);
            SwObject("SwLily", x + width - 2, y + height - 2, swampPads);
            SwObject("SwLily", x + 2, y + height / 2, swampPads);
            SwObject("SwRipple", x + 3, y + 1, swampRipples);
            SwObject("SwRipple", x + 2, y + height - 2, swampRipples);
        }

        static void SwLayout()
        {
            for (int x = -12; x < 12; x++) for (int y = -10; y < 14; y++)
                Paint(floor, new Vector3Int(x, y, 0), SwTile(((x + y) & 1) == 0 ? "SwGrassA" : "SwGrassB"));
            var reference = AssetDatabase.LoadAssetAtPath<GameObject>(Rooms + "/AbandonedCemetery.prefab")
                .transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            foreach (var cell in reference.cellBounds.allPositionsWithin)
            {
                if (!(cell.x <= -12 || cell.x >= 11 || cell.y <= -10 || cell.y >= 13)) continue;
                var sprite = reference.GetSprite(cell); if (!sprite) continue;
                var matrix = reference.GetTransformMatrix(cell);
                string key = "SwMasonry_" + sprite.name + "_" + Hash128.Compute(JsonUtility.ToJson(matrix)).ToString().Substring(0, 8);
                if (!tiles.TryGetValue(key, out var tile))
                {
                    string path = Tiles + "/" + key + ".asset"; tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                    if (!tile) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
                    tile.name = key; tile.sprite = sprite; tile.transform = matrix; tile.color = reference.GetColor(cell);
                    tile.flags = TileFlags.LockColor; tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
                    tiles[key] = tile; EditorUtility.SetDirty(tile);
                }
                Paint(structures, cell, tile); swampUsed.Add(tile); sizes[tile.name] = Vector2Int.one;
            }
            swampWater = Map("03 Water and banks", -575); swampRipples = Map("03 Water ripples", -564); swampPads = Map("03 Lily pads", -562);
            SwPool(-8, 6, 6, 5); SwPool(3, 7, 6, 5); SwPool(-9, -6, 7, 6); SwPool(4, -6, 6, 6);
            var mud = new HashSet<Vector2Int>();
            foreach (var patch in new[] { (-9, 3, 2, 1), (-2, 4, 2, 1), (4, 2, 2, 1), (8, 3, 2, 1), (-1, -3, 2, 1), (2, -7, 2, 1), (0, 2, 2, 2) })
                for (int dx = -patch.Item3; dx <= patch.Item3; dx++) for (int dy = -patch.Item4; dy <= patch.Item4; dy++)
                    if (dx * dx / (float)(patch.Item3 * patch.Item3 + 1) + dy * dy / (float)(patch.Item4 * patch.Item4 + 1) <= 1)
                        mud.Add(new Vector2Int(patch.Item1 + dx, patch.Item2 + dy));
            SwEarth(mud); SwObject("SwStatue", 0, 1); SwObject("SwDeadTree", 9, 2); SwObject("SwRoots", -10, 10);
            foreach (var p in new[] { (-9, 3), (-2, 4), (4, 2), (-1, -3), (2, -7), (7, 3) }) SwObject("SwGrass", p.Item1, p.Item2);
            foreach (int side in new[] { -1, 1 })
            { SwObject("SwBush", side < 0 ? -10 : 10, 12); SwObject("SwBush", side < 0 ? -9 : 9, 11); SwObject("SwBush", side < 0 ? -10 : 10, -9); SwObject("SwBush", side < 0 ? -9 : 9, -8); }
            SwObject("SwStones", -6, 3); SwObject("SwStones", 3, -8);
        }

        public static void BuildSwamp()
        {
            if(File.Exists(Rooms+"/CursedSwamp.reference.txt")){Debug.Log("Preserving completed CursedSwamp visual and manual edits.");return;}
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) throw new InvalidOperationException("Edit Mode only");
            const string path = Rooms + "/CursedSwamp.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage && stage.assetPath == path && stage.scene.isDirty)
            { PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, path); File.Copy(path, "Temp/CursedSwampBefore/Room-from-open-stage.prefab", true); }
            LoadSwampArt(); var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var previous = root.transform.Find("Visuals"); if (previous) Object.DestroyImmediate(previous.gameObject);
                var visual = new GameObject("Visuals"); visual.transform.SetParent(root.transform, false);
                gridRoot = new GameObject("Grid", typeof(Grid)).transform; gridRoot.SetParent(visual.transform, false); gridRoot.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
                floor = Map("01 Ground base", -600); ground = Map("02 Mud and islands", -570); paths = Map("03 Paths", -550);
                structures = Map("04 Walls", -30); props = Map("05 Swamp objects", -20); canopy = Map("06 Foreground", 210);
                SwLayout(); foreach (var map in visual.GetComponentsInChildren<Tilemap>()) map.CompressBounds();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var tile in swampUsed) AssetDatabase.SaveAssetIfDirty(tile);
            MakePalette("02 CursedSwamp", swampUsed.OrderBy(tile => tile.name).ToArray()); AssetDatabase.SaveAssets();
            OpenSwampView();
        }

        public static void OpenSwampView()
        {
            const string path = Rooms + "/CursedSwamp.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage && stage.scene.isDirty) return;
            if (stage && stage.assetPath == path) StageUtility.GoToMainStage(); PrefabStageUtility.OpenPrefab(path);
            var view = EditorWindow.GetWindow<SceneView>(); view.Show(); view.Focus(); view.in2DMode = true;
            view.orthographic = true; view.pivot = new Vector3(0, 2.5f, 0); view.size = 17; view.drawGizmos = false; view.Repaint(); Selection.activeObject = null;
        }
    }
}
