using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
namespace LittleLich.Reworked.Editor
{
    [InitializeOnLoad]
    public static class UnifiedTilesetAuthoring
    {
        static UnifiedTilesetAuthoring(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string path="Temp/unified-tileset-command.txt";
            if(!File.Exists(path)||EditorApplication.isCompiling||EditorApplication.isUpdating||BuildPipeline.isBuildingPlayer)return;
            var command=File.ReadAllText(path).Trim();File.Delete(path);
            try{if(command=="inventory")Inventory();else if(command=="create")Create();else if(command=="verify")Verify();File.WriteAllText("Temp/unified-tileset-result.txt",command+" OK");}catch(Exception e){File.WriteAllText("Temp/unified-tileset-result.txt",e.ToString());Debug.LogException(e);}
        }
        static Type FindType(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).FirstOrDefault(t=>t!=null);
        static void Inventory()
        {
            var lines=new List<string>();
            foreach(var path in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/GameAssets/GFX/Sprites/Tiles"}).Select(AssetDatabase.GUIDToAssetPath))
            {
                var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
                lines.Add(path+" sprites="+sprites.Length+" dims="+string.Join(",",sprites.GroupBy(s=>s.rect.size).Select(g=>g.Key+":"+g.Count())));
            }
            foreach(var name in new[]{"UnityEditor.Tilemaps.GridPaletteUtility","UnityEditor.Tilemaps.GridPalette","UnityEditor.U2D.SpriteAtlasExtensions"})
            {var type=FindType(name);lines.Add(name+" assembly="+type?.Assembly.GetName().Name);if(type!=null)foreach(var method in type.GetMethods().Where(m=>m.Name.Contains("CreateNewPalette")))lines.Add(method.ToString());}
            File.WriteAllLines("Temp/unified-tileset-inventory.txt",lines);
        }
        const string Root="Assets/GameAssets/Reworked/Tileset";
        sealed class Entry{public Sprite Sprite;public string Group,Name;public Matrix4x4 Transform=Matrix4x4.identity;public Tile Tile;public Vector3Int Cell;}
        static readonly List<Entry> entries=new();static readonly HashSet<string> hashes=new();
        static Color32[] pixels;static int pixelWidth,pixelHeight;
        static void ReadPixels(Texture2D texture)
        {
            var previous=RenderTexture.active;var rt=RenderTexture.GetTemporary(texture.width,texture.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Graphics.Blit(texture,rt);RenderTexture.active=rt;var copy=new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false);copy.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);copy.Apply();
            pixels=copy.GetPixels32();pixelWidth=copy.width;pixelHeight=copy.height;UnityEngine.Object.DestroyImmediate(copy);RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);
        }
        static string Fingerprint(Rect rect)
        {
            int x0=(int)rect.x,y0=(int)rect.y,w=(int)rect.width,h=(int)rect.height;ulong hash=14695981039346656037UL;bool visible=false;
            unchecked{for(int y=y0;y<y0+h;y++)for(int x=x0;x<x0+w;x++)
            {if(x<0||y<0||x>=pixelWidth||y>=pixelHeight)continue;var c=pixels[y*pixelWidth+x];if(c.a<24)continue;visible=true;hash=(hash^(uint)(c.r|c.g<<8|c.b<<16|c.a<<24))*1099511628211UL;hash=(hash^(uint)((y-y0)*w+x-x0))*1099511628211UL;}}
            return visible?w+"x"+h+"_"+hash:null;
        }
        static void Add(Sprite sprite,string group,string name,Matrix4x4 matrix)
        {
            string hash=Fingerprint(sprite.rect);if(hash==null||!hashes.Add(hash+"_"+sprite.pixelsPerUnit))return;
            entries.Add(new Entry{Sprite=sprite,Group=group,Name=name,Transform=matrix});
        }
        static void Create()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            Directory.CreateDirectory(Root+"/Tiles");Directory.CreateDirectory(Root+"/Sprites");AssetDatabase.Refresh();entries.Clear();hashes.Clear();
            foreach(var path in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/GameAssets/GFX/Sprites/Tiles"}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p))
            {
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);ReadPixels(texture);string group="Legacy_"+System.IO.Path.GetFileNameWithoutExtension(path);
                foreach(var sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderByDescending(s=>s.rect.y).ThenBy(s=>s.rect.x))Add(sprite,group,sprite.name,Matrix4x4.identity);
            }
            var concept=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GameAssets/Reworked/Environment/RoomConceptAtlas.png");ReadPixels(concept);
            // Hand-defined object boundaries: this sheet is not a uniform tile grid.
            Row(concept,"Ground",18,80,"18:80 104:80 190:80 277:80 365:80 450:80 537:80 623:80 713:80 800:80 888:80 976:80 1065:80 1153:80",true);
            Row(concept,"Ground",106,84,"18:80 104:80 190:80 277:80 365:80 450:80 537:80 623:80 712:80 800:80 888:80 976:80 1064:62",true);
            Row(concept,"Wood",103,89,"1132:45 1184:56 1244:82 1330:60");
            Row(concept,"Walls",203,78,"18:104 125:96 222:92 315:94 410:80 496:69 574:94 674:98 780:77 858:86 946:59 1008:83 1098:94");
            Row(concept,"Walls",286,89,"18:104 126:97 226:91 318:92 412:85 499:65 576:94 675:96 780:78 862:40 906:39 950:47 1004:47 1055:43 1104:89");
            Row(concept,"Fences",209,58,"1224:207");Row(concept,"Fences",274,44,"1224:207");Row(concept,"Fences",319,55,"1224:102 1330:102");
            Row(concept,"Graves",384,82,"18:59 80:55 139:44 185:42 229:51 283:62 347:54 404:52 458:47 509:55 568:57 627:59");
            Row(concept,"DeadTrees",385,98,"688:99 788:98 883:96 980:66 1051:65 1114:69");Row(concept,"Rubble",401,64,"1197:66 1269:58 1328:58 1389:46");
            Row(concept,"Crypts",474,133,"18:101 122:95 220:80 302:76");
            Row(concept,"PurpleRitual",481,90,"385:54 440:44 486:44");Row(concept,"PurpleRitual",573,52,"404:62 472:61");
            Row(concept,"RedRitual",472,148,"540:126");
            Row(concept,"RitualFloor",479,78,"680:97 778:97 876:97",true);Row(concept,"RitualFloor",557,78,"680:97 778:97 876:97",true);
            Row(concept,"RedRitual",480,95,"980:48 1031:48 1082:48 1136:48 1187:48");Row(concept,"RedRitual",575,48,"980:48 1031:48");
            Row(concept,"Banners",479,93,"1240:60 1304:47 1356:36 1394:40");Row(concept,"Fungi",578,62,"1128:96 1228:64 1296:60 1360:46 1408:30");
            Row(concept,"Fields",637,80,"18:85 105:77 184:47 235:53 301:52 359:61 426:59 489:61 559:64 625:68 698:59 763:54");
            Row(concept,"FarmProps",638,79,"820:65 891:60 953:45 1000:45 1053:39 1097:54 1157:60 1226:48 1284:50 1339:39 1383:58");
            Row(concept,"WaterPlants",734,76,"18:55 77:61 143:47 192:69 266:66");Row(concept,"Mushrooms",735,75,"338:56 394:43 442:35 484:29");
            Row(concept,"Nature",735,74,"522:62 587:67 661:66 731:69 802:73");Row(concept,"LowRuins",733,76,"881:72 960:90 1051:102 1156:49");Row(concept,"Wood",731,82,"1217:43 1263:42 1312:71 1392:40");
            Row(concept,"Crystals",824,109,"14:96 113:70 187:66 257:45 305:35 343:47");
            Row(concept,"Sanctuary",815,118,"392:77 474:66 545:48 599:51 654:67 729:61 794:71 867:68 946:59 1007:109 1122:81");
            Row(concept,"SanctuaryFloor",860,64,"1217:61 1284:51 1337:45 1385:48",true);
            Row(concept,"SmallRocks",970,62,"16:85 104:52 162:42 207:50 257:52");Row(concept,"Greenery",971,63,"321:68 394:63 459:63 527:49 581:55 637:63 705:58 765:61");
            Row(concept,"GroundDecals",971,63,"826:60 890:44 940:50 994:50 1044:66 1116:60 1177:49");Row(concept,"Lights",951,105,"1243:54 1302:40 1348:44 1393:40");
            foreach(var source in new[]{"RoomRelics.png","RoomNature.png"})
            {
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GameAssets/Reworked/Environment/"+source);ReadPixels(texture);
                foreach(var path in AssetDatabase.FindAssets("t:Sprite",new[]{"Assets/GameAssets/Reworked/Environment/Sprites"}).Select(AssetDatabase.GUIDToAssetPath))
                {var s=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(s&&s.texture==texture)Add(s,"AdditionalArt",s.name,Matrix4x4.Scale(Vector3.one*.5f));}
            }
            AssetDatabase.StartAssetEditing();
            try{foreach(var e in entries)
            {
                string folder=Root+"/Tiles/"+Safe(e.Group);Directory.CreateDirectory(folder);string path=folder+"/"+Safe(e.Name)+".asset";
                var tile=AssetDatabase.LoadAssetAtPath<Tile>(path);if(!tile){tile=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(tile,path);}tile.sprite=e.Sprite;tile.colliderType=Tile.ColliderType.None;tile.transform=e.Transform;tile.flags=TileFlags.LockColor;e.Tile=tile;EditorUtility.SetDirty(tile);
            }}finally{AssetDatabase.StopAssetEditing();}
            AssetDatabase.Refresh();MakePalette();MakeAtlas();
        }
        static string Safe(string name)=>string.Concat(name.Select(c=>char.IsLetterOrDigit(c)||c=='_'||c=='-'?c:'_'));
        static void Row(Texture2D source,string group,int top,int height,string columns,bool terrain=false)
        {
            foreach(var column in columns.Split(' '))
            {
                var data=column.Split(':');int x=int.Parse(data[0]),w=int.Parse(data[1]),h=height,y=source.height-top-height;
                if(terrain&&group=="Ground"){x+=6;y+=6;w-=12;h-=12;}
                var rect=new Rect(x,y,w,h);string name=group+"_"+x+"_"+top;string path=Root+"/Sprites/"+name+".asset";
                if(Fingerprint(rect)==null)continue;var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if(!sprite){sprite=Sprite.Create(source,rect,new Vector2(.5f,terrain?.5f:0),64,0,SpriteMeshType.FullRect);sprite.name=name;AssetDatabase.CreateAsset(sprite,path);}
                Matrix4x4 transform=terrain?Matrix4x4.Scale(new Vector3(1/sprite.bounds.size.x,1/sprite.bounds.size.y,1)):Matrix4x4.Translate(new Vector3(0,-.5f,0));
                Add(sprite,"Concept_"+group,name,transform);
            }
        }
        static void MakePalette()
        {
            const string name="Little Lich - All Environment";string path=Root+"/"+name+".prefab";
            var utility=FindType("UnityEditor.Tilemaps.GridPaletteUtility");var method=utility.GetMethods().First(m=>m.Name=="CreateNewPalette"&&m.GetParameters().Length==8);var args=method.GetParameters();
            if(!AssetDatabase.LoadAssetAtPath<GameObject>(path))method.Invoke(null,new object[]{Root,name,GridLayout.CellLayout.Rectangle,Enum.Parse(args[3].ParameterType,"Manual"),new Vector3(1,1,0),GridLayout.CellSwizzle.XYZ,TransparencySortMode.CustomAxis,new Vector3(0,1,0)});
            var palette=PrefabUtility.LoadPrefabContents(path);var manifest=new List<string>{"Group,Tile,PaletteX,PaletteY,Sprite"};
            try
            {
                var grid=palette.GetComponent<Grid>();grid.cellSize=new Vector3(1,1,0);var map=palette.GetComponentInChildren<Tilemap>();map.ClearAllTiles();
                int y=0;
                foreach(var group in entries.GroupBy(e=>e.Group).OrderBy(g=>g.Key.StartsWith("Concept_")?0:g.Key=="AdditionalArt"?1:2))
                {
                    int x=0,rowHeight=0;
                    foreach(var e in group)
                    {
                        Vector3 size=e.Transform.MultiplyVector(e.Sprite.bounds.size);int width=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(size.x))),height=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(size.y)));
                        if(x+width>48){y-=rowHeight+2;x=0;rowHeight=0;}e.Cell=new Vector3Int(x,y,0);map.SetTile(e.Cell,e.Tile);manifest.Add(group.Key+","+e.Name+","+x+","+y+","+AssetDatabase.GetAssetPath(e.Sprite));x+=width+1;rowHeight=Mathf.Max(rowHeight,height);
                    }
                    y-=rowHeight+4;
                }
                map.CompressBounds();PrefabUtility.SaveAsPrefabAsset(palette,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(palette);}
            AssetDatabase.StartAssetEditing();try{foreach(var e in entries)AssetDatabase.SaveAssetIfDirty(e.Tile);}finally{AssetDatabase.StopAssetEditing();}
            File.WriteAllLines(Root+"/TileIndex.csv",manifest);AssetDatabase.Refresh();
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(path);var sub=AssetDatabase.LoadAllAssetsAtPath(path);var tilemap=saved.GetComponentInChildren<Tilemap>();
            int count=0;foreach(var cell in tilemap.cellBounds.allPositionsWithin)if(tilemap.HasTile(cell))count++;
            bool settings=sub.Any(a=>a&&a.GetType().Name=="GridPalette");
            if(!settings||count!=entries.Count||saved.GetComponent<Grid>().cellSize!=new Vector3(1,1,0)||entries.Any(e=>!e.Tile.sprite))throw new Exception("Palette verification failed: settings="+settings+", placed="+count+", expected="+entries.Count);
            File.WriteAllLines("Temp/unified-tileset-verification.txt",new[]{"SUCCESS","Tiles="+count,"Groups="+entries.Select(e=>e.Group).Distinct().Count(),"GridPalette subasset verified","Grid: Rectangle, manual cells (1,1,0)","All tiles have sprites; collision disabled for manual room design"});
            OpenPalette();
        }
        [MenuItem("Little Lich/Tileset/Open unified palette")]
        public static void OpenPalette()
        {
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Little Lich - All Environment.prefab");
            if(!saved)throw new InvalidOperationException("Unified palette has not been created");
            Selection.activeObject=saved;EditorGUIUtility.PingObject(saved);EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
            FindType("UnityEditor.Tilemaps.GridPaintingState")?.GetProperty("palette",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static)?.SetValue(null,saved);
        }
        static void MakeAtlas()
        {
            string path=Root+"/AllEnvironment.spriteatlas";
            var atlas=AssetDatabase.LoadAssetAtPath<UnityEngine.U2D.SpriteAtlas>(path);
            if(!atlas){atlas=new UnityEngine.U2D.SpriteAtlas();AssetDatabase.CreateAsset(atlas,path);}
            var previous=UnityEditor.U2D.SpriteAtlasExtensions.GetPackables(atlas);if(previous.Length>0)UnityEditor.U2D.SpriteAtlasExtensions.Remove(atlas,previous);
            UnityEditor.U2D.SpriteAtlasExtensions.Add(atlas,entries.Select(e=>(UnityEngine.Object)e.Sprite).Distinct().ToArray());
            var packing=UnityEditor.U2D.SpriteAtlasExtensions.GetPackingSettings(atlas);packing.enableRotation=false;packing.enableTightPacking=false;packing.padding=4;UnityEditor.U2D.SpriteAtlasExtensions.SetPackingSettings(atlas,packing);
            var texture=UnityEditor.U2D.SpriteAtlasExtensions.GetTextureSettings(atlas);texture.filterMode=FilterMode.Point;texture.generateMipMaps=false;UnityEditor.U2D.SpriteAtlasExtensions.SetTextureSettings(atlas,texture);
            EditorUtility.SetDirty(atlas);AssetDatabase.SaveAssetIfDirty(atlas);
            UnityEditor.U2D.SpriteAtlasUtility.PackAtlases(new[]{atlas},EditorUserBuildSettings.activeBuildTarget,false);
            File.AppendAllText("Temp/unified-tileset-verification.txt","\nPacked atlas sprite count="+atlas.spriteCount);
        }
        [MenuItem("Little Lich/Tileset/Verify unified palette")]
        public static void Verify()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            var palette=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Little Lich - All Environment.prefab");
            var tiles=AssetDatabase.FindAssets("t:Tile",new[]{Root+"/Tiles"}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Tile>).ToArray();
            var atlas=AssetDatabase.LoadAssetAtPath<UnityEngine.U2D.SpriteAtlas>(Root+"/AllEnvironment.spriteatlas");
            var report=new List<string>();
            void Check(bool value,string text){if(!value)throw new Exception(text);report.Add("PASS "+text);}
            Check(palette&&palette.GetComponent<Grid>().cellLayout==GridLayout.CellLayout.Rectangle,"rectangular palette exists");
            Check(palette.GetComponent<Grid>().cellSize==new Vector3(1,1,0),"manual cell size 1 x 1");
            Check(AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(palette)).Any(a=>a&&a.GetType().Name=="GridPalette"),"GridPalette settings persist");
            Check(tiles.Length==1566&&tiles.All(t=>t&&t.sprite),"1566 saved tiles have valid sprites after reload");
            Check(tiles.All(t=>(t.flags&TileFlags.LockTransform)==0),"brush rotation is enabled");
            Check(UnityEditor.U2D.SpriteAtlasExtensions.GetPackables(atlas).Length==tiles.Length,"one atlas contains all palette sprites");
            var oldScene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
            try
            {
                var grid=new GameObject("Palette verification grid",typeof(Grid));var map=new GameObject("Paint test",typeof(Tilemap),typeof(TilemapRenderer)).GetComponent<Tilemap>();map.transform.SetParent(grid.transform,false);
                var ground=tiles.First(t=>t.name.StartsWith("Ground_"));
                for(int x=0;x<3;x++)for(int y=0;y<3;y++)map.SetTile(new Vector3Int(x,y,0),ground);
                map.RefreshAllTiles();bool groundValid=true;for(int x=0;x<3;x++)for(int y=0;y<3;y++)groundValid&=map.GetSprite(new Vector3Int(x,y,0))==ground.sprite;
                Check(groundValid,"3 x 3 ground brush paints with correct sprites");
                int i=0;foreach(var tile in tiles.GroupBy(t=>System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(t))).Select(g=>g.First()))
                {
                    var cell=new Vector3Int(i++*8,-8,0);map.SetTile(cell,tile);map.RefreshTile(cell);
                    Check(map.GetSprite(cell)==tile.sprite&&map.GetTransformMatrix(cell)==tile.transform,"paint and scale persist: "+tile.name);
                }
                var prop=tiles.First(t=>t.name.StartsWith("Crypts_"));var p=new Vector3Int(10,10,0);map.SetTile(p,prop);var rotated=Matrix4x4.Rotate(Quaternion.Euler(0,0,90))*prop.transform;map.SetTransformMatrix(p,rotated);
                Check(map.GetTransformMatrix(p)==rotated,"large stamp can rotate without losing scale");
            }
            finally{UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);if(oldScene.IsValid()&&oldScene.isLoaded)UnityEngine.SceneManagement.SceneManager.SetActiveScene(oldScene);}
            report.Add("SUCCESS");Directory.CreateDirectory("Documentation/Reworked/Tileset");File.WriteAllLines("Documentation/Reworked/Tileset/verification.txt",report);OpenPalette();
        }
    }
}
