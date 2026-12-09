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
        const string TempleSheet = Root + "/GFX/Sprites/Environment/DefiledTemple/Temple.png";
        static readonly HashSet<Tile> templeUsed = new();
        static Tilemap templeReference;

        static void LoadTempleArt()
        {
            art.Clear(); tiles.Clear(); sizes.Clear(); used.Clear(); templeUsed.Clear(); theme = "DefiledTemple";
            AssetDatabase.ImportAsset(TempleSheet);
            var importer = (TextureImporter)AssetImporter.GetAtPath(TempleSheet);
            importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(TempleSheet);
            var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false); pixels.LoadImage(File.ReadAllBytes(TempleSheet));
            var crops = new[] { ("DtColumn", 0, 0), ("DtBrokenColumn", 32, 0), ("DtPillar", 64, 0), ("DtBanner", 96, 0), ("DtBrazier", 0, 64), ("DtOffering", 96, 64) };
            foreach (var crop in crops)
            {
                int minX = 32, minY = 64, maxX = -1, maxY = -1;
                for (int x = 0; x < 32; x++) for (int y = 0; y < 64; y++)
                    if (pixels.GetPixel(crop.Item2 + x, 127 - crop.Item3 - y).a > .5f)
                    { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
                if (maxX < 0) throw new Exception("Empty temple sprite: " + crop.Item1);
                Crop(crop.Item1, sheet, crop.Item2 + minX, crop.Item3 + minY, maxX - minX + 1, maxY - minY + 1);
            }
            Object.DestroyImmediate(pixels); Crop("DtSigil", sheet, 32, 64, 64, 64, true);
            foreach (var pair in new[] { ("DtGate", "NecGate"), ("DtPaving", "NecPaving"), ("DtCourtBase", "NecCourtBase"), ("DtAmber", "NecAmberBrazier"), ("DtBush", "CemBush"), ("DtStones", "CemStones") })
                art[pair.Item1] = AssetDatabase.LoadAssetAtPath<Sprite>(Slices + "/" + pair.Item2 + ".asset");
            var atlas = Texture("01_tILESET_NEcro_and_deco.png");
            Crop("DtGrassA", atlas, 960, 496, 16, 16, true); Crop("DtGrassB", atlas, 976, 496, 16, 16, true);
            foreach (int x in new[] { 512, 544, 576 }) foreach (int y in new[] { 320, 352, 384 })
                Crop("DtEarth" + x + "_" + y, atlas, x, y, 16, 16, true);
        }

        static Tile DtTile(string id)
        {
            var tile = Tile(id);
            bool axial = id == "DtGate" || id == "DtPillar" || id == "DtSigil" || id == "DtBrazier" || id == "DtOffering";
            tile.transform = axial ? Matrix4x4.Translate(new Vector3(-.5f, -.5f, 0)) : art[id].pivot.y > 1 ? Matrix4x4.identity : Matrix4x4.Translate(Vector3.down * .5f);
            tile.color = id.StartsWith("DtEarth") ? new Color(.62f, .68f, .70f) : id == "DtCourtBase" ? new Color(.55f, .65f, .64f) : Color.white;
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[tile.name] = new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.x)), Mathf.Max(1, Mathf.CeilToInt(art[id].bounds.size.y)));
            templeUsed.Add(tile); EditorUtility.SetDirty(tile); return tile;
        }

        static void DtObject(string id, int x, int y, Tilemap target = null)
        {
            var map = target ? target : props; var cell = new Vector3Int(x, y, 0);
            if (map.HasTile(cell)) map = Map("Detail " + id + " " + x + " " + y, map.GetComponent<TilemapRenderer>().sortingOrder + 1);
            Paint(map, cell, DtTile(id));
        }

        static void DtCopyWall(Vector3Int source, Vector3Int destination, bool mirror = false)
        {
            var sprite = templeReference.GetSprite(source); if (!sprite) return;
            var matrix = templeReference.GetTransformMatrix(source); var color = templeReference.GetColor(source);
            if (mirror) matrix = Matrix4x4.Scale(new Vector3(-1, 1, 1)) * matrix;
            string key = "DtMasonry_" + sprite.name + "_" + Hash128.Compute(JsonUtility.ToJson(matrix) + JsonUtility.ToJson(color)).ToString().Substring(0, 8);
            if (!tiles.TryGetValue(key, out var tile))
            {
                string path = Tiles + "/" + key + ".asset"; tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (!tile) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
                tile.name = key; tile.sprite = sprite; tile.transform = matrix; tile.color = color;
                tile.flags = TileFlags.LockColor; tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None; tiles[key] = tile; EditorUtility.SetDirty(tile);
            }
            Paint(structures, destination, tile); templeUsed.Add(tile); sizes[tile.name] = Vector2Int.one;
        }

        static void TempleLayout()
        {
            for (int x = -12; x < 12; x++) for (int y = -10; y < 14; y++) Paint(floor, new Vector3Int(x, y, 0), DtTile(((x + y) & 1) == 0 ? "DtGrassA" : "DtGrassB"));
            foreach (var cell in templeReference.cellBounds.allPositionsWithin)
                if (cell.x <= -12 || cell.x >= 11 || cell.y <= -10 || cell.y >= 13) DtCopyWall(cell, cell);
            var approach = new HashSet<Vector2Int>(); for (int y = -9; y <= 9; y++) for (int x = -1; x <= 0; x++) approach.Add(new Vector2Int(x, y));
            foreach (var p in approach)
            {
                int x = !approach.Contains(p + Vector2Int.left) ? 512 : !approach.Contains(p + Vector2Int.right) ? 576 : 544;
                int y = !approach.Contains(p + Vector2Int.up) ? 320 : !approach.Contains(p + Vector2Int.down) ? 384 : 352;
                Paint(ground, new Vector3Int(p.x, p.y, 0), DtTile("DtEarth" + x + "_" + y));
            }
            var paving = Map("03 Ritual court paving", -549); var marks = Map("03 Crimson ritual marking", -548);
            for (int x = -4; x < 4; x++) for (int y = -1; y < 6; y++)
            { Paint(paths, new Vector3Int(x, y, 0), DtTile("DtCourtBase")); Paint(paving, new Vector3Int(x, y, 0), DtTile("DtPaving")); }
            DtObject("DtSigil", 0, 2, marks); DtObject("DtPillar", 0, 1); DtObject("DtOffering", 0, 7);
            foreach (var p in new[] { (-3, 2), (3, 2), (0, -1), (0, 5) }) DtObject("DtBrazier", p.Item1, p.Item2);
            foreach (int side in new[] { -1, 1 })
            {
                int x = side < 0 ? -10 : 9, bannerX = side < 0 ? -9 : 8;
                foreach (int y in new[] { -6, 2, 7 }) { DtObject("DtColumn", x, y); DtObject("DtBanner", bannerX, y); }
                DtObject("DtBrokenColumn", side < 0 ? -4 : 3, -7);
                DtObject("DtAmber", side < 0 ? -5 : 4, 8);
                DtObject("DtBush", side < 0 ? -10 : 9, 11); DtObject("DtBush", side < 0 ? -9 : 8, 10);
                DtObject("DtBush", side < 0 ? -10 : 9, -9); DtObject("DtBush", side < 0 ? -9 : 8, -8);
                DtObject("DtStones", side < 0 ? -7 : 6, side < 0 ? -2 : -3);
            }
            for (int ix = 0; ix < 3; ix++) for (int iy = 0; iy < 3; iy++)
            {
                var source = new Vector3Int(ix == 0 ? -10 : ix == 2 ? -7 : -9, -6 + iy, 0);
                DtCopyWall(source, new Vector3Int(-5 + ix, 9 + iy, 0)); DtCopyWall(source, new Vector3Int(4 - ix, 9 + iy, 0), true);
            }
            DtObject("DtGate", 0, 9, structures);
        }

        public static void BuildTemple()
        {
            if(File.Exists(Rooms+"/DefiledTemple.reference.txt")){Debug.Log("Preserving completed DefiledTemple visual and manual edits.");return;}
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) throw new InvalidOperationException("Edit Mode only");
            const string path = Rooms + "/DefiledTemple.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage && stage.assetPath == path && stage.scene.isDirty)
            { PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, path); File.Copy(path, "Temp/DefiledTempleBefore/Room-from-open-stage.prefab", true); }
            LoadTempleArt(); templeReference = AssetDatabase.LoadAssetAtPath<GameObject>(Rooms + "/AbandonedCemetery.prefab").transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var prior = root.transform.Find("Visuals"); if (prior) Object.DestroyImmediate(prior.gameObject);
                var visual = new GameObject("Visuals"); visual.transform.SetParent(root.transform, false);
                gridRoot = new GameObject("Grid", typeof(Grid)).transform; gridRoot.SetParent(visual.transform, false); gridRoot.GetComponent<Grid>().cellSize = new Vector3(1, 1, 0);
                floor = Map("01 Ground base", -600); ground = Map("02 Earth approach", -570); paths = Map("03 Court base", -550);
                structures = Map("04 Walls and gate", -30); props = Map("05 Temple objects", -20); canopy = Map("06 Foreground", 210);
                TempleLayout(); foreach (var map in visual.GetComponentsInChildren<Tilemap>()) map.CompressBounds(); PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (var tile in templeUsed) AssetDatabase.SaveAssetIfDirty(tile);
            MakePalette("13 DefiledTemple", templeUsed.OrderBy(tile => tile.name).ToArray()); AssetDatabase.SaveAssets(); OpenTempleView();
        }
        public static void OpenTempleView()
        {
            const string path = Rooms + "/DefiledTemple.prefab"; var stage = PrefabStageUtility.GetCurrentPrefabStage(); if (stage && stage.scene.isDirty) return;
            if (stage && stage.assetPath == path) StageUtility.GoToMainStage(); PrefabStageUtility.OpenPrefab(path);
            var view = EditorWindow.GetWindow<SceneView>(); view.Show(); view.Focus(); view.in2DMode = true; view.orthographic = true;
            view.pivot = new Vector3(0, 2.5f, 0); view.size = 17; view.drawGizmos = false; view.Repaint(); Selection.activeObject = null;
        }
    }
}
