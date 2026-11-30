#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace LittleLich.Reworked
{
 public sealed class RunRewardsProbe : MonoBehaviour
 {
  readonly List<string> report=new List<string>();int count,errors;string original;const string Key="LittleLich.Reworked.Profile";
  public void Run(){DontDestroyOnLoad(gameObject);original=PlayerPrefs.GetString(Key);Application.logMessageReceived+=Log;StartCoroutine(Guard());}
  void Log(string msg,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception){errors++;report.Add("LOG "+msg);}}
  void Check(bool condition,string name){if(!condition)throw new Exception(name);count++;report.Add("PASS "+name);}
  IEnumerator Guard(){var tests=Tests();while(true){object next=null;bool more=false;try{more=tests.MoveNext();if(more)next=tests.Current;}catch(Exception e){report.Add("FAIL "+e);break;}if(!more)break;yield return next;}Application.logMessageReceived-=Log;RunLaunch.ReplayTutorial=RunLaunch.ReturningFromReplay=false;if(original.Length==0)PlayerPrefs.DeleteKey(Key);else PlayerPrefs.SetString(Key,original);PlayerPrefs.Save();Directory.CreateDirectory("Documentation/Reworked/FirstPlay");File.WriteAllLines("Documentation/Reworked/FirstPlay/run-rewards-verification.txt",report.Prepend("CHECKS "+count));}
  IEnumerator Tests()
  {
   RunLaunch.ReplayTutorial=true;SceneManager.LoadScene("ReworkedArena");yield return new WaitUntil(()=>FindFirstObjectByType<ArenaSession>()?.Tutorial!=null);yield return new WaitForSecondsRealtime(.2f);
   var s=FindFirstObjectByType<ArenaSession>();var ui=FindFirstObjectByType<TutorialOverlayView>();ui.PauseForNewInstruction=false;ui.Acknowledge();s.Player.GetComponent<ArenaPlayerInput>().enabled=false;foreach(var unit in s.Units)if(unit&&unit.GetComponent<UnitBrain>())unit.GetComponent<UnitBrain>().enabled=false;
   var gear=s.Player.GetComponent<StaffEquipment>();var inventory=FindFirstObjectByType<WeaponInventoryView>();var tabs=inventory.GetComponent<InventoryRunBuffsView>();Check(tabs&&tabs.BuffsTab&&tabs.WeaponsTab,"inventory has two authored tabs");
   inventory.Toggle();tabs.BuffsTab.onClick.Invoke();yield return null;Check(tabs.ShowingBuffs&&tabs.Empty.gameObject.activeSelf,"buff tab has an empty-run state");
   var rewards=s.Balance.WheelRewards;var damage=rewards.Weapon.First(x=>x.Kind==RunUpgradeKind.WeaponDamage);var cooldown=rewards.Weapon.First(x=>x.Kind==RunUpgradeKind.WeaponCooldown);var armyDamage=rewards.Army.First(x=>x.Kind==RunUpgradeKind.MinionDamage);var health=rewards.Army.First(x=>x.Kind==RunUpgradeKind.MinionHealth);
   s.Run.Apply(damage,s);s.Run.Apply(damage,s);s.Run.Apply(armyDamage,s);s.Run.Apply(armyDamage,s);s.Run.Apply(health,s);s.Run.Apply(health,s);for(int i=0;i<12;i++)s.Run.Apply(cooldown,s);foreach(var rune in rewards.Runes)s.Run.Apply(rune,s);yield return new WaitForSecondsRealtime(.2f);
   Check(s.Run.Stacks.Count==6,"all six buff types are listed");var stack=s.Run.Stacks.First(x=>x.Kind==RunUpgradeKind.WeaponDamage);Check(stack.Count==2&&Mathf.Abs(stack.Total-damage.Amount*2)<.001f,"two damage upgrades show count and additive total");
   stack=s.Run.Stacks.First(x=>x.Kind==RunUpgradeKind.WeaponCooldown);Check(stack.Count==12&&Mathf.Abs(stack.Total-(1-rewards.MinimumCooldownMultiplier))<.001f,"cooldown total respects the actual gameplay cap");
   int before=s.Run.Stacks.First(x=>x.Kind==rewards.Runes[0].Kind).Count;Check(!s.Run.Apply(rewards.Runes[0],s)&&s.Run.Stacks.First(x=>x.Kind==rewards.Runes[0].Kind).Count==before,"rejected duplicate rune does not increment stack count");
   Check(tabs.Content.GetComponentsInChildren<RunBuffRowView>().Length==6&&!tabs.Empty.gameObject.activeSelf,"buff page renders all acquired rows");
   ScreenCapture.CaptureScreenshot("Documentation/Reworked/FirstPlay/run-buffs-inventory.png");yield return new WaitForSecondsRealtime(.2f);tabs.Scroll.verticalNormalizedPosition=0;yield return new WaitForSecondsRealtime(.1f);ScreenCapture.CaptureScreenshot("Documentation/Reworked/FirstPlay/run-buffs-runes.png");
   gear.ResetTutorialInventory(s.Balance.StarterWeapon);foreach(var weapon in s.Balance.Weapons.Where(x=>!gear.Slots.Contains(x)).Take(2).ToArray())gear.ReceiveReward(weapon);gear.ReceiveReward(s.Balance.Weapons.First(x=>!gear.Slots.Contains(x)));yield return new WaitForSecondsRealtime(.2f);Check(gear.HasPendingWeapon&&!tabs.ShowingBuffs&&!tabs.BuffsTab.interactable,"full inventory replacement forces the weapon tab");gear.ReplaceSlot(-1);inventory.ClosePanel();
   typeof(TutorialDirector).GetField("<Active>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(s.Tutorial,false);ui.Acknowledge();s.Waves.ResetProgress();foreach(var unit in s.Units.Where(x=>x&&x!=s.Player).ToArray()){s.Unregister(unit);unit.gameObject.SetActive(false);Destroy(unit.gameObject);}s.SetPhase(ArenaPhase.Intermission);s.Waves.StartWave();
   float timeout=Time.unscaledTime+15;while(s.Shadow.State!=ArenaShop.Stage.Open&&Time.unscaledTime<timeout){foreach(var enemy in s.Units.Where(x=>x&&x.Team==Allegiance.Enemy&&x.Vitals.Alive).ToArray())enemy.Vitals.Kill();yield return new WaitForSecondsRealtime(.15f);}
   Check(s.Shadow.State==ArenaShop.Stage.Open&&Time.timeScale==0,"real room clear automatically opens and pauses at the reward wheel");Check(!FindObjectsByType<InteractionBeacon>(FindObjectsSortMode.None).Any(x=>x.LabelKey=="beacon.shadow")&&!SceneManager.GetActiveScene().GetRootGameObjects().Any(x=>x.name=="Shadow"),"no merchant NPC or interaction beacon exists");
   yield return new WaitForSecondsRealtime(.2f);var hud=FindFirstObjectByType<ArenaHud>();Check(hud.Wheel.Panel.anchoredPosition==Vector2.zero,"automatic wheel is centered on screen");ScreenCapture.CaptureScreenshot("Documentation/Reworked/FirstPlay/automatic-wheel.png");
   var sectors=(List<ArenaShop.Reward>)typeof(ArenaShop).GetField("sectors",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(s.Shadow);sectors.Clear();for(int i=0;i<4;i++)sectors.Add(new ArenaShop.Reward(damage));int coins=s.Wallet.Coins;int stacks= s.Run.Stacks.First(x=>x.Kind==RunUpgradeKind.WeaponDamage).Count;s.Shadow.Spin();yield return new WaitForSecondsRealtime(s.Balance.SpinSeconds+.2f);Check(s.Shadow.State==ArenaShop.Stage.Result&&s.Wallet.Coins==coins&&s.Run.Stacks.First(x=>x.Kind==RunUpgradeKind.WeaponDamage).Count==stacks,"automatic opening keeps free preview semantics");
   s.Shadow.Claim();s.Shadow.Claim();Check(s.Run.Stacks.First(x=>x.Kind==RunUpgradeKind.WeaponDamage).Count==stacks+1,"claim adds exactly one stack");s.Shadow.Arrive();Check(s.Shadow.State==ArenaShop.Stage.Hidden,"same room cannot reopen a second reward");
   s.Shadow.LeaveRoom();s.Shadow.Arrive();s.Shadow.Skip();Check(s.Shadow.State==ArenaShop.Stage.Hidden&&s.CanAct,"skip reward resumes gameplay without starting another wave");s.Shadow.Arrive();Check(s.Shadow.State==ArenaShop.Stage.Hidden,"skipped reward cannot be reopened");
   inventory.Toggle();tabs.ShowBuffs();Check(tabs.ShowingBuffs,"buffs remain accessible after the reward");s.Run.Clear();yield return new WaitForSecondsRealtime(.2f);Check(s.Run.Stacks.Count==0&&tabs.Empty.gameObject.activeSelf,"new-run reset clears all stack rows");Check(errors==0,"no runtime errors");report.Add("SUCCESS");
  }
 }
}
#endif
