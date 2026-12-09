using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LittleLich.Reworked.Editor
{
    public static partial class RoomTilemapAuthoring
    {
        [MenuItem("Little Lich/Rooms/Capture accepted cemetery reference")]
        public static void CaptureCemeteryReference()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||BuildPipeline.isBuildingPlayer)throw new InvalidOperationException("Edit Mode only.");
            const string path=Rooms+"/AbandonedCemetery.prefab";
            const string destination=Review+"/AcceptedReference";
            Directory.CreateDirectory(destination);
            var report=new List<string>{"AbandonedCemetery: user-authored visual reference, accepted 2026-12-01", "Editor version: "+Application.unityVersion,"Play Mode: false; player build: false"};
            var stage=PrefabStageUtility.GetCurrentPrefabStage();
            report.Add("Open prefab stage: "+(stage?stage.assetPath:"none"));
            if(stage&&stage.assetPath==path&&stage.scene.isDirty)
            {
                File.Copy(path,"Temp/AbandonedCemetery-before-reference-save.prefab",true);
                PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot,path);
                report.Add("Saved the user's pending prefab-stage edits before taking the reference.");
            }
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            int tilesCount=0,missingSprites=0;var sources=new HashSet<string>();
            foreach(var map in prefab.GetComponentsInChildren<Tilemap>(true))
            {
                int count=0;
                foreach(var cell in map.cellBounds.allPositionsWithin)
                {
                    var tile=map.GetTile(cell);if(!tile)continue;count++;tilesCount++;
                    var sprite=map.GetSprite(cell);if(!sprite){missingSprites++;continue;}
                    sources.Add(AssetDatabase.GetAssetPath(sprite.texture));
                }
                report.Add("Tilemap: "+map.name+"; cells="+count+"; bounds="+map.cellBounds+"; scale="+map.transform.lossyScale);
            }
            foreach(var source in sources.OrderBy(x=>x))
            {
                var importer=AssetImporter.GetAtPath(source) as TextureImporter;
                report.Add("Texture: "+source+"; filter="+importer?.filterMode+"; mipmaps="+importer?.mipmapEnabled+"; compression="+importer?.textureCompression);
            }
            report.Add("Placed tiles="+tilesCount+"; missing tile sprites="+missingSprites);
            if(missingSprites!=0)throw new InvalidOperationException("Missing tile sprites: "+missingSprites);
            report.Add("Prefab GUID="+AssetDatabase.AssetPathToGUID(path));
            File.Copy(path,destination+"/AbandonedCemetery.prefab.snapshot",true);
            File.Copy(path+".meta",destination+"/AbandonedCemetery.prefab.meta.snapshot",true);
            File.WriteAllText(CemeteryReference,"Accepted user-authored visual reference: AbandonedCemetery.\nDo not regenerate this prefab, its palette, or reset its tile colors/transforms.\nReference: Documentation/Reworked/RoomVisuals/AcceptedReference/README.md\nFurther manual editing remains supported.\n");
            AssetDatabase.ImportAsset(CemeteryReference);
            File.WriteAllLines(destination+"/Editor-inspection.txt",report);
            File.WriteAllText("Temp/cemetery-reference-result.txt","SUCCESS: inspected and preserved user-authored room; authoritative visual reference is the native Scene View observation.");
        }
    }
}
