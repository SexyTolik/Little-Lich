using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace LittleLich.Reworked.Editor
{
    [InitializeOnLoad]
    public static class CemeteryArtAuthoring
    {
        const string Root="Assets/GameAssets/Reworked", Art=Root+"/Environment/CemeteryAtlasSprites", Path=Root+"/Rooms/Concepts/DesecratedCemetery.prefab";
        static Texture2D atlas;static Transform geometry;static readonly Dictionary<string,Sprite> sprites=new();
        static CemeteryArtAuthoring(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string p="Temp/cemetery-art-command.txt";if(!File.Exists(p)||EditorApplication.isCompiling||EditorApplication.isUpdating||BuildPipeline.isBuildingPlayer)return;
            var command=File.ReadAllText(p).Trim();File.Delete(p);
            try{if(command=="apply")Apply();else if(command=="preview"&&EditorApplication.isPlaying)new GameObject("Cemetery art review").AddComponent<CemeteryArtProbe>().Run();File.WriteAllText("Temp/cemetery-art-result.txt",command+" OK");}catch(Exception e){File.WriteAllText("Temp/cemetery-art-result.txt",e.ToString());Debug.LogException(e);}
        }
        [MenuItem("Little Lich/Rooms/Author cemetery art reference")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            Directory.CreateDirectory(Art);AssetDatabase.Refresh();string source=Root+"/Environment/RoomConceptAtlas.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(source);importer.textureType=TextureImporterType.Sprite;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.SaveAndReimport();
            atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(source);sprites.Clear();
            var root=PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var room=root.GetComponent<ArenaRoom>();var env=root.GetComponent<RoomEnvironment>();
                foreach(var t in root.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(t.gameObject);
                geometry=Child("Authored cemetery composition",root.transform);
                var grass=Crop("Grass",26,26,64,64,false);var floor=Draw("Grass base",grass,new Vector2(0,2),new Vector2(4,4),-600);floor.drawMode=SpriteDrawMode.Tiled;floor.size=new Vector2(24,24);
                // Broad worn routes connect the court, the graves and the exit.
                for(int y=-8;y<=11;y+=2)Ground("Worn approach",98,110,78,76,new Vector2((y%4==0?.15f:-.12f),y),new Vector2(2.8f,2.3f),-570);
                foreach(int side in new[]{-1,1})foreach(float y in new[]{-4f,2f,8f})
                    for(int x=2;x<=8;x+=2)Ground("Burial path",98,110,78,76,new Vector2(side*x,y),new Vector2(2.2f,1.4f),-568);
                var stone=Crop("CourtStoneInterior",724,26,60,60,false);
                var court=Draw("Continuous altar court",stone,new Vector2(0,1.6f),stone.bounds.size,-540);court.drawMode=SpriteDrawMode.Tiled;court.size=new Vector2(6.4f,5.4f);
                var boundary=Child("Perimeter",geometry);
                for(int i=0;i<8;i++)
                {
                    float x=-10.5f+i*3;
                    Prop("Northern ruined wall",18,205,105,74,new Vector2(x,12.4f),new Vector2(3.1f,1.9f),boundary);
                    Prop("Southern picket fence",1224,208,207,64,new Vector2(x,-9),new Vector2(3.1f,.95f),boundary);
                }
                for(int i=0;i<8;i++)foreach(int side in new[]{-1,1})
                {
                    var r=Prop("Side ruin",18,205,105,74,new Vector2(side*11.2f,-8+i*2.8f),new Vector2(2.8f,1.35f),boundary);r.transform.rotation=Quaternion.Euler(0,0,90);
                }
                Block("Boundary N",new Vector2(0,13.6f),new Vector2(24,1));Block("Boundary S",new Vector2(0,-9.8f),new Vector2(24,1));Block("Boundary W",new Vector2(-11.8f,2),new Vector2(1,24));Block("Boundary E",new Vector2(11.8f,2),new Vector2(1,24));
                // Each plot has several readable gravestones, disturbed earth and clustered detail.
                foreach(int side in new[]{-1,1})foreach(float row in new[]{-5f,1f,7f})
                {
                    var plot=Child("Burial plot "+side+" "+row,geometry);
                    for(int i=0;i<5;i++)
                    {
                        float x=side*(4.2f+(i%3)*1.65f),y=row+(i/3)*1.5f+(i%2)*.2f;
                        Ground("Disturbed grave earth",18,108,78,80,new Vector2(x,y-.3f),new Vector2(1.3f,1.8f),-555);
                        int[] gx={20,80,138,229,283};int[] gy={394,401,396,386,384};int[] gw={55,53,46,51,62};
                        Prop("Gravestone "+i,gx[i],gy[i],gw[i],76,new Vector2(x,y),new Vector2(.95f,1.3f),plot);
                        Block("Grave footprint",new Vector2(x,y),new Vector2(.55f,.35f));
                        if(i%2==0)Prop("Grave rubble",1195,406,67,54,new Vector2(x+.55f,y-.6f),new Vector2(.65f,.5f),plot);
                    }
                    Ground("Moss around graves",278,17,83,78,new Vector2(side*7.7f,row+1.7f),new Vector2(2.5f,2.2f),-580);
                    Prop("Deadwood tree",688,386,99,96,new Vector2(side*9.4f,row+.7f),new Vector2(2.4f,2.7f),plot);Block("Tree roots",new Vector2(side*9.4f,row+.7f),new Vector2(.75f,.5f));
                }
                var north=Child("Crypt skyline",geometry);
                Prop("Skull gate",785,196,217,102,new Vector2(0,10.1f),new Vector2(6.3f,3),north);Block("Sealed crypt",new Vector2(0,10.1f),new Vector2(5.5f,1.2f));
                foreach(int side in new[]{-1,1})
                {
                    Prop("Overgrown crypt",122,480,96,125,new Vector2(side*7.4f,10),new Vector2(2.3f,3),north);Block("Crypt footprint",new Vector2(side*7.4f,10),new Vector2(1.8f,.8f));
                    Prop("Framing dead tree",788,386,98,96,new Vector2(side*9.4f,12),new Vector2(2.4f,2.9f),north);
                    Prop("Broken column",1001,304,44,73,new Vector2(side*3.8f,10.9f),new Vector2(.8f,1.5f),north);
                }
                var altar=Child("Altar centerpiece",geometry);
                var shrine=Prop("Necromancer altar",18,473,102,132,new Vector2(0,1.2f),new Vector2(2.7f,3.5f),altar);Block("Altar base",new Vector2(0,1.2f),new Vector2(1.7f,1.1f));env.Altar=shrine.transform;
                foreach(int side in new[]{-1,1})foreach(float y in new[]{-.5f,3.5f})
                {
                    Prop("Soul brazier",385,481,56,91,new Vector2(side*2.4f,y),new Vector2(.95f,1.6f),altar);Block("Brazier base",new Vector2(side*2.4f,y),new Vector2(.5f,.4f));
                }
                var hint=Marker("Altar hint",root.transform,new Vector2(0,3.3f));var beacon=hint.gameObject.AddComponent<InteractionBeacon>();beacon.LabelKey="room.cemetery.altar";beacon.Tint=new Color(.8f,.5f,1);
                // Border dressing stays outside the broad central approach.
                foreach(int side in new[]{-1,1})
                {
                    Prop("Fallen trunk",659,744,143,62,new Vector2(side*8,-7.2f),new Vector2(2.6f,1),geometry);
                    Prop("Burial coffin",403,396,52,84,new Vector2(side*9.5f,-7.5f),new Vector2(.8f,1.4f),geometry);
                    Prop("Iron lantern",1382,970,47,61,new Vector2(side*3.1f,-7.6f),new Vector2(.6f,1),geometry);
                    for(int i=0;i<8;i++)
                    {
                        float y=-7+i*2.5f;
                        Ground("Low cemetery shrub",321,975,66,54,new Vector2(side*(9.8f-(i%2)*.8f),y),new Vector2(1.6f,1.1f),-560);
                        Prop("Scattered stones",16,978,89,51,new Vector2(side*(2.3f+i%3),y+.3f),new Vector2(.6f,.4f),geometry);
                    }
                }
                room.Arrival=Marker("Player Arrival",root.transform,new Vector2(0,-6.8f));room.PortalPoint=Marker("Portal",root.transform,new Vector2(0,7));
                room.EnemyEntries=new[]{Marker("Entry NW",root.transform,new Vector2(-10,11)),Marker("Entry NE",root.transform,new Vector2(10,11)),Marker("Entry W",root.transform,new Vector2(-10,-1.8f)),Marker("Entry E",root.transform,new Vector2(10,-1.8f))};
                room.Obstacles=root.GetComponentsInChildren<BoxCollider2D>();env.Areas=Array.Empty<RoomArea>();env.Props=Array.Empty<RoomDestructible>();env.Corruption=env.AuraRing=null;
                PrefabUtility.SaveAsPrefabAsset(root,Path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        static Transform Child(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        static Transform Marker(string name,Transform parent,Vector2 p){var t=Child(name,parent);t.localPosition=p;return t;}
        static Sprite Crop(string name,int x,int y,int w,int h,bool bottom=true)
        {
            if(sprites.TryGetValue(name,out var s))return s;
            string p=Art+"/"+name+".asset";s=AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if(!s){s=Sprite.Create(atlas,new Rect(x,atlas.height-y-h,w,h),new Vector2(.5f,bottom?.12f:.5f),16,0,SpriteMeshType.FullRect);s.name=name;AssetDatabase.CreateAsset(s,p);}sprites[name]=s;return s;
        }
        static SpriteRenderer Draw(string name,Sprite s,Vector2 p,Vector2 size,int order,Transform parent=null)
        {
            var t=Marker(name,parent?parent:geometry,p);var r=t.gameObject.AddComponent<SpriteRenderer>();r.sprite=s;r.sortingOrder=order;t.localScale=new Vector3(size.x/s.bounds.size.x,size.y/s.bounds.size.y,1);return r;
        }
        static SpriteRenderer Prop(string name,int x,int y,int w,int h,Vector2 p,Vector2 size,Transform parent)
        {var r=Draw(name,Crop(name.Split(' ')[0]+"_"+x+"_"+y,x,y,w,h),p,size,100-Mathf.RoundToInt(p.y*10),parent);OcclusionSilhouette.AddMask(r);return r;}
        static void Ground(string name,int x,int y,int w,int h,Vector2 p,Vector2 size,int order)=>Draw(name,Crop("Ground_"+x+"_"+y,x,y,w,h,false),p,size,order);
        static void Block(string name,Vector2 p,Vector2 size){var t=Marker(name,geometry,p);t.gameObject.AddComponent<BoxCollider2D>().size=size;}
    }
}
