using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LittleLich.Reworked.Editor
{
    public static class WeaponContentBuilder
    {
        public const string Root="Assets/GameAssets/Reworked/Weapons/Arsenal";
        public static StaffDefinition[] Build()
        {
            Directory.CreateDirectory(Root+"/Attacks");AssetDatabase.Refresh();WeaponAtlasSource.Validate();
            var atlas=AssetDatabase.LoadAllAssetsAtPath(WeaponAtlasSource.Path).OfType<Sprite>().ToDictionary(x=>x.name);
            var fire=AssetDatabase.LoadAllAssetsAtPath("Assets/GameAssets/Reworked/GFX/Sprites/Weapons/Projectiles.png").OfType<Sprite>().First(x=>x.name=="fireBall1");
            var death=AssetDatabase.LoadAllAssetsAtPath("Assets/GameAssets/Reworked/GFX/Sprites/Weapons/Projectiles.png").OfType<Sprite>().First(x=>x.name=="deathBall1");
            var blue=new Color(.35f,.8f,1);var red=new Color(1,.25f,.3f);var purple=new Color(.7f,.4f,1);var gold=new Color(1,.8f,.3f);var green=new Color(.5f,1,.3f);
            var weapons=new StaffDefinition[12];
            weapons[0]=Weapon("CrystalShard","Осколок кристалла","Weap_oskolokManaKristala",atlas,
                Attack("CrystalStrike","Удар",WeaponAttackKind.Strike,3,.45f,2),Attack("CrystalLightning","Разряд молнии",WeaponAttackKind.Lightning,18,2,9,0,.25f,blue),
                "1: слабый удар (3 урона).\n2: молния в ближайшего врага (18 урона); 25% максимума маны.\n\nПассивка: +1 маны/с.");weapons[0].Passives.ManaRegenBonus=1;
            var chain=Attack("MageChain","Цепная молния",WeaponAttackKind.ChainLightning,4,.75f,9,1,0,blue);chain.Count=4;
            weapons[1]=Weapon("MageStaff","Посох мага","Weap_PosohCharodea",atlas,chain,Attack("MageAnnihilation","Аннигиляция",WeaponAttackKind.Annihilate,0,8,9,30,0,blue),
                "1: цепная молния до 4 целей (4 урона); 1 маны.\n2: мгновенное убийство обычного врага; 30 маны.\n\nПассивки: +2 маны/с, +50% максимума маны.");weapons[1].Passives.ManaRegenBonus=2;weapons[1].Passives.MaxManaMultiplier=1.5f;
            var bloodThrust=Attack("BloodThrust","Кровавый укол",WeaponAttackKind.LifeStealThrust,10,2,2,8,0,red);bloodThrust.LifeSteal=.5f;
            weapons[2]=Weapon("BloodDagger","Кинжал крови","Weap_ZatochkaInBloodStone",atlas,Attack("BloodSweep","Размашистый удар",WeaponAttackKind.Sweep,3,.5f,2,0,0,red),bloodThrust,
                "1: слабый удар по области спереди (3 урона).\n2: укол (10 урона), вампиризм 50%; 8 маны.\n\nПассивка: скелеты получают 20% вампиризма.");weapons[2].Passives.SkeletonLifeSteal=.2f;
            var runeThrust=Attack("RuneThrust","Укол с вампиризмом",WeaponAttackKind.LifeStealThrust,7,.6f,2,0,0,purple);runeThrust.LifeSteal=.3f;
            var rune=Attack("RuneConversion","Руна обращения",WeaponAttackKind.ConversionRune,0,8,8,25,0,purple);rune.Duration=6;rune.Radius=1;
            weapons[3]=Weapon("RuneSword","Рунный меч","Weap_RuneSword",atlas,runeThrust,rune,
                "1: укол (7 урона), вампиризм 30%.\n2: руна-мина под ногами превращает наступившего врага в гуля; 25 маны. Время жизни задаётся Duration атаки. Учитывает лимит армии.\n\nПассивка: все миньоны получают 20% вампиризма.");weapons[3].Passives.MinionLifeSteal=.2f;
            var bird=Attack("GoldenBird","Золотая птичка",WeaponAttackKind.GoldenBird,2,.4f,9,1);bird.Duration=6;
            weapons[4]=Weapon("AncientScepter","Древний скипитр","Weap_AncientScepter",atlas,bird,Attack("ArmyHeal","Исцеление армии",WeaponAttackKind.HealArmy,0,7,20,15,0,gold),
                "1: золотая птичка (2 урона); 1 маны. До 3 птичек на враге, по 1 урона/с в течение 6 с.\n2: +30% максимального HP игроку и всем миньонам; 15 маны.\n\nПассивка: миньоны восстанавливают 1% HP/с.");weapons[4].Passives.MinionRegenFraction=.01f;
            var scarabVolley=Attack("ScarabVolley","Рой скарабеев",WeaponAttackKind.ScarabVolley,4,4,9,15);scarabVolley.Count=8;scarabVolley.ProjectileSpeed=16;
            weapons[5]=Weapon("CursedWand","Проклятая палочка","Weap_CursedWand",atlas,Attack("Scarab","Скарабей",WeaponAttackKind.Scarab,4,.5f,9),scarabVolley,
                "1: скарабей в ближайшую цель (4 урона).\n2: 8 быстрых скарабеев (по 4 урона); 15 маны.\n\nПассивка: +1 маны/с.");weapons[5].Passives.ManaRegenBonus=1;
            var orbit=Attack("ArthurOrbit","Вращение меча",WeaponAttackKind.OrbitSword,7,7,3,15);orbit.Duration=3;orbit.Radius=1.6f;
            weapons[6]=Weapon("ArthurSword","Меч Артура","Weap_KingArturSword",atlas,Attack("ArthurStrike","Тяжёлый удар",WeaponAttackKind.Strike,20,1.3f,2),orbit,
                "1: сильный медленный удар (20 урона).\n2: меч вращается 3 с; 7 урона за контакт с интервалом 0,25 с; 15 маны.\n\nПассивка: +50% урона миньонам, интервал их атак +40%.");weapons[6].Passives.MinionDamageMultiplier=1.5f;weapons[6].Passives.MinionAttackIntervalMultiplier=1.4f;
            var crater=Attack("StoneCrater","Деш и кратер",WeaponAttackKind.DashCrater,6,5,2,18);crater.Radius=2.5f;
            weapons[7]=Weapon("StoneSword","Меч в камне","Weap_SwordInStone",atlas,Attack("StoneStrike","Сокрушающий удар",WeaponAttackKind.Strike,28,2,2),crater,
                "1: очень медленный удар (28 урона).\n2: короткий деш и кратер: 6 урона по области, 24 в эпицентре; 18 маны.\n\nПассивка: атаки миньонов с шансом 20% ослабляют броню (+30% входящего урона на 4 с).");weapons[7].Passives.ArmorBreakChance=.2f;
            var poison=Attack("PoisonBall","Ядовитый фаербол",WeaponAttackKind.PoisonBall,5,.7f,10,1,0,green);poison.ProjectileSprite=fire;
            var poisonVolley=Attack("PoisonVolley","Ядовитый залп",WeaponAttackKind.PoisonVolley,5,4,10,12,0,green);poisonVolley.Count=4;poisonVolley.ProjectileSpeed=16;poisonVolley.ProjectileSprite=fire;
            weapons[8]=Weapon("DeadGrimoire","Гримуар мёртвых","Weap_BookOfDeads",atlas,poison,poisonVolley,
                "1: ядовитый фаербол (5 урона + яд 2/с на 4 с); 1 маны.\n2: 4 быстрых ядовитых фаербола перед собой; 12 маны.\n\nПассивка: призыв расходует на 25% меньше маны. Трупы не дешевеют.");weapons[8].Passives.SummonDiscount=.25f;
            var cursed=Attack("CursedBall","Курседбол",WeaponAttackKind.CursedBall,30,4,10,0,.25f,new Color(1,.5f,1));cursed.Radius=2;cursed.ProjectileSprite=death;
            weapons[9]=Weapon("ScaryStaff","Стрёмный посох","Weap_ScaryCane",atlas,Attack("ScaryStrike","Удар",WeaponAttackKind.Strike,3,.4f,2),cursed,
                "1: слабый удар (3 урона).\n2: курседбол (30 урона врагам и 30 лечения союзникам); 25% максимума маны.\n\nПассивка: зомби замедляют врагов на 50% на 3 с.");weapons[9].Passives.ZombieSlow=true;
            weapons[10]=Weapon("MetalStaff","Посох металла","Weap_HolyGrail",atlas,Attack("MetalStrike","Металлический удар",WeaponAttackKind.Strike,10,.75f,2),Attack("MetalPipe","Металлическая труба",WeaponAttackKind.MetalPipe,18,3,9,8),
                "1: удар среднего урона (10).\n2: труба в ближайшего врага (18 урона и отталкивание); 8 маны.\n\nПассивка: игрок получает на 30% меньше урона.");weapons[10].Passives.PlayerDamageReduction=.3f;
            var spikes=Attack("ObsidianRing","Кольцо шипов",WeaponAttackKind.ObsidianRing,12,4,3,15,0,purple);spikes.Radius=3;
            weapons[11]=Weapon("ObsidianStaff","Посох обсидиана","Weap_CusedGrail",atlas,Attack("ObsidianBolt","Обсидиановый шип",WeaponAttackKind.ObsidianBolt,9,.7f,9),spikes,
                "1: шип в ближайшего противника (9 урона).\n2: шипы вокруг игрока (12 урона); 15 маны.\n\nПассивка: миньоны получают на 25% меньше урона.");weapons[11].Passives.MinionDamageReduction=.25f;
            foreach(var weapon in weapons){EditorUtility.SetDirty(weapon);EditorUtility.SetDirty(weapon.Primary);EditorUtility.SetDirty(weapon.Secondary);}
            AssetDatabase.SaveAssets();return weapons;
        }
        static WeaponAttackDefinition Attack(string id,string name,WeaponAttackKind kind,float damage,float cooldown,float range,float mana=0,float fraction=0,Color? color=null)
        {
            var attack=Asset<WeaponAttackDefinition>(Root+"/Attacks/"+id+".asset");attack.DisplayName=name;attack.Kind=kind;attack.Damage=damage;attack.Cooldown=cooldown;attack.Range=range;attack.ManaCost=mana;attack.MaxManaCostFraction=fraction;attack.Count=1;attack.Radius=2;attack.Duration=3;attack.LifeSteal=0;attack.ProjectileSpeed=10;attack.ProjectileSprite=null;attack.Tint=color??Color.white;return attack;
        }
        static StaffDefinition Weapon(string id,string name,string spriteName,System.Collections.Generic.Dictionary<string,Sprite> atlas,WeaponAttackDefinition primary,WeaponAttackDefinition secondary,string description)
        {
            var weapon=Asset<StaffDefinition>(Root+"/"+id+".asset");weapon.Id=id;weapon.DisplayName=name;weapon.Sprite=atlas[spriteName];weapon.Primary=primary;weapon.Secondary=secondary;weapon.Description=description;weapon.Passives=new WeaponPassiveParameters();weapon.Price=15;return weapon;
        }
        static T Asset<T>(string path)where T:ScriptableObject{var asset=AssetDatabase.LoadAssetAtPath<T>(path);if(!asset){asset=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(asset,path);}return asset;}
    }
}
