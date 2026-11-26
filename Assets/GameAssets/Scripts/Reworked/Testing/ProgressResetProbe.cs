using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class ProgressResetProbe : MonoBehaviour
    {
        readonly List<string> report=new List<string>();int failures;
        void Check(bool pass,string name){report.Add((pass?"PASS ":"FAIL ")+name);if(!pass)failures++;}
        void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){report.Add("ERROR "+text);failures++;}}
        IEnumerator Start()
        {
            yield return null;yield return null;Application.logMessageReceived+=Log;
            var menu=GetComponent<ReworkedMenuNavigation>();var balance=menu.Balance;
            var profile=new PlayerProfile{Souls=777,Weapon=balance.Weapons.Last().Id,SlotOne=balance.Minions.Last().Unit.Id,SlotTwo=balance.Minions.Last().Unit.Id};
            profile.PurchasedWeapons.Add(profile.Weapon);profile.PurchasedMinions.Add(profile.SlotOne);for(int i=0;i<profile.UpgradeLevels.Length;i++)profile.UpgradeLevels[i]=5;profile.Save();
            string before=PlayerPrefs.GetString("LittleLich.Reworked.Profile");float music=AudioPreferences.Music,effects=AudioPreferences.Effects,scale=UiScalePreference.Scale;string locale=PlayerPrefs.GetString("LittleLich.Language","");
            menu.OpenSettings.onClick.Invoke();yield return null;
            var reset=menu.Settings.GetComponent<ProgressResetPanel>();
            Check(reset&&reset.Open.gameObject.activeInHierarchy,"Settings contains reset progress button in main menu");
            reset.Confirm.onClick.Invoke();Check(PlayerPrefs.GetString("LittleLich.Reworked.Profile")==before,"Confirm without opening prompt cannot reset progress");
            reset.Open.onClick.Invoke();Check(reset.Confirmation.activeInHierarchy,"Reset button opens confirmation");
            Directory.CreateDirectory("Documentation/Reworked/ProgressReset");Capture("confirmation");
            reset.Cancel.onClick.Invoke();Check(!reset.Confirmation.activeSelf&&PlayerPrefs.GetString("LittleLich.Reworked.Profile")==before,"Cancel preserves complete saved progress");
            reset.Open.onClick.Invoke();menu.SettingsBack.onClick.Invoke();Check(!reset.Confirmation.activeSelf&&PlayerPrefs.GetString("LittleLich.Reworked.Profile")==before,"Leaving settings cancels pending confirmation");
            menu.OpenSettings.onClick.Invoke();yield return null;reset.Open.onClick.Invoke();reset.Confirm.onClick.Invoke();
            var fresh=PlayerProfile.Load();
            Check(!PlayerPrefs.HasKey("LittleLich.Reworked.Profile")&&fresh.Souls==0,"Confirmation removes persisted profile and banked souls");
            Check(fresh.PurchasedWeapons.Count==0&&fresh.PurchasedMinions.Count==0,"Reset clears weapon and minion purchases");
            Check(fresh.UpgradeLevels.All(level=>level==0),"Reset clears all seven upgrade levels");
            Check(fresh.StartingWeapon(balance)==balance.StarterWeapon&&fresh.StartingMinion(balance,0)==balance.StarterMinion&&fresh.StartingMinion(balance,1)==balance.StarterMinion,"Reset restores default staff and both starting minion slots");
            Check(menu.Storage.text=="0"&&menu.LoadoutIcons[0].sprite==balance.StarterWeapon.Sprite,"Main menu refreshes wallet and starting weapon immediately");
            Check(AudioPreferences.Music==music&&AudioPreferences.Effects==effects&&UiScalePreference.Scale==scale&&PlayerPrefs.GetString("LittleLich.Language","")==locale,"Reset preserves audio, UI scale and language preferences");
            Check(!reset.Confirmation.activeSelf&&!reset.Open.interactable&&reset.OpenLabel.GetComponent<TMPro.TMP_Text>().text==ReworkedText.Get("reset.done"),"Successful reset closes prompt and shows completion label");
            reset.Confirm.onClick.Invoke();Check(!PlayerPrefs.HasKey("LittleLich.Reworked.Profile"),"Repeated confirm has no pending action");
            menu.SettingsBack.onClick.Invoke();menu.OpenUpgrades.onClick.Invoke();yield return null;
            Check(menu.Upgrades.Bonuses.All(x=>x.text=="+0%"||x.text=="+0"),"Upgrade window displays zero bonuses after reset");menu.Upgrades.gameObject.SetActive(false);
            Application.logMessageReceived-=Log;File.WriteAllText("Documentation/Reworked/ProgressReset/verification.txt",(failures==0?"SUCCESS":"FAILED")+"\n"+string.Join("\n",report));Destroy(this);
        }
        void Capture(string name)
        {
            Canvas.ForceUpdateCanvases();var cam=Camera.main;var canvases=FindObjectsByType<Canvas>(FindObjectsSortMode.None);var orders=canvases.Select(x=>x.sortingOrder).ToArray();var modes=canvases.Select(x=>x.renderMode).ToArray();
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=1;canvas.sortingOrder=32760;}
            var rt=new RenderTexture(1280,720,24);var old=cam.targetTexture;var active=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes("Documentation/Reworked/ProgressReset/"+name+".png",tex.EncodeToPNG());
            cam.targetTexture=old;RenderTexture.active=active;Destroy(rt);Destroy(tex);for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=modes[i];canvases[i].sortingOrder=orders[i];}
        }
    }
}
