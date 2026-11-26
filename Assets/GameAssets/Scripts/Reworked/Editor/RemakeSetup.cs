using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace LittleLich.Reworked.Editor
{
    public static class RemakeSetup
    {
        const string Root = ReworkArenaBuilder.Root;
        public const string MenuScene = "Assets/Scenes/ReworkedMenu.unity";
        public const string ArenaScene = ReworkArenaBuilder.ScenePath;
        const string BalancePath = Root + "/Balance/GameBalance.asset";

        public static void Apply()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || active.isDirty)
                throw new InvalidOperationException("Save the open scene and exit Play Mode first.");
            Directory.CreateDirectory(RemakeUiBuilder.Folder);
            Directory.CreateDirectory(Root + "/Balance");
            AssetDatabase.Refresh();

            var balance = MakeBalance();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "/Fonts/ArenaFont.asset");
            var arenaHud = AssetDatabase.LoadAssetAtPath<ArenaHud>(RemakeUiBuilder.Folder + "/ArenaHud.prefab");
            if (!arenaHud) arenaHud = RemakeUiBuilder.MakeArena(font);
            var menu = AssetDatabase.LoadAssetAtPath<ReworkedMenuNavigation>(RemakeUiBuilder.Folder + "/MainMenu.prefab");
            if (!menu) menu = RemakeUiBuilder.MakeMenu(font, balance);

            SetupArena();
            SetupMenu();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScene, true),
                new EditorBuildSettingsScene(ArenaScene, true)
            }.Concat(EditorBuildSettings.scenes.Where(scene => scene.path != MenuScene && scene.path != ArenaScene)
                .Select(scene => new EditorBuildSettingsScene(scene.path, false))).ToArray();
            AssetDatabase.SaveAssets();
            ReworkVerification.Run();
        }

        static GameBalance MakeBalance()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameBalance>(BalancePath);
            if (existing) return existing;
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            balance.StarterWeapon = AssetDatabase.LoadAssetAtPath<StaffDefinition>(Root + "/Weapons/Apprentice.asset");
            balance.StarterMinion = Unit("ZombieData");
            balance.Weapons = AssetDatabase.FindAssets("t:StaffDefinition", new[] { Root + "/Weapons" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<StaffDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(weapon => weapon != balance.StarterWeapon).ThenBy(weapon => weapon.Price).ThenBy(weapon => weapon.Id).ToArray();
            balance.Minions = new[]
            {
                new GameBalance.MinionEntry { Unit = balance.StarterMinion },
                new GameBalance.MinionEntry { Unit = Unit("SceletonData"), Price = 30 },
                new GameBalance.MinionEntry { Unit = Unit("GhoulData"), Price = 50 }
            };
            balance.Enemies = new[]
            {
                new GameBalance.EnemyEntry { Unit = Unit("VillagerData"), FirstWave = 1, Souls = 1 },
                new GameBalance.EnemyEntry { Unit = Unit("MinerData"), FirstWave = 2, Souls = 1 },
                new GameBalance.EnemyEntry { Unit = Unit("ArcherData"), FirstWave = 3, Souls = 2 },
                new GameBalance.EnemyEntry { Unit = Unit("KnightData"), FirstWave = 4, Souls = 2 },
                new GameBalance.EnemyEntry { Unit = Unit("Brigadier"), FirstWave = 5, Souls = 3 }
            };
            AssetDatabase.CreateAsset(balance, BalancePath);
            return balance;
        }

        static UnitDefinition Unit(string id) => AssetDatabase.LoadAssetAtPath<UnitDefinition>(Root + "/Units/" + id + ".asset");

        static void SetupArena()
        {
            var scene = EditorSceneManager.OpenScene(ArenaScene, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var session = roots.Select(root => root.GetComponent<ArenaSession>()).First(component => component);
            if (session.Balance)
            {
                RemakeUiBuilder.AddEventSystem();
                EditorSceneManager.SaveScene(scene);
                return;
            }

            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(BalancePath);
            var shadow = session.GetComponent<ArenaShop>();
            var merchant = roots.Single(root => root.name == "Торговец посохами");
            merchant.name = "Shadow";
            merchant.transform.position = new Vector3(0, 2.3f);
            merchant.GetComponent<SpriteRenderer>().color = new Color(.39f, .30f, .53f);
            merchant.GetComponent<SpriteRenderer>().sortingOrder = 77;
            merchant.SetActive(false);
            shadow.Merchant = merchant.transform;

            foreach (var root in roots)
                if (root.name == "Целитель" || root.name == "ЦЕЛИТЕЛЬ" || root.name == "ПОСОХИ" ||
                    root.name.StartsWith("Ancient grave", StringComparison.Ordinal) || root.name == "Ossuary plinth" ||
                    root.name.StartsWith("Sanctuary ", StringComparison.Ordinal))
                    Object.DestroyImmediate(root);

            session.Gate = null;
            session.GateAnimator = null;
            session.Balance = balance;
            session.EnemyTypes = balance.Enemies.Select(entry => entry.Unit).ToArray();
            session.MinionTypes = balance.Minions.Select(entry => entry.Unit).ToArray();
            session.Player.transform.position = session.BattleStart = Vector2.zero;
            roots.Where(root => root).Select(root => root.GetComponent<Camera>()).First(camera => camera).transform.position = new Vector3(0, 0, -10);

            BuildDistricts(roots.First(root => root && root.GetComponent<Grid>()).transform, session);
            var oldHud = session.GetComponent<ArenaHud>();
            if (oldHud) Object.DestroyImmediate(oldHud);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemakeUiBuilder.Folder + "/ArenaHud.prefab");
            var hud = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<ArenaHud>();
            hud.Session = session;
            PrefabUtility.RecordPrefabInstancePropertyModifications(hud);
            RemakeUiBuilder.AddEventSystem();
            EditorSceneManager.SaveScene(scene);
        }

        static void SetupMenu()
        {
            var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            if (scene.GetRootGameObjects().Any(root => root.TryGetComponent<ReworkedMenuNavigation>(out var menu) && menu.Balance)) return;
            foreach (var root in scene.GetRootGameObjects())
                if (!root.GetComponent<Camera>())
                    Object.DestroyImmediate(root);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RemakeUiBuilder.Folder + "/MainMenu.prefab");
            PrefabUtility.InstantiatePrefab(prefab, scene);
            RemakeUiBuilder.AddEventSystem();
            EditorSceneManager.SaveScene(scene);
        }

        static void BuildDistricts(Transform grid, ArenaSession session)
        {
            var floor = grid.Find("Floor").GetComponent<Tilemap>();
            var masonry = grid.Find("Masonry").GetComponent<Tilemap>();
            var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/GameAssets/GFX/Sprites/Tiles/TileAndMore(0.7).png")
                .OfType<Sprite>().Where(sprite => sprite.rect.width == 16 && sprite.rect.height == 16)
                .ToDictionary(sprite => Vector2Int.RoundToInt(sprite.rect.position));
            var grassA = AssetDatabase.LoadAssetAtPath<TileBase>(Root + "/Units/DarkGrassA.asset");
            var grassB = AssetDatabase.LoadAssetAtPath<TileBase>(Root + "/Units/DarkGrassB.asset");
            for (int x = -11; x < 11; x++)
            for (int y = -9; y < 13; y++)
            {
                var cell = new Vector3Int(x, y);
                masonry.SetTile(cell, null);
                floor.SetTile(cell, ((x + y) & 1) == 0 ? grassA : grassB);
                floor.SetTileFlags(cell, TileFlags.None);
                var color = new Color(.93f, 1.23f, .86f);
                if (y > 6) color = new Color(.70f, .80f, .79f);
                else if (y < -4) color = new Color(1.28f, 1.07f, .61f);
                else if (x < -5) color = new Color(.66f, .78f, .89f);
                else if (x > 5) color = new Color(1.1f, 1.03f, .72f);
                floor.SetColor(cell, color);
            }

            var obstacles = session.GetComponent<ArenaNavigation>().Obstacles.Where(collider => collider).ToList();
            var north = District(grid, "North - Castle");
            Stamp(north, sprites, 512, 16, 3, 3, -1, 9);
            Stamp(north, sprites, 560, 16, 3, 3, -5, 9);
            Stamp(north, sprites, 608, 16, 3, 3, 3, 9);
            var south = District(grid, "South - Field");
            for (int x = -5; x <= 3; x += 2)
            {
                Stamp(south, sprites, 224, 208, 2, 2, x, -8, true);
                Stamp(south, sprites, 176, 208, 2, 2, x, -6, true);
            }
            var east = District(grid, "East - Village");
            Stamp(east, sprites, 64, 32, 3, 3, 6, 3);
            Stamp(east, sprites, 112, 32, 3, 3, 8, -1);
            Stamp(east, sprites, 208, 32, 3, 3, 6, -4);
            var west = District(grid, "West - Graveyard");
            for (int i = 0; i < 3; i++)
            {
                var mob = AssetDatabase.LoadAssetAtPath<MobData>("Assets/Resources/Mobs/" + session.MinionTypes[i].Id + ".asset");
                for (int row = 0; row < 2; row++)
                {
                    var marker = new GameObject("Grave", typeof(SpriteRenderer));
                    marker.transform.SetParent(west, false);
                    marker.transform.position = new Vector3(-9.5f + i * 1.45f, -.6f + row * 3.0f);
                    var renderer = marker.GetComponent<SpriteRenderer>();
                    renderer.sprite = mob.GraveBought;
                    renderer.sortingOrder = 100 - Mathf.RoundToInt(marker.transform.position.y * 10);
                }
            }
            foreach (var district in new[] { north, east, west })
                obstacles.AddRange(district.GetComponentsInChildren<BoxCollider2D>());

            var nav = session.GetComponent<ArenaNavigation>();
            nav.Obstacles = obstacles.ToArray();
            nav.Gate = null;
            var spawns = new[] { new Vector2(-9, -6.7f), new Vector2(9, -6.7f), new Vector2(-9, 7), new Vector2(9, 7) };
            for (int i = 0; i < session.SpawnPoints.Length; i++) session.SpawnPoints[i].position = spawns[i % spawns.Length];
        }

        static Transform District(Transform grid, string name)
        {
            var district = new GameObject(name).transform;
            district.SetParent(grid, false);
            return district;
        }

        static void Stamp(Transform district, System.Collections.Generic.Dictionary<Vector2Int, Sprite> sprites,
            int atlasX, int atlasTop, int width, int height, int worldX, int worldY, bool ground = false)
        {
            // Slice coordinates are in the original 16 px tile grid.
            int order = ground ? -810 : 100 - worldY * 10;
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                var key = new Vector2Int(atlasX + x * 16, 240 - atlasTop - y * 16);
                if (!sprites.TryGetValue(key, out var sprite)) continue;
                var tile = new GameObject(sprite.name, typeof(SpriteRenderer));
                tile.transform.SetParent(district, false);
                tile.transform.position = new Vector3(worldX + x + .5f, worldY + height - y - .5f);
                var renderer = tile.GetComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = order;
            }
            if (ground) return;
            var obstacle = new GameObject("Building footprint", typeof(BoxCollider2D));
            obstacle.transform.SetParent(district, false);
            obstacle.transform.position = new Vector3(worldX + width * .5f, worldY + .48f);
            obstacle.GetComponent<BoxCollider2D>().size = new Vector2(width - .2f, .82f);
        }
    }
}
