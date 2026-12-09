#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace LittleLich.Reworked
{
 public sealed class TutorialPresentationProbe:MonoBehaviour
 {
  readonly List<string> report=new();readonly List<string> errors=new();readonly List<UnityEngine.Object> copies=new();int checks;bool invulnerable=true;bool noJumps=true;bool arrived;
  ArenaSession session;string original;
  public void Run(){DontDestroyOnLoad(gameObject);original=PlayerPrefs.GetString("LittleLich.Reworked.Profile","");PlayerProfile.BeginSandbox(this,new PlayerProfile{Version=PlayerProfile.CurrentVersion,TutorialCompleted=true,Souls=321});Application.logMessageReceived+=Log;SceneManager.sceneLoaded+=Loaded;StartCoroutine(Guard());}
  void Loaded(Scene scene,LoadSceneMode mode){session=FindFirstObjectByType<ArenaSession>();if(!session)return;var balance=Instantiate(session.Balance);copies.Add(balance);session.Balance=balance;balance.Feedback.HeavyHitStopFrames=balance.Feedback.FinisherHitStopFrames=0;balance.Feedback.SoundVolume=0;session.Music=null;}
  void Log(string message,string trace,LogType kind){if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors.Add(message+"\n"+trace);}
  void Check(bool value,string label){checks++;if(!value)throw new Exception("FAIL "+label);report.Add("PASS "+label);}
  void Update(){if(!session||!session.Player||session.Player.Vitals==null)return;session.Player.GetComponent<ArenaPlayerInput>().enabled=false;session.Player.Vitals.Invulnerable=invulnerable;foreach(var unit in session.Units)if(unit&&unit.GetComponent<UnitBrain>())unit.GetComponent<UnitBrain>().enabled=false;}
  IEnumerator Guard()
  {
   var stack=new Stack<IEnumerator>();stack.Push(Tests());
   while(stack.Count>0)
   {
    object step=null;bool more=false;Exception failure=null;try{more=stack.Peek().MoveNext();if(more)step=stack.Peek().Current;}catch(Exception e){failure=e;}
    if(failure!=null){report.Add(failure.ToString());break;}if(!more){stack.Pop();continue;}if(step is IEnumerator nested){stack.Push(nested);continue;}yield return step;
   }
   report.Add("Runtime errors: "+errors.Count);report.AddRange(errors);report.Add("Original profile unchanged: "+(original==PlayerPrefs.GetString("LittleLich.Reworked.Profile","")));
   Directory.CreateDirectory("Documentation/Reworked/ContinuousTutorial");File.WriteAllLines("Documentation/Reworked/ContinuousTutorial/Verification.txt",report);UnityEditor.EditorApplication.isPlaying=false;
  }
  IEnumerator Walk(Vector2 target,float stop=.25f)
  {
   arrived=false;float until=Time.realtimeSinceStartup+12;
   while(session&&session.Player&&Time.realtimeSinceStartup<until)
   {
    var player=session.Player;if(Vector2.Distance(player.Body.position,target)<=stop){arrived=true;player.Move(Vector2.zero);yield break;}
    Vector2 before=player.Body.position;float tick=Time.fixedTime;
    player.Move(session.Navigation.Direction(before,target));yield return new WaitForFixedUpdate();
    if(player)noJumps&=Vector2.Distance(before,player.Body.position)<=Mathf.Max(.15f,(Time.fixedTime-tick+Time.fixedDeltaTime)*player.Speed*1.5f);
   }
   if(session)session.Player.Move(Vector2.zero);
  }
  void KillEnemies(){foreach(var unit in session.Units.Where(x=>x&&x.Team==Allegiance.Enemy&&x.Vitals.Alive).ToArray())unit.Vitals.Kill();}
  void Shot(string name){var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes("Documentation/Reworked/ContinuousTutorial/"+name+".png",image.EncodeToPNG());Destroy(image);}
  IEnumerator Tests()
  {
   string saved=JsonUtility.ToJson(PlayerProfile.Load());RunLaunch.Replay();yield return new WaitUntil(()=>session&&session.Training);yield return null;yield return null;
   var tutorial=session.Tutorial;var view=FindFirstObjectByType<TutorialOverlayView>();var map=session.Rooms.Current;var player=session.Player;var gear=player.GetComponent<StaffEquipment>();
   Check(view&&view.Panel.activeInHierarchy,"instruction window visible");Check(!view.AcknowledgeButton.gameObject.activeSelf&&!view.Retry.gameObject.activeSelf,"no confirmation or retry buttons");
   Check(view.Panel.GetComponentsInChildren<Graphic>(true).All(x=>!x.raycastTarget),"instruction window does not intercept clicks");
   float clock=Time.time;yield return new WaitForSecondsRealtime(.25f);Check(Time.time>clock+.1f&&Time.timeScale>0&&!session.TutorialReading,"game runs while first instruction is shown");
   view.PauseForNewInstruction=true;session.SetTutorialReading(true);yield return null;Check(!session.TutorialReading&&Time.timeScale>0,"legacy pause flag cannot freeze training");
   yield return new WaitForEndOfFrame();Shot("Movement");
   yield return Walk(tutorial.MoveMarker);Check(arrived&&tutorial.HasMoved,"movement task completed by real Rigidbody walking");yield return null;
   Check(view.Instruction=="tutorial.attack"&&!view.Reading&&Time.timeScale>0,"next instruction appears automatically without acknowledgement");
   gear.Melee();KillEnemies();yield return null;yield return null;Check(tutorial.ReadyForPortal,"first lesson completes");
   yield return Walk((Vector2)map.PortalPoint.position-Vector2.up*1.15f+Vector2.right*.35f);
   Check(arrived,"player walks to first threshold");player.Move(Vector2.right*.2f);
   var position=player.Body.position;var transformPosition=player.transform.position;var velocity=player.Body.linearVelocity;var motion=player.Motion;var staff=gear.Current;
   var corpse=session.Units.First(x=>x&&x.Corpse);var corpsePosition=corpse.transform.position;
   tutorial.EnterPortal();Check(tutorial.Room==1,"next lesson selected");
   Check(session.Rooms.Current==map&&player.Body.position==position&&player.transform.position==transformPosition,"lesson transition neither reloads room nor teleports player");
   Check(player.Motion==motion&&player.Body.linearVelocity==velocity&&gear.Current==staff,"movement and weapon survive transition");
   Check(corpse&&corpse.transform.position==corpsePosition,"existing corpse survives transition");player.Move(Vector2.zero);
   KillEnemies();yield return null;
   foreach(var unit in session.Units.Where(x=>x&&x.Corpse).ToArray()){session.Unregister(unit);Destroy(unit.gameObject);}position=player.Body.position;
   yield return new WaitForSeconds(1.1f);Check(session.Units.Any(x=>x&&x.Team==Allegiance.Enemy&&x.Vitals.Alive),"missing corpses automatically replaced by practice targets");
   Check(player.Body.position==position&&!view.Retry.gameObject.activeSelf&&Time.timeScale>0,"automatic help preserves position and never pauses");KillEnemies();yield return null;
   var targetCorpse=session.Units.Where(x=>x&&x.Corpse).OrderBy(x=>(x.transform.position-player.transform.position).sqrMagnitude).First();yield return Walk(targetCorpse.transform.position,1);
   Check(arrived&&session.Summoning.Summon(0),"Q summoning completed without confirmation");KillEnemies();yield return null;yield return null;
   var ally=session.Units.First(x=>x&&x.Team==Allegiance.Minion&&x.Vitals.Alive);int lesson=tutorial.Room;
   Check(tutorial.ReadyForPortal,"summon lesson completes");yield return Walk(map.PortalPoint.position);
   Check(tutorial.Room==lesson+1&&session.Rooms.Current==map&&ally&&ally.Vitals.Alive,"walking onwards preserves room and summoned ally");
   position=player.Body.position;invulnerable=false;player.Vitals.Invulnerable=false;player.Vitals.Kill();yield return new WaitForSecondsRealtime(.75f);invulnerable=true;
   Check(player.Vitals.Alive&&Vector2.Distance(position,player.Body.position)<.02f&&tutorial.Room==2,"death recovers in place without restarting the lesson");
   tutorial.AttackPerformed(true);KillEnemies();yield return null;yield return null;
   Check(tutorial.ReadyForPortal,"secondary attack lesson completes");yield return Walk(map.PortalPoint.position);Check(tutorial.Room==3,"walk reaches skeleton lesson");
   KillEnemies();yield return null;
   if(session.Summoning.NearbyCorpses<session.Summoning.Slots[1].CorpseCost){targetCorpse=session.Units.Where(x=>x&&x.Corpse).OrderBy(x=>(x.transform.position-player.transform.position).sqrMagnitude).First();yield return Walk(targetCorpse.transform.position,.6f);}
   int trainingCapacity=session.Summoning.Capacity;var zombie=session.Summoning.Slots[0];var skeleton=session.Summoning.Slots[1];
   Check(session.Summoning.Count<trainingCapacity&&tutorial.SkeletonReplacement(1)==null,"free army slot requires no zombie replacement");
   var otherMinion=session.Spawn(skeleton,player.transform.position,Allegiance.Minion);
   while(session.Summoning.Count<trainingCapacity)session.Spawn(zombie,player.transform.position,Allegiance.Minion);
   var army=session.Units.Where(x=>x&&x.Team==Allegiance.Minion&&x.Vitals.Alive).ToArray();
   yield return new WaitForSeconds(.15f);Check(session.Summoning.Capacity==trainingCapacity&&army.All(x=>x.Vitals.Alive),"full army is unchanged while the skeleton instruction is displayed");
   Check(session.Summoning.Status(1).Ready&&view.GetComponentInParent<ArenaHud>().Compact.SummonButtons[1].interactable,"required skeleton remains available to keyboard and on-screen button at army limit");
   Check(!session.Summoning.Summon(0)&&army.All(x=>x.Vitals.Alive),"Q cannot replace a zombie or increase capacity");
   float mana=player.Vitals.Mana;player.Vitals.SpendMana(mana);
   Check(session.Summoning.Status(1).Block==SummonBlock.Mana&&!session.Summoning.Summon(1)&&army.All(x=>x.Vitals.Alive),"failed skeleton summon without mana kills no zombie");player.Vitals.RestoreMana(mana);
   float radius=session.Summoning.Radius;session.Summoning.Radius=-1;
   Check(session.Summoning.Status(1).Block==SummonBlock.Corpses&&!session.Summoning.Summon(1)&&army.All(x=>x.Vitals.Alive),"failed skeleton summon without corpses kills no zombie");session.Summoning.Radius=radius;
   Check(session.Summoning.Summon(1),"E summons skeleton at army limit");
   var dead=army.Where(x=>!x.Vitals.Alive).ToArray();
   Check(dead.Length==1&&dead[0].Definition==zombie&&otherMinion.Vitals.Alive,"exactly one zombie dies and existing skeleton is spared");
   Check(session.Summoning.Count==trainingCapacity&&session.Summoning.Capacity==trainingCapacity,"successful replacement keeps army count and capacity unchanged");
   Check(!session.Summoning.Summon(1)&&army.Count(x=>!x.Vitals.Alive)==1,"immediate repeat cannot sacrifice another zombie");
   session.Summoning.ResetCooldowns();Check(session.Summoning.Status(1).Block==SummonBlock.ArmyFull,"replacement stops after completing the skeleton summon objective");KillEnemies();yield return null;yield return null;
   Check(tutorial.ReadyForPortal,"skeleton lesson completes after replacing a zombie");yield return Walk(map.PortalPoint.position);Check(tutorial.Room==4,"walk reaches final lesson");
   session.Summoning.ResetCooldowns();Check(session.Summoning.Status(1).Block==SummonBlock.ArmyFull&&session.Summoning.Capacity==trainingCapacity,"later tutorial lesson does not replace zombies or raise capacity");
   KillEnemies();yield return null;yield return null;Check(session.Shadow.IsModal&&Time.timeScale>0&&session.CanAct,"reward interface does not pause tutorial");
   clock=Time.time;session.Shadow.Spin();yield return new WaitForSecondsRealtime(.3f);Check(Time.time>clock+.1f,"world time continues during wheel animation");
   for(int i=0;i<2000&&session.Shadow.State==ArenaShop.Stage.Spinning;i++)yield return null;
   Check(session.Shadow.State==ArenaShop.Stage.Result,"wheel result appears");session.Shadow.Claim();if(session.Shadow.State==ArenaShop.Stage.ChoosingSlot)session.Shadow.ChooseSlot(-1);yield return null;
   var inventoryView=FindFirstObjectByType<WeaponInventoryView>();inventoryView.Toggle();yield return null;
   Check(tutorial.SawInventory&&Time.timeScale>0&&session.CanAct,"inventory instruction remains live");
   int other=Array.FindIndex(gear.Slots,x=>x&&x!=gear.Current);Check(other>=0&&gear.SelectSlot(other),"weapon can be switched in live tutorial");yield return null;
   Check(tutorial.SwitchedWeapon&&tutorial.TookReward,"inventory and reward conditions tracked");inventoryView.ClosePanel();yield return null;
   Check(tutorial.ReadyForPortal,"final passage opens");
   session.TogglePause();yield return null;Check(session.Paused&&Time.timeScale==0,"manual pause still works");session.TogglePause();yield return null;Check(!session.Paused&&Time.timeScale>0,"manual resume works");
   yield return new WaitForSecondsRealtime(.2f);yield return new WaitForEndOfFrame();Shot("Final-instruction");
   var panelCorners=new Vector3[4];((RectTransform)view.Panel.transform).GetWorldCorners(panelCorners);var panelRect=new Rect(panelCorners[0],panelCorners[2]-panelCorners[0]);
   Check(view.GetComponentsInChildren<TutorialArrowView>().All(arrow=>{var corners=new Vector3[4];((RectTransform)arrow.transform).GetWorldCorners(corners);return !panelRect.Overlaps(new Rect(corners[0],corners[2]-corners[0]));}),"instruction arrows do not overlap its text window");
   yield return Walk(map.PortalPoint.position);
   for(int i=0;i<600&&!FindFirstObjectByType<ReworkedMenuNavigation>();i++)yield return null;
   Check(FindFirstObjectByType<ReworkedMenuNavigation>(),"walking out returns to menu");Check(noJumps,"physics walk across every section has no position jumps");
   Check(saved==JsonUtility.ToJson(PlayerProfile.Load()),"replay preserves saved progression");
   FindFirstObjectByType<ReworkedMenuNavigation>().LaunchArena();yield return null;yield return null;
   Check(!session.Training,"ordinary run is separate");
   session.Summoning.EquipReward(1,skeleton);while(session.Summoning.Count<session.Summoning.Capacity)session.Spawn(zombie,session.Player.transform.position,Allegiance.Minion);
   int normalCapacity=session.Summoning.Capacity;var normalArmy=session.Units.Where(x=>x&&x.Team==Allegiance.Minion&&x.Vitals.Alive).ToArray();
   Check(session.Summoning.Status(1).Block==SummonBlock.ArmyFull&&!session.Summoning.Summon(1)&&normalArmy.All(x=>x.Vitals.Alive)&&session.Summoning.Capacity==normalCapacity,"ordinary run never replaces zombies at army limit");
   session.InventoryModal=true;yield return null;yield return null;Check(Time.timeScale==0&&!session.CanAct,"ordinary inventory modal retains its pause policy");session.InventoryModal=false;yield return null;
   session.Shadow.Arrive();yield return null;yield return null;Check(Time.timeScale==0&&!session.CanAct,"ordinary reward still pauses normally");session.Shadow.Skip();yield return null;
   Check(errors.Count==0,"no runtime errors");report.Add("SUCCESS "+checks+" checks");
  }
  void OnDestroy(){SceneManager.sceneLoaded-=Loaded;Application.logMessageReceived-=Log;PlayerProfile.EndSandbox(this);foreach(var copy in copies)if(copy)Destroy(copy);}
 }
}
#endif
