using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;
namespace LittleLich.Reworked.Editor
{
    public static partial class RoomTilemapAuthoring
    {
        const string FieldsSheet=Root+"/GFX/Sprites/Environment/CorruptedFields/Fields.png";
        static readonly HashSet<Tile> fieldsUsed=new();static Tilemap fieldsReference;
        static void LoadFieldsArt()
        {
            AssetDatabase.ImportAsset(FieldsSheet);var imp=(TextureImporter)AssetImporter.GetAtPath(FieldsSheet);
            imp.textureType=TextureImporterType.Sprite;imp.spritePixelsPerUnit=16;imp.filterMode=FilterMode.Point;imp.mipmapEnabled=false;imp.alphaIsTransparency=true;imp.npotScale=TextureImporterNPOTScale.None;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
            var sheet=AssetDatabase.LoadAssetAtPath<Texture2D>(FieldsSheet);var read=new Texture2D(2,2,TextureFormat.RGBA32,false);read.LoadImage(File.ReadAllBytes(FieldsSheet));
            string[] names={"CfWheat","CfStubble","CfBadWheat","CfScarecrow","CfCrystal","CfCrack","CfSoil","CfPlinth"};
            for(int i=0;i<8;i++)
            {
                if(i==6){Crop(names[i],sheet,69,89,16,16,true);continue;}
                // The neighbouring scarecrow arm crosses the nominal cell edge.
                if(i==2){Crop(names[i],sheet,67,31,20,29);continue;}
                int x0=i%4*32,top=i/4*64,minX=32,minY=64,maxX=0,maxY=0;
                for(int x=0;x<32;x++)for(int y=0;y<64;y++)if(read.GetPixel(x0+x,127-top-y).a>.5f){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
                if(minX>maxX)throw new Exception("Empty fields sprite "+i);
                Crop(names[i],sheet,x0+minX,top+minY,maxX-minX+1,maxY-minY+1,i==5);
            }
            Object.DestroyImmediate(read);art["CfCrackVertical"]=art["CfCrack"];
            var main=Texture("01_tILESET_NEcro_and_deco.png");Crop("CfGrassA",main,960,496,16,16,true);Crop("CfGrassB",main,976,496,16,16,true);
            Crop("CfCrate",main,352,64,16,16);Crop("CfBarrel",main,432,128,16,16);Crop("CfFence",main,16,192,16,16);
            foreach(int x in new[]{512,544,576})foreach(int y in new[]{320,352,384})Crop("CfEarth"+x+"_"+y,main,x,y,16,16,true);
            art["CfBush"]=AssetDatabase.LoadAssetAtPath<Sprite>(Slices+"/CemBush.asset");art["CfStones"]=AssetDatabase.LoadAssetAtPath<Sprite>(Slices+"/CemStones.asset");
        }
        static Tile FieldsTile(string id)
        {
            var t=Tile(id);t.transform=id=="CfCrystal"||id=="CfPlinth"?Matrix4x4.Translate(new Vector3(-.5f,-.5f,0)):id.StartsWith("CfCrack")?Matrix4x4.TRS(new Vector3(-.5f,-.5f,0),Quaternion.Euler(0,0,id=="CfCrackVertical"?90:0),Vector3.one):art[id].pivot.y>1?Matrix4x4.identity:Matrix4x4.Translate(Vector3.down*.5f);
            t.color=id.StartsWith("CfEarth")?new Color(.62f,.68f,.70f):Color.white;t.colliderType=UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[t.name]=new Vector2Int(Mathf.Max(1,Mathf.CeilToInt(art[id].bounds.size.x)),Mathf.Max(1,Mathf.CeilToInt(art[id].bounds.size.y)));fieldsUsed.Add(t);EditorUtility.SetDirty(t);return t;
        }
        static void FieldsObject(string id,int x,int y,Tilemap map=null)
        {map=map?map:props;var cell=new Vector3Int(x,y,0);if(map.HasTile(cell))map=Map("Detail "+id+" "+x+" "+y,map.GetComponent<TilemapRenderer>().sortingOrder+1);Paint(map,cell,FieldsTile(id));}
        static void FieldsEarth(HashSet<Vector2Int> area)
        {foreach(var p in area){int x=!area.Contains(p+Vector2Int.left)?512:!area.Contains(p+Vector2Int.right)?576:544;int y=!area.Contains(p+Vector2Int.up)?320:!area.Contains(p+Vector2Int.down)?384:352;Paint(ground,new Vector3Int(p.x,p.y,0),FieldsTile("CfEarth"+x+"_"+y));}}
        static void FieldsPlot(int x,int y,bool right)
        {
            var area=new HashSet<Vector2Int>();for(int i=x;i<x+6;i++)for(int j=y;j<y+5;j++)area.Add(new Vector2Int(i,j));FieldsEarth(area);
            for(int i=0;i<6;i++)for(int j=0;j<5;j+=2)
            {
                bool infected=(right?i<2:i>3)&&j>0&&j<4;bool cut=(i==1||i==2)&&j==0;
                FieldsObject(infected?"CfBadWheat":cut?"CfStubble":"CfWheat",x+i,y+j);
            }
            FieldsObject("CfScarecrow",x+(right?4:1),y+5);
            FieldsObject("CfFence",x,y-1);FieldsObject("CfFence",x+5,y-1);
            FieldsObject("CfCrate",x,y-2);FieldsObject("CfBarrel",x+1,y-2);
        }
        static void FieldsLayout(RoomDestructible source)
        {
            for(int x=-12;x<12;x++)for(int y=-10;y<14;y++)Paint(floor,new Vector3Int(x,y,0),FieldsTile(((x+y)&1)==0?"CfGrassA":"CfGrassB"));
            foreach(var cell in fieldsReference.cellBounds.allPositionsWithin)
            {
                if(!(cell.x<=-12||cell.x>=11||cell.y<=-10||cell.y>=13))continue;var s=fieldsReference.GetSprite(cell);if(!s)continue;
                var m=fieldsReference.GetTransformMatrix(cell);string key="CfMasonry_"+s.name+"_"+Hash128.Compute(JsonUtility.ToJson(m)).ToString().Substring(0,8);
                if(!tiles.TryGetValue(key,out var t)){string path=Tiles+"/"+key+".asset";t=AssetDatabase.LoadAssetAtPath<Tile>(path);if(!t){t=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(t,path);}t.name=key;t.sprite=s;t.transform=m;t.color=fieldsReference.GetColor(cell);t.flags=TileFlags.LockColor;t.colliderType=UnityEngine.Tilemaps.Tile.ColliderType.None;tiles[key]=t;EditorUtility.SetDirty(t);}
                Paint(structures,cell,t);sizes[t.name]=Vector2Int.one;fieldsUsed.Add(t);
            }
            FieldsPlot(-9,6,false);FieldsPlot(3,6,true);FieldsPlot(-9,-6,false);FieldsPlot(3,-6,true);
            var blight=new HashSet<Vector2Int>();
            for(int x=-3;x<=2;x++)for(int y=-1;y<=3;y++)if((x+.5f)*(x+.5f)/10f+(y-1f)*(y-1f)/6f<1)blight.Add(new Vector2Int(x,y));
            for(int y=-8;y<=11;y++)for(int x=-1;x<=0;x++)blight.Add(new Vector2Int(x,y));
            for(int x=-10;x<=9;x++)for(int y=0;y<=1;y++)blight.Add(new Vector2Int(x,y));
            FieldsEarth(blight);var corruption=Map("03 Blighted earth",-555);var cracks=Map("03 Corruption cracks",-545);
            foreach(var p in blight)Paint(corruption,new Vector3Int(p.x,p.y,0),FieldsTile("CfSoil"));
            foreach(int y in new[]{-7,-4,-1,4,7,10})FieldsObject("CfCrackVertical",0,y,cracks);
            foreach(int x in new[]{-9,-6,-3,3,6,9})FieldsObject("CfCrack",x,1,cracks);
            FieldsObject("CfPlinth",0,1);
            var parent=source.Artwork.transform;foreach(var r in parent.GetComponentsInChildren<SpriteRenderer>(true))r.enabled=false;
            var old=parent.Find("Source visuals");if(old)Object.DestroyImmediate(old.gameObject);var save=gridRoot;
            gridRoot=new GameObject("Source visuals",typeof(Grid)).transform;gridRoot.SetParent(parent,false);gridRoot.GetComponent<Grid>().cellSize=new Vector3(1,1,0);
            var crystal=Map("Crystal",-19);Paint(crystal,Vector3Int.zero,FieldsTile("CfCrystal"));gridRoot=save;
            foreach(int side in new[]{-1,1}){FieldsObject("CfBush",side<0?-10:9,11);FieldsObject("CfBush",side<0?-10:9,-9);FieldsObject("CfStones",side<0?-10:9,3);}
        }
        public static void BuildCorruptedFields()
        {
            if(File.Exists(Rooms+"/CorruptedFields.reference.txt")){Debug.Log("Preserving completed CorruptedFields visual and manual edits.");return;}
            if(EditorApplication.isPlayingOrWillChangePlaymode||BuildPipeline.isBuildingPlayer)throw new InvalidOperationException("Edit Mode only");
            const string path=Rooms+"/CorruptedFields.prefab";var stage=PrefabStageUtility.GetCurrentPrefabStage();
            if(stage&&stage.assetPath==path&&stage.scene.isDirty){PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot,path);File.Copy(path,"Temp/CorruptedFieldsBefore/Room-from-open-stage.prefab",true);}
            LoadArt();LoadFieldsArt();used.Clear();theme="CorruptedFields";fieldsUsed.Clear();fieldsReference=AssetDatabase.LoadAssetAtPath<GameObject>(Rooms+"/AbandonedCemetery.prefab").transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var source=root.GetComponentsInChildren<RoomDestructible>(true).First(d=>d.Objective);var prior=root.transform.Find("Visuals");if(prior)Object.DestroyImmediate(prior.gameObject);
                var visual=new GameObject("Visuals");visual.transform.SetParent(root.transform,false);gridRoot=new GameObject("Grid",typeof(Grid)).transform;gridRoot.SetParent(visual.transform,false);gridRoot.GetComponent<Grid>().cellSize=new Vector3(1,1,0);
                floor=Map("01 Ground base",-600);ground=Map("02 Terrain and soil",-570);paths=Map("03 Paths",-550);structures=Map("04 Walls",-30);props=Map("05 Field objects",-20);canopy=Map("06 Foreground",210);
                FieldsLayout(source);source.Artwork.SetActive(true);if(source.HealthTrack)source.HealthTrack.enabled=false;if(source.HealthFill)source.HealthFill.enabled=false;
                var env=root.GetComponent<RoomEnvironment>();if(env.Corruption){var c=env.Corruption.color;c.a=0;env.Corruption.color=c;}
                foreach(var map in root.GetComponentsInChildren<Tilemap>(true))map.CompressBounds();PrefabUtility.SaveAsPrefabAsset(root,path);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.StartAssetEditing();try{foreach(var t in tiles.Values)AssetDatabase.SaveAssetIfDirty(t);}finally{AssetDatabase.StopAssetEditing();}
            MakePalette("04 CorruptedFields",fieldsUsed.OrderBy(t=>t.name).ToArray());AssetDatabase.SaveAssets();
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(path);int count=0,missing=0;foreach(var map in saved.GetComponentsInChildren<Tilemap>(true))foreach(var cell in map.cellBounds.allPositionsWithin){if(!map.HasTile(cell))continue;count++;if(!map.GetSprite(cell))missing++;}
            File.WriteAllLines(Review+"/CorruptedFields-v2/Editor-inspection.txt",new[]{"Edit Mode visual authoring only","Tiles="+count+"; missing sprites="+missing,"Native density 16 PPU, Point, no sprite stretching","Crystal artwork follows existing Objective.Artwork visibility; gameplay references and collider positions retained. Gameplay, Play Mode and player builds not run.","Prefab GUID="+AssetDatabase.AssetPathToGUID(path)});if(missing>0)throw new Exception("Missing fields sprites");OpenCorruptedFieldsView();
        }
        public static void OpenCorruptedFieldsView(){const string path=Rooms+"/CorruptedFields.prefab";var stage=PrefabStageUtility.GetCurrentPrefabStage();if(stage&&stage.scene.isDirty)return;if(stage&&stage.assetPath==path)StageUtility.GoToMainStage();PrefabStageUtility.OpenPrefab(path);var v=EditorWindow.GetWindow<SceneView>();v.Show();v.Focus();if(v){v.in2DMode=true;v.orthographic=true;v.pivot=new Vector3(0,2.5f,0);v.size=17;v.drawGizmos=false;v.Repaint();}Selection.activeObject=null;}
    }
}
