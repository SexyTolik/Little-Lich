#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace LittleLich.Reworked
{
    public sealed class CemeteryArtProbe:MonoBehaviour
    {
        const string Key="LittleLich.Reworked.Profile",Folder="Documentation/Reworked/CemeteryArt";
        string original;readonly List<string> report=new();ArenaSession s;
        public void Run(){original=PlayerPrefs.GetString(Key);DontDestroyOnLoad(gameObject);StartCoroutine(Guard());}
        IEnumerator Guard()
        {
            Directory.CreateDirectory(Folder);var work=Preview();while(true){bool more=false;object next=null;try{more=work.MoveNext();if(more)next=work.Current;}catch(Exception e){report.Add("FAIL "+e);break;}if(!more)break;yield return next;}
            if(original.Length==0)PlayerPrefs.DeleteKey(Key);else PlayerPrefs.SetString(Key,original);PlayerPrefs.Save();File.WriteAllLines(Folder+"/review.txt",report);
        }
        bool Route(Vector2 start,Vector2 end)
        {for(int i=0;i<240;i++){if(Vector2.Distance(start,end)<.65f)return true;var d=s.Navigation.Direction(start,end);if(d.sqrMagnitude<.001f)return false;start+=d*.24f;}return false;}
        IEnumerator Preview()
        {
            RunLaunch.ReplayTutorial=RunLaunch.ReturningFromReplay=false;new PlayerProfile{Version=PlayerProfile.CurrentVersion,TutorialCompleted=true}.Save();
            SceneManager.LoadScene("ReworkedArena");yield return new WaitUntil(()=>FindFirstObjectByType<ArenaSession>()?.Rooms?.Current!=null);yield return new WaitForSecondsRealtime(.3f);
            s=FindFirstObjectByType<ArenaSession>();s.Waves.ResetProgress();s.Shadow.LeaveRoom();s.Rooms.HideExit();s.SetPhase(ArenaPhase.Intermission);s.Notify(string.Empty);
            typeof(WaveDirector).GetField("<Wave>k__BackingField",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(s.Waves,5);
            foreach(var u in s.Units.Where(u=>u&&u!=s.Player).ToArray()){s.Unregister(u);u.gameObject.SetActive(false);Destroy(u.gameObject);}
            s.Player.GetComponent<ArenaPlayerInput>().enabled=false;s.Rooms.LoadRoom(s.Balance.Rooms.First(r=>r.Environment.Balance.Theme==RoomTheme.DesecratedCemetery));yield return null;
            var room=s.Rooms.Current;report.Add("Gravestones: "+room.GetComponentsInChildren<SpriteRenderer>().Count(r=>r.name.StartsWith("Gravestone")));
            report.Add((Route(room.Arrival.position,room.PortalPoint.position)?"PASS ":"FAIL ")+"Arrival to portal");
            foreach(var entry in room.EnemyEntries)report.Add((Route(room.Arrival.position,entry.position)?"PASS ":"FAIL ")+entry.name);
            report.Add((room.Environment.Altar&&room.Environment.RemainingReinforcements>0?"PASS ":"FAIL ")+"Altar mechanics preserved");
            for(int i=0;i<2;i++){var u=s.Spawn(s.Balance.StarterMinion,new Vector2(i==0?-1:1,-3),Allegiance.Minion);u.GetComponent<UnitBrain>().enabled=false;}
            s.Player.Body.position=new Vector2(0,-1.5f);s.Player.transform.position=s.Player.Body.position;s.Player.Move(Vector2.zero);
            yield return new WaitForSecondsRealtime(.6f);ScreenCapture.CaptureScreenshot(Folder+"/cemetery-gameplay.png");yield return new WaitForSecondsRealtime(.3f);
            var camera=Camera.main;camera.GetComponent<ArenaCamera>().enabled=false;camera.orthographicSize=13;camera.transform.position=new Vector3(0,2,-10);FindFirstObjectByType<ArenaHud>().Canvas.enabled=false;
            yield return new WaitForSecondsRealtime(.3f);ScreenCapture.CaptureScreenshot(Folder+"/cemetery-overview.png");yield return new WaitForSecondsRealtime(.3f);
            for(int i=0;i<3;i++)s.Spawn(s.Balance.StarterMinion,new Vector2(i-1,-5),Allegiance.Minion);
            foreach(var u in s.Units.Where(u=>u&&u.Team==Allegiance.Minion))u.GetComponent<UnitBrain>().enabled=true;
            s.Player.Body.position=room.PortalPoint.position;s.Player.transform.position=room.PortalPoint.position;Physics2D.SyncTransforms();
            float timeout=Time.time+20;
            while(Time.time<timeout&&s.Units.Count(u=>u&&u.Team==Allegiance.Minion&&Vector2.Distance(u.transform.position,s.Player.transform.position)<3.2f)<5)yield return null;
            int arrived=s.Units.Count(u=>u&&u.Team==Allegiance.Minion&&Vector2.Distance(u.transform.position,s.Player.transform.position)<3.2f);
            report.Add((arrived==5?"PASS ":"FAIL ")+"Five minions traverse altar court: "+arrived+"/5");
            foreach(var u in s.Units.Where(u=>u&&u.Team==Allegiance.Minion))report.Add("Minion position "+u.Body.position+", distance "+Vector2.Distance(u.Body.position,s.Player.Body.position).ToString("0.00"));
            report.Add("Preview captured without building a player");
        }
    }
}
#endif
