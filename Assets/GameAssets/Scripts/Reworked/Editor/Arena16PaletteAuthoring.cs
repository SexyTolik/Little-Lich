using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LittleLich.Reworked.Editor
{
    /// <summary>Explicit, repeatable palette authoring; does not edit scenes or legacy importers.</summary>
    public static class Arena16PaletteAuthoring
    {
        public const string Root = "Assets/GameAssets/Reworked/Tileset/Arena16";
        public const string PropsPath = "Assets/GameAssets/Reworked/GFX/Sprites/Tiles/SpecialRooms/SpecialRoomProps.png";
        public const string LandmarksPath = "Assets/GameAssets/Reworked/GFX/Sprites/Tiles/SpecialRooms/SpecialRoomLandmarks.png";
        static readonly string[] LandmarkNames = {"DeadTree","HoodedStatue","MossArch","SwampIdol","Scarecrow","SoulAltar","FlameTotem","RedSigil","PurpleSigil","Banner","Fountain","AngelStatue","ManorRoof","MineSupport","ManaCrystal","BlueCrystal"};
        static readonly int[][] LandmarkRooms =
        {
            new[]{0,2},new[]{3,0},new[]{1,5,8},new[]{4,14},new[]{0,1},new[]{4,3},new[]{13},new[]{6,7,9},new[]{0,1,8},new[]{5,6,7,8,9},new[]{10,11,12},new[]{13,6,9},new[]{14,15,3}
        };
        const string SourcePath = "Assets/GameAssets/Reworked/GFX/Sprites/Tiles/01_tILESET_NEcro_and_deco.png";
        static readonly string[][] Names =
        {
            new[]{"Headstone","StoneCross","BrokenMarker","OpenGrave","CoffinSlab","SkullPedestal","DeadTree","HoodedStatue"},
            new[]{"MossColumn","MossWall","ArchFragment","Shrub","TallGrass","RootStone","Rubble","Thorns"},
            new[]{"Cattails","LilyPad","MarshGrass","RottenStump","SwampIdol","Mushrooms","MossLog","SlimePuddle"},
            new[]{"Wheat","Stubble","Hay","Scarecrow","Barrel","Crate","CorruptWheat","CorruptSoil"},
            new[]{"SoulAltar","FlameTotem","Brazier","RedSigil","PurpleSigil","Banner","Candles","BrokenAltar"},
            new[]{"Hedge","HedgeCorner","RoseBush","Bench","Lantern","Fountain","AngelStatue","RoofFragment"},
            new[]{"RockPile","BlueOre","MineSupport","MineCart","Pickaxe","BrokenWall","CrackedPillar","Chest"},
            new[]{"ManaCrystal","CrystalShard","DormantCrystal","BlueCrystal","RuneStone","CrystalPlinth","CrystalFragments","CrystalSoil"}
        };
        static readonly string[] Groups = {"Cemetery","Ruins","Swamp","Fields","Ritual","Manor","Quarry","Sanctuary"};
        sealed class Item
        {
            public string Name, Group;
            public int X, Top;
            public Tile Tile;
        }
        sealed class Room
        {
            public string Name;
            public int[] Rows;
            public bool Water, Plants, Wood, Graves;
            public Room(string name, int[] rows, bool water=false, bool plants=false, bool wood=false, bool graves=false)
            { Name=name; Rows=rows; Water=water; Plants=plants; Wood=wood; Graves=graves; }
        }
        static readonly Room[] Rooms =
        {
            new Room("01 Overgrown Ruins",new[]{1,0,6},plants:true,wood:true),
            new Room("02 Cursed Swamp",new[]{2,1,7},water:true,plants:true),
            new Room("03 Ancient Necropolis",new[]{0,4,7},graves:true),
            new Room("04 Defiled Fields",new[]{3,7,4},wood:true),
            new Room("05 Abandoned Cemetery",new[]{0,1,4},plants:true,graves:true),
            new Room("06 Infected Fields",new[]{3,1,2},plants:true,wood:true),
            new Room("07 Old Quarry",new[]{6,1,3},wood:true),
            new Room("08 Defiled Temple",new[]{4,0,6},graves:true),
            new Room("09 Desecrated Cemetery",new[]{0,2,4},plants:true,graves:true),
            new Room("10 Ritual Circle",new[]{4,1,7}),
            new Room("11 Ruined Manor",new[]{5,1,4},water:true,plants:true),
            new Room("12 Abandoned Fortress",new[]{6,4,3},wood:true),
            new Room("13 Sanctuary Ruins",new[]{7,1,2},water:true,plants:true)
        };
        public static void Create()
        {
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before authoring palettes.");
            Directory.CreateDirectory(Root+"/Palettes");
            Directory.CreateDirectory(Root+"/Tiles");
            AssetDatabase.Refresh();
            SliceProps();
            SliceLandmarks();
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            source.LoadImage(File.ReadAllBytes(SourcePath));
            try { CreatePalettes(source); }
            finally { UnityEngine.Object.DestroyImmediate(source); }
        }

        static void SliceProps()
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(PropsPath);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit=16;
            var settings=new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            importer.filterMode=FilterMode.Point;
            importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency=true;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.maxTextureSize=128;
            importer.SaveAndReimport();
            var factories=new SpriteDataProviderFactories(); factories.Init();
            var provider=factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var old=provider.GetSpriteRects().ToDictionary(s=>s.name);
            var rects=new List<SpriteRect>();
            for(int row=0;row<8;row++) for(int col=0;col<8;col++)
            {
                string name=Groups[row]+"_"+Names[row][col];
                rects.Add(new SpriteRect { name=name,rect=new Rect(col*16,112-row*16,16,16),
                    alignment=SpriteAlignment.Center,pivot=new Vector2(.5f,.5f),
                    spriteID=old.TryGetValue(name,out var existing)?existing.spriteID:GUID.Generate() });
            }
            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
            provider.Apply(); importer.SaveAndReimport();
        }

        static Tile SaveTile(Sprite sprite,string group,string name,bool wall=false)
        {
            string folder=Root+"/Tiles/"+group; Directory.CreateDirectory(folder);
            string path=folder+"/"+name+".asset";
            var tile=AssetDatabase.LoadAssetAtPath<Tile>(path);
            var collider=wall?Tile.ColliderType.Grid:Tile.ColliderType.None;
            if(tile&&tile.sprite==sprite&&tile.color==Color.white&&tile.transform==Matrix4x4.identity&&tile.colliderType==collider&&tile.flags==TileFlags.LockColor) return tile;
            if(!tile) { tile=ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile,path); }
            tile.sprite=sprite; tile.color=Color.white; tile.transform=Matrix4x4.identity;
            tile.colliderType=collider;
            tile.flags=TileFlags.LockColor; EditorUtility.SetDirty(tile); AssetDatabase.SaveAssetIfDirty(tile);
            return tile;
        }

        static List<Item> Region(Texture2D texture,Dictionary<Vector2Int,Sprite> sprites,string group,int x0,int top0,int width,int height,bool wall=false)
        {
            var result=new List<Item>();
            for(int top=top0;top<top0+height;top+=16) for(int x=x0;x<x0+width;x+=16)
            {
                int bottom=texture.height-top-16;
                if(!sprites.TryGetValue(new Vector2Int(x,bottom),out var sprite)) continue;
                bool visible=false;
                for(int dy=0;dy<16&&!visible;dy++) for(int dx=0;dx<16;dx++)
                    if(texture.GetPixel(x+dx,bottom+dy).a>.5f) { visible=true; break; }
                if(!visible) continue;
                string name=group+"_x"+x.ToString("D4")+"_y"+top.ToString("D4");
                result.Add(new Item {Name=name,Group=group,X=(x-x0)/16,Top=(top-top0)/16,Tile=SaveTile(sprite,group,name,wall)});
            }
            return result;
        }

        static void CreatePalettes(Texture2D source)
        {
            AssetDatabase.StartAssetEditing();
            List<Item> walls,floors,water,plants,wood,graves,props,landmarks;
            try {
            var sprites=AssetDatabase.LoadAllAssetsAtPath(SourcePath).OfType<Sprite>().Where(s=>s.rect.width==16&&s.rect.height==16)
                .GroupBy(s=>new Vector2Int((int)s.rect.x,(int)s.rect.y)).ToDictionary(g=>g.Key,g=>g.First());
            walls=Region(source,sprites,"MainWalls",16,288,224,416,true);
            floors=Region(source,sprites,"MainFloors",960,496,144,64);
            water=Region(source,sprites,"MainWaterAndSoil",320,192,336,240);
            plants=Region(source,sprites,"MainFoliage",832,16,272,448);
            wood=Region(source,sprites,"MainWood",16,192,208,80);
            graves=Region(source,sprites,"MainGraves",256,656,752,176);
            var newSprites=AssetDatabase.LoadAllAssetsAtPath(PropsPath).OfType<Sprite>().ToDictionary(s=>s.name);
            props=new List<Item>();
            for(int row=0;row<8;row++) for(int col=0;col<8;col++)
            {
                string name=Groups[row]+"_"+Names[row][col];
                props.Add(new Item { Name=name,Group=Groups[row],X=col,Top=row,Tile=SaveTile(newSprites[name],Groups[row],name) });
            }
            var landmarkSprites=AssetDatabase.LoadAllAssetsAtPath(LandmarksPath).OfType<Sprite>().ToDictionary(s=>s.name);
            landmarks=new List<Item>();
            for(int i=0;i<16;i++) for(int y=0;y<2;y++) for(int x=0;x<2;x++)
            {
                string name=LandmarkNames[i]+"_"+x+"_"+y;
                landmarks.Add(new Item {Name=name,Group="Landmarks",X=i*3+x,Top=y,Tile=SaveTile(landmarkSprites[name],"Landmarks",name)});
            }
            } finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
            var index=new List<string>{"Palette,Group,Tile,CellX,CellY,Source"};
            Palette("00 Main Walls and Floors",(map,name)=>
            {
                Place(map,name,floors,0,0,index); Place(map,name,walls,0,-7,index);
            });
            for(int roomIndex=0;roomIndex<Rooms.Length;roomIndex++)
            {
                var room=Rooms[roomIndex]; int currentRoom=roomIndex;
                Palette(room.Name,(map,name)=>
                {
                    for(int i=0;i<room.Rows.Length;i++)
                        Place(map,name,props.Where(p=>p.Top==room.Rows[i]),0,-i*3,index,room.Rows[i]);
                    for(int i=0;i<LandmarkRooms[currentRoom].Length;i++)
                    {
                        int id=LandmarkRooms[currentRoom][i];
                        Place(map,name,landmarks.Where(p=>p.X/3==id),(i%6)*3-id*3,-11-(i/6)*4,index);
                    }
                    int y=-20;
                    void Add(List<Item> items,int height) { Place(map,name,items,0,y,index); y-=height+3; }
                    if(room.Water) Add(water,15);
                    if(room.Plants) Add(plants,28);
                    if(room.Wood) Add(wood,5);
                    if(room.Graves) Add(graves,11);
                });
            }
            File.WriteAllLines(Root+"/TileIndex.csv",index);
            AssetDatabase.Refresh();
        }

        static void SliceLandmarks()
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(LandmarksPath);
            importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit=16; importer.filterMode=FilterMode.Point;
            var settings=new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            importer.mipmapEnabled=false; importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency=true; importer.npotScale=TextureImporterNPOTScale.None;
            importer.wrapMode=TextureWrapMode.Clamp; importer.maxTextureSize=128; importer.SaveAndReimport();
            var factories=new SpriteDataProviderFactories(); factories.Init();
            var provider=factories.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
            var old=provider.GetSpriteRects().ToDictionary(r=>r.name); var rects=new List<SpriteRect>();
            for(int i=0;i<16;i++) for(int y=0;y<2;y++) for(int x=0;x<2;x++)
            {
                string name=LandmarkNames[i]+"_"+x+"_"+y;
                rects.Add(new SpriteRect { name=name, rect=new Rect((i%4)*32+x*16,112-(i/4)*32-y*16,16,16),
                    alignment=SpriteAlignment.Center,pivot=new Vector2(.5f,.5f),spriteID=old.TryGetValue(name,out var r)?r.spriteID:GUID.Generate() });
            }
            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
            provider.Apply(); importer.SaveAndReimport();
        }

        static void Place(Tilemap map,string palette,IEnumerable<Item> items,int x,int y,List<string> index,int rowOffset=0)
        {
            foreach(var item in items)
            {
                var cell=new Vector3Int(x+item.X,y-item.Top+rowOffset,0); map.SetTile(cell,item.Tile);
                index.Add(palette+","+item.Group+","+item.Name+","+cell.x+","+cell.y+","+AssetDatabase.GetAssetPath(item.Tile.sprite));
            }
        }

        static void Palette(string name,Action<Tilemap,string> paint)
        {
            string folder=Root+"/Palettes",path=folder+"/"+name+".prefab";
            if(!AssetDatabase.LoadAssetAtPath<GameObject>(path))
            {
                var utility=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("UnityEditor.Tilemaps.GridPaletteUtility")).First(t=>t!=null);
                var method=utility.GetMethods().First(m=>m.Name=="CreateNewPalette"&&m.GetParameters().Length==8);
                method.Invoke(null,new object[]{folder,name,GridLayout.CellLayout.Rectangle,Enum.Parse(method.GetParameters()[3].ParameterType,"Manual"),new Vector3(1,1,0),GridLayout.CellSwizzle.XYZ,TransparencySortMode.CustomAxis,new Vector3(0,1,0)});
            }
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.GetComponent<Grid>().cellSize=new Vector3(1,1,0);
                var map=root.GetComponentInChildren<Tilemap>(); map.ClearAllTiles(); paint(map,name); map.CompressBounds();
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        public static void OpenMain() => VisualAssetMigration.OpenCurrentTerrainPalette();

    }
}
