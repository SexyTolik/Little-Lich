using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LittleLich.Reworked.Editor
{
    /// <summary>Explicit sprite organization only. Preserves asset GUIDs and all import settings.</summary>
    public static class VisualAssetMigration
    {
        public const string SpriteRoot = "Assets/GameAssets/Reworked/GFX/Sprites";
        const string Backup = "Temp/RoomVisualRestore-20261201";
        static readonly List<string> Report = new List<string>();

        [MenuItem("Little Lich/Rooms/Organize existing sprite sources")]
        public static void Run()
        {
            if (EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
                throw new InvalidOperationException("Sprite organization requires Edit Mode.");
            if (!Directory.Exists(Backup))
                throw new InvalidOperationException("The room visual restore snapshot is missing: " + Backup);
            Report.Clear();
            Directory.CreateDirectory("Temp");
            try
            {
                Move("Assets/GameAssets/GFX/Sprites/Tiles", SpriteRoot + "/Tiles");
                Move("Assets/GameAssets/GFX/Sprites/Mobs", SpriteRoot + "/Characters");
                Move("Assets/GameAssets/GFX/Sprites/Weaphons", SpriteRoot + "/Weapons");
                Move("Assets/GameAssets/GFX/Sprites/UI", SpriteRoot + "/UI/Legacy");
                Move("Assets/GameAssets/Reworked/Environment", SpriteRoot + "/Environment");
                Move("Assets/GameAssets/Reworked/Tileset/Sprites", SpriteRoot + "/Environment/ConceptSlices");
                Move("Assets/GameAssets/Reworked/UI/Art", SpriteRoot + "/UI/Interface");
                Move("Assets/GameAssets/Reworked/Presentation/VFX/Sprites", SpriteRoot + "/VFX/Weapons");
                Move("Assets/GameAssets/Reworked/Presentation/VFX/Enemies", SpriteRoot + "/VFX/Enemies");
                const string oldRoot = "Assets/GameAssets/GFX/Sprites";
                if (Directory.Exists(oldRoot))
                    foreach (var file in Directory.GetFiles(oldRoot).Where(IsImage))
                        Move(file.Replace('\\', '/'), SpriteRoot + "/Legacy/" + Path.GetFileName(file));

                // One obsolete palette was superseded by the per-room palettes. Its Tile assets
                // and atlas remain available because existing scenes may reference them.
                RemoveUnreferencedPalette("Assets/GameAssets/Reworked/Tileset/Little Lich - All Environment.prefab");
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Report.Add("SUCCESS. Sprite GUIDs and import settings preserved. No gameplay or build started.");
            }
            finally { File.WriteAllLines("Temp/visual-asset-migration.txt", Report); }
        }

        static bool IsImage(string path)
        {
            var extension = Path.GetExtension(path).ToLowerInvariant();
            return extension == ".png" || extension == ".jpg" || extension == ".jpeg" || extension == ".psd";
        }

        /// <summary>Run only after the replacement room palettes have been saved.</summary>
        public static void CleanupObsoletePalettes()
        {
            if (EditorApplication.isPlaying || BuildPipeline.isBuildingPlayer)
                throw new InvalidOperationException("Palette cleanup requires Edit Mode.");
            if (!Directory.Exists(Backup)) throw new IOException("Missing restore snapshot: " + Backup);
            const string current = "Assets/GameAssets/Reworked/Tileset/Palettes";
            if (!AssetDatabase.IsValidFolder(current) || AssetDatabase.FindAssets("t:Prefab", new[] { current }).Length < 14)
                throw new InvalidOperationException("Save all 14 replacement room palettes before removing old palettes.");
            Report.Clear();
            try
            {
                var candidates = AssetDatabase.GetAllAssetPaths()
                    .Where(p => p.StartsWith("Assets/") && p.EndsWith(".prefab") && !p.StartsWith(current + "/"))
                    .Where(p => p.StartsWith("Assets/GameAssets/Reworked/Tileset/Arena16/Palettes/") ||
                        p == "Assets/GameAssets/Reworked/Tileset/Little Lich - All Environment.prefab" ||
                        File.ReadAllText(p).Contains("m_Name: Palette Settings"))
                    .Distinct().ToArray();
                var guids = candidates.ToDictionary(p => p, p => AssetDatabase.AssetPathToGUID(p));
                var referenced = new Dictionary<string, string>();
                var searchable = new HashSet<string>(new[] { ".prefab", ".unity", ".asset", ".controller", ".overrideController", ".playable" }, StringComparer.OrdinalIgnoreCase);
                // Read each serialized asset once; references between obsolete palettes do not
                // prevent removing the obsolete set together.
                foreach (var other in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && !guids.ContainsKey(p) && searchable.Contains(Path.GetExtension(p))))
                {
                    if (!File.Exists(other)) continue;
                    var contents = File.ReadAllText(other);
                    foreach (var entry in guids)
                        if (!referenced.ContainsKey(entry.Key) && contents.Contains("guid: " + entry.Value)) referenced[entry.Key] = other;
                }
                foreach (var palette in candidates)
                {
                    if (referenced.TryGetValue(palette, out var owner)) Report.Add("KEEP referenced palette: " + palette + " <- " + owner);
                    else ArchiveAsset(palette);
                }
                const string arenaPalettes = "Assets/GameAssets/Reworked/Tileset/Arena16/Palettes";
                if (Directory.Exists(arenaPalettes) && !Directory.EnumerateFileSystemEntries(arenaPalettes).Any())
                    AssetDatabase.DeleteAsset(arenaPalettes);
                ArchiveAsset("Assets/GameAssets/Reworked/Tileset/TileIndex.csv");
                ArchiveAsset("Assets/GameAssets/Reworked/Tileset/VERIFICATION.txt");
                const string readme = "Assets/GameAssets/Reworked/Tileset/README.txt";
                var archivedReadme = Backup + "/RemovedPalettes/Tileset-README.previous.txt";
                Directory.CreateDirectory(Path.GetDirectoryName(archivedReadme));
                if (File.Exists(readme) && !File.Exists(archivedReadme)) File.Copy(readme, archivedReadme);
                File.WriteAllText(readme, CurrentInstructions);
                AssetDatabase.ImportAsset(readme);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                OpenCurrentTerrainPalette();
                Report.Add("SUCCESS. Removed obsolete palette prefabs only; all sprite sources and shared Tile assets retained.");
            }
            finally { File.WriteAllLines("Temp/visual-palette-cleanup.txt", Report); }
        }

        [MenuItem("Little Lich/Tileset/Open terrain palette")]
        public static void OpenCurrentTerrainPalette()
        {
            var palette = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameAssets/Reworked/Tileset/Palettes/00 Terrain and walls.prefab");
            if (!palette) throw new InvalidOperationException("The current terrain palette has not been saved yet.");
            Selection.activeObject = palette;
            EditorGUIUtility.PingObject(palette);
            EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
            var state = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.Tilemaps.GridPaintingState")).FirstOrDefault(t => t != null);
            state?.GetProperty("palette", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.SetValue(null, palette);
        }

        static void ArchiveAsset(string path)
        {
            if (!File.Exists(path)) return;
            var archive = Backup + "/RemovedPalettes/" + path;
            Directory.CreateDirectory(Path.GetDirectoryName(archive));
            File.Copy(path, archive, true);
            if (File.Exists(path + ".meta")) File.Copy(path + ".meta", archive + ".meta", true);
            if (!AssetDatabase.DeleteAsset(path)) throw new IOException("Cannot remove obsolete asset: " + path);
            Report.Add("ARCHIVE " + path + " -> " + archive);
        }

        const string CurrentInstructions = @"Комнаты и палитры Little Lich

Префабы 13 визуальных композиций: Assets/GameAssets/Reworked/Rooms/Concepts.
Откройте нужный префаб двойным щелчком. Рисунок находится в Visuals/Grid:
01 Ground base — основной пол;
02 Terrain and water — грунт, вода и участки поверхности;
03 Paths and paving — дорожки и мощение;
04 Walls and buildings — стены, арки и здания;
05 Objects and planting — предметы и растительность;
06 Foreground — передний план.

Это шесть основных слоёв. Дополнительные Tilemap с именами Detail … содержат перекрывающиеся штампы с совпавшими опорными клетками. Всего в префабе 6–18 Tilemap; для правки таких предметов выбирайте соответствующий Detail-слой в Active Tilemap.

Палитры: Assets/GameAssets/Reworked/Tileset/Palettes. Общая 00 Terrain and walls содержит пол, грунт, стены и границы. Остальные 13 палитр содержат используемые объекты соответствующих комнат. Открытие общей палитры: Little Lich → Tileset → Open terrain palette. В окне Window → 2D → Tile Palette выберите палитру и нужную Active Tilemap из Visuals/Grid.

Сетка прямоугольная, клетка 1×1. Земля рисуется клетками. Крупные объекты размещаются цельными штампами; их пропорции и привязка уже сохранены в Tile. Для замены объекта стирайте его опорную клетку на соответствующем слое и рисуйте новый штамп.

Тайлы текущих комнат: Assets/GameAssets/Reworked/Tileset/RoomTiles.
Все источники спрайтов: Assets/GameAssets/Reworked/GFX/Sprites. Tiles — исходные тайлсеты; Environment — дополнительные атласы и нарезка; Characters — персонажи; Weapons — оружие; UI — интерфейс; VFX — эффекты. Изображения и их GUID сохранены при переносе.

Gameplay и компоненты механик в существующих префабах отделены от Visuals. Эта работа касается изображения комнат. Коллизии и механики не следует считать согласованными с новой расстановкой: их отдельная доработка ещё предстоит. Геймплей, Play Mode и сборка игры в этой итерации не запускались.

Старые общая палитра и Arena16/Palettes убраны из рабочего набора. Источники спрайтов и прежние Tile assets сохранены для совместимости. Резервная копия до изменений: Temp/RoomVisualRestore-20261201. Удалённые палитры дополнительно сохранены в RemovedPalettes внутри этой копии.

Превью комнат: Documentation/Reworked/RoomVisuals. После ручных правок префабов не запускайте команды авторской пересборки: они заменяют визуальную расстановку. Для обычной работы достаточно редактирования Tilemap в префабе.
";

        static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(path))))
                throw new IOException("Cannot create asset folder: " + path);
        }

        static void Move(string from, string to)
        {
            var guid = AssetDatabase.AssetPathToGUID(from);
            if (string.IsNullOrEmpty(guid)) { Report.Add("SKIP absent source: " + from); return; }
            if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(to)))
                throw new IOException("Destination already exists; refusing to overwrite: " + to);
            EnsureFolder(Path.GetDirectoryName(to).Replace('\\', '/'));
            var tracked = AssetDatabase.IsValidFolder(from)
                ? AssetDatabase.FindAssets("", new[] { from }).Select(g => new KeyValuePair<string, string>(g, AssetDatabase.GUIDToAssetPath(g))).ToArray()
                : new[] { new KeyValuePair<string, string>(guid, from) };
            var error = AssetDatabase.MoveAsset(from, to);
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
            if (AssetDatabase.GUIDToAssetPath(guid) != to) throw new IOException("Moved asset GUID verification failed: " + from);
            foreach (var entry in tracked)
            {
                var expected = to + entry.Value.Substring(from.Length);
                if (AssetDatabase.GUIDToAssetPath(entry.Key) != expected)
                    throw new IOException("Asset GUID verification failed: " + entry.Value);
            }
            Report.Add("MOVE " + from + " -> " + to + " | GUIDs checked=" + tracked.Length);
        }

        static void RemoveUnreferencedPalette(string path)
        {
            if (!File.Exists(path)) return;
            var guid = AssetDatabase.AssetPathToGUID(path);
            var searchable = new HashSet<string>(new[] { ".prefab", ".unity", ".asset", ".controller", ".overrideController", ".playable" }, StringComparer.OrdinalIgnoreCase);
            foreach (var other in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p != path && searchable.Contains(Path.GetExtension(p))))
            {
                if (!File.Exists(other)) continue;
                if (File.ReadAllText(other).Contains("guid: " + guid))
                {
                    Report.Add("KEEP referenced palette: " + path + " <- " + other);
                    return;
                }
            }
            var archive = Backup + "/RemovedPalettes/" + Path.GetFileName(path);
            Directory.CreateDirectory(Path.GetDirectoryName(archive));
            File.Copy(path, archive, true);
            if (File.Exists(path + ".meta")) File.Copy(path + ".meta", archive + ".meta", true);
            if (!AssetDatabase.DeleteAsset(path)) throw new IOException("Cannot remove obsolete palette: " + path);
            Report.Add("ARCHIVE obsolete palette: " + path + " -> " + archive);
        }
    }
}
