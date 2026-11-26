using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LittleLich.Reworked.Editor
{
    public static class ReworkVerification
    {
        [MenuItem("Little Lich/Reworked/Validate remake content")]
        public static void Run()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(ReworkArenaBuilder.Root + "/Balance/GameBalance.asset");
            Check(balance && balance.StarterWeapon && balance.StarterMinion, "Missing default loadout");
            Check(balance.Weapons.Contains(balance.StarterWeapon) &&
                balance.Weapons.All(weapon => weapon && weapon.Sprite && (weapon.Secondary || weapon.Spell)), "Invalid weapon catalog");
            Check(balance.Weapons.Select(weapon => weapon.Id).Distinct().Count() == balance.Weapons.Length, "Duplicate weapon IDs");
            Check(balance.Minions.Any(entry => entry.Unit == balance.StarterMinion), "Starter minion must be in the catalog");
            Check(balance.Enemies.Any(entry => entry.FirstWave == 1), "Wave one needs at least one enemy");
            Check(balance.Enemies.Select(entry => entry.Unit).Concat(balance.Minions.Select(entry => entry.Unit))
                .All(unit => unit && unit.Prefab && unit.Prefab.GetComponent<UnitActor>()), "Invalid unit catalog");
            Check(balance.Weapons.Length + balance.Minions.Length > 3, "Wheel needs eligible rewards with a full loadout");

            foreach (string prefab in new[] { "ArenaHud", "TouchControls", "ShadowWheel", "MinionReward", "Defeat", "Pause",
                "MainMenu", "Bestiary", "LoadoutShop", "Settings", "CatalogCard", "LoadoutCard" })
                Check(AssetDatabase.LoadAssetAtPath<GameObject>(ReworkArenaBuilder.Root + "/UI/Prefabs/" + prefab + ".prefab"),
                    "Missing UI prefab: " + prefab);

            Debug.Log("Little Lich remake content validation passed.");
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
