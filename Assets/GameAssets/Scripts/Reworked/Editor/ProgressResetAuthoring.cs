using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LittleLich.Reworked.Editor
{
    [InitializeOnLoad]
    static class ProgressResetAuthoring
    {
        static ProgressResetAuthoring(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string request="Temp/progress-reset-command.txt";
            if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            var command=File.ReadAllText(request).Trim();File.Delete(request);
            try
            {
                if(command=="apply")Apply();
                if(command=="backup")File.WriteAllText("Temp/progress-reset-profile.txt",PlayerPrefs.GetString("LittleLich.Reworked.Profile",""));
                if(command=="restore")
                {
                    var json=File.ReadAllText("Temp/progress-reset-profile.txt");if(json.Length==0)PlayerPrefs.DeleteKey("LittleLich.Reworked.Profile");else PlayerPrefs.SetString("LittleLich.Reworked.Profile",json);PlayerPrefs.Save();
                }
                if(command=="menu")EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/ReworkedMenu.unity",new LoadSceneParameters(LoadSceneMode.Single));
                if(command=="probe")UnityEngine.Object.FindFirstObjectByType<ReworkedMenuNavigation>().gameObject.AddComponent<ProgressResetProbe>();
                if(command=="inspect")File.WriteAllText("Temp/progress-reset-editor.txt","Target: "+EditorUserBuildSettings.activeBuildTarget+"; Web module: "+BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL,BuildTarget.WebGL));
                File.WriteAllText("Temp/progress-reset-result.txt",command+" OK "+DateTime.UtcNow);
            }
            catch(Exception e){File.WriteAllText("Temp/progress-reset-result.txt",e.ToString());Debug.LogException(e);}
        }
        static void Apply()
        {
            const string path="Assets/GameAssets/Reworked/UI/Prefabs/Settings.prefab";
            var stage=PrefabStageUtility.GetCurrentPrefabStage();bool staged=stage!=null&&stage.assetPath==path;
            var root=staged?stage.prefabContentsRoot:PrefabUtility.LoadPrefabContents(path);
            try
            {
                if(root.GetComponent<ProgressResetPanel>())return;
                var panel=(RectTransform)root.transform.Find("Panel");
                var back=panel.Find("Back").GetComponent<Button>();
                var controller=root.AddComponent<ProgressResetPanel>();
                controller.Open=Button(back,panel,"ResetProgress","reset.open",new Vector2(0,-157),new Vector2(330,46));
                controller.OpenLabel=controller.Open.GetComponentInChildren<LocalizedLabel>();
                var backRect=(RectTransform)back.transform;backRect.anchoredPosition=new Vector2(0,-221);backRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,48);
                var shade=new GameObject("ResetConfirmation",typeof(RectTransform),typeof(Image));shade.transform.SetParent(root.transform,false);
                var full=(RectTransform)shade.transform;full.anchorMin=Vector2.zero;full.anchorMax=Vector2.one;full.offsetMin=full.offsetMax=Vector2.zero;
                shade.GetComponent<Image>().color=new Color(.015f,.015f,.025f,.85f);
                var card=new GameObject("Panel",typeof(RectTransform),typeof(Image));card.transform.SetParent(shade.transform,false);
                var rect=(RectTransform)card.transform;rect.sizeDelta=new Vector2(550,330);
                var image=card.GetComponent<Image>();image.sprite=panel.GetComponent<Image>().sprite;image.type=Image.Type.Sliced;
                var title=UnityEngine.Object.Instantiate(panel.Find("Title").gameObject,card.transform).GetComponent<TMP_Text>();
                Label(title,"reset.title",new Vector2(0,107),new Vector2(510,58));title.fontSize=28;
                var body=UnityEngine.Object.Instantiate(panel.Find("MusicLabel").gameObject,card.transform).GetComponent<TMP_Text>();
                Label(body,"reset.body",new Vector2(0,15),new Vector2(480,116));body.fontSize=20;body.textWrappingMode=TextWrappingModes.Normal;
                controller.Confirm=Button(back,card.transform,"ConfirmReset","reset.confirm",new Vector2(-125,-112),new Vector2(220,48));
                controller.Cancel=Button(back,card.transform,"CancelReset","reset.cancel",new Vector2(125,-112),new Vector2(220,48),false);
                controller.Confirmation=shade;shade.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{if(!staged)PrefabUtility.UnloadPrefabContents(root);}
        }
        static Button Button(Button template,Transform parent,string name,string key,Vector2 position,Vector2 size,bool danger=true)
        {
            var button=UnityEngine.Object.Instantiate(template,parent);button.name=name;button.onClick=new Button.ButtonClickedEvent();
            var icon=button.transform.Find("ButtonIcon");if(icon)UnityEngine.Object.DestroyImmediate(icon.gameObject);
            var rect=(RectTransform)button.transform;rect.anchoredPosition=position;rect.sizeDelta=size;
            if(danger)button.GetComponent<Image>().color=new Color(1,.55f,.55f);
            var text=button.GetComponentInChildren<TMP_Text>();Label(text,key,Vector2.zero,size-new Vector2(12,8));text.alignment=TextAlignmentOptions.Center;
            return button;
        }
        static void Label(TMP_Text text,string key,Vector2 position,Vector2 size)
        {
            var localized=text.GetComponent<LocalizedLabel>();if(!localized)localized=text.gameObject.AddComponent<LocalizedLabel>();localized.Key=key;
            text.text=ReworkedText.Get(key);text.alignment=TextAlignmentOptions.Center;
            text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(.5f,.5f);text.rectTransform.anchoredPosition=position;text.rectTransform.sizeDelta=size;
        }
    }
}
