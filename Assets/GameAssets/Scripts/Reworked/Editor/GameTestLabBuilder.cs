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
    [InitializeOnLoad]
    public static class GameTestLabBuilder
    {
        public const string ScenePath="Assets/Scenes/Editor/GameTestLab.unity";
        static GameTestLabBuilder(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string request="Temp/game-test-lab-command.txt";
            if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            try
            {
                string command=File.ReadAllText(request).Trim();File.Delete(request);
                if(command=="create")Create();else if(command=="open")Open();else throw new ArgumentException(command);
                File.WriteAllText("Temp/game-test-lab-result.txt",command+" OK "+DateTime.UtcNow);
            }
            catch(Exception exception){File.WriteAllText("Temp/game-test-lab-result.txt",exception.ToString());Debug.LogException(exception);}
        }
        [MenuItem("Little Lich/Testing/Create game test lab (if absent)")]
        public static void Create()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            if(File.Exists(ScenePath)){Open();return;}
            if(Enumerable.Range(0,EditorSceneManager.sceneCount).Select(EditorSceneManager.GetSceneAt).Any(x=>x.isDirty))throw new InvalidOperationException("Save current scene changes first.");
            Directory.CreateDirectory("Assets/Scenes/Editor");AssetDatabase.Refresh();
            if(!File.Exists(ScenePath) && !AssetDatabase.CopyAsset("Assets/Scenes/ReworkedArena.unity",ScenePath))throw new IOException("Could not copy the arena scene.");
            var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var session=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<ArenaSession>(true)).Single();
            session.IsContentLab=true;session.IsWeaponLab=false;
            var lab=session.GetComponent<GameTestLab>();if(!lab)lab=session.gameObject.AddComponent<GameTestLab>();lab.Session=session;
            var hud=session.GetComponent<GameTestLabHud>();
            if(!hud)
            {
                hud=session.gameObject.AddComponent<GameTestLabHud>();hud.Lab=lab;
                hud.Font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/GameAssets/Reworked/Fonts/ArenaFont.asset");hud.CreateView();
            }
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save GameTestLab.");
            EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(x=>x.path!=ScenePath).ToArray();
            AssetDatabase.SaveAssets();
            var balance=session.Balance;
            File.WriteAllText("Temp/game-test-lab-catalog.txt",$"Rooms: {balance.Rooms.Length}\nWeapons: {balance.Weapons.Length}\nEnemies: {balance.Enemies.Length}\nMinions: {balance.Minions.Length}\nMeta: {balance.MetaUpgrades.Upgrades.Length}\n"+
                string.Join("\n",balance.Weapons.Select(x=>x.name))+"\nENEMIES\n"+string.Join("\n",balance.Enemies.Select(x=>x.Unit.name))+"\nMINIONS\n"+string.Join("\n",balance.Minions.Select(x=>x.Unit.name)));
        }
        [MenuItem("Little Lich/Testing/Open game test lab")]
        public static void Open(){if(!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);}
    }
    public sealed class GameTestLabBuildGuard : IProcessSceneWithReport
    {
        public int callbackOrder=>0;
        public void OnProcessScene(Scene scene,BuildReport report)
        {
            if(report!=null && scene.path==GameTestLabBuilder.ScenePath)throw new BuildFailedException("GameTestLab is an Editor test scene. Remove it from this build profile.");
        }
    }
}
