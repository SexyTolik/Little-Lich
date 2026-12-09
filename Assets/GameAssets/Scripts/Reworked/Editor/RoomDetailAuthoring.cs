using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LittleLich.Reworked.Editor
{
    [InitializeOnLoad]
    public static class RoomDetailAuthoring
    {
        const string Rooms="Assets/GameAssets/Reworked/Rooms/Concepts";
        const string Docs="Documentation/Reworked/WallEdgesAndPebbles";
        static RoomDetailAuthoring(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string file="Temp/room-detail-command.txt";
            if(!File.Exists(file)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying)return;
            string command=File.ReadAllText(file).Trim();File.Delete(file);
            try{if(command=="inspect")Inspect();else if(command=="apply")Apply();else if(command=="trim-foreground")TrimForeground();else throw new ArgumentException(command);File.WriteAllText("Temp/room-detail-result.txt",command+" OK");}
            catch(Exception e){File.WriteAllText("Temp/room-detail-result.txt",e.ToString());Debug.LogException(e);}
        }
        static void TrimForeground()
        {
            const string folder="Documentation/Reworked/WallTrimForeground";
            var world=AssetDatabase.LoadAssetAtPath<Material>("Assets/GameAssets/Reworked/Presentation/WorldOccluder.mat");
            world.SetFloat("_StencilValue",1);EditorUtility.SetDirty(world);AssetDatabase.SaveAssetIfDirty(world);
            const string materialPath="Assets/GameAssets/Reworked/Presentation/WallTrimForeground.mat";
            var cover=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(!cover){cover=new Material(world);AssetDatabase.CreateAsset(cover,materialPath);}
            // Opaque trim covers the body, weapon and any occlusion highlight below it.
            cover.SetFloat("_StencilValue",0);EditorUtility.SetDirty(cover);AssetDatabase.SaveAssetIfDirty(cover);
            var report=new StringBuilder();
            foreach(string file in Directory.GetFiles(Rooms,"*.prefab"))
            {
                string path=file.Replace('\\','/');var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    string before=ArtworkHash(root);int moved=0;
                    foreach(var source in root.GetComponentsInChildren<Tilemap>(true))
                    {
                        if(RoomTileRules.WallTrimMap(source.name)||source.GetComponent<TilemapRenderer>().sortingLayerName!=RoomVisualSorting.World)continue;
                        var cells=new List<Vector3Int>();foreach(var cell in source.cellBounds.allPositionsWithin)if(source.HasTile(cell)&&(RoomTileRules.WalkableWallTrim(source.GetTile(cell).name)||RoomTileRules.WalkableWallTrim(source.GetSprite(cell)?.name)))cells.Add(cell);
                        if(cells.Count==0)continue;
                        string name="09 Wall trim ("+source.name+")";var child=source.transform.parent.Find(name);
                        var target=child?child.GetComponent<Tilemap>():new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer)).GetComponent<Tilemap>();
                        target.transform.SetParent(source.transform.parent,false);target.transform.localPosition=source.transform.localPosition;target.transform.localRotation=source.transform.localRotation;target.transform.localScale=source.transform.localScale;
                        target.tileAnchor=source.tileAnchor;target.orientation=source.orientation;target.orientationMatrix=source.orientationMatrix;target.color=source.color;
                        var renderer=target.GetComponent<TilemapRenderer>();renderer.sortingLayerName=RoomVisualSorting.Foreground;renderer.sortingOrder=0;renderer.mode=TilemapRenderer.Mode.Individual;renderer.sharedMaterial=cover;renderer.enabled=source.GetComponent<TilemapRenderer>().enabled;
                        foreach(var cell in cells)
                        {
                            if(target.HasTile(cell))throw new Exception("Occupied trim cell "+name+" "+cell);
                            var tile=source.GetTile(cell);var matrix=source.GetTransformMatrix(cell);var color=source.GetColor(cell);var flags=source.GetTileFlags(cell);
                            target.SetTile(cell,tile);target.SetTileFlags(cell,TileFlags.None);target.SetColor(cell,color);target.SetTransformMatrix(cell,matrix);target.SetTileFlags(cell,flags);source.SetTile(cell,null);moved++;
                            foreach(var prop in root.GetComponentsInChildren<RoomDestructible>(true))
                            {
                                var groups=prop.TileArtwork.ToList();
                                foreach(var group in groups.ToArray())if(group.Map==source&&group.Cells.Contains(cell))
                                {
                                    group.Cells=group.Cells.Where(x=>x!=cell).ToArray();
                                    var destination=groups.FirstOrDefault(x=>x.Map==target);
                                    if(destination==null){destination=new RoomDestructible.TileArtworkGroup{Map=target};groups.Add(destination);}
                                    destination.Cells=destination.Cells.Append(cell).ToArray();
                                }
                                prop.TileArtwork=groups.Where(x=>x.Cells.Length>0).ToArray();
                            }
                        }
                    }
                    string after=ArtworkHash(root);if(before!=after)throw new Exception("Trim artwork moved: "+path);
                    if(moved>0)PrefabUtility.SaveAsPrefabAsset(root,path);
                    report.AppendLine(Path.GetFileNameWithoutExtension(path)+": foreground trim cells="+moved+"; artwork unchanged "+after);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            File.WriteAllText(folder+"/Installation.txt",report.ToString());
        }
        // Compare artwork in world space, allowing a cell to move to another editable map.
        public static string ArtworkHash(GameObject root)
        {
            var cells=new List<string>();
            foreach(var map in root.GetComponentsInChildren<Tilemap>(true))foreach(var cell in map.cellBounds.allPositionsWithin)if(map.HasTile(cell))
            {
                var matrix=map.transform.localToWorldMatrix*Matrix4x4.Translate(map.CellToLocalInterpolated((Vector3)cell+map.tileAnchor))*map.orientationMatrix*map.GetTransformMatrix(cell);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(map.GetTile(cell),out string guid,out long id);
                cells.Add(guid+"/"+id+"/"+matrix.ToString("F6")+"/"+(map.color*map.GetColor(cell))+"/"+map.GetTileFlags(cell));
            }
            cells.Sort(StringComparer.Ordinal);using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n",cells)))).Replace("-","");
        }
        static void Apply()
        {
            var report=new StringBuilder();
            foreach(string file in Directory.GetFiles(Rooms,"*.prefab"))
            {
                string path=file.Replace('\\','/');var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    string before=ArtworkHash(root);var room=root.GetComponent<ArenaRoom>();var removed=new HashSet<BoxCollider2D>();
                    foreach(var stamp in RoomGameplayRepair.Stamps(root))
                    {
                        if(!stamp.Map.Contains("/04 ")||!RoomTileRules.WalkableWallTrim(stamp.Sprite)&&!RoomTileRules.WalkableWallTrim(stamp.Tile))continue;
                        if(stamp.Cell.x<=-12||stamp.Cell.x>=11||stamp.Cell.y<=-10||stamp.Cell.y>=13)continue;
                        foreach(var box in room.Obstacles)if(box&&box.name.StartsWith("Masonry ")&&((Vector2)box.transform.TransformPoint(box.offset)-(Vector2)stamp.Center).sqrMagnitude<.00001f)
                        {removed.Add(box);report.AppendLine($"REMOVE {Path.GetFileNameWithoutExtension(path)} {stamp.Tile} {stamp.Cell} / {box.name}");}
                    }
                    room.Obstacles=room.Obstacles.Where(x=>x&&!removed.Contains(x)).ToArray();
                    foreach(var prop in root.GetComponentsInChildren<RoomDestructible>(true))
                    {
                        var previous=new[]{prop.Blocker}.Concat(prop.AdditionalBlockers).Where(x=>x).ToArray();
                        if(!previous.Any(removed.Contains))continue;
                        var remaining=previous.Where(x=>!removed.Contains(x)).ToArray();
                        if(remaining.Length==0)throw new Exception("Trim removal would leave a destructible without its solid base: "+prop.name);
                        prop.Blocker=remaining[0];prop.AdditionalBlockers=remaining.Skip(1).ToArray();
                    }
                    foreach(var box in removed)
                    {
                        if(box.transform.childCount==0&&box.GetComponents<Component>().Length==2)UnityEngine.Object.DestroyImmediate(box.gameObject);
                        else UnityEngine.Object.DestroyImmediate(box);
                    }
                    int moved=0;
                    foreach(var source in root.GetComponentsInChildren<Tilemap>(true))
                    {
                        if(RoomTileRules.GroundDetailsMap(source.name))continue;
                        var cells=new List<Vector3Int>();foreach(var cell in source.cellBounds.allPositionsWithin)if(source.HasTile(cell)&&RoomTileRules.SmallStone(source.GetTile(cell).name))cells.Add(cell);
                        if(cells.Count==0)continue;
                        string name="08 Ground details ("+source.name+")";var child=source.transform.parent.Find(name);
                        var target=child?child.GetComponent<Tilemap>():new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer)).GetComponent<Tilemap>();
                        target.transform.SetParent(source.transform.parent,false);target.transform.localPosition=source.transform.localPosition;target.transform.localRotation=source.transform.localRotation;target.transform.localScale=source.transform.localScale;
                        target.tileAnchor=source.tileAnchor;target.orientation=source.orientation;target.orientationMatrix=source.orientationMatrix;target.color=source.color;target.animationFrameRate=source.animationFrameRate;
                        var renderer=target.GetComponent<TilemapRenderer>();renderer.sortingLayerName=RoomVisualSorting.GroundDetails;renderer.sortingOrder=-30;renderer.mode=TilemapRenderer.Mode.Individual;renderer.sharedMaterial=AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");renderer.enabled=source.GetComponent<TilemapRenderer>().enabled;
                        foreach(var cell in cells)
                        {
                            if(target.HasTile(cell))throw new Exception("Occupied detail cell: "+name+" "+cell);
                            var tile=source.GetTile(cell);var matrix=source.GetTransformMatrix(cell);var color=source.GetColor(cell);var flags=source.GetTileFlags(cell);
                            // No destructible artwork currently contains these flat decorations.
                            if(root.GetComponentsInChildren<RoomDestructible>(true).Any(p=>p.TileArtwork.Any(g=>g.Map==source&&g.Cells.Contains(cell))))throw new Exception("Flat detail is owned by a destructible: "+tile.name);
                            target.SetTile(cell,tile);target.SetTileFlags(cell,TileFlags.None);target.SetColor(cell,color);target.SetTransformMatrix(cell,matrix);target.SetTileFlags(cell,flags);source.SetTile(cell,null);moved++;
                        }
                    }
                    string after=ArtworkHash(root);if(before!=after)throw new Exception("Artwork changed: "+path);
                    if(removed.Count>0||moved>0)PrefabUtility.SaveAsPrefabAsset(root,path);
                    report.AppendLine($"ROOM {Path.GetFileNameWithoutExtension(path)} removed={removed.Count} flat stones={moved} artwork unchanged {after}");
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            File.WriteAllText(Docs+"/Installation.txt",report.ToString());
        }
        static void Inspect()
        {
            var report=new StringBuilder();var signatures=new HashSet<string>();var textures=new Dictionary<string,Texture2D>();
            foreach(string file in Directory.GetFiles(Rooms,"*.prefab"))
            {
                var root=PrefabUtility.LoadPrefabContents(file.Replace('\\','/'));
                try
                {
                    report.AppendLine("ROOM "+Path.GetFileNameWithoutExtension(file));
                    foreach(var map in root.GetComponentsInChildren<Tilemap>(true))foreach(var cell in map.cellBounds.allPositionsWithin)
                    {
                        if(!map.HasTile(cell))continue;var sprite=map.GetSprite(cell);if(!sprite)continue;
                        string tile=map.GetTile(cell).name;
                        if(tile.Contains("Stones")||tile.Contains("Rubble")||tile.Contains("Chips")||tile.Contains("SmallRock"))report.AppendLine("SMALL "+tile+" "+cell+" "+sprite.rect);
                        if(!map.name.StartsWith("04")||(!tile.Contains("Masonry")&&!tile.StartsWith("01_tILESET")))continue;
                        string path=AssetDatabase.GetAssetPath(sprite.texture),key=path+sprite.rect;
                        if(signatures.Add(key))
                        {
                            if(!textures.TryGetValue(path,out var texture)){texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes(path));textures.Add(path,texture);}
                            var rect=sprite.rect;int count=0,minX=10000,minY=10000,maxX=-1,maxY=-1;
                            for(int y=0;y<(int)rect.height;y++)for(int x=0;x<(int)rect.width;x++)if(texture.GetPixel((int)rect.x+x,(int)rect.y+y).a>.1f)
                            {count++;minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
                            report.AppendLine($"WALL {tile} sprite {sprite.name} source {rect} alpha {count}/{rect.width*rect.height} pixels bounds {minX},{minY}..{maxX},{maxY}");
                        }
                        if(Path.GetFileNameWithoutExtension(file)=="AbandonedCemetery"&&cell.x>=-11&&cell.x<=-6&&cell.y>=-6&&cell.y<=-3)report.AppendLine("CORNER "+cell+" "+tile+" "+sprite.rect);
                    }
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            foreach(var texture in textures.Values)UnityEngine.Object.DestroyImmediate(texture);
            File.WriteAllText(Docs+"/Inventory.txt",report.ToString());
        }
    }
}
