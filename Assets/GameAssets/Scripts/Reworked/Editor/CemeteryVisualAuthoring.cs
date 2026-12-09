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
    public static partial class RoomTilemapAuthoring
    {
        const string CemeterySheet=Root+"/GFX/Sprites/Environment/AbandonedCemetery/Cemetery.png";
        static readonly string[] cemeteryNames={"CemAltar","CemArch","CemGrave","CemBrokenGrave","CemFlame","CemBush","CemStump","CemStones"};
        public static void BuildCemetery(){BuildSelected(new[]{"AbandonedCemetery"});}
        static void LoadCemeteryArt()
        {
            if(!File.Exists(CemeterySheet))return;
            var importer=(TextureImporter)AssetImporter.GetAtPath(CemeterySheet);
            if(importer.textureType!=TextureImporterType.Sprite||importer.filterMode!=FilterMode.Point||importer.textureCompression!=TextureImporterCompression.Uncompressed)
            {importer.textureType=TextureImporterType.Sprite;importer.spritePixelsPerUnit=16;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();}
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(CemeterySheet);
            var readable=new Texture2D(2,2,TextureFormat.RGBA32,false);readable.LoadImage(File.ReadAllBytes(CemeterySheet));
            for(int i=0;i<8;i++)
            {
                int x0=(i%4)*32,y0=i<4?64:0,minX=32,minY=64,maxX=0,maxY=0;
                for(int x=0;x<32;x++)for(int y=0;y<64;y++)if(readable.GetPixel(x0+x,y0+y).a>.5f){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
                if(minX>maxX)throw new Exception("Empty cemetery cell "+i);
                Crop(cemeteryNames[i],texture,x0+minX,128-y0-maxY-1,maxX-minX+1,maxY-minY+1);
            }
            Object.DestroyImmediate(readable);
            var main=Texture("01_tILESET_NEcro_and_deco.png");
            Crop("CemGrass",main,976,496,16,16,true);Crop("CemGrassAlt",main,976,496,16,16,true);
            Crop("CemBrick",main,32,384,16,16);Crop("CemPost",main,16,192,16,16);
            Crop("CemPaving",main,1040,496,16,16,true);
            foreach(int sx in new[]{512,544,576})foreach(int sy in new[]{320,352,384})Crop("CemEarth"+sx+"_"+sy,main,sx,sy,16,16,true);
        }
        static Tile CemeteryTile(string id)
        {
            var tile=Tile(id);tile.transform=art[id].pivot.y>1?Matrix4x4.identity:Matrix4x4.Translate(Vector3.down*.5f);
            tile.color=id=="CemGrassAlt"?new Color(.96f,.98f,.97f):id=="CemBrick"?new Color(.78f,.85f,.84f):id=="CemPaving"?new Color(.66f,.76f,.75f):id.StartsWith("CemEarth")?new Color(.62f,.68f,.70f):Color.white;
            sizes[tile.name]=new Vector2Int(Mathf.Max(1,Mathf.CeilToInt(art[id].bounds.size.x)),Mathf.Max(1,Mathf.CeilToInt(art[id].bounds.size.y)));
            EditorUtility.SetDirty(tile);return tile;
        }
        static void CemeteryObject(string id,int x,int y,Tilemap target=null)
        {
            var map=target?target:props;var cell=new Vector3Int(x,y,0);if(map.HasTile(cell))map=Map("Detail "+id+" "+x+" "+y,map.GetComponent<TilemapRenderer>().sortingOrder+1);
            Paint(map,cell,CemeteryTile(id));
        }
        static void CemeteryLayout()
        {
            floor.ClearAllTiles();
            for(int x=-12;x<12;x++)for(int y=-10;y<14;y++)Paint(floor,new Vector3Int(x,y,0),CemeteryTile(((x+y)&1)==0?"CemGrass":"CemGrassAlt"));
            for(int y=-9;y<13;y++){CemeteryObject("CemBrick",-12,y,structures);CemeteryObject("CemBrick",11,y,structures);}
            for(int x=-12;x<12;x++){CemeteryObject("CemPost",x,-10,structures);CemeteryObject("CemPost",x,13,structures);}
            var soil=new HashSet<Vector2Int>();
            for(int y=-9;y<=12;y++)for(int x=-1;x<=0;x++)soil.Add(new Vector2Int(x,y));
            for(int x=-5;x<=4;x++)for(int y=-3;y<=7;y++)if((x+.5f)*(x+.5f)/22f+(y-2f)*(y-2f)/24f<1)soil.Add(new Vector2Int(x,y));
            foreach(var p in soil)
            {
                int sx=!soil.Contains(p+Vector2Int.left)?512:!soil.Contains(p+Vector2Int.right)?576:544;
                int sy=!soil.Contains(p+Vector2Int.up)?320:!soil.Contains(p+Vector2Int.down)?384:352;
                Paint(ground,new Vector3Int(p.x,p.y,0),CemeteryTile("CemEarth"+sx+"_"+sy));
            }
            for(int x=-1;x<=1;x++)for(int y=1;y<3;y++)Paint(paths,new Vector3Int(x,y,0),CemeteryTile("CemPaving"));
            CemeteryObject("CemAltar",0,1);
            foreach(var p in new[]{new Vector2Int(-4,5),new Vector2Int(-2,7),new Vector2Int(2,7),new Vector2Int(4,5),new Vector2Int(-5,1),new Vector2Int(5,1),new Vector2Int(-3,-3),new Vector2Int(3,-3)})
            {CemeteryObject(p.x%2==0?"CemGrave":"CemBrokenGrave",p.x,p.y);CemeteryObject("CemFlame",p.x+(p.x<0?1:-1),p.y-1);}
            CemeteryObject("CemArch",-8,8,structures);CemeteryObject("CemArch",8,8,structures);
            foreach(int side in new[]{-1,1})
            {
                int x=side<0?-10:7;
                for(int j=0;j<4;j++)CemeteryObject("CemBrick",x+j,-6,structures);
                for(int j=1;j<3;j++)CemeteryObject("CemBrick",x+(side<0?0:3),-6+j,structures);
                foreach(int y in new[]{-8,11}){CemeteryObject("CemBush",side*9,y);CemeteryObject("CemBush",side*10,y-1);}
                CemeteryObject("CemBush",side*10,-4);CemeteryObject("CemStump",side*9,1);
                CemeteryObject("CemStones",side*7,-7);CemeteryObject("CemStones",side*9,6);
            }
            CemeteryObject("CemStump",0,-6);CemeteryObject("CemStones",-4,9);CemeteryObject("CemStones",5,-5);
        }
    }
}
