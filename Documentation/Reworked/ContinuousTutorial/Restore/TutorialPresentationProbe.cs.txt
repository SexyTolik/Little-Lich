#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace LittleLich.Reworked
{
 public sealed class TutorialPresentationProbe : MonoBehaviour
 {
  readonly List<string> report=new List<string>();int checks,errors;string original;
  const string Key="LittleLich.Reworked.Profile";
  public void Run(){DontDestroyOnLoad(gameObject);original=PlayerPrefs.GetString(Key);Application.logMessageReceived+=Log;StartCoroutine(Guard());}
  void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception){errors++;report.Add("LOG "+message);}}
  void Check(bool condition,string name){if(!condition)throw new Exception(name);checks++;report.Add("PASS "+name);}
  IEnumerator Guard(){var steps=Checks();while(true){object wait=null;bool more=false;try{more=steps.MoveNext();if(more)wait=steps.Current;}catch(Exception e){report.Add("FAIL "+e);break;}if(!more)break;yield return wait;}Application.logMessageReceived-=Log;if(original.Length==0)PlayerPrefs.DeleteKey(Key);else PlayerPrefs.SetString(Key,original);PlayerPrefs.Save();Directory.CreateDirectory("Documentation/Reworked/FirstPlay");File.WriteAllLines("Documentation/Reworked/FirstPlay/tutorial-presentation-verification.txt",report.Prepend("CHECKS "+checks));}
  IEnumerator Checks()
  {
   RunLaunch.ReplayTutorial=true;SceneManager.LoadScene("ReworkedArena");yield return new WaitUntil(()=>FindFirstObjectByType<ArenaSession>()?.Tutorial!=null);yield return new WaitForSecondsRealtime(.3f);
   var s=FindFirstObjectByType<ArenaSession>();var view=FindFirstObjectByType<TutorialOverlayView>();s.Player.GetComponent<ArenaPlayerInput>().enabled=false;
   Check(view.Hint is TextMeshProUGUI,"tutorial uses TextMeshProUGUI");Check(view.Reading&&Time.timeScale==0,"new instruction pauses combat until acknowledgement");
   var panel=(RectTransform)view.Panel.transform;Check(panel.anchorMin==new Vector2(.5f,1)&&panel.rect.height<=80,"compact panel is anchored at upper center");
   var arrow=view.GetComponentsInChildren<TutorialArrowView>().First();var position=arrow.transform.localPosition;var enemy=s.Units.First(x=>x.Team==Allegiance.Enemy);var enemyPosition=enemy.Body.position;
   ScreenCapture.CaptureScreenshot("Documentation/Reworked/FirstPlay/tutorial-reading.png");yield return new WaitForSecondsRealtime(.37f);
   Check(Vector3.Distance(position,arrow.transform.localPosition)>.05f,"attention arrow animates while the game is paused");Check(Vector2.Distance(enemyPosition,enemy.Body.position)<.01f,"enemy cannot approach while reading");
   view.AcknowledgeButton.onClick.Invoke();Check(!view.Reading&&Time.timeScale>0,"Got it resumes combat");view.PauseForNewInstruction=false;
   WeaponCombatRules.Deal(s.Player,enemy,1);yield return new WaitForSecondsRealtime(.15f);
   var damage=FindObjectsByType<WorldTextLabel>(FindObjectsSortMode.None).First(x=>x.gameObject.name=="Damage Number");var number=damage.Text;
   Check(number is TextMeshProUGUI&&number.canvas.rootCanvas.renderMode==RenderMode.ScreenSpaceOverlay,"damage numbers bypass the low-resolution world camera");
   yield return new WaitForEndOfFrame();var projected=Camera.main.WorldToScreenPoint(damage.transform.position);var native=RectTransformUtility.WorldToScreenPoint(null,number.rectTransform.position);Check(Vector2.Distance(projected,native)<3,"native damage label follows its world anchor");ScreenCapture.CaptureScreenshot("Documentation/Reworked/FirstPlay/native-damage-number.png");
   yield return new WaitForSecondsRealtime(.9f);Check(!number,"expired damage popup releases its canvas label");
   s.Rooms.ShowExit(false);s.Player.Body.position=s.Rooms.Portal.transform.position+Vector3.down*.8f;s.Player.transform.position=s.Player.Body.position;yield return new WaitForSecondsRealtime(.2f);
   var portal=s.Rooms.Portal.GetComponentInChildren<WorldTextLabel>();
   Check(portal&&portal.Text is TextMeshProUGUI,"portal name uses native-resolution TMP canvas text");
   view.gameObject.SetActive(false);ScreenCapture.CaptureScreenshot("Documentation/Reworked/FirstPlay/native-world-text.png");yield return new WaitForSecondsRealtime(.2f);view.gameObject.SetActive(true);
   var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
   typeof(TutorialDirector).GetField("<ReadyForPortal>k__BackingField",flags).SetValue(s.Tutorial,true);
   s.Tutorial.EnterPortal();view.PauseForNewInstruction=true;yield return new WaitForSecondsRealtime(.2f);
   Check(view.Instruction=="tutorial.makeCorpse"&&view.Reading,"corpse lesson first explains defeating the enemy");
   var top=((RectTransform)view.Panel.transform).anchoredPosition;view.Acknowledge();
   var victim=s.Units.First(x=>x.Team==Allegiance.Enemy&&x.Vitals.Alive);victim.Vitals.Kill();yield return new WaitForSecondsRealtime(.85f);
   view.Acknowledge();s.Player.Body.position=victim.transform.position;s.Player.transform.position=s.Player.Body.position;yield return new WaitForSecondsRealtime(.2f);
   Check(view.Instruction=="tutorial.q"&&view.Reading,"summon instruction waits for acknowledgement near the corpse");
   Check(view.GetComponentsInChildren<TutorialArrowView>().Length>=2,"corpse and summon control are both marked by arrows");
   Check(Vector2.Distance(top,((RectTransform)view.Panel.transform).anchoredPosition)<.01f,"tutorial window stays at the upper center instead of following the corpse");
   ScreenCapture.CaptureScreenshot("Documentation/Reworked/FirstPlay/tutorial-corpse-arrows.png");yield return new WaitForSecondsRealtime(.1f);
   s.Tutorial.Skip();yield return new WaitForSecondsRealtime(.7f);Check(PlayerPrefs.GetString(Key)==original,"presentation verification preserves the saved profile");Check(errors==0,"no runtime errors during presentation verification");report.Add("SUCCESS");
  }
 }
}
#endif
