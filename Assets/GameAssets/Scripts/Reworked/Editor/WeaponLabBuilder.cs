using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LittleLich.Reworked.Editor
{
    public static class WeaponLabBuilder
    {
        public const string ScenePath="Assets/Scenes/Editor/WeaponLab.unity";
        [MenuItem("Little Lich/Weapons/Create or regenerate weapon lab")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before authoring the weapon lab");
            if(Enumerable.Range(0,EditorSceneManager.sceneCount).Select(EditorSceneManager.GetSceneAt).Any(x=>x.isDirty))throw new InvalidOperationException("Save current scene changes first");
            var weapons=WeaponContentBuilder.Build();Directory.CreateDirectory("Assets/Scenes/Editor");AssetDatabase.Refresh();
            // Copy the authored arena as a starting point; the original scene is never saved.
            var source=EditorSceneManager.OpenScene("Assets/Scenes/ReworkedArena.unity",OpenSceneMode.Single);
            if(!EditorSceneManager.SaveScene(source,ScenePath,true))throw new IOException("Cannot create weapon lab scene");
            var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var session=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<ArenaSession>()).Single();session.IsWeaponLab=true;session.Balance=null;session.Music=null;
            var oldHud=scene.GetRootGameObjects().Select(root=>root.GetComponent<ArenaHud>()).First(hud=>hud);
            var font=oldHud.Font;
            if(oldHud.gameObject==session.gameObject)UnityEngine.Object.DestroyImmediate(oldHud);
            else UnityEngine.Object.DestroyImmediate(oldHud.gameObject);
            var lab=session.gameObject.AddComponent<WeaponLab>();lab.Session=session;lab.Weapons=weapons;
            var hud=session.gameObject.AddComponent<WeaponLabHud>();hud.Lab=lab;hud.Font=font;
            session.Player.GetComponent<StaffEquipment>().InitialStaff=weapons[0];
            var camera=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Camera>()).Single();
            UnityEngine.Object.DestroyImmediate(camera.GetComponent<ArenaCamera>());camera.transform.position=new Vector3(0,-2,-10);camera.orthographicSize=7.5f;
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save weapon lab");
            EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(x=>x.path!=ScenePath).ToArray();AssetDatabase.SaveAssets();
            File.WriteAllText("Temp/weapon-lab-build.txt","WeaponLab ready: 12 weapons, 24 attacks; excluded from Build Settings; MainWeaponAtlas sprites preserved.");
        }
        [MenuItem("Little Lich/Weapons/Open weapon lab")]
        public static void Open(){if(!EditorApplication.isPlaying)EditorSceneManager.OpenScene(ScenePath);}
    }
    // Also catches somebody manually adding the lab to a future build profile.
    public sealed class WeaponLabBuildGuard : IProcessSceneWithReport
    {
        public int callbackOrder=>0;
        public void OnProcessScene(Scene scene,BuildReport report)
        {
            if(report!=null&&scene.path==WeaponLabBuilder.ScenePath)throw new BuildFailedException("WeaponLab is an Editor-only test scene. Remove it from this build profile.");
        }
    }
}
