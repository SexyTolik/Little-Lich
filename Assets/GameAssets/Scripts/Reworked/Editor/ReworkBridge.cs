using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LittleLich.Reworked.Editor
{
    // Local, explicit editor commands; never evaluates arbitrary source text.
    [InitializeOnLoad]
    public static class ReworkBridge
    {
        static ReworkBridge() { EditorApplication.update += Poll; }
        static void Poll()
        {
            const string request = "Temp/rework-command.txt";
            if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string command;
            try { command = File.ReadAllText(request).Trim(); File.Delete(request); }
            catch (IOException) { return; }
            try
            {
                if (command == "inspect") Inspect();
                else if (command == "refresh") AssetDatabase.Refresh();
                else if (command == "recover-authoring")
                {
                    foreach(var scene in Enumerable.Range(0,EditorSceneManager.sceneCount).Select(EditorSceneManager.GetSceneAt).ToArray())
                        if(string.IsNullOrEmpty(scene.path) && scene.GetRootGameObjects().Any(x=>x.name=="Reworked Arena — Systems")) EditorSceneManager.CloseScene(scene,true);
                }
                else if (command == "build") ReworkArenaBuilder.Build();
                else if (command == "weapon-build") WeaponLabBuilder.Build();
                else if (command == "weapon-open") WeaponLabBuilder.Open();
                else if (command == "weapon-verify") WeaponLabVerification.Run();
                else if (command == "arena-open") EditorSceneManager.OpenScene(ReworkArenaBuilder.ScenePath);
                else if (command == "play") { Application.runInBackground = true; EditorApplication.isPlaying = true; }
                else if (command == "stop") EditorApplication.isPlaying = false;
                else if (command == "verify") ReworkVerification.Run();
                else if (command == "build-web") ReworkBuilds.WebAt("C:/gamebuild");
                else if (command == "capture") Capture();
                else if (command == "preview")
                {
                    var session=UnityEngine.Object.FindFirstObjectByType<ArenaSession>();session.Begin();
                    Camera.main.transform.position=new Vector3(0,2,-10);Camera.main.orthographicSize=12.5f;Capture();Camera.main.orthographicSize=6.75f;
                }
                else if (command == "menu") EditorSceneManager.OpenScene("Assets/Scenes/ReworkedMenu.unity");
                else if (command == "launch") UnityEngine.Object.FindFirstObjectByType<ReworkedMenuNavigation>().LaunchArena();
                File.WriteAllText("Temp/rework-result.txt", command + " OK " + DateTime.UtcNow);
            }
            catch (Exception e) { File.WriteAllText("Temp/rework-result.txt", e.ToString()); Debug.LogException(e); }
        }
        static void Inspect()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/InfinityArena.unity", OpenSceneMode.Additive);
            var b = new StringBuilder();
            foreach (var root in scene.GetRootGameObjects())
            {
                b.AppendLine("ROOT " + root.name + " " + root.transform.position);
                foreach (var t in root.GetComponentsInChildren<Tilemap>(true))
                {
                    var tiles = t.GetTilesBlock(t.cellBounds).Where(x => x != null).GroupBy(x => x).OrderByDescending(x => x.Count());
                    b.AppendLine("TILEMAP " + t.name + " bounds " + t.cellBounds + " scale " + t.transform.lossyScale);
                    foreach (var g in tiles.Take(12)) b.AppendLine(g.Count() + " " + AssetDatabase.GetAssetPath(g.Key));
                }
            }
            File.WriteAllText("Temp/rework-inspect.txt", b.ToString());
            EditorSceneManager.CloseScene(scene, true);
        }
        static void Capture()
        {
            var cam = Camera.main;
            var canvases=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
            foreach(var canvas in canvases) { canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=1; }
            Canvas.ForceUpdateCanvases();
            var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280,720,TextureFormat.RGB24,false); tex.ReadPixels(new Rect(0,0,1280,720),0,0); tex.Apply();
            File.WriteAllBytes("Temp/rework-camera.png", tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
            foreach(var canvas in canvases) canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        }
    }
}
