using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;

namespace LittleLich.Reworked.Editor
{
    [InitializeOnLoad]
    public static class RoomGameplayRepair
    {
        const string Rooms="Assets/GameAssets/Reworked/Rooms/Concepts";
        const string Folder="Documentation/Reworked/RoomGameplay/2026-12-03/Fixes";
        static RoomGameplayRepair(){EditorApplication.update+=Poll;}
        [MenuItem("Little Lich/Rooms/Align gameplay to current tilemaps")]
        public static void AlignGameplay()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode before aligning room gameplay.");
            Apply();
        }
        static void Poll()
        {
            const string request="Temp/room-repair-command.txt";
            if(!File.Exists(request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying)return;
            string command;try{command=File.ReadAllText(request).Trim();File.Delete(request);}catch(IOException){return;}
            try
            {
                if(command=="inspect")Inspect();else if(command=="apply")Apply();else throw new InvalidOperationException(command);
                File.WriteAllText("Temp/room-repair-result.txt",command+" OK "+DateTime.UtcNow.ToString("O"));
            }catch(Exception e){File.WriteAllText("Temp/room-repair-result.txt",e.ToString());Debug.LogException(e);}
        }
        [Serializable]public class Stamp
        {
            public string Map,Tile,Sprite;public Vector3Int Cell;public Vector3 Center,Size;
        }
        [Serializable]public class RoomStamps{public string Room;public Stamp[] Stamps;}
        [Serializable]public class Catalog{public RoomStamps[] Rooms;}
        static IEnumerable<string> Paths()=>Directory.GetFiles(Rooms,"*.prefab").OrderBy(p=>p);
        public static string VisualHash(GameObject root)
        {
            var b=new StringBuilder();
            foreach(var map in root.GetComponentsInChildren<Tilemap>(true).OrderBy(m=>PathOf(m.transform,root.transform)))
            {
                b.AppendLine(PathOf(map.transform,root.transform)+"|"+map.transform.localToWorldMatrix+"|"+map.tileAnchor+"|"+map.color);
                var r=map.GetComponent<TilemapRenderer>();b.AppendLine(r.sortingOrder+"|"+r.sortingLayerID+"|"+r.mode+"|"+r.enabled);
                foreach(var cell in map.cellBounds.allPositionsWithin)
                {
                    var tile=map.GetTile(cell);if(!tile)continue;AssetDatabase.TryGetGUIDAndLocalFileIdentifier(tile,out string guid,out long id);
                    b.AppendLine(cell+"|"+guid+"|"+id+"|"+map.GetColor(cell)+"|"+map.GetTransformMatrix(cell)+"|"+map.GetTileFlags(cell));
                }
            }
            using var sha=SHA256.Create();return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(b.ToString()))).Replace("-","");
        }
        static string PathOf(Transform t,Transform root)=>t==root?"":PathOf(t.parent,root)+"/"+t.name;
        sealed class Part
        {
            public readonly List<Stamp> Stamps=new();public readonly List<BoxCollider2D> Boxes=new();
            public Bounds Bounds{get{var b=new Bounds(Stamps[0].Center,Stamps[0].Size);foreach(var s in Stamps)b.Encapsulate(new Bounds(s.Center,s.Size));return b;}}
        }
        static Transform Child(Transform parent,string name){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        static BoxCollider2D Box(Transform parent,string name,Vector2 center,Vector2 size)
        {
            var t=Child(parent,name);t.position=center;var box=t.gameObject.AddComponent<BoxCollider2D>();box.size=new Vector2(Mathf.Max(.12f,size.x),Mathf.Max(.12f,size.y));return box;
        }
        static bool Frame(Stamp s)=>s.Cell.x<=-12||s.Cell.x>=11||s.Cell.y<=-10||s.Cell.y>=13;
        static bool Masonry(Stamp s)=>s.Map.Contains("/04 ")&&(s.Tile.Contains("Masonry")||s.Tile.StartsWith("01_tILESET",StringComparison.Ordinal))&&!RoomTileRules.WalkableWallTrim(s.Sprite)&&!RoomTileRules.WalkableWallTrim(s.Tile);
        static bool Fence(Stamp s)=>s.Tile.Contains("Fence")||new[]{"428","429","430","464","465","466"}.Any(id=>s.Tile=="01_tILESET_NEcro_and_deco_"+id);
        static List<Part> Groups(IEnumerable<Stamp> source)
        {
            var left=source.ToList();var result=new List<Part>();
            while(left.Count>0)
            {
                var part=new Part();part.Stamps.Add(left[0]);left.RemoveAt(0);
                for(int i=0;i<part.Stamps.Count;i++)for(int j=left.Count-1;j>=0;j--)
                    if(left[j].Map==part.Stamps[i].Map&&(left[j].Cell-part.Stamps[i].Cell).sqrMagnitude<=1){part.Stamps.Add(left[j]);left.RemoveAt(j);}
                result.Add(part);
            }
            return result;
        }
        static Vector2 Foot(Stamp s,float height)=>new Vector2(s.Center.x,s.Center.y-s.Size.y*.5f+height*.5f);
        static Tilemap Map(GameObject root,Stamp stamp)=>root.transform.Find(stamp.Map.TrimStart('/')).GetComponent<Tilemap>();
        static void Apply()
        {
            var report=new List<string>();var installed=new List<ArenaRoom>();
            foreach(var path in Paths())
            {
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    string name=Path.GetFileNameWithoutExtension(path);root.name=name;string before=VisualHash(root);
                    var stamps=Stamps(root);var room=root.GetComponent<ArenaRoom>()??root.AddComponent<ArenaRoom>();
                    var env=root.GetComponent<RoomEnvironment>()??root.AddComponent<RoomEnvironment>();room.Environment=env;
                    if(!env.Balance)
                    {
                        string config="Assets/GameAssets/Reworked/Balance/Rooms/"+name+".asset";
                        var balance=AssetDatabase.LoadAssetAtPath<RoomMechanicBalance>(config);
                        if(!balance){balance=ScriptableObject.CreateInstance<RoomMechanicBalance>();balance.Theme=(RoomTheme)Enum.Parse(typeof(RoomTheme),name);balance.Id=name;balance.FirstRoom=name=="AbandonedCemetery"?1:name=="OldQuarry"?3:6;balance.ExtraEnemies=0;balance.ManaPerSecond=0;balance.LichDamageMultiplier=balance.ArmyDamageMultiplier=1;AssetDatabase.CreateAsset(balance,config);}
                        env.Balance=balance;
                    }
                    var oldProps=env.Props??Array.Empty<RoomDestructible>();var oldAreas=env.Areas??Array.Empty<RoomArea>();
                    var propPositions=oldProps.Where(p=>p&&!p.Objective).Select(p=>(Vector2)p.transform.position).ToArray();
                    var source=oldProps.FirstOrDefault(p=>p&&p.Objective);
                    var bar=oldProps.FirstOrDefault(p=>p&&p.HealthTrack&&p.HealthFill);
                    Sprite trackSprite=bar?bar.HealthTrack.sprite:null,fillSprite=bar?bar.HealthFill.sprite:null;
                    var aura=oldAreas.Where(a=>a&&a.Kind==RoomAreaKind.Aura).ToArray();
                    var cover=oldAreas.Where(a=>a&&a.Kind==RoomAreaKind.Cover).Select(a=>(position:a.transform.position,size:a.Size,ellipse:a.Ellipse)).ToArray();
                    foreach(var collider in root.GetComponentsInChildren<BoxCollider2D>(true))Object.DestroyImmediate(collider);
                    foreach(var prop in oldProps)if(prop&&prop!=source)Object.DestroyImmediate(prop.gameObject);
                    foreach(var area in oldAreas)if(area&&area.Kind!=RoomAreaKind.Aura)Object.DestroyImmediate(area.gameObject);
                    var prior=root.transform.Find("Gameplay/Aligned gameplay");if(prior)Object.DestroyImmediate(prior.gameObject);
                    var gameplay=root.transform.Find("Gameplay")??Child(root.transform,"Gameplay");var aligned=Child(gameplay,"Aligned gameplay");
                    var obstacles=new List<BoxCollider2D>();var props=new List<RoomDestructible>();var areas=new List<RoomArea>();areas.AddRange(aura);
                    obstacles.Add(Box(aligned,"West stone boundary",new Vector2(-12.5f,2),new Vector2(1,30)));
                    obstacles.Add(Box(aligned,"East stone boundary",new Vector2(12.5f,2),new Vector2(1,30)));
                    obstacles.Add(Box(aligned,"South stone boundary",new Vector2(0,-9.5f),new Vector2(26,1)));
                    obstacles.Add(Box(aligned,"North stone boundary",new Vector2(0,14.5f),new Vector2(26,1)));
                    var walls=Groups(stamps.Where(s=>Masonry(s)&&!Frame(s)));
                    foreach(var part in walls)foreach(var stamp in part.Stamps)part.Boxes.Add(Box(aligned,"Masonry "+stamp.Cell,new Vector2(stamp.Center.x,stamp.Center.y),new Vector2(stamp.Size.x,stamp.Size.y)));
                    var fences=Groups(stamps.Where(Fence));
                    foreach(var part in fences)foreach(var stamp in part.Stamps)part.Boxes.Add(Box(aligned,"Field fence "+stamp.Cell,stamp.Center,new Vector2(stamp.Size.x,Mathf.Min(.6f,stamp.Size.y))));
                    var columns=new List<Part>();
                    foreach(var stamp in stamps.Where(s=>!Masonry(s)&&!Fence(s)))
                    {
                        string id=stamp.Tile;
                        if(id.Contains("Arch"))
                        {
                            float h=Mathf.Min(.65f,stamp.Size.y*.4f),w=stamp.Size.x*.2f;var p=Foot(stamp,h);
                            obstacles.Add(Box(aligned,id+" left pier",p+Vector2.left*(stamp.Size.x*.5f-w*.5f),new Vector2(w,h)));
                            obstacles.Add(Box(aligned,id+" right pier",p+Vector2.right*(stamp.Size.x*.5f-w*.5f),new Vector2(w,h)));continue;
                        }
                        float width=0,height=0;
                        if(id.Contains("Manor")){width=stamp.Size.x*.94f;height=stamp.Size.y*.42f;}
                        else if(id.Contains("Gate")){width=stamp.Size.x*.92f;height=.8f;}
                        else if(id.Contains("Column")||id.Contains("Pillar")||id.Contains("Pier")){width=stamp.Size.x*.75f;height=Mathf.Min(.65f,stamp.Size.y*.4f);}
                        else if(id.Contains("Grave")){width=stamp.Size.x*.75f;height=.4f;}
                        else if(id.Contains("Altar")||id.Contains("Statue")||id.Contains("Shrine")){width=stamp.Size.x*.85f;height=Mathf.Min(.9f,stamp.Size.y*.35f);}
                        else if(id.Contains("TallRock")||id.Contains("SplitRock")||id.Contains("OreRock")||id.Contains("CutStone")){width=stamp.Size.x*.85f;height=stamp.Size.y*.45f;}
                        else if(id.Contains("Crate")||id.Contains("Barrel")||id.EndsWith("_277",StringComparison.Ordinal)){width=stamp.Size.x*.85f;height=Mathf.Min(.55f,stamp.Size.y*.65f);}
                        else if(id.Contains("Bush")&&!id.Contains("LowBush")){width=stamp.Size.x*.4f;height=.3f;}
                        else if(id.Contains("DeadTree")||id.Contains("Stump")){width=stamp.Size.x*.5f;height=.4f;}
                        else if(id.Contains("Hedge")){width=stamp.Size.x*.9f;height=stamp.Size.y*.8f;}
                        else if(id.Contains("Bench")){width=stamp.Size.x*.9f;height=.4f;}
                        else if(id.Contains("Brazier")||id.Contains("Flame")||id.Contains("Torch")||id.Contains("Amber")){width=Mathf.Min(.5f,stamp.Size.x*.65f);height=.3f;}
                        if(width<=0)continue;var box=Box(aligned,id+" "+stamp.Cell,Foot(stamp,height),new Vector2(width,height));
                        if(name=="SanctuaryRuins"&&id.Contains("Column")){var part=new Part();part.Stamps.Add(stamp);part.Boxes.Add(box);columns.Add(part);}else obstacles.Add(box);
                    }
                    var candidates=name=="AbandonedFortress"||name=="OvergrownRuins"?walls:name=="InfectedFields"?fences:columns;
                    var chosen=new List<Part>();foreach(var old in propPositions){var best=candidates.Where(p=>!chosen.Contains(p)).OrderBy(p=>Vector2.SqrMagnitude((Vector2)p.Bounds.center-old)).FirstOrDefault();if(best!=null)chosen.Add(best);}
                    foreach(var part in walls.Concat(fences).Concat(columns))
                    {
                        obstacles.AddRange(part.Boxes);if(!chosen.Contains(part))continue;
                        var bounds=part.Bounds;var holder=Child(aligned,name=="InfectedFields"?"Breakable field fence":"Breakable masonry");holder.position=bounds.center;
                        var prop=holder.gameObject.AddComponent<RoomDestructible>();prop.Blocker=part.Boxes[0];prop.AdditionalBlockers=part.Boxes.Skip(1).ToArray();
                        foreach(var box in part.Boxes)box.transform.SetParent(holder,true);
                        prop.TileArtwork=part.Stamps.GroupBy(s=>s.Map).Select(g=>new RoomDestructible.TileArtworkGroup{Map=Map(root,g.First()),Cells=g.Select(s=>s.Cell).Distinct().ToArray()}).ToArray();
                        if(trackSprite&&fillSprite)
                        {
                            var track=Child(holder,"Health background").gameObject.AddComponent<SpriteRenderer>();track.sprite=trackSprite;track.color=new Color(.08f,.06f,.12f);track.sortingOrder=410;track.transform.localPosition=new Vector3(0,bounds.extents.y+.35f);track.transform.localScale=new Vector3(1.7f,.14f,1);track.enabled=false;
                            var fill=Child(holder,"Health fill").gameObject.AddComponent<SpriteRenderer>();fill.sprite=fillSprite;fill.color=new Color(.85f,.65f,.35f);fill.sortingOrder=411;fill.transform.localPosition=track.transform.localPosition;fill.transform.localScale=new Vector3(1.6f,.08f,1);fill.enabled=false;prop.HealthTrack=track;prop.HealthFill=fill;
                        }
                        props.Add(prop);
                    }
                    if(source)
                    {
                        var crystal=stamps.First(s=>s.Map.Contains("Source visuals/Crystal"));var foot=Foot(crystal,.6f);source.Blocker=Box(source.transform,"Corruption source base",foot,new Vector2(crystal.Size.x*.85f,.6f));source.AdditionalBlockers=Array.Empty<BoxCollider2D>();obstacles.Add(source.Blocker);props.Add(source);
                    }
                    foreach(var part in Groups(stamps.Where(s=>s.Tile.Contains("Bank")&&s.Map.Contains("Water"))))
                    {
                        var b=part.Bounds;var area=Child(aligned,"Water matching pond").gameObject.AddComponent<RoomArea>();area.Kind=RoomAreaKind.Water;area.transform.position=b.center;area.Size=new Vector2(b.size.x-.25f,b.size.y-.25f);areas.Add(area);
                    }
                    bool crops=name=="CorruptedFields"||name=="InfectedFields";
                    if(crops)
                    {
                        foreach(var stamp in stamps.Where(s=>s.Tile.Contains("Wheat")))
                        {
                            var area=Child(aligned,"Cover matching wheat "+stamp.Cell).gameObject.AddComponent<RoomArea>();area.Kind=RoomAreaKind.Cover;area.transform.position=Foot(stamp,1);area.Size=new Vector2(Mathf.Min(1,stamp.Size.x),1);areas.Add(area);
                        }
                    }
                    else foreach(var old in cover){var area=Child(aligned,"Tall grass cover").gameObject.AddComponent<RoomArea>();area.Kind=RoomAreaKind.Cover;area.transform.position=old.position;area.Size=old.size;area.Ellipse=old.ellipse;areas.Add(area);}
                    env.Areas=areas.ToArray();env.Props=props.ToArray();room.Obstacles=obstacles.ToArray();
                    if(!room.Arrival)room.Arrival=Child(aligned,"Player Arrival");if(!room.PortalPoint)room.PortalPoint=Child(aligned,"Portal");
                    bool Free(Vector2 p,float clearance)=>!obstacles.Any(c=>Vector2.Distance(new Bounds(c.transform.TransformPoint(c.offset),Vector3.Scale(new Vector3(c.size.x,c.size.y,0),c.transform.lossyScale)).ClosestPoint(p),p)<clearance);
                    Vector2 Safe(Vector2 desired){for(float radius=0;radius<5;radius+=.5f)for(int i=0;i<32;i++){var p=desired+new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16))*radius;if(p.x>-11&&p.x<11&&p.y>-8.5f&&p.y<13.2f&&Free(p,.65f))return p;}throw new Exception(name+" no clear marker near "+desired);}
                    room.Arrival.position=Safe(new Vector2(0,-6.5f));room.PortalPoint.position=Safe(new Vector2(0,7));
                    if(room.EnemyEntries==null||room.EnemyEntries.Length!=4||room.EnemyEntries.Any(entry=>!entry))room.EnemyEntries=Enumerable.Range(0,4).Select(i=>Child(aligned,"Enemy Entry "+i)).ToArray();
                    var entries=new[]{new Vector2(-10,10),new Vector2(10,10),new Vector2(-10,2),new Vector2(10,2)};for(int i=0;i<4;i++)room.EnemyEntries[i].position=Safe(entries[i]);
                    Physics2D.SyncTransforms();string after=VisualHash(root);if(before!=after)throw new Exception(name+" visual state changed; refusing to save");
                    PrefabUtility.SaveAsPrefabAsset(root,path);installed.Add(AssetDatabase.LoadAssetAtPath<ArenaRoom>(path));report.Add(name+": visual hash unchanged "+after+"; obstacles="+obstacles.Count+" breakables="+props.Count+" water="+areas.Count(a=>a.Kind==RoomAreaKind.Water)+" cover="+areas.Count(a=>a.Kind==RoomAreaKind.Cover));
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            var catalog=AssetDatabase.LoadAssetAtPath<GameBalance>("Assets/GameAssets/Reworked/Balance/GameBalance.asset");catalog.Rooms=installed.ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
            File.WriteAllLines(Folder+"/migration.txt",report);
        }
        public static Stamp[] Stamps(GameObject root)
        {
            var result=new List<Stamp>();
            foreach(var map in root.GetComponentsInChildren<Tilemap>(true))foreach(var cell in map.cellBounds.allPositionsWithin)
            {
                var tile=map.GetTile(cell);if(!tile)continue;var sprite=map.GetSprite(cell);if(!sprite)continue;
                var matrix=map.transform.localToWorldMatrix*Matrix4x4.Translate(map.CellToLocalInterpolated((Vector3)cell+map.tileAnchor))*map.GetTransformMatrix(cell);
                var b=sprite.bounds;var corners=new[]{new Vector3(b.min.x,b.min.y),new Vector3(b.min.x,b.max.y),new Vector3(b.max.x,b.min.y),new Vector3(b.max.x,b.max.y)}.Select(p=>matrix.MultiplyPoint3x4(p)).ToArray();
                var bounds=new Bounds(corners[0],Vector3.zero);foreach(var p in corners)bounds.Encapsulate(p);
                result.Add(new Stamp{Map=PathOf(map.transform,root.transform),Tile=tile.name,Sprite=sprite.name,Cell=cell,Center=bounds.center,Size=bounds.size});
            }
            return result.ToArray();
        }
        static void Inspect()
        {
            Directory.CreateDirectory(Folder);var catalog=new Catalog{Rooms=Paths().Select(p=>{var root=PrefabUtility.LoadPrefabContents(p);try{return new RoomStamps{Room=root.name,Stamps=Stamps(root)};}finally{PrefabUtility.UnloadPrefabContents(root);}}).ToArray()};
            File.WriteAllText("Temp/RoomGameplayFix/stamps.json",JsonUtility.ToJson(catalog,true));
            File.WriteAllLines(Folder+"/visual-before.txt",Paths().Select(p=>{var root=AssetDatabase.LoadAssetAtPath<GameObject>(p);return root.name+" "+VisualHash(root);}));
            var lines=new List<string>();foreach(var room in catalog.Rooms){lines.Add("\n"+room.Room);foreach(var group in room.Stamps.GroupBy(s=>s.Map))lines.Add(group.Key+" : "+string.Join(", ",group.Select(s=>s.Tile).Distinct()));}
            File.WriteAllLines("Temp/RoomGameplayFix/stamp-names.txt",lines);
        }
    }
}
