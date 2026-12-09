using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace LittleLich.Reworked.Editor
{
    // Explicit, one-time content installation. Never runs automatically on import.
    [InitializeOnLoad]
    public static class ConceptRoomAuthoring
    {
        const string Root="Assets/GameAssets/Reworked", Folder=Root+"/Rooms/Concepts", Art=Root+"/GFX/Sprites/Environment";
        static Texture2D atlas,relics,foliage,farm;
        static readonly Dictionary<string,Sprite> sprites=new();
        static ArenaRoom room;static RoomEnvironment env;static Transform decor;
        static readonly List<RoomArea> areas=new();static readonly List<RoomDestructible> props=new();
        static ConceptRoomAuthoring(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string p="Temp/concept-rooms-command.txt";
            if(!File.Exists(p)||EditorApplication.isCompiling||EditorApplication.isUpdating||BuildPipeline.isBuildingPlayer)return;
            string command=File.ReadAllText(p).Trim();File.Delete(p);
            try{if(command=="install")Install();else if(command=="test"){if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play Mode first");new GameObject("Concept room verification").AddComponent<ConceptRoomsProbe>().Run();}File.WriteAllText("Temp/concept-rooms-result.txt",command+" OK");}catch(Exception e){File.WriteAllText("Temp/concept-rooms-result.txt",e.ToString());Debug.LogException(e);}
        }
        [MenuItem("Little Lich/Rooms/Install concept rooms")]
        public static void Install()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            Directory.CreateDirectory(Folder);Directory.CreateDirectory(Root+"/Balance/Rooms");Directory.CreateDirectory(Art+"/Sprites");AssetDatabase.Refresh();
            atlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GameAssets/Reworked/GFX/Sprites/Tiles/01_tILESET_NEcro_and_deco.png");
            string path=Art+"/RoomRelics.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.maxTextureSize=256;importer.SaveAndReimport();
            relics=AssetDatabase.LoadAssetAtPath<Texture2D>(path);sprites.Clear();
            string foliagePath=Art+"/RoomNature.png";
            if(File.Exists(foliagePath))
            {
                var f=(TextureImporter)AssetImporter.GetAtPath(foliagePath);f.textureType=TextureImporterType.Sprite;f.filterMode=FilterMode.Point;f.textureCompression=TextureImporterCompression.Uncompressed;f.alphaIsTransparency=true;f.maxTextureSize=256;f.SaveAndReimport();
                foliage=AssetDatabase.LoadAssetAtPath<Texture2D>(foliagePath);
            }
            farm=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GameAssets/Reworked/GFX/Sprites/Tiles/TileAndMore(0.7).png");
            var balance=AssetDatabase.LoadAssetAtPath<GameBalance>(Root+"/Balance/GameBalance.asset");
            var result=new List<ArenaRoom>();
            foreach(RoomTheme theme in Enum.GetValues(typeof(RoomTheme)))
            {
                var authored=AssetDatabase.LoadAssetAtPath<ArenaRoom>(Folder+"/"+theme+".prefab");
                // Keep authored Tilemap rooms (including subsequent manual edits) intact.
                if(authored&&(authored.transform.Find("Visuals/Grid")||authored.transform.Find("Authored cemetery composition"))){result.Add(authored);continue;}
                room=new GameObject(theme.ToString()).AddComponent<ArenaRoom>();decor=Child("Geometry",room.transform);areas.Clear();props.Clear();
                env=room.gameObject.AddComponent<RoomEnvironment>();room.Environment=env;
                string configPath=Root+"/Balance/Rooms/"+theme+".asset";
                var config=AssetDatabase.LoadAssetAtPath<RoomMechanicBalance>(configPath);
                if(!config)
                {
                    config=ScriptableObject.CreateInstance<RoomMechanicBalance>();config.Theme=theme;config.Id=theme.ToString();
                    config.FirstRoom=theme switch{RoomTheme.OvergrownRuins=>1,RoomTheme.CursedSwamp=>2,RoomTheme.InfectedFields=>3,RoomTheme.AncientNecropolis=>4,RoomTheme.RuinedManor=>4,RoomTheme.DesecratedCemetery=>5,RoomTheme.RitualCircle=>6,RoomTheme.AbandonedFortress=>7,RoomTheme.SanctuaryRuins=>8,_=>9};
                    config.Reinforcement=balance.Enemies.First(x=>x.Unit.Id=="VillagerData").Unit;
                    config.ManaPerSecond=theme==RoomTheme.AncientNecropolis?4:2;
                    config.LichDamageMultiplier=theme==RoomTheme.RitualCircle?1.25f:1;
                    config.ArmyDamageMultiplier=theme==RoomTheme.SanctuaryRuins?1.3f:theme==RoomTheme.RitualCircle?1.15f:1;
                    AssetDatabase.CreateAsset(config,configPath);
                }
                env.Balance=config;
                Floor();Boundary();room.Arrival=Marker("Player Arrival",new Vector2(0,-6.5f));room.PortalPoint=Marker("Portal",new Vector2(0,6));
                room.EnemyEntries=new[]{Marker("Entry NW",new Vector2(-9.5f,11)),Marker("Entry NE",new Vector2(9.5f,11)),Marker("Entry W",new Vector2(-9.5f,0)),Marker("Entry E",new Vector2(9.5f,0))};
                Layout(theme);env.Areas=areas.ToArray();env.Props=props.ToArray();room.Obstacles=room.GetComponentsInChildren<BoxCollider2D>();
                result.Add(PrefabUtility.SaveAsPrefabAsset(room.gameObject,Folder+"/"+theme+".prefab").GetComponent<ArenaRoom>());Object.DestroyImmediate(room.gameObject);
            }
            balance.Rooms=result.ToArray();EditorUtility.SetDirty(balance);AssetDatabase.SaveAssets();
        }
        static Transform Child(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        static Transform Marker(string name,Vector2 point){var t=Child(name,room.transform);t.localPosition=point;return t;}
        static Sprite Crop(string name,Texture2D texture,Rect rect,float ppu=16)
        {
            if(sprites.TryGetValue(name,out var cached))return cached;
            string path=Art+"/Sprites/"+name+".asset";var s=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(!s){s=Sprite.Create(texture,rect,new Vector2(.5f,.5f),ppu,0,SpriteMeshType.FullRect);s.name=name;AssetDatabase.CreateAsset(s,path);}sprites[name]=s;return s;
        }
        static Sprite Tile(string name,int x,int top,int w=16,int h=16)=>Crop(name,atlas,new Rect(x,atlas.height-top-h,w,h));
        static Sprite Relic(int index)
        {
            int w=relics.width/2,h=relics.height/2;
            return Crop("Relic"+index,relics,new Rect(index%2*w,index<2?h:0,w,h),32);
        }
        static Sprite Nature(int index)
        {
            if(!foliage)return Tile("FoliageFallback",112,768,32,48);
            int w=foliage.width/2,h=foliage.height/2;
            return Crop("Nature"+index,foliage,new Rect(index%2*w,index<2?h:0,w,h),32);
        }
        static SpriteRenderer Draw(string name,Sprite sprite,Vector2 point,Vector2 size,int order=-20,Transform parent=null)
        {
            var go=new GameObject(name,typeof(SpriteRenderer));go.transform.SetParent(parent?parent:decor,false);go.transform.localPosition=point;
            var r=go.GetComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;go.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);return r;
        }
        static void Floor()
        {
            var s=Tile("Floor",960,496,64,64);var r=Draw("Grass floor",s,new Vector2(0,2),s.bounds.size,-600);
            r.drawMode=SpriteDrawMode.Tiled;r.size=new Vector2(24,24);
        }
        static void Boundary()
        {
            var fence=Tile("Fence",16,192,16,32);
            for(int x=-11;x<=11;x++){Draw("North fence",fence,new Vector2(x,13.2f),new Vector2(1,1.6f),-40);Draw("South fence",fence,new Vector2(x,-9.2f),new Vector2(1,1.6f),210);}
            for(int y=-8;y<=12;y+=2){Draw("West trees",Nature(0),new Vector2(-11.4f,y),new Vector2(2,2.7f),210);Draw("East trees",Nature(0),new Vector2(11.4f,y),new Vector2(2,2.7f),210);}
            Block("North boundary",new Vector2(0,13.8f),new Vector2(24,1));Block("South boundary",new Vector2(0,-9.8f),new Vector2(24,1));Block("West boundary",new Vector2(-11.8f,2),new Vector2(1,24));Block("East boundary",new Vector2(11.8f,2),new Vector2(1,24));
        }
        static BoxCollider2D Block(string name,Vector2 point,Vector2 size,Transform parent=null)
        {
            var t=Child(name,parent?parent:decor);t.localPosition=point;var c=t.gameObject.AddComponent<BoxCollider2D>();c.size=size;return c;
        }
        static void Tree(Vector2 p,float scale=1)
        {
            var r=Draw("Overgrown tree",Nature(0),p+Vector2.up*.5f,new Vector2(2.8f,3.2f)*scale,100-Mathf.RoundToInt(p.y*10));OcclusionSilhouette.AddMask(r);Block("Tree trunk",p,new Vector2(1.1f,.7f)*scale);
        }
        static RoomArea Area(RoomAreaKind kind,Vector2 p,Vector2 size,bool ellipse=false)
        {
            var t=Marker(kind.ToString(),p);var a=t.gameObject.AddComponent<RoomArea>();a.Kind=kind;a.Size=size;a.Ellipse=ellipse;areas.Add(a);return a;
        }
        static void Grass(Vector2 p,Vector2 size,bool crop=false)
        {
            Area(RoomAreaKind.Cover,p,size);
            if(crop)
            {
                var wheat=Crop("WheatPatch",farm,new Rect(224,farm.height-256,48,48));Draw("High wheat",wheat,p,size,-10);
                for(int side=-1;side<=1;side+=2)for(float y=-size.y*.5f;y<=size.y*.5f;y+=1)Draw("Field fence",Tile("Fence",16,192,16,32),p+new Vector2(side*(size.x*.5f+.2f),y),new Vector2(.3f,.6f),-9);
                return;
            }
            for(float x=-size.x*.5f+.4f;x<size.x*.5f;x+=.75f)for(float y=-size.y*.5f+.4f;y<size.y*.5f;y+=.75f)
                Draw("Tall grass",Nature(2),p+new Vector2(x,y),new Vector2(1.2f,1.3f),-10);
        }
        static void Water(Vector2 p,Vector2 size)
        {
            // Tile water and its authored banks rather than stretching the bank pixels.
            Area(RoomAreaKind.Water,p,size);
            int w=Mathf.RoundToInt(size.x),h=Mathf.RoundToInt(size.y);
            for(int x=0;x<w;x++)for(int y=0;y<h;y++)
            {
                int sx=x==0?512:x==w-1?576:544,sy=y==0?256:y==h-1?192:224;
                Draw("Water and bank",Tile("PondTile"+sx+"_"+sy,sx,sy),p+new Vector2(x-(w-1)*.5f,y-(h-1)*.5f),Vector2.one,-520);
            }
            for(int i=0;i<3;i++)Draw("Reeds",Nature(2),p+new Vector2(-size.x*.5f+.4f+i*1.2f,-size.y*.5f+.1f),new Vector2(.8f,1.1f),-18);
            for(int i=0;i<2;i++){var lily=Draw("Marsh lily",Tile("MarshStone",432,64),p+new Vector2(i*1.3f-.7f,.3f-i),new Vector2(.5f,.4f),-510);lily.color=new Color(.45f,.9f,.35f);}
        }
        static RoomDestructible Wall(Vector2 p,Vector2 size,bool breakable=true)
        {
            var root=Marker(breakable?"Breakable stone wall":"Stone wall",p);var c=root.gameObject.AddComponent<BoxCollider2D>();c.size=size;
            var art=Child("Artwork",root);
            for(float x=-size.x*.5f+.5f;x<size.x*.5f;x++)for(float y=-size.y*.5f+.5f;y<size.y*.5f;y++)
            {var r=Draw("Masonry",Tile("StoneBlocks",32,368),new Vector2(x,y+.35f),new Vector2(1,1.3f),100-Mathf.RoundToInt(p.y*10),art);OcclusionSilhouette.AddMask(r);}
            if(!breakable)return null;var d=root.gameObject.AddComponent<RoomDestructible>();d.Blocker=c;d.Artwork=art.gameObject;
            d.Rubble=Draw("Collapsed masonry",Nature(3),Vector2.zero,new Vector2(Mathf.Max(1,size.x),Mathf.Max(.8f,size.y*.5f)),-25,root).gameObject;d.Rubble.SetActive(false);
            Bars(d,size.y*.5f+.6f);props.Add(d);return d;
        }
        static Sprite Solid()=>Crop("IndicatorPixel",RingSprite().texture,new Rect(31,61,1,1),1);
        static void Bars(RoomDestructible d,float y)
        {
            d.HealthTrack=Draw("Health background",Solid(),new Vector2(0,y),new Vector2(1.7f,.14f),410,d.transform);d.HealthTrack.color=new Color(.08f,.06f,.12f);
            d.HealthFill=Draw("Health fill",Solid(),new Vector2(0,y),new Vector2(1.6f,.08f),411,d.transform);d.HealthFill.color=d.Objective?new Color(1,.35f,.7f):new Color(.85f,.65f,.35f);
        }
        static Transform Landmark(int index,Vector2 p,string label,bool aura=false)
        {
            var r=Draw(label,Relic(index),p+Vector2.up*.5f,new Vector2(2.6f,2.6f),100-Mathf.RoundToInt(p.y*10));OcclusionSilhouette.AddMask(r);
            Block("Landmark base",p,new Vector2(1.4f,1));
            var hint=Marker("Landmark hint",p+Vector2.up*1.2f);var beacon=hint.gameObject.AddComponent<InteractionBeacon>();beacon.LabelKey=label;beacon.Tint=new Color(.85f,.6f,1);
            if(aura)
            {
                var a=Area(RoomAreaKind.Aura,p,Vector2.one*env.Balance.AuraRadius*2,true);
                env.AuraRing=Draw("Aura radius",RingSprite(),p,Vector2.one*env.Balance.AuraRadius*2,-500);env.AuraRing.color=new Color(.7f,.4f,1,.3f);
            }
            return r.transform;
        }
        static Sprite RingSprite()
        {
            const string path=Art+"/MechanicRing.png";if(!File.Exists(path))
            {
                // Code-native indicator texture, with intentionally stepped pixel edges.
                var t=new Texture2D(64,64,TextureFormat.RGBA32,false);var pixels=new Color[4096];
                for(int y=0;y<64;y++)for(int x=0;x<64;x++){float r=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(32,32));pixels[y*64+x]=r<31&&r>29?Color.white:r<29?new Color(1,1,1,.12f):Color.clear;}
                t.SetPixels(pixels);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
                var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.filterMode=FilterMode.Point;imp.alphaIsTransparency=true;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static void Graves()
        {
            for(int side=-1;side<=1;side+=2)for(int row=0;row<3;row++)
            {
                var p=new Vector2(side*(row%2==0?6:8),-3+row*5);
                var r=Draw("Ancient grave",Nature(1),p,new Vector2(1.4f,1.7f),100-Mathf.RoundToInt(p.y*10));Block("Grave base",p,new Vector2(.6f,.4f));
            }
        }
        static void Ruins(Vector2 p,bool breakable=false){Wall(p,new Vector2(4,1),breakable);Wall(p+new Vector2(-1.5f,1.5f),new Vector2(1,2),breakable);Tree(p+new Vector2(2,1));}
        static void Layout(RoomTheme theme)
        {
            switch(theme)
            {
                case RoomTheme.OvergrownRuins:
                    Ruins(new Vector2(-5,7));Ruins(new Vector2(5,2));Ruins(new Vector2(-4,-3));
                    Grass(new Vector2(-7,3),new Vector2(3,3));Grass(new Vector2(5,8),new Vector2(4,3));Grass(new Vector2(6,-4),new Vector2(3,3));
                    Wall(new Vector2(-1,9),Vector2.one);Wall(new Vector2(7,-1),Vector2.one);break;
                case RoomTheme.CursedSwamp:
                    Water(new Vector2(-6,8),new Vector2(5,4));Water(new Vector2(6,8),new Vector2(6,4));Water(new Vector2(-6,-2),new Vector2(6,5));Water(new Vector2(6,-3),new Vector2(5,5));
                    Tree(new Vector2(-9,4));Tree(new Vector2(9,1));Tree(new Vector2(0,10));break;
                case RoomTheme.AncientNecropolis:
                    Graves();Landmark(0,new Vector2(0,1),"room.mana",true);Ruins(new Vector2(-5,10));Ruins(new Vector2(5,10));break;
                case RoomTheme.CorruptedFields:
                    for(int side=-1;side<=1;side+=2){Grass(new Vector2(side*6,8),new Vector2(4,3),true);Grass(new Vector2(side*6,-3),new Vector2(4,3),true);}
                    var source=Marker("Corruption source",new Vector2(0,1));var d=source.gameObject.AddComponent<RoomDestructible>();d.Objective=true;d.MeleeOnly=false;d.Blocker=source.gameObject.AddComponent<BoxCollider2D>();d.Blocker.size=new Vector2(1.2f,1);
                    var art=Child("Artwork",source);Draw("Source crystal",Relic(1),Vector2.up*.5f,new Vector2(2.6f,2.6f),90,art);var hint=Child("Source hint",art);hint.localPosition=Vector2.up*1.1f;var beacon=hint.gameObject.AddComponent<InteractionBeacon>();beacon.LabelKey="room.source";d.Artwork=art.gameObject;Bars(d,1.5f);props.Add(d);
                    env.Corruption=Draw("Spreading corruption",RingSprite(),new Vector2(0,1),Vector2.one*3,-505);env.Corruption.color=new Color(.75f,.17f,.8f,.4f);break;
                case RoomTheme.DesecratedCemetery:
                    Graves();env.Altar=Landmark(0,new Vector2(0,3),"room.altar");Tree(new Vector2(-8,9));Tree(new Vector2(8,9));Tree(new Vector2(-8,-5));Tree(new Vector2(8,-5));break;
                case RoomTheme.RitualCircle:
                    Landmark(2,new Vector2(0,2),"room.ritual",true);for(int side=-1;side<=1;side+=2){Ruins(new Vector2(side*7,8));Wall(new Vector2(side*7,-3),new Vector2(3,1),false);}break;
                case RoomTheme.RuinedManor:
                    for(int side=-1;side<=1;side+=2)
                    {
                        var p=new Vector2(side*6,4);Wall(p,new Vector2(1,8),false);Wall(new Vector2(side*3,6),new Vector2(3,1),false);Tree(new Vector2(side*8,-4));
                        Draw("Manor facade",Tile("ManorBody",16,64,48,32),new Vector2(side*3.1f,9.8f),new Vector2(5,2.5f),-20);
                        Draw("Manor roof",Tile("ManorRoof",16,32,48,16),new Vector2(side*3.1f,11.675f),new Vector2(5,1.25f),-19);Block("Manor wing base",new Vector2(side*3.1f,10),new Vector2(4.5f,2));
                    }
                    Landmark(3,new Vector2(0,2),"room.manor");break;
                case RoomTheme.InfectedFields:
                    Grass(new Vector2(-6,8),new Vector2(5,4),true);Grass(new Vector2(6,8),new Vector2(4,4),true);Grass(new Vector2(-6,-2),new Vector2(4,4),true);Grass(new Vector2(6,-3),new Vector2(4,3),true);Grass(new Vector2(0,3),new Vector2(3,3),true);
                    Wall(new Vector2(-8,3),Vector2.one);Wall(new Vector2(8,2),Vector2.one);break;
                case RoomTheme.AbandonedFortress:
                    for(int side=-1;side<=1;side+=2){Ruins(new Vector2(side*6,9));Wall(new Vector2(side*4,3),new Vector2(1,5));Wall(new Vector2(side*6,-3),new Vector2(5,1));Wall(new Vector2(side*4,6),new Vector2(3,1),false);}break;
                case RoomTheme.SanctuaryRuins:
                    for(int side=-1;side<=1;side+=2){Water(new Vector2(side*6,8),new Vector2(4,4));Water(new Vector2(side*6,-3),new Vector2(4,4));Wall(new Vector2(side*3,4),Vector2.one);Wall(new Vector2(side*3,-1),Vector2.one);}
                    Landmark(1,new Vector2(0,2),"room.crystal",true);break;
            }
            Tree(new Vector2(-9,12));Tree(new Vector2(9,12));
        }
    }
}
