using System.IO;
using UnityEditor;
using UnityEngine;
namespace LittleLich.Reworked.Editor
{
    // Editor-only presentation verification. Does not author prefabs or build players.
    [InitializeOnLoad]
    public static class TutorialPresentationAuthoring
    {
        const string Pending="LittleLich.TutorialPresentation.Pending";
        static TutorialPresentationAuthoring(){EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=Changed;}
        static void Poll()
        {
            const string path="Temp/tutorial-ui-command.txt";
            if(!File.Exists(path)||EditorApplication.isCompiling||EditorApplication.isUpdating||BuildPipeline.isBuildingPlayer)return;
            var command=File.ReadAllText(path).Trim();File.Delete(path);
            if(command=="reading-test")Run();
            else if(command=="screen"&&EditorApplication.isPlaying)ScreenCapture.CaptureScreenshot("Temp/tutorial-ui-screen.png");
        }
        [MenuItem("Little Lich/First Play/Verify tutorial presentation")]
        public static void Run()
        {
            if(BuildPipeline.isBuildingPlayer)return;
            if(EditorApplication.isPlaying)Boot();
            else{SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        }
        static void Changed(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);Boot();}
            if(state==PlayModeStateChange.ExitingPlayMode)SessionState.SetBool(Pending,false);
        }
        static void Boot(){Application.runInBackground=true;new GameObject("Tutorial presentation verification").AddComponent<TutorialPresentationProbe>().Run();}
    }
}
