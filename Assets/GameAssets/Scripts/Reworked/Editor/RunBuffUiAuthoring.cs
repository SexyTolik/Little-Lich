using System.IO;
using UnityEditor;
using UnityEngine;
namespace LittleLich.Reworked.Editor
{
    [InitializeOnLoad]
    public static class RunBuffUiAuthoring
    {
        static RunBuffUiAuthoring(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string path="Temp/run-buff-ui-command.txt";
            if(!File.Exists(path)||EditorApplication.isCompiling||EditorApplication.isUpdating||BuildPipeline.isBuildingPlayer)return;
            var command=File.ReadAllText(path).Trim();File.Delete(path);
            if(command=="test")Run();
        }
        [MenuItem("Little Lich/First Play/Verify run buffs and automatic rewards")]
        public static void Run()
        {
            if(!EditorApplication.isPlaying)throw new System.InvalidOperationException("Enter Play Mode before running this verification.");
            new GameObject("Run rewards verification").AddComponent<RunRewardsProbe>().Run();
        }
    }
}
