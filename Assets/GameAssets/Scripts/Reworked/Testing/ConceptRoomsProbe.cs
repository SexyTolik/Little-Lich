#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace LittleLich.Reworked
{
    public sealed class ConceptRoomsProbe:MonoBehaviour
    {
        const string Key="LittleLich.Reworked.Profile",Folder="Documentation/Reworked/ConceptRooms";
        string original;readonly List<string> report=new();int checks,errors;ArenaSession s;
        public void Run(){original=PlayerPrefs.GetString(Key);DontDestroyOnLoad(gameObject);Application.logMessageReceived+=Log;StartCoroutine(Guard());}
        void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception){errors++;report.Add("LOG "+text);}}
        void Check(bool value,string name){File.WriteAllText("Temp/concept-rooms-live.txt",name);if(!value)throw new Exception(name);checks++;report.Add("PASS "+name);}
        IEnumerator Guard()
        {
            Directory.CreateDirectory(Folder);var tests=Tests();while(true){object next=null;bool more;try{more=tests.MoveNext();if(more)next=tests.Current;}catch(Exception e){report.Add("FAIL "+e);break;}if(!more)break;yield return next;}
            Application.logMessageReceived-=Log;RunLaunch.ReplayTutorial=RunLaunch.ReturningFromReplay=false;
            if(original.Length==0)PlayerPrefs.DeleteKey(Key);else PlayerPrefs.SetString(Key,original);PlayerPrefs.Save();
            File.WriteAllLines(Folder+"/verification.txt",report.Prepend("CHECKS "+checks));
        }
        void Freeze()
        {
            s.Waves.StopAllCoroutines();s.Shadow.LeaveRoom();s.Rooms.HideExit();s.SetPhase(ArenaPhase.Intermission);Time.timeScale=1;
            s.Player.GetComponent<ArenaPlayerInput>().enabled=false;
            foreach(var u in s.Units.Where(x=>x&&x!=s.Player).ToArray()){s.Unregister(u);u.gameObject.SetActive(false);Destroy(u.gameObject);}
            s.Player.Vitals.Initialize(10000,100);s.Player.Move(Vector2.zero);s.Run.Clear();
        }
        RoomEnvironment Load(RoomTheme theme)
        {
            Freeze();s.Rooms.LoadRoom(s.Balance.Rooms.First(x=>x.Environment.Balance.Theme==theme));Physics2D.SyncTransforms();return s.Rooms.Current.Environment;
        }
        UnitActor Spawn(Allegiance team,Vector2 position)
        {
            var definition=team==Allegiance.Minion?s.Balance.StarterMinion:s.Balance.Enemies.First(x=>x.Unit.Id=="VillagerData").Unit;
            var unit=s.Spawn(definition,position,team);unit.GetComponent<UnitBrain>().enabled=false;unit.Move(Vector2.zero);return unit;
        }
        void At(UnitActor unit,Vector2 point){unit.Move(Vector2.zero);unit.Body.position=point;unit.transform.position=point;Physics2D.SyncTransforms();}
        bool Reachable(Vector2 start,Vector2 end)
        {
            var point=start;for(int i=0;i<220;i++){if(Vector2.Distance(point,end)<.7f)return true;var d=s.Navigation.Direction(point,end);if(d.sqrMagnitude<.0001f)return false;point+=d*.24f;}return false;
        }
        IEnumerator Tests()
        {
            RunLaunch.ReplayTutorial=RunLaunch.ReturningFromReplay=false;new PlayerProfile{Version=PlayerProfile.CurrentVersion,TutorialCompleted=true}.Save();
            SceneManager.LoadScene("ReworkedArena");yield return new WaitUntil(()=>FindFirstObjectByType<ArenaSession>()?.Rooms?.Current!=null);yield return new WaitForSecondsRealtime(.3f);s=FindFirstObjectByType<ArenaSession>();Freeze();
            Check(s.Balance.Rooms.Length==Enum.GetValues(typeof(RoomTheme)).Length,"all authored room themes are included in the room pool");
            var hud=FindFirstObjectByType<ArenaHud>();hud.Canvas.enabled=false;var camera=Camera.main;camera.GetComponent<ArenaCamera>().enabled=false;camera.orthographicSize=14;camera.transform.position=new Vector3(0,2,-10);
            foreach(var prefab in s.Balance.Rooms)
            {
                var e=Load(prefab.Environment.Balance.Theme);yield return new WaitForSecondsRealtime(.2f);
                Check(e.Balance&&e.Areas!=null&&e.Props!=null,prefab.name+" has authored mechanics and balance");
                Check(Reachable(s.Rooms.Current.Arrival.position,s.Rooms.Current.PortalPoint.position),prefab.name+" arrival can reach portal");
                foreach(var entry in s.Rooms.Current.EnemyEntries)Check(Reachable(s.Rooms.Current.Arrival.position,entry.position),prefab.name+" entry reachable: "+entry.name);
                ScreenCapture.CaptureScreenshot(Folder+"/"+e.Balance.Theme+".png");yield return new WaitForSecondsRealtime(.1f);
            }
            // Repeated requests return the same instance, with breakables restored.
            var room=Load(RoomTheme.AbandonedFortress);var prop=room.Props[0];At(s.Player,prop.ClosestPoint(s.Player.transform.position)+Vector2.down*.1f);
            float hp=prop.Health;Check(!prop.Damage(s.Player,999,false)&&prop.Health==hp,"ranged damage cannot break walls");
            Check(prop.Damage(s.Player,999,true)&&prop.Broken&&!prop.Blocker.enabled,"melee breaks wall and releases its collider");
            var originalRoom=s.Rooms.Current;room=Load(RoomTheme.AbandonedFortress);Check(s.Rooms.Current==originalRoom&&!room.Props[0].Broken&&room.Props[0].Blocker.enabled,"pooled room restores broken walls and navigation blockers");
            room=Load(RoomTheme.CursedSwamp);var water=room.Areas.First(x=>x.Kind==RoomAreaKind.Water);var ally=Spawn(Allegiance.Minion,water.transform.position);var enemy=Spawn(Allegiance.Enemy,water.transform.position);At(s.Player,water.transform.position);
            yield return new WaitForSecondsRealtime(.25f);Check(Mathf.Approximately(s.Player.EnvironmentSpeed,room.Balance.WaterSpeed)&&Mathf.Approximately(ally.EnvironmentSpeed,room.Balance.WaterSpeed)&&Mathf.Approximately(enemy.EnvironmentSpeed,room.Balance.WaterSpeed),"water slows player, minion and enemy equally");
            At(s.Player,new Vector2(0,-6));yield return new WaitForSecondsRealtime(.25f);Check(s.Player.EnvironmentSpeed==1,"water slow ends outside water");
            room=Load(RoomTheme.InfectedFields);var grass=room.Areas.First(x=>x.Kind==RoomAreaKind.Cover);enemy=Spawn(Allegiance.Enemy,grass.transform.position);At(s.Player,new Vector2(0,-6));yield return new WaitForSecondsRealtime(.25f);
            Check(!room.Visible(s.Player,enemy)&&enemy.Graphics.color.a==0,"grass hides enemy visually and from targeting");enemy.Reveal();yield return new WaitForSecondsRealtime(.25f);Check(room.Visible(s.Player,enemy)&&enemy.Graphics.color.a>.9f,"attacking reveals a concealed unit");
            ally=Spawn(Allegiance.Minion,grass.transform.position);yield return new WaitForSecondsRealtime(.25f);Check(ally.Graphics.color.a>.3f&&ally.Graphics.color.a<.6f,"concealed allied minion remains visible to player");
            enemy.Vitals.Kill();Check(enemy.Graphics.color.a>.9f,"death restores hidden sprite so the corpse remains readable");
            room=Load(RoomTheme.SanctuaryRuins);At(s.Player,new Vector2(0,2));s.Player.Vitals.SpendMana(50);s.SetPhase(ArenaPhase.Combat);ally=Spawn(Allegiance.Minion,new Vector2(2,0));yield return new WaitForSecondsRealtime(.25f);
            Check(ally.EnvironmentDamage==room.Balance.ArmyDamageMultiplier&&s.Player.Vitals.Mana>50,"nearby crystal grants army damage and mana");At(s.Player,new Vector2(0,-6));yield return new WaitForSecondsRealtime(.25f);Check(ally.EnvironmentDamage==1,"crystal bonus ends when lich leaves radius");
            s.SetPhase(ArenaPhase.Intermission);At(s.Player,new Vector2(0,2));yield return new WaitForSecondsRealtime(.25f);Check(ally.EnvironmentDamage==room.Balance.ArmyDamageMultiplier,"proximity bonus remains active between fights while lich is nearby");
            room=Load(RoomTheme.CorruptedFields);s.Waves.ResetProgress();s.SetPhase(ArenaPhase.Combat);s.Waves.RecheckCompletion();Check(s.Phase==ArenaPhase.Combat&&room.BlocksExit,"living corruption source blocks a cleared room exit");
            yield return new WaitForSecondsRealtime(.2f);Check(room.Corruption.enabled&&room.CorruptionRadius>=room.Balance.CorruptionStartRadius,"corruption has a visible spreading radius");
            var objective=room.Objective;At(s.Player,new Vector2(0,-2));var lightning=s.Balance.Weapons.SelectMany(w=>new[]{w.Primary,w.Secondary}).First(a=>a&&a.Kind==WeaponAttackKind.Lightning);
            var executor=s.Player.GetComponent<WeaponAttackExecutor>();executor.Initialize(s.Player);Check(executor.CanExecute(lightning),"targeted magic can target source with no living enemy");float sourceHP=objective.Health;executor.Execute(lightning);Check(objective.Health<sourceHP,"lightning damages the mandatory source");
            ally=Spawn(Allegiance.Minion,new Vector2(3,1));ally.GetComponent<UnitBrain>().enabled=true;sourceHP=objective.Health;yield return new WaitForSeconds(4);Check(objective.Health<sourceHP,"minion closes distance and attacks source after enemies are gone");ally.GetComponent<UnitBrain>().enabled=false;
            At(s.Player,new Vector2(0,1.8f));At(ally,new Vector2(-.8f,1));enemy=Spawn(Allegiance.Enemy,new Vector2(.8f,1));s.Waves.RegisterRoomEnemy();float playerHP=s.Player.Vitals.Health,allyHP=ally.Vitals.Health,enemyHP=enemy.Vitals.Health;
            yield return new WaitForSeconds(.4f);Check(s.Player.Vitals.Health<playerHP&&ally.Vitals.Health<allyHP&&enemy.Vitals.Health<enemyHP,"active corruption damages all three allegiances");enemy.Vitals.Kill();
            room.Objective.Damage(s.Player,999,false);Check(!room.BlocksExit&&!room.Corruption.enabled&&s.Shadow.State==ArenaShop.Stage.Open,"destroying source clears hazard and opens room reward");
            room=Load(RoomTheme.DesecratedCemetery);s.Waves.ResetProgress();s.SetPhase(ArenaPhase.Combat);s.Waves.RecheckCompletion();Check(room.RemainingReinforcements>0&&s.Phase==ArenaPhase.Combat,"altar reserves reinforcements before normal clear");
            yield return new WaitForSeconds(room.Balance.SpawnInterval+.25f);Check(s.Waves.Alive==1&&room.RemainingReinforcements==room.Balance.ExtraEnemies-1,"altar spawns a counted enemy from a finite budget");
            enemy=s.Units.First(x=>x&&x.Team==Allegiance.Enemy);enemy.Vitals.Kill();Check(enemy.Corpse&&s.Waves.Alive==0,"altar enemy leaves a summonable corpse and decrements wave count");
            room=Load(RoomTheme.RuinedManor);var manor=s.Rooms.Current.Obstacles.First(o=>o.name.StartsWith("RmManor",StringComparison.Ordinal)).bounds;
            var outsideLeft=new Vector2(manor.min.x-1,manor.center.y);var outsideRight=new Vector2(manor.max.x+1,manor.center.y);
            enemy=Spawn(Allegiance.Enemy,outsideLeft);At(s.Player,outsideRight);Check(!room.Visible(enemy,s.Player),"visible manor building blocks enemy sight");
            At(s.Player,outsideLeft+Vector2.up*.65f);var brain=enemy.GetComponent<UnitBrain>();brain.enabled=true;yield return new WaitForSeconds(.35f);At(s.Player,outsideRight);yield return new WaitForSeconds(.35f);Check(brain.Searching&&brain.LastKnownPosition.x<manor.min.x,"manor enemy searches last seen position instead of tracking through building");brain.enabled=false;
            Freeze();s.Waves.ResetProgress();s.Rooms.LoadRoom();var previous=s.Rooms.Current.Environment.Balance.Theme;
            for(int i=0;i<12;i++){s.Rooms.LoadRoom();Check(s.Rooms.Current.Environment.Balance.FirstRoom<=1,"room selection respects unlock threshold");}
            // Force a late room count to check non-repetition across the full pool.
            typeof(WaveDirector).GetField("<Wave>k__BackingField",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(s.Waves,12);
            for(int i=0;i<25;i++){s.Rooms.LoadRoom();var theme=s.Rooms.Current.Environment.Balance.Theme;Check(theme!=previous,"room selection avoids immediate repeat");previous=theme;}
            Check(errors==0,"no runtime exceptions");report.Add("SUCCESS");
        }
    }
}
#endif
