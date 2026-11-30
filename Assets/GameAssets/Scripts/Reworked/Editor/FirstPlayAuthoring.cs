using System.IO;
using UnityEditor;
using UnityEngine;
namespace LittleLich.Reworked.Editor
{
    [InitializeOnLoad]
    public static class FirstPlayAuthoring
    {
        const string Active="LittleLich.FirstPlay.Verifying", Pending="LittleLich.FirstPlay.Pending";
        static FirstPlayAuthoring(){EditorApplication.playModeStateChanged+=Changed;EditorApplication.update+=Poll;}
        static bool weaponsPending;
        static void Poll(){if(weaponsPending&&EditorApplication.isPlaying){var lab=Object.FindFirstObjectByType<WeaponLab>();if(lab&&lab.Ready){weaponsPending=false;WeaponLabVerification.Run();}}const string path="Temp/firstplay-command.txt";if(!File.Exists(path)||EditorApplication.isCompiling||EditorApplication.isUpdating||BuildPipeline.isBuildingPlayer)return;var command=File.ReadAllText(path).Trim();File.Delete(path);if(command=="tests")Run();else if(command=="restore")FirstPlayProbe.Restore();else if(command=="weapons"&&EditorApplication.isPlaying){UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/Editor/WeaponLab.unity",new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));weaponsPending=true;}}
        [MenuItem("Little Lich/First Play/Run verification")]
        public static void Run()
        {
            if(SessionState.GetBool(Active,false))throw new System.InvalidOperationException("First play verification is already running");
            File.WriteAllText("Temp/firstplay-profile-backup.txt",PlayerPrefs.GetString("LittleLich.Reworked.Profile"));
            SessionState.SetBool(Active,true);
            if(EditorApplication.isPlaying)Boot();else{SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        }
        static void Changed(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);Boot();}
            if(state==PlayModeStateChange.ExitingPlayMode&&SessionState.GetBool(Active,false)){FirstPlayProbe.Restore();SessionState.SetBool(Pending,false);}
        }
        static void Boot(){Application.runInBackground=true;new GameObject("First play verification").AddComponent<FirstPlayProbe>().Run();}
    }
}
