using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LittleLich.Reworked.Editor
{
    public static class WeaponAtlasSource
    {
        public const string Path="Assets/GameAssets/Reworked/GFX/Sprites/Weapons/MainWeaponAtlas.png";
        public static void Validate()
        {
            var sprites=AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Sprite>().ToArray();
            var expected=new[]{"Weap_oskolokManaKristala","Weap_PosohCharodea","Weap_ZatochkaInBloodStone","Weap_RuneSword","Weap_AncientScepter","Weap_CursedWand","Weap_KingArturSword","Weap_SwordInStone","Weap_BookOfDeads","Weap_ScaryCane","Weap_HolyGrail","Weap_CusedGrail"};
            if(expected.Any(name=>!sprites.Any(sprite=>sprite.name==name&&sprite.rect.width==16&&sprite.rect.height==16)))
                throw new InvalidOperationException("MainWeaponAtlas is missing an expected 16x16 weapon sprite. Existing atlas metadata was not modified.");
        }
    }
}
