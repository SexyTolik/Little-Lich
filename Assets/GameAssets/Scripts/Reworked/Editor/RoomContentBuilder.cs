using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LittleLich.Reworked.Editor
{
    public static class RoomContentBuilder
    {
        const string Root = ReworkArenaBuilder.Root;

        [MenuItem("Little Lich/Reworked/Install room progression")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(Root + "/Balance/GameBalance.asset");
            CreateUpgrades(balance);
            CreateRooms(balance);
            RemakeUiBuilder.UpdateRoomUi(balance);
            EditorUtility.SetDirty(balance);
            AssetDatabase.SaveAssets();
            ReworkVerification.Run();
        }

        static void CreateUpgrades(GameBalance balance)
        {
            if (balance.MetaUpgrades) return;
            var upgrades = ScriptableObject.CreateInstance<MetaUpgradeBalance>();
            var values = new[] { .05f, .08f, .08f, .15f, .15f, .2f, .03f };
            var starts = new[] { 20, 20, 20, 25, 35, 20, 25 };
            var icons = new[] { "Sword", "Heart", "Drop", "Drop", "Heart", "Skull", "Move" };
            upgrades.Upgrades = Enumerable.Range(0, values.Length).Select(i => new MetaUpgradeBalance.Upgrade
            {
                Stat = (MetaStat)i,
                Icon = RemakeUiSkin.Sprite(icons[i]),
                Bonuses = Enumerable.Repeat(values[i], 10).ToArray(),
                Prices = Enumerable.Range(0, 10).Select(level => Mathf.RoundToInt(starts[i] * Mathf.Pow(1.45f, level))).ToArray()
            }).ToArray();
            AssetDatabase.CreateAsset(upgrades, Root + "/Balance/MetaUpgrades.asset");
            balance.MetaUpgrades = upgrades;
        }

        static void CreateRooms(GameBalance balance)
        {
            if (balance.Rooms != null && balance.Rooms.Length > 0) return;
            string folder = Root + "/Rooms";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var scene = SceneManager.GetSceneByPath(RemakeSetup.ArenaScene);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(RemakeSetup.ArenaScene, OpenSceneMode.Additive);
            if (scene.isDirty) throw new InvalidOperationException("Save ReworkedArena before migrating its geometry.");
            try
            {
                var roots = scene.GetRootGameObjects();
                var session = roots.Select(go => go.GetComponent<ArenaSession>()).First(value => value);
                var navigation = session.GetComponent<ArenaNavigation>();
                var room = new GameObject("Courtyard").AddComponent<ArenaRoom>();
                SceneManager.MoveGameObjectToScene(room.gameObject, scene);
                // Scene-owned systems and actors survive each room checkout.
                foreach (var root in roots)
                {
                    if (root == session.gameObject || root.GetComponent<Camera>() || root.GetComponent<Canvas>() ||
                        root.GetComponent<UnitActor>() || root.GetComponent<UnityEngine.EventSystems.EventSystem>() ||
                        root.transform == session.GetComponent<ArenaShop>().Merchant) continue;
                    root.transform.SetParent(room.transform, true);
                }
                room.Obstacles = navigation.Obstacles.Where(obstacle => obstacle).ToArray();
                room.EnemyEntries = session.SpawnPoints;
                room.Arrival = Marker(room.transform, "Player Arrival", new Vector2(0, -2.7f));
                room.PortalPoint = Marker(room.transform, "Portal", Vector2.zero);
                room.MerchantPoint = Marker(room.transform, "Shadow", new Vector2(2.1f, 0));
                AddBoundaries(room.transform, false);
                foreach (var renderer in room.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (renderer.sortingOrder < -500) continue;
                    OcclusionSilhouette.AddMask(renderer);
                }
                var courtyard = PrefabUtility.SaveAsPrefabAsset(room.gameObject, folder + "/Courtyard.prefab").GetComponent<ArenaRoom>();
                var grove = Object.Instantiate(room);
                grove.name = "Overgrown Courtyard";
                AddBoundaries(grove.transform, true);
                foreach (var group in new[] { "East - Village", "West - Graveyard" })
                {
                    var district = grove.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == group);
                    if (district) district.position += group.StartsWith("East") ? Vector3.up * 2 : Vector3.down;
                }
                var groveAsset = PrefabUtility.SaveAsPrefabAsset(grove.gameObject, folder + "/OvergrownCourtyard.prefab").GetComponent<ArenaRoom>();
                Object.DestroyImmediate(grove.gameObject);
                Object.DestroyImmediate(room.gameObject);
                balance.Rooms = new[] { courtyard, groveAsset };
                session.SpawnPoints = Array.Empty<Transform>();
                navigation.Obstacles = Array.Empty<BoxCollider2D>();
                session.Gate = null;
                navigation.Gate = null;
                EditorUtility.SetDirty(session);
                EditorUtility.SetDirty(navigation);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        static Transform Marker(Transform parent, string name, Vector2 position)
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(parent, false);
            marker.localPosition = position;
            return marker;
        }

        static void AddBoundaries(Transform parent, bool forest)
        {
            var source = AssetDatabase.LoadAllAssetsAtPath("Assets/GameAssets/GFX/Sprites/Tiles/01_tILESET_NEcro_and_deco.png")
                .OfType<Sprite>().ToArray();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GameAssets/GFX/Sprites/Tiles/01_tILESET_NEcro_and_deco.png");
            if (forest)
            {
                // Use the authored 3 x 4 tile tree from the lower-left decoration block.
                var tree = new GameObject("Tree boundary").transform;
                tree.SetParent(parent, false);
                for (int side = -1; side <= 1; side += 2)
                    for (int row = -8; row <= 11; row += 4)
                        for (int x = 0; x < 3; x++)
                            for (int y = 0; y < 4; y++)
                            {
                                var sprite = source.FirstOrDefault(s => Mathf.Approximately(s.rect.x, 32 + x * 16) &&
                                    Mathf.Approximately(s.rect.y, texture.height - 752 - 16 - y * 16));
                                if (sprite) Decoration(tree, sprite, new Vector2(side * 11 + x - 1, row + 3 - y), 220);
                            }
            }
            else
            {
                var fence = source.FirstOrDefault(s => Mathf.Approximately(s.rect.x, 16) &&
                    Mathf.Approximately(s.rect.y, texture.height - 192 - 16));
                if (!fence) throw new InvalidOperationException("Fence sprite missing from source tileset.");
                var border = new GameObject("Fence boundary").transform;
                border.SetParent(parent, false);
                for (int x = -11; x <= 11; x++)
                {
                    Decoration(border, fence, new Vector2(x, -9.4f), 230);
                    Decoration(border, fence, new Vector2(x, 13.4f), -40);
                }
            }
        }

        static void Decoration(Transform parent, Sprite sprite, Vector2 point, int order)
        {
            var go = new GameObject(sprite.name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = point;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            OcclusionSilhouette.AddMask(renderer);
        }
    }
}
