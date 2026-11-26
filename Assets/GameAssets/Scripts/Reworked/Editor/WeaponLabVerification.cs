using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LittleLich.Reworked.Editor
{
    public static class WeaponLabVerification
    {
        static WeaponLab lab;
        static IEnumerator<float> sequence;
        static double nextStep,watchdog;
        static int checks,errors;
        static readonly List<string> report=new List<string>();
        static UnityEngine.Random.State randomState;
        static bool inputWasEnabled;

        [MenuItem("Little Lich/Weapons/Verify all weapons in Play Mode")]
        public static void Run()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play Mode in WeaponLab first");
            lab=UnityEngine.Object.FindFirstObjectByType<WeaponLab>();if(!lab||!lab.Ready)throw new InvalidOperationException("WeaponLab is not ready");
            if(sequence!=null)throw new InvalidOperationException("Verification already running");
            report.Clear();checks=errors=0;randomState=UnityEngine.Random.state;UnityEngine.Random.InitState(451);
            inputWasEnabled=lab.Session.Player.GetComponent<ArenaPlayerInput>().enabled;lab.Session.Player.GetComponent<ArenaPlayerInput>().enabled=false;
            Application.logMessageReceived+=Log;sequence=Checks();nextStep=Time.time;watchdog=EditorApplication.timeSinceStartup+30;EditorApplication.update+=Tick;
        }
        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup>watchdog)throw new Exception("Simulation did not advance before timeout");
                if(Time.time<nextStep)return;
                if(!EditorApplication.isPlaying)throw new Exception("Play Mode stopped");
                if(!sequence.MoveNext()){Finish("SUCCESS");return;}
                nextStep=Time.time+sequence.Current;watchdog=EditorApplication.timeSinceStartup+30;
            }
            catch(Exception error){report.Add(error.ToString());Finish("FAILED");Debug.LogException(error);}
        }
        static void Check(bool value,string name){if(!value)throw new Exception("FAIL: "+name);checks++;report.Add("PASS: "+name);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.015f;
        static UnitActor[] Prepare(int index)
        {
            lab.Select(index);lab.ResetRoom();lab.Session.Player.Aim(Vector2.right);
            foreach(var unit in lab.Session.Units.ToArray())if(unit.Team==Allegiance.Enemy){lab.Session.Unregister(unit);unit.gameObject.SetActive(false);UnityEngine.Object.Destroy(unit.gameObject);}
            Vector2 start=lab.Session.Player.transform.position;
            return new[]{lab.SpawnEnemy(start+Vector2.right,1000),lab.SpawnEnemy(start+new Vector2(1.6f,.05f),1000),lab.SpawnEnemy(start+new Vector2(2.1f,.1f),1000)};
        }
        static UnitActor Ally(int type)=>lab.Session.Units.First(x=>x&&x.Team==Allegiance.Minion&&x.Definition==lab.Session.MinionTypes[type]);
        static IEnumerator<float> Checks()
        {
            int frame=Time.frameCount;float clock=Time.time;yield return .2f;
            Check(Time.frameCount>frame&&Time.time>clock,"Editor simulation advances");
            Check(lab.Weapons.Length==12&&lab.Weapons.All(x=>x.Primary&&x.Secondary),"12 weapons and 24 attack definitions");
            Check(lab.Weapons.Select(x=>x.Sprite).Distinct().Count()==12&&lab.Weapons.All(x=>AssetDatabase.GetAssetPath(x.Sprite)==WeaponAtlasSource.Path),"12 distinct weapon sprites from MainWeaponAtlas");
            Check(!EditorBuildSettings.scenes.Any(x=>x.path==WeaponLabBuilder.ScenePath),"WeaponLab excluded from Build Settings");

            for(int i=0;i<12;i++)
            {
                var targets=Prepare(i);yield return .08f;
                if(i==3)lab.Session.Player.Vitals.Damage(40);
                float mana=lab.Session.Player.Vitals.Mana,cost=lab.Equipment.PrimaryManaCost;
                lab.Equipment.Melee();
                Check(lab.Equipment.PrimaryRemaining>0&&Near(lab.Session.Player.Vitals.Mana,mana-cost),lab.Weapons[i].DisplayName+": primary attack cost and cooldown");
                float remainingMana=lab.Session.Player.Vitals.Mana;lab.Equipment.Melee();Check(Near(lab.Session.Player.Vitals.Mana,remainingMana),lab.Weapons[i].DisplayName+": primary cooldown blocks repeat");
                yield return .45f;
                Check(targets.Any(x=>x&&x.Vitals.Health<1000),lab.Weapons[i].DisplayName+": primary attack hits actual target");
                if(i==1)Check(targets.All(x=>x.Vitals.Health<1000),"Chain lightning jumps between separate enemies");
                if(i==2)Check(targets.Count(x=>x.Vitals.Health<1000)>=2,"Blood dagger sweep hits multiple enemies");
                if(i==3)Check(lab.Session.Player.Vitals.Health>60,"Runic sword primary thrust steals health");

                targets=Prepare(i);lab.DamageParty();
                var friendly=Ally(1);friendly.transform.position=lab.Session.Player.transform.position+new Vector3(.5f,.5f);
                if(i==7)targets[2].transform.position=lab.Session.Player.transform.position+Vector3.right*3.4f;
                mana=lab.Session.Player.Vitals.Mana;cost=lab.Equipment.SecondaryManaCost;int allies=lab.Session.Summoning.Count,coins=lab.Session.Wallet.Coins;
                Vector2 position=lab.Session.Player.transform.position;
                Check(lab.Equipment.Cast()&&Near(lab.Session.Player.Vitals.Mana,mana-cost),lab.Weapons[i].DisplayName+": secondary attack cost");
                if (i == 3)
                {
                    var mine = UnityEngine.Object.FindFirstObjectByType<ConversionRune>();
                    Check(mine && Vector2.Distance(mine.transform.position, position) < .01f, "Rune mine is planted at the player's feet");
                    targets[0].Body.position = position;
                    targets[0].transform.position = position;
                    Physics2D.SyncTransforms();
                }
                Check(!lab.Equipment.Cast(),lab.Weapons[i].DisplayName+": secondary cooldown blocks repeat");
                if(i==0||i==9)Check(Near(cost,lab.Session.Player.Vitals.MaxMana*.25f),"Quarter-mana cost uses maximum mana");
                if(i==4)Check(lab.Session.Player.Vitals.Health>=89.9f&&friendly.Vitals.Health>=friendly.Vitals.MaxHealth*.899f,"Scepter instantly heals player and minions by 30% max HP");
                if(i==2)Check(lab.Session.Player.Vitals.Health>60,"Weapon thrust steals actual health");
                yield return i==6?3.3f:1;
                if(i==3)
                {
                    Check(lab.Session.Summoning.Count==allies+1&&lab.Session.Units.Count(x=>x&&x.Team==Allegiance.Enemy)==2,"Rune converts enemy to a ghoul and removes enemy from registry");
                    Check(lab.Session.Wallet.Coins==coins&&!lab.Session.Units.Any(x=>x&&x.Corpse),"Conversion does not create a corpse or death reward");
                }
                else if(i!=4)Check(targets.Any(x=>x&&x.Vitals.Health<1000),lab.Weapons[i].DisplayName+": secondary damages actual enemies");
                if(i==1)Check(targets.Count(x=>!x.Vitals.Alive)==1,"Annihilation instantly kills exactly nearest normal enemy");
                if(i==5)Check(targets[0].Vitals.Health<=968,"Scarab volley launches all eight projectiles");
                if(i==6)Check(!UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(x=>x.name=="Orbiting sword"),"Orbit ends after three seconds");
                if(i==7){Check(Vector2.Distance(position,lab.Session.Player.transform.position)>.8f,"Stone sword performs an actual dash");Check(targets[0].Vitals.Health<targets[2].Vitals.Health,"Crater epicenter damage exceeds outer area damage");}
                if(i==8)Check(targets[0].Vitals.Health<=980&&targets[0].Statuses.Poisoned,"Grimoire fires four poisonous balls and applies poison");
                if(i==9)Check(Near(friendly.Vitals.Health,friendly.Vitals.MaxHealth),"Cursed ball heals allies in explosion area");
            }

            var enemies=Prepare(0);lab.Session.Player.Vitals.SpendMana(10);float previous=lab.Session.Player.Vitals.Mana;yield return .6f;
            Check(lab.Session.Player.Vitals.Mana>previous+1,"Crystal increases actual mana regeneration");
            lab.Select(1);Check(Near(lab.Session.Player.Vitals.MaxMana,67.5f),"Mage staff increases maximum mana by 50%");
            lab.Refill();lab.Select(0);lab.Select(1);Check(lab.Session.Player.Vitals.Mana<=45.01f,"Swapping capacity bonus cannot refill mana");
            lab.Select(2);Check(Near(lab.Session.Player.Vitals.MaxMana,45)&&Near(lab.Session.Player.Vitals.ManaRegenBonus,0),"Unequipping staff removes mana passives");

            enemies=Prepare(2);var skeleton=Ally(1);var zombie=Ally(0);skeleton.Vitals.Damage(5);zombie.Vitals.Damage(5);
            float before=skeleton.Vitals.Health;WeaponCombatRules.Deal(skeleton,enemies[0],10);Check(Near(skeleton.Vitals.Health,before+2),"Blood dagger gives skeletons 20% lifesteal");
            before=zombie.Vitals.Health;WeaponCombatRules.Deal(zombie,enemies[0],10);Check(Near(zombie.Vitals.Health,before),"Blood dagger does not give zombies lifesteal");
            lab.Select(3);before=zombie.Vitals.Health;WeaponCombatRules.Deal(zombie,enemies[0],10);Check(Near(zombie.Vitals.Health,before+2),"Runic sword grants lifesteal to other minion types");
            lab.Select(0);before=skeleton.Vitals.Health;WeaponCombatRules.Deal(skeleton,enemies[0],1);Check(Near(skeleton.Vitals.Health,before),"Lifesteal passive disappears on weapon swap");

            enemies=Prepare(4);zombie=Ally(0);zombie.Vitals.Damage(5);before=zombie.Vitals.Health;yield return 1.1f;
            Check(zombie.Vitals.Health>before+.19f,"Scepter regenerates minion HP over time");lab.Select(0);before=zombie.Vitals.Health;yield return .4f;
            Check(Near(zombie.Vitals.Health,before),"Scepter regeneration stops on unequip");

            enemies=Prepare(6);zombie=Ally(0);before=enemies[0].Vitals.Health;WeaponCombatRules.Deal(zombie,enemies[0],10);
            Check(Near(before-enemies[0].Vitals.Health,15),"Arthur sword increases minion damage by 50%");
            // Let the new windup/strike finish before measuring the interval to the second hit.
            zombie.transform.position=lab.Session.Player.transform.position+new Vector3(.3f,0);zombie.GetComponent<UnitBrain>().enabled=true;yield return .4f;
            before=enemies[0].Vitals.Health;yield return .95f;Check(Near(enemies[0].Vitals.Health,before),"Arthur passive delays minion next attack");
            yield return .6f;Check(enemies[0].Vitals.Health<before,"Minion attacks again after increased interval");zombie.GetComponent<UnitBrain>().enabled=false;

            enemies=Prepare(7);zombie=Ally(0);
            for(int i=0;i<100&&enemies[0].Statuses.DamageTakenMultiplier==1;i++)WeaponCombatRules.Deal(zombie,enemies[0],.1f);
            Check(enemies[0].Statuses.DamageTakenMultiplier>1,"Stone sword minion attacks can break armor");before=enemies[0].Vitals.Health;WeaponCombatRules.Deal(zombie,enemies[0],10);
            Check(Near(before-enemies[0].Vitals.Health,13),"Armor break increases incoming damage by 30%");

            enemies=Prepare(8);Check(Near(lab.Session.Summoning.ManaCost(lab.Session.MinionTypes[0]),3.75f),"Grimoire reduces summon mana cost by 25%");
            var corpse=lab.SpawnEnemy(lab.Session.Player.transform.position+Vector3.up,1);corpse.Vitals.Damage(2);previous=lab.Session.Player.Vitals.Mana;
            Check(lab.Session.Summoning.Summon(0)&&Near(previous-lab.Session.Player.Vitals.Mana,3.75f),"Summoning spends discounted mana and still requires a corpse");

            enemies=Prepare(9);zombie=Ally(0);float speed=enemies[0].Speed;WeaponCombatRules.Deal(zombie,enemies[0],1);Check(Near(enemies[0].Speed,speed*.5f),"Scary staff zombie attacks halve enemy speed");
            enemies=Prepare(10);before=lab.Session.Player.Vitals.Health;lab.Session.Player.Vitals.Damage(20);Check(Near(before-lab.Session.Player.Vitals.Health,14),"Metal staff reduces player incoming damage by 30%");
            enemies=Prepare(11);zombie=Ally(0);before=zombie.Vitals.Health;zombie.Vitals.Damage(8);Check(Near(before-zombie.Vitals.Health,6),"Obsidian staff reduces minion incoming damage by 25%");
            before=lab.Session.Player.Vitals.Health;lab.Session.Player.Vitals.Damage(10);Check(Near(before-lab.Session.Player.Vitals.Health,10),"Obsidian protection does not apply to player");

            enemies=Prepare(4);for(int i=0;i<6;i++)enemies[0].Statuses.AddBird(lab.Session.Player,1,6);Check(enemies[0].Statuses.BirdStacks==3,"Golden birds are capped at three per target");
            before=enemies[0].Vitals.Health;yield return 1.1f;Check(before-enemies[0].Vitals.Health>=3,"Stacked golden birds deal periodic damage");
            enemies=Prepare(8);enemies[0].Statuses.Poison(lab.Session.Player,2,4);before=enemies[0].Vitals.Health;yield return 4.2f;
            Check(Near(before-enemies[0].Vitals.Health,8),"Poison delivers all four damage ticks including final duration boundary");
            before=enemies[0].Vitals.Health;yield return .5f;Check(Near(before,enemies[0].Vitals.Health),"Expired poison stops dealing damage");

            enemies=Prepare(3);while(lab.Session.Summoning.Count<lab.Session.Summoning.Capacity)lab.SpawnAlly(0,new Vector2(-3,-4));
            previous=lab.Session.Player.Vitals.Mana;Check(!lab.Equipment.Cast()&&Near(previous,lab.Session.Player.Vitals.Mana),"Full army prevents conversion without spending mana");
            enemies=Prepare(1);enemies[0].CanBeAnnihilated=false;previous=lab.Session.Player.Vitals.Mana;Check(!lab.Equipment.Cast()&&Near(previous,lab.Session.Player.Vitals.Mana),"Protected enemy cannot be annihilated or consume mana");

            enemies=Prepare(0);lab.Equipment.Cast();lab.Select(1);previous=lab.Session.Player.Vitals.Mana;Check(!lab.Equipment.Cast()&&Near(previous,lab.Session.Player.Vitals.Mana),"Weapon swap cannot bypass secondary cooldown");
            enemies=Prepare(6);lab.Equipment.Cast();yield return .1f;lab.Select(0);yield return .1f;
            Check(!UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(x=>x.name=="Orbiting sword"),"Unequipping Arthur sword cancels active orbit");
            enemies=Prepare(5);lab.Equipment.Cast();lab.Select(0);yield return .8f;
            Check(enemies[0].Vitals.Health>=996,"Unequipping cursed wand cancels unfinished volley");
            Check(errors==0,"No runtime errors during weapon verification");
        }
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){errors++;report.Add("LOG: "+message);}}
        static void Finish(string status)
        {
            EditorApplication.update-=Tick;Application.logMessageReceived-=Log;sequence?.Dispose();sequence=null;UnityEngine.Random.state=randomState;
            if(lab){lab.ResetRoom();lab.Session.Player.GetComponent<ArenaPlayerInput>().enabled=inputWasEnabled;}
            Directory.CreateDirectory("Documentation/Reworked");File.WriteAllText("Documentation/Reworked/weapon-verification.txt",status+" — "+checks+" checks\n"+string.Join("\n",report));
        }
    }
}
