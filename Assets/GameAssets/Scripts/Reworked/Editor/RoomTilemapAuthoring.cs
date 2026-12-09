using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace LittleLich.Reworked.Editor
{
    // Explicit visual authoring only. Never enters Play Mode or invokes a player build.
    [InitializeOnLoad]
    public static partial class RoomTilemapAuthoring
    {
        const string Root = "Assets/GameAssets/Reworked";
        const string Rooms = Root + "/Rooms/Concepts";
        const string Tiles = Root + "/Tileset/RoomTiles";
        const string Slices = Root + "/GFX/Sprites/Environment/RoomSlices";
        const string Palettes = Root + "/Tileset/Palettes";
        const string Review = "Documentation/Reworked/RoomVisuals";
        const string CemeteryReference = Rooms + "/AbandonedCemetery.reference.txt";
        static readonly Dictionary<string, Sprite> art = new();
        static readonly Dictionary<string, Tile> tiles = new();
        static readonly Dictionary<string, HashSet<Tile>> used = new();
        static readonly Dictionary<string, Vector2Int> sizes = new();
        static readonly string[] themes = {"OvergrownRuins","CursedSwamp","AncientNecropolis","CorruptedFields","DesecratedCemetery","InfectedFields","RitualCircle","RuinedManor","AbandonedFortress","SanctuaryRuins","AbandonedCemetery","OldQuarry","DefiledTemple"};
        static Tilemap floor, ground, paths, structures, props, canopy;
        static string theme;
        static Transform gridRoot;
        static RoomTilemapAuthoring() { EditorApplication.update += ReviewTick; }
        static Texture2D Texture(string filename)
        {
            var candidates=AssetDatabase.FindAssets(System.IO.Path.GetFileNameWithoutExtension(filename)+" t:Texture2D",new[]{"Assets/GameAssets"})
                .Select(AssetDatabase.GUIDToAssetPath).Where(p=>System.IO.Path.GetFileName(p)==filename).ToArray();
            if(candidates.Length!=1) throw new Exception("Expected one texture "+filename+", found "+string.Join(",",candidates));
            return AssetDatabase.LoadAssetAtPath<Texture2D>(candidates[0]);
        }
        static void Crop(string id, Texture2D texture,int x,int top,int w,int h,bool terrain=false)
        {
            string path=Slices+"/"+id+".asset";
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var rect=new Rect(x,texture.height-top-h,w,h);
            if(!sprite)
            {
                sprite=Sprite.Create(texture,rect,new Vector2(.5f,terrain?.5f:0),16,0,SpriteMeshType.FullRect);
                sprite.name=id; AssetDatabase.CreateAsset(sprite,path);
            }
            else if(sprite.rect!=rect)
            {
                var replacement=Sprite.Create(texture,rect,new Vector2(.5f,terrain?.5f:0),16,0,SpriteMeshType.FullRect);
                replacement.name=id;EditorUtility.CopySerialized(replacement,sprite);EditorUtility.SetDirty(sprite);AssetDatabase.SaveAssetIfDirty(sprite);Object.DestroyImmediate(replacement);
            }
            art[id]=sprite;
        }
        static void LoadArt()
        {
            Directory.CreateDirectory(Slices);Directory.CreateDirectory(Tiles);Directory.CreateDirectory(Palettes);Directory.CreateDirectory(Review);
            AssetDatabase.Refresh();art.Clear();tiles.Clear();sizes.Clear();
            var c=Texture("RoomConceptAtlas.png"); var m=Texture("01_tILESET_NEcro_and_deco.png");
            // Whole object crops keep the source intact; no image generation or resampling.
            Crop("Floor",m,960,496,16,16,true); Crop("FloorB",m,976,496,16,16,true);
            Crop("Dirt",c,110,116,64,64,true);Crop("Moss",c,286,26,64,64,true);
            Crop("Stone",c,724,26,60,60,true); Crop("CorruptGround",c,632,26,64,64,true);
            Crop("Miasma",c,374,116,64,64,true);Crop("Water",c,894,122,60,60,true);
            Crop("Wall",c,18,205,104,74);Crop("WallCorner",c,412,203,80,78);
            Crop("Arch",c,1098,203,94,78);Crop("Crypt",c,122,480,96,125);
            Crop("SkullGate",c,785,196,217,102);Crop("Column",c,862,296,39,77);Crop("ColumnBroken",c,1004,304,44,69);
            Crop("Grave1",c,20,394,55,76);Crop("Grave2",c,80,401,53,66);Crop("Grave3",c,138,396,46,74);Crop("Grave4",c,229,386,51,80);Crop("Grave5",c,283,384,62,82);
            Crop("DeadTree",c,688,386,99,96);Crop("Stump",c,980,395,66,78);Crop("Bones",c,1197,401,66,64);Crop("Rubble",c,1269,401,58,64);
            Crop("SoulBrazier",c,385,481,54,90);Crop("RedBrazier",c,980,480,48,95);Crop("RitualCenter",c,540,472,126,148);
            Crop("Banner",c,1240,479,60,93);Crop("Fungi",c,1128,578,96,62);
            Crop("Wheat",c,20,641,78,73,true);Crop("Crops",c,307,646,46,60,true);Crop("Pumpkin",c,559,643,64,74,true);
            Crop("Barrel",c,953,638,45,79);Crop("Crate",c,1097,638,54,79);Crop("Scarecrow",c,820,638,65,79);
            Crop("Reeds",c,18,734,55,76);Crop("Lily",c,192,734,69,76);
            Crop("Crystal",c,14,824,96,109);Crop("BlueCrystal",c,113,824,70,109);Crop("Statue",c,392,815,77,118);
            Crop("ShrineColumn",c,654,815,67,118);Crop("ShrineArch",c,729,815,61,118);Crop("BlueShrine",c,1007,815,109,118);
            Crop("Shrub",c,321,975,66,54);Crop("Hedge",c,527,975,49,54);Crop("FlowerShrub",c,394,971,63,63);
            Crop("Torch",c,1243,951,54,105);Crop("Bench",Texture("SpecialRoomProps.png"),48,80,16,16);
            Crop("Roof",m,16,32,48,16);Crop("House",m,16,64,48,32);Crop("Door",m,81,163,15,13);
            Crop("Fence",m,16,192,16,32);Crop("FenceRail",c,1224,209,207,58);Crop("BorderWall",m,32,368,16,16);
            Crop("WaterSolid",m,544,224,16,16,true);
            Crop("Altar",c,18,473,102,132);Crop("Rock",c,16,978,85,51);
            Crop("RitualNW",c,680,479,97,78,true);Crop("RitualN",c,778,479,97,78,true);Crop("RitualNE",c,876,479,97,78,true);
            Crop("RitualSW",c,680,557,97,78,true);Crop("RitualS",c,778,557,97,78,true);Crop("RitualSE",c,876,557,97,78,true);
            Crop("SanctuaryStone",c,1284,860,51,64,true);
            Crop("PurpleSigil",Texture("SpecialRoomLandmarks.png"),0,64,32,32,true);
        }

        static Tile Tile(string id,int w=1,int h=1)
        {
            string key=id+"_"+w+"x"+h;
            if(!tiles.TryGetValue(key,out var tile))
            {
                tile=AssetDatabase.LoadAssetAtPath<Tile>(Tiles+"/"+key+".asset");
                if(!tile){tile=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(tile,Tiles+"/"+key+".asset");}
                tile.name=key;tile.sprite=art[id];tile.color=Color.white;tile.colliderType=UnityEngine.Tilemaps.Tile.ColliderType.None;tile.flags=TileFlags.LockColor;
                bool terrain=tile.sprite.pivot.y>1;
                tile.transform=Matrix4x4.Translate(new Vector3((w-1)*.5f,terrain?(h-1)*.5f:-.5f,0))*Matrix4x4.Scale(new Vector3(w/tile.sprite.bounds.size.x,h/tile.sprite.bounds.size.y,1));
                EditorUtility.SetDirty(tile);tiles[key]=tile;sizes[key]=new Vector2Int(w,h);
            }
            if(!used.ContainsKey(theme))used[theme]=new HashSet<Tile>();used[theme].Add(tile);
            return tile;
        }
        static Tilemap Map(string name,int order)
        {
            var go=new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer));go.transform.SetParent(gridRoot,false);
            var map=go.GetComponent<Tilemap>();map.tileAnchor=new Vector3(.5f,.5f,0);
            var renderer=go.GetComponent<TilemapRenderer>();renderer.sortingOrder=order;renderer.mode=TilemapRenderer.Mode.Individual;
            renderer.sortOrder=TilemapRenderer.SortOrder.TopLeft;return map;
        }
        static void Ground(string id,int x,int y,int w,int h)
        {for(int i=x;i<x+w;i++)for(int j=y;j<y+h;j++){Paint(ground,new Vector3Int(i,j,0),Tile(id));paths.SetTile(new Vector3Int(i,j,0),null);}}
        static void Paint(Tilemap map,Vector3Int cell,Tile tile)
        {
            map.SetTile(cell,tile);map.SetTileFlags(cell,TileFlags.LockColor);map.SetTransformMatrix(cell,tile.transform);
        }
        static void Patch(string id,int cx,int cy,int rx,int ry,int seed=0)
        {
            for(int x=-rx;x<=rx;x++)for(int y=-ry;y<=ry;y++)
            {float d=(float)(x*x)/(rx*rx+1)+(float)(y*y)/(ry*ry+1);if(d<.92f+((x*17+y*31+seed*13)&7)*.025f)Ground(id,cx+x,cy+y,1,1);}
        }
        static void Prop(string id,int x,int y,int w=1,int h=1)
        {
            Tilemap map=id.StartsWith("RitualN")||id.StartsWith("RitualS")||id=="PurpleSigil"?paths:id=="Wall"||id=="WallCorner"||id=="Arch"||id=="SkullGate"||id=="House"||id=="Roof"||id=="Crypt"?structures:props;
            var cell=new Vector3Int(x,y,0);
            // Sparse overflow layers let overlapping stamps remain independently editable.
            if(map.HasTile(cell))map=Map("Detail "+id+" "+x+" "+y,map.GetComponent<TilemapRenderer>().sortingOrder+1);
            Paint(map,cell,Tile(id,w,h));
        }
        static void GravelPath(int x,int y,int w,int h)
        {for(int i=x;i<x+w;i++)for(int j=y;j<y+h;j++)Paint(paths,new Vector3Int(i,j,0),Tile("Dirt"));}
        static void WallRun(int x,int y,int length,bool vertical=false)
        {for(int i=0;i<length;i+=2)Prop(vertical?"WallCorner":"Wall",x+(vertical?0:i),y+(vertical?i:0),vertical?1:Math.Min(2,length-i),2);}
        static void Hedge(int x,int y,int length,bool vertical=false)
        {for(int i=0;i<length;i++)Prop("Hedge",x+(vertical?0:i),y+(vertical?i:0),1,1);}
        static void Ruin(int x,int y,bool flip=false)
        {
            Ground("Moss",x-1,y-1,6,4);WallRun(x,y+2,4);Prop("Arch",x+1,y,3,3);Prop("WallCorner",x+(flip?4:-1),y+1,2,3);
            Prop("Shrub",x-1,y,2,1);Prop("Shrub",x+3,y+2,2,2);Prop("Rubble",x+3,y-1,1,1);
        }
        static void Field(int x,int y,int w,int h,bool infected=false)
        {
            Ground("Dirt",x,y,w,h);
            for(int i=x;i<x+w;i++)for(int j=y;j<y+h;j++)Prop(infected&&((i+j)%4==0)?"Crops":"Wheat",i,j,1,1);
            for(int i=0;i<w;i+=4)Prop("FenceRail",x+i,y-1,Math.Min(4,w-i),1);
            Prop("Scarecrow",x+w/2,y+h,1,2);
        }
        static void Pool(int x,int y,int w,int h)
        {
            // Existing authored 16px bank tiles form a nine-slice pond, no stretched edges.
            var source=Texture("01_tILESET_NEcro_and_deco.png");
            for(int i=0;i<w;i++)for(int j=0;j<h;j++)
            {
                int sx=i==0?512:i==w-1?576:544, top=j==0?256:j==h-1?192:224;
                string id="Bank"+sx+"_"+top;
                if(!art.ContainsKey(id))Crop(id,source,sx,top,16,16,true);
                Paint(ground,new Vector3Int(x+i,y+j,0),Tile(id));
            }
            for(int i=1;i<w-1;i++)for(int j=1;j<h-1;j++)Paint(ground,new Vector3Int(x+i,y+j,0),Tile("WaterSolid"));
            Prop("Reeds",x,y+h-1,1,2);Prop("Reeds",x+w-1,y,1,2);
            if(w>3&&h>2){Prop("Lily",x+1,y+1,1,1);Prop("Lily",x+w-2,y+h-2,1,1);}
        }
        static void Boundary()
        {
            for(int x=-12;x<12;x+=4){Prop("FenceRail",x,13,4,1);Prop("FenceRail",x,-10,4,1);}
            for(int y=-9;y<13;y++){Prop("BorderWall",-12,y,1,1);Prop("BorderWall",11,y,1,1);}
        }

        [MenuItem("Little Lich/Rooms/Recreate visual Tilemap layouts")]
        public static void BuildRooms()
        { BuildSelected(themes); }
        static void BuildSelected(string[] selection)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode only");
            bool allRooms=selection.Length==themes.Length;
            selection=selection.Where(name=>!File.Exists(Rooms+"/"+name+".reference.txt")).ToArray();
            if(selection.Length==0){Debug.Log("Preserving manually refined room references and their palettes.");return;}
            if(selection.Contains("AbandonedFortress"))
            {
                BuildFortress();selection=selection.Where(name=>name!="AbandonedFortress").ToArray();
                if(selection.Length==0)return;
            }
            if(selection.Contains("AncientNecropolis"))
            {
                BuildNecropolis();selection=selection.Where(name=>name!="AncientNecropolis").ToArray();
                if(selection.Length==0)return;
            }
            if(selection.Contains("CorruptedFields")){BuildCorruptedFields();selection=selection.Where(name=>name!="CorruptedFields").ToArray();if(selection.Length==0)return;}
              if(selection.Contains("CursedSwamp")){BuildSwamp();selection=selection.Where(name=>name!="CursedSwamp").ToArray();if(selection.Length==0)return;}
              if(selection.Contains("DefiledTemple")){BuildTemple();selection=selection.Where(name=>name!="DefiledTemple").ToArray();if(selection.Length==0)return;}
              if(selection.Contains("DesecratedCemetery")){BuildDesecratedCemetery();selection=selection.Where(name=>name!="DesecratedCemetery").ToArray();if(selection.Length==0)return;}
              if(selection.Contains("InfectedFields")){BuildInfectedFields();selection=selection.Where(name=>name!="InfectedFields").ToArray();if(selection.Length==0)return;}
              if(selection.Contains("OldQuarry")){BuildQuarry();selection=selection.Where(name=>name!="OldQuarry").ToArray();if(selection.Length==0)return;}
              if(selection.Contains("OvergrownRuins")){BuildOvergrownRuins();selection=selection.Where(name=>name!="OvergrownRuins").ToArray();if(selection.Length==0)return;}
              if(selection.Contains("RitualCircle")){BuildRitualCircle();selection=selection.Where(name=>name!="RitualCircle").ToArray();if(selection.Length==0)return;}
              if(selection.Contains("RuinedManor")){BuildManor();selection=selection.Where(name=>name!="RuinedManor").ToArray();if(selection.Length==0)return;}
              if(selection.Contains("SanctuaryRuins")){BuildSanctuary();selection=selection.Where(name=>name!="SanctuaryRuins").ToArray();if(selection.Length==0)return;}
            LoadArt();if(!File.Exists(CemeteryReference))LoadCemeteryArt();used.Clear();
            foreach(var name in selection)
            {
                theme=name;File.WriteAllText("Temp/room-visual-progress.txt",name);
                string path=Rooms+"/"+name+".prefab";bool exists=File.Exists(path);var root=exists?PrefabUtility.LoadPrefabContents(path):new GameObject(name);
                try
                {
                    var previous=root.transform.Find("Visuals");if(previous)Object.DestroyImmediate(previous.gameObject);
                    var gameplay=root.transform.Find("Gameplay");
                    if(!gameplay)
                    {
                        gameplay=new GameObject("Gameplay").transform;gameplay.SetParent(root.transform,false);
                        foreach(var child in root.transform.Cast<Transform>().Where(t=>t!=gameplay).ToArray())child.SetParent(gameplay,false);
                        var env=root.GetComponent<RoomEnvironment>();var dynamicRenderers=new HashSet<SpriteRenderer>();if(env){dynamicRenderers.Add(env.Corruption);dynamicRenderers.Add(env.AuraRing);}
                        foreach(var d in root.GetComponentsInChildren<RoomDestructible>(true)){dynamicRenderers.Add(d.HealthTrack);dynamicRenderers.Add(d.HealthFill);}
                        foreach(var r in gameplay.GetComponentsInChildren<SpriteRenderer>(true))if(!dynamicRenderers.Contains(r))r.enabled=false;
                    }
                    var visuals=new GameObject("Visuals");visuals.transform.SetParent(root.transform,false);
                    gridRoot=new GameObject("Grid",typeof(Grid)).transform;gridRoot.SetParent(visuals.transform,false);
                    gridRoot.GetComponent<Grid>().cellSize=new Vector3(1,1,0);
                    floor=Map("01 Ground base",-600);ground=Map("02 Terrain and water",-570);paths=Map("03 Paths and paving",-550);
                    structures=Map("04 Walls and buildings",-30);props=Map("05 Objects and planting",-20);canopy=Map("06 Foreground",210);
                    for(int x=-12;x<12;x++)for(int y=-10;y<14;y++)Paint(floor,new Vector3Int(x,y,0),Tile(((x+y)&1)==0?"Floor":"FloorB"));
                    if(name=="AbandonedCemetery"&&art.ContainsKey("CemAltar"))CemeteryLayout();else{Boundary();Layout(name);}
                    foreach(var map in visuals.GetComponentsInChildren<Tilemap>())map.CompressBounds();
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{if(exists)PrefabUtility.UnloadPrefabContents(root);else Object.DestroyImmediate(root);}
            }
            AssetDatabase.StartAssetEditing();try{foreach(var tile in tiles.Values)AssetDatabase.SaveAssetIfDirty(tile);}finally{AssetDatabase.StopAssetEditing();}
            if(allRooms)MakePalettes();else foreach(var name in selection)MakePalette((Array.IndexOf(themes,name)+1).ToString("D2")+" "+name,used[name].OrderBy(t=>t.name).ToArray());
            AssetDatabase.SaveAssets();Inspect();reviewThemes=selection;StartPreviews();
        }

        static Type EditorType(string name)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).FirstOrDefault(t=>t!=null);
        static void MakePalettes()
        {
            // One terrain palette and one concise palette for each room, using exactly the placed stamps.
            var all=used.Values.SelectMany(x=>x).Distinct().ToArray();
            MakePalette("00 Terrain and walls",all.Where(t=>t.name.StartsWith("Floor")||t.name.StartsWith("Dirt")||t.name.StartsWith("Stone")||t.name.StartsWith("Bank")||t.name.StartsWith("Wall")||t.name.StartsWith("Border")||t.name.StartsWith("Fence")).ToArray());
            for(int i=0;i<themes.Length;i++){string room=themes[i];if(used.ContainsKey(room))MakePalette((i+1).ToString("D2")+" "+room,used[room].Where(t=>!t.name.StartsWith("Floor")&&!t.name.StartsWith("BorderWall")&&!t.name.StartsWith("Fence")).OrderBy(t=>t.name).ToArray());}
        }
        static void MakePalette(string name,Tile[] content)
        {
            string path=Palettes+"/"+name+".prefab";
            if(!AssetDatabase.LoadAssetAtPath<GameObject>(path))
            {
                var method=EditorType("UnityEditor.Tilemaps.GridPaletteUtility").GetMethods().First(m=>m.Name=="CreateNewPalette"&&m.GetParameters().Length==8);
                method.Invoke(null,new object[]{Palettes,name,GridLayout.CellLayout.Rectangle,Enum.Parse(method.GetParameters()[3].ParameterType,"Manual"),new Vector3(1,1,0),GridLayout.CellSwizzle.XYZ,TransparencySortMode.CustomAxis,new Vector3(0,1,0)});
            }
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var map=root.GetComponentInChildren<Tilemap>();map.ClearAllTiles();map.tileAnchor=new Vector3(.5f,.5f,0);
                var rows=new List<List<Tile>>();var current=new List<Tile>();int width=0;
                foreach(var tile in content)
                {
                    var size=sizes[tile.name];if(width+size.x>24&&current.Count>0){rows.Add(current);current=new List<Tile>();width=0;}
                    current.Add(tile);width+=size.x+2;
                }
                if(current.Count>0)rows.Add(current);int y=0;
                foreach(var row in rows){int height=row.Max(t=>sizes[t.name].y);y-=height+2;int x=0;foreach(var tile in row){Paint(map,new Vector3Int(x,y,0),tile);x+=sizes[tile.name].x+2;}}
                map.CompressBounds();PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }

        static int reviewIndex=-1,reviewTicks;
        static string[] reviewThemes=themes;
        static UnityEngine.SceneManagement.Scene reviewScene;
        static Camera reviewCamera;
        static RenderTexture reviewTarget;
        [MenuItem("Little Lich/Rooms/Capture prefab visual previews")]
        static void PreviewAll(){reviewThemes=themes.Where(name=>name!="AbandonedCemetery"||!File.Exists(CemeteryReference)).ToArray();StartPreviews();}
        static void StartPreviews(){Directory.CreateDirectory(Review);reviewIndex=0;reviewTicks=0;File.WriteAllText("Temp/room-visual-preview.txt","Rendering Edit Mode previews");}
        static void ReviewTick()
        {
            if(reviewIndex<0||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            try
            {
                if(reviewTicks==0)
                {
                    reviewScene=EditorSceneManager.NewPreviewScene();
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Rooms+"/"+reviewThemes[reviewIndex]+".prefab");
                    var instance=Object.Instantiate(prefab);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(instance,reviewScene);
                    // Accepted hand-painted cells may carry their own matrices/colors.
                    // RefreshAllTiles would replace those with Tile asset defaults in the preview.
                    if(reviewThemes[reviewIndex]!="AbandonedFortress"&&(reviewThemes[reviewIndex]!="AbandonedCemetery"||!File.Exists(CemeteryReference)))
                        foreach(var map in instance.GetComponentsInChildren<Tilemap>())map.RefreshAllTiles();
                    var cameraObject=new GameObject("Visual review camera",typeof(Camera));UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject,reviewScene);
                    reviewCamera=cameraObject.GetComponent<Camera>();reviewCamera.scene=reviewScene;reviewCamera.orthographic=true;reviewCamera.orthographicSize=13.5f;reviewCamera.transform.position=new Vector3(0,2,-20);reviewCamera.clearFlags=CameraClearFlags.SolidColor;reviewCamera.backgroundColor=new Color(.025f,.03f,.045f);reviewCamera.nearClipPlane=.1f;reviewCamera.farClipPlane=50;
                    int resolution=reviewThemes[reviewIndex]=="AbandonedCemetery"?864:1080;
                    if(reviewThemes[reviewIndex]=="SanctuaryRuins"||reviewThemes[reviewIndex]=="RuinedManor"||reviewThemes[reviewIndex]=="RitualCircle"||reviewThemes[reviewIndex]=="OvergrownRuins"||reviewThemes[reviewIndex]=="OldQuarry"||reviewThemes[reviewIndex]=="InfectedFields"||reviewThemes[reviewIndex]=="DesecratedCemetery"||reviewThemes[reviewIndex]=="DefiledTemple"||reviewThemes[reviewIndex]=="CursedSwamp"||reviewThemes[reviewIndex]=="CorruptedFields"||reviewThemes[reviewIndex]=="AbandonedFortress"||(reviewThemes[reviewIndex]=="AbandonedCemetery"&&File.Exists(CemeteryReference)))
                    {
                        bool first=true;var bounds=new Bounds();
                        foreach(var map in instance.GetComponentsInChildren<Tilemap>())
                        {
                            if(map.GetUsedTilesCount()==0)continue;var cells=map.cellBounds;
                            Vector3 a=map.CellToWorld(cells.min),b=map.CellToWorld(cells.max);
                            if(first){bounds=new Bounds((a+b)*.5f,b-a);first=false;}else{bounds.Encapsulate(a);bounds.Encapsulate(b);}
                        }
                        if(!first){reviewCamera.orthographicSize=Mathf.Ceil(Mathf.Max(bounds.size.x,bounds.size.y)*.5f+1);reviewCamera.transform.position=new Vector3(bounds.center.x,bounds.center.y,-20);resolution=Mathf.RoundToInt(reviewCamera.orthographicSize*(reviewThemes[reviewIndex]=="SanctuaryRuins"||reviewThemes[reviewIndex]=="RuinedManor"||reviewThemes[reviewIndex]=="RitualCircle"||reviewThemes[reviewIndex]=="OvergrownRuins"||reviewThemes[reviewIndex]=="OldQuarry"||reviewThemes[reviewIndex]=="InfectedFields"||reviewThemes[reviewIndex]=="DesecratedCemetery"||reviewThemes[reviewIndex]=="DefiledTemple"||reviewThemes[reviewIndex]=="CursedSwamp"||reviewThemes[reviewIndex]=="CorruptedFields"?80:64));}
                    }
                    reviewTarget=new RenderTexture(resolution,resolution,24);reviewCamera.targetTexture=reviewTarget;
                }
                else if(reviewTicks==2)reviewCamera.Render();
                else if(reviewTicks>=5)
                {
                    var old=RenderTexture.active;Texture2D output=null;
                    try{reviewCamera.Render();RenderTexture.active=reviewTarget;int resolution=reviewTarget.width;output=new Texture2D(resolution,resolution,TextureFormat.RGB24,false);output.ReadPixels(new Rect(0,0,resolution,resolution),0,0);output.Apply();File.WriteAllBytes(Review+"/"+reviewThemes[reviewIndex]+".png",output.EncodeToPNG());}
                    finally{RenderTexture.active=old;if(output)Object.DestroyImmediate(output);if(reviewCamera)reviewCamera.targetTexture=null;Object.DestroyImmediate(reviewTarget);EditorSceneManager.ClosePreviewScene(reviewScene);}
                    reviewIndex++;reviewTicks=-1;
                    if(reviewIndex>=reviewThemes.Length){reviewIndex=-1;File.WriteAllText("Temp/room-visual-preview.txt","SUCCESS: "+reviewThemes.Length+" Edit Mode prefab previews; no gameplay execution");}
                }
                reviewTicks++;EditorApplication.QueuePlayerLoopUpdate();
            }
            catch(Exception e){reviewIndex=-1;if(reviewScene.IsValid())EditorSceneManager.ClosePreviewScene(reviewScene);File.WriteAllText("Temp/room-visual-preview.txt",e.ToString());Debug.LogException(e);}
        }
        static void Inspect()
        {
            var report=new List<string>{"EDIT MODE VISUAL INVENTORY — no Play Mode, gameplay tests or player builds"};
            foreach(var name in themes)
            {
                var root=AssetDatabase.LoadAssetAtPath<GameObject>(Rooms+"/"+name+".prefab");var maps=root.transform.Find("Visuals").GetComponentsInChildren<Tilemap>();int count=0;
                foreach(var map in maps)foreach(var cell in map.cellBounds.allPositionsWithin)
                {var tile=map.GetTile<Tile>(cell);if(!tile)continue;if(!tile.sprite)throw new Exception(name+" missing sprite "+tile.name);count++;}
                report.Add(name+": "+maps.Length+" editable Tilemaps, "+count+" tiles; prefab GUID "+AssetDatabase.AssetPathToGUID(Rooms+"/"+name+".prefab"));
            }
            report.Add("Existing gameplay components, markers and collider positions retained; their fit to new artwork is untested.");
            File.WriteAllLines(Review+"/Inventory.txt",report);
        }
    }
}
