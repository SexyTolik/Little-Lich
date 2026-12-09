using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LittleLich.Reworked.Editor
{
    [InitializeOnLoad]
    public static class RoomSortingAuthoring
    {
        const string Room="Assets/GameAssets/Reworked/Rooms/Concepts/AbandonedCemetery.prefab";
        const string Docs="Documentation/Reworked/DepthSorting";
        static RoomSortingAuthoring(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string request="Temp/room-sorting-command.txt";
            if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying)return;
            string command=File.ReadAllText(request).Trim();File.Delete(request);
            try
            {
                if(command=="inspect")Inspect();
                else if(command=="apply")Apply();
                else if(command=="inspect-all")InspectAll();
                else if(command=="apply-all")
                {
                    foreach(string path in Directory.GetFiles("Assets/GameAssets/Reworked/Rooms/Concepts","*.prefab"))Apply(path);
                }
                File.WriteAllText("Temp/room-sorting-result.txt",command+" OK");
            }
            catch(Exception e){File.WriteAllText("Temp/room-sorting-result.txt",e.ToString());Debug.LogException(e);}
        }
        static void Layers()
        {
            foreach(string name in new[]{RoomVisualSorting.Ground,RoomVisualSorting.GroundDetails,RoomVisualSorting.World,RoomVisualSorting.Foreground,RoomVisualSorting.Feedback})
            {
                if(SortingLayer.layers.Any(x=>x.name==name))continue;
                var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
                var layers=tags.FindProperty("m_SortingLayers");int last=layers.arraySize;layers.InsertArrayElementAtIndex(last);
                uint id;do{id=BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(),0);}while(id==0||SortingLayer.layers.Any(x=>unchecked((uint)x.id)==id));
                layers.GetArrayElementAtIndex(last).FindPropertyRelative("uniqueID").longValue=id;
                layers.GetArrayElementAtIndex(last).FindPropertyRelative("locked").boolValue=false;
                layers.GetArrayElementAtIndex(last).FindPropertyRelative("name").stringValue=name;
                if(name!=RoomVisualSorting.Feedback)
                {
                    int index=0;while(index<last&&layers.GetArrayElementAtIndex(index).FindPropertyRelative("name").stringValue!="Default")index++;
                    layers.MoveArrayElement(last,index);
                }
                tags.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        public static string VisualHash(GameObject root)
        {
            var data=new StringBuilder();
            foreach(var map in root.GetComponentsInChildren<Tilemap>(true).OrderBy(x=>x.name))
            {
                data.Append(map.name).Append(map.transform.localToWorldMatrix.ToString("F6")).Append(map.tileAnchor).Append(map.color).Append(map.orientationMatrix.ToString("F6"));
                foreach(var cell in map.cellBounds.allPositionsWithin)if(map.HasTile(cell))
                    data.Append(cell).Append(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(map.GetTile(cell)))).Append(map.GetColor(cell)).Append(map.GetTransformMatrix(cell).ToString("F6")).Append(map.GetTileFlags(cell));
            }
            using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(data.ToString()))).Replace("-","");
        }
        static void InspectAll()
        {
            var report=new StringBuilder();
            foreach(string path in Directory.GetFiles("Assets/GameAssets/Reworked/Rooms/Concepts","*.prefab"))
            {
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    report.AppendLine("ROOM "+root.name);
                    foreach(var map in root.GetComponentsInChildren<Tilemap>(true))
                    {
                        var tiles=new HashSet<string>();int count=0;
                        foreach(var cell in map.cellBounds.allPositionsWithin)if(map.HasTile(cell)){count++;tiles.Add(map.GetTile(cell).name);}
                        report.AppendLine("  "+map.name+" cells "+count+" order "+map.GetComponent<TilemapRenderer>().sortingOrder+" examples "+string.Join(", ",tiles.Take(16)));
                    }
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            File.WriteAllText(Docs+"/AllRoomsInventory.txt",report.ToString());
        }
        static void Apply()=>Apply(Room);
        static void Apply(string room)
        {
            room=room.Replace('\\','/');
            Layers();
            const string path="Assets/GameAssets/Reworked/Presentation/WorldOccluder.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(Resources.Load<Shader>("WorldOccluder"));AssetDatabase.CreateAsset(material,path);}
            var root=PrefabUtility.LoadPrefabContents(room);var report=new StringBuilder();
            try
            {
                string before=VisualHash(root);
                if(!root.GetComponent<RoomVisualSorting>())root.AddComponent<RoomVisualSorting>();
                foreach(var map in root.GetComponentsInChildren<Tilemap>(true))
                {
                    var renderer=map.GetComponent<TilemapRenderer>();
                    bool ground=map.name.StartsWith("01")||map.name.StartsWith("02")||map.name.StartsWith("03");
                    bool details=RoomTileRules.GroundDetailsMap(map.name);
                    bool trim=RoomTileRules.WallTrimMap(map.name);
                    int order=renderer.sortingOrder;
                    bool alreadyGround=renderer.sortingLayerName==RoomVisualSorting.Ground;
                    renderer.sortingLayerName=details?RoomVisualSorting.GroundDetails:ground?RoomVisualSorting.Ground:trim||map.name.StartsWith("06")?RoomVisualSorting.Foreground:RoomVisualSorting.World;
                    // Preserve the order of overlapping terrain, banks, paving and sigils.
                    renderer.sortingOrder=details?-30:ground?(alreadyGround?order:order+600):0;
                    if(!ground&&!details&&!trim){renderer.mode=TilemapRenderer.Mode.Individual;renderer.sharedMaterial=material;}
                    report.AppendLine(map.name+": "+renderer.sortingLayerName+" / "+renderer.sortingOrder+" / "+renderer.mode);
                }
                var environment=root.GetComponent<ArenaRoom>().Environment;
                if(environment)
                {
                    Set(environment.AuraRing,RoomVisualSorting.GroundDetails,-20);
                    Set(environment.Corruption,RoomVisualSorting.GroundDetails,-10);
                    if(environment.Cloud)Set(environment.Cloud.Graphics,RoomVisualSorting.Foreground,0);
                    foreach(var prop in environment.Props)if(prop)
                    {
                        Set(prop.HealthTrack,RoomVisualSorting.Feedback,10);Set(prop.HealthFill,RoomVisualSorting.Feedback,11);
                        if(prop.Rubble)foreach(var sprite in prop.Rubble.GetComponentsInChildren<SpriteRenderer>(true))Set(sprite,RoomVisualSorting.GroundDetails,0);
                    }
                }
                string after=VisualHash(root);if(before!=after)throw new Exception("Tile composition changed");
                PrefabUtility.SaveAsPrefabAsset(root,room);
                report.AppendLine("Tile composition hash unchanged: "+after);
                report.AppendLine("Layers: "+string.Join(", ",SortingLayer.layers.Select(x=>x.name+"="+x.value)));
                File.WriteAllText(Docs+"/Installation-"+Path.GetFileNameWithoutExtension(room)+".txt",report.ToString());
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        static void Set(Renderer renderer,string layer,int order){if(renderer){renderer.sortingLayerName=layer;renderer.sortingOrder=order;}}
        static void Inspect()
        {
            var root=PrefabUtility.LoadPrefabContents(Room);var report=new StringBuilder();
            try
            {
                foreach(var map in root.GetComponentsInChildren<Tilemap>(true))
                {
                    var renderer=map.GetComponent<TilemapRenderer>();
                    report.AppendLine($"MAP {map.name} anchor {map.tileAnchor} transform {map.transform.localToWorldMatrix} order {renderer.sortingOrder} mode {renderer.mode}");
                    var occupied=new List<Vector3Int>();foreach(var position in map.cellBounds.allPositionsWithin)if(map.HasTile(position))occupied.Add(position);
                    foreach(var cells in occupied.GroupBy(x=>map.GetTile(x).name))
                    {
                        var cell=cells.First();var sprite=map.GetSprite(cell);
                        report.AppendLine($"  {cells.Count()} x {cells.Key} example {cell}: sprite {sprite?.name} rect {sprite?.rect} pivot {sprite?.pivot} bounds {sprite?.bounds} cellmatrix {map.GetTransformMatrix(cell)}");
                    }
                }
                foreach(var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))report.AppendLine($"SPRITE {renderer.name} enabled {renderer.enabled} active {renderer.gameObject.activeInHierarchy} order {renderer.sortingOrder} position {renderer.transform.position} bounds {renderer.bounds}");
                File.WriteAllText(Docs+"/Inventory.txt",report.ToString());
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
    }
}
