using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;
namespace LittleLich.Reworked.Editor
{
    [InitializeOnLoad]
    public static class RoomAmbientAuthoring
    {
        const string Docs="Documentation/Reworked/RoomAnimations";
        static RoomAmbientAuthoring(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string request="Temp/room-ambient-command.txt";
            if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying)return;
            string command;try{command=File.ReadAllText(request).Trim();File.Delete(request);}catch(IOException){return;}
            try{if(command=="export")Export();else if(command=="apply")Apply();else throw new Exception(command);File.WriteAllText("Temp/room-ambient-result.txt",command+" OK "+DateTime.UtcNow.ToString("O"));}
            catch(Exception e){File.WriteAllText("Temp/room-ambient-result.txt",e.ToString());Debug.LogException(e);}
        }
        [Serializable]public class Entry{public string Key,Kind,Texture;public Rect Rect;public Vector2 Pivot;public float Ppu;public string[] Tiles;}
        [Serializable]public class Manifest{public Entry[] Entries;}
        static bool Relevant(string name)=>new[]{"Flame","Brazier","Amber","Torch","Reeds","Wheat"}.Any(name.Contains);
        static string Signature(Sprite s)=>AssetDatabase.GetAssetPath(s.texture)+"|"+s.rect+"|"+s.pivot+"|"+s.pixelsPerUnit;
        [MenuItem("Little Lich/Rooms/Install three-frame ambient tiles")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Docs+"/manifest.json"));
            const string tiles="Assets/GameAssets/Reworked/Tileset/Animated";Directory.CreateDirectory(tiles);AssetDatabase.Refresh();
            var replacements=new Dictionary<Tile,RoomAnimatedTile>();
            foreach(var e in manifest.Entries)
            {
                var frames=new Sprite[3];
                for(int f=0;f<3;f++)
                {
                    string path="Assets/GameAssets/Reworked/GFX/Sprites/Environment/Animations/"+e.Key+"/"+f+".png";
                    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=e.Ppu;
                    var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2((e.Pivot.x+2)/(e.Rect.width+4),(e.Pivot.y+2)/(e.Rect.height+4));importer.SetTextureSettings(settings);
                    importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.maxTextureSize=128;importer.SaveAndReimport();
                    frames[f]=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(!frames[f])throw new Exception("Missing frame "+path);
                }
                foreach(string path in e.Tiles)
                {
                    var source=AssetDatabase.LoadAssetAtPath<Tile>(path);if(!source)throw new Exception("Missing tile "+path);
                    string target=tiles+"/"+source.name+".asset";var animated=AssetDatabase.LoadAssetAtPath<RoomAnimatedTile>(target);
                    if(!animated){animated=ScriptableObject.CreateInstance<RoomAnimatedTile>();AssetDatabase.CreateAsset(animated,target);}
                    animated.name=source.name;animated.sprite=source.sprite;animated.color=source.color;animated.transform=source.transform;animated.flags=source.flags;animated.colliderType=source.colliderType;animated.gameObject=source.gameObject;
                    animated.Frames=frames;animated.FramesPerSecond=e.Kind=="Fire"?6:e.Kind=="Reeds"?2.5f:3;EditorUtility.SetDirty(animated);AssetDatabase.SaveAssetIfDirty(animated);replacements[source]=animated;
                }
            }
            var report=new List<string>();
            foreach(var folder in new[]{"Assets/GameAssets/Reworked/Rooms/Concepts","Assets/GameAssets/Reworked/Tileset/Palettes"})foreach(string path in Directory.GetFiles(folder,"*.prefab"))
            {
                var root=PrefabUtility.LoadPrefabContents(path);int count=0;
                try
                {
                    foreach(var map in root.GetComponentsInChildren<Tilemap>(true))foreach(var cell in map.cellBounds.allPositionsWithin)
                    {
                        var source=map.GetTile<Tile>(cell);if(!source||!replacements.TryGetValue(source,out var animated))continue;
                        var color=map.GetColor(cell);var matrix=map.GetTransformMatrix(cell);var flags=map.GetTileFlags(cell);
                        map.SetTile(cell,animated);map.SetTileFlags(cell,TileFlags.None);map.SetColor(cell,color);map.SetTransformMatrix(cell,matrix);map.SetTileFlags(cell,flags);count++;
                    }
                    if(count>0)PrefabUtility.SaveAsPrefabAsset(root,path);report.Add(Path.GetFileNameWithoutExtension(path)+": animated cells="+count);
                }finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            File.WriteAllLines(Docs+"/installation.txt",report);
        }
        static void Export()
        {
            Directory.CreateDirectory(Docs+"/Originals");var groups=new Dictionary<string,(Sprite sprite,List<string> tiles)>();
            foreach(var path in Directory.GetFiles("Assets/GameAssets/Reworked/Rooms/Concepts","*.prefab"))
            {
                var root=PrefabUtility.LoadPrefabContents(path);
                try{foreach(var map in root.GetComponentsInChildren<Tilemap>(true))foreach(var cell in map.cellBounds.allPositionsWithin)
                {
                    var tile=map.GetTile<Tile>(cell);if(!tile||!Relevant(tile.name)||!tile.sprite)continue;
                    var key=Signature(tile.sprite);if(!groups.TryGetValue(key,out var entry))entry=(tile.sprite,new List<string>());entry.tiles.Add(AssetDatabase.GetAssetPath(tile));groups[key]=entry;
                }}finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            var entries=new List<Entry>();int index=0;
            foreach(var group in groups.Values.OrderBy(e=>e.tiles[0]))
            {
                var s=group.sprite;string key=index++.ToString("D2")+"_"+s.name;string kind=group.tiles.Any(t=>t.Contains("Reeds"))?"Reeds":group.tiles.Any(t=>t.Contains("Wheat"))?"Wheat":"Fire";
                string path=AssetDatabase.GetAssetPath(s.texture);var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes(path));
                var crop=new Texture2D((int)s.rect.width,(int)s.rect.height,TextureFormat.RGBA32,false);crop.SetPixels(texture.GetPixels((int)s.rect.x,(int)s.rect.y,crop.width,crop.height));crop.Apply();File.WriteAllBytes(Docs+"/Originals/"+key+".png",crop.EncodeToPNG());
                entries.Add(new Entry{Key=key,Kind=kind,Texture=path,Rect=s.rect,Pivot=s.pivot,Ppu=s.pixelsPerUnit,Tiles=group.tiles.Distinct().OrderBy(x=>x).ToArray()});Object.DestroyImmediate(texture);Object.DestroyImmediate(crop);
            }
            File.WriteAllText(Docs+"/manifest.json",JsonUtility.ToJson(new Manifest{Entries=entries.ToArray()},true));
        }
    }
}
