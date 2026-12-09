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
        const string NecropolisSheet=Root+"/GFX/Sprites/Environment/AncientNecropolis/Necropolis.png";
        static readonly HashSet<Tile> necropolisUsed=new();
        static Tilemap necropolisWallReference;
        static void LoadNecropolisArt()
        {
            AssetDatabase.ImportAsset(NecropolisSheet);
            var importer=(TextureImporter)AssetImporter.GetAtPath(NecropolisSheet);
            if(importer.textureType!=TextureImporterType.Sprite||importer.filterMode!=FilterMode.Point||importer.textureCompression!=TextureImporterCompression.Uncompressed)
            {importer.textureType=TextureImporterType.Sprite;importer.spritePixelsPerUnit=16;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();}
            var sheet=AssetDatabase.LoadAssetAtPath<Texture2D>(NecropolisSheet);
            var readable=new Texture2D(2,2,TextureFormat.RGBA32,false);readable.LoadImage(File.ReadAllBytes(NecropolisSheet));
            foreach(var item in new[]{("NecGate",0,0),("NecAmberBrazier",64,64)})
            {
                int minX=64,minY=64,maxX=0,maxY=0;
                for(int x=0;x<64;x++)for(int y=0;y<64;y++)if(readable.GetPixel(item.Item2+x,127-item.Item3-y).a>.5f){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
                Crop(item.Item1,sheet,item.Item2+minX,item.Item3+minY,maxX-minX+1,maxY-minY+1);
            }
            Object.DestroyImmediate(readable);
            Crop("NecSigil",sheet,64,0,64,64,true);Crop("NecPaving",sheet,24,88,16,16,true);
            var main=Texture("01_tILESET_NEcro_and_deco.png");
            Crop("NecGrassA",main,960,496,16,16,true);Crop("NecGrassB",main,976,496,16,16,true);Crop("NecCourtBase",main,1040,496,16,16,true);
            foreach(int x in new[]{512,544,576})foreach(int top in new[]{320,352,384})Crop("NecEarth"+x+"_"+top,main,x,top,16,16,true);
            foreach(var pair in new[]{("NecGrave","CemGrave"),("NecBrokenGrave","CemBrokenGrave"),("NecFlame","CemFlame"),("NecBush","CemBush"),("NecStones","CemStones")})
                art[pair.Item1]=AssetDatabase.LoadAssetAtPath<Sprite>(Slices+"/"+pair.Item2+".asset");
        }
        static Tile NecTile(string id)
        {
            var tile=Tile(id);tile.transform=id=="NecSigil"||id=="NecGate"?Matrix4x4.Translate(new Vector3(-.5f,-.5f,0)):art[id].pivot.y>1?Matrix4x4.identity:Matrix4x4.Translate(Vector3.down*.5f);
            tile.color=id.StartsWith("NecEarth")?new Color(.62f,.68f,.70f):id=="NecCourtBase"?new Color(.55f,.65f,.64f):Color.white;
            tile.colliderType=UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[tile.name]=new Vector2Int(Mathf.Max(1,Mathf.CeilToInt(art[id].bounds.size.x)),Mathf.Max(1,Mathf.CeilToInt(art[id].bounds.size.y)));
            necropolisUsed.Add(tile);EditorUtility.SetDirty(tile);return tile;
        }
        static void NecObject(string id,int x,int y,Tilemap target=null)
        {
            var map=target?target:props;var cell=new Vector3Int(x,y,0);
            if(map.HasTile(cell))map=Map("Detail "+id+" "+x+" "+y,map.GetComponent<TilemapRenderer>().sortingOrder+1);
            Paint(map,cell,NecTile(id));
        }
        static void NecCopyWall(Vector3Int source,Vector3Int destination,bool mirror=false)
        {
            var sprite=necropolisWallReference.GetSprite(source);if(!sprite)return;
            var matrix=necropolisWallReference.GetTransformMatrix(source);
            if(mirror)matrix=Matrix4x4.Scale(new Vector3(-1,1,1))*matrix;
            string key="NecMasonry_"+sprite.name+"_"+Hash128.Compute(JsonUtility.ToJson(matrix)).ToString().Substring(0,8);
            if(!tiles.TryGetValue(key,out var tile))
            {
                string path=Tiles+"/"+key+".asset";tile=AssetDatabase.LoadAssetAtPath<Tile>(path);
                if(!tile){tile=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(tile,path);}
                tile.name=key;tile.sprite=sprite;tile.transform=matrix;tile.color=necropolisWallReference.GetColor(source);tile.flags=TileFlags.LockColor;tile.colliderType=UnityEngine.Tilemaps.Tile.ColliderType.None;
                tiles[key]=tile;EditorUtility.SetDirty(tile);
            }
            Paint(structures,destination,tile);necropolisUsed.Add(tile);sizes[tile.name]=Vector2Int.one;
        }
        static void NecWall(int x,int y,int width,bool mirror=false)
        {
            for(int ix=0;ix<width;ix++)for(int iy=0;iy<3;iy++)NecCopyWall(new Vector3Int(ix==0?-10:ix==width-1?-7:-9,-6+iy,0),new Vector3Int(x+(mirror?width-1-ix:ix),y+iy,0),mirror);
        }
        static void NecEarth(HashSet<Vector2Int> cells)
        {
            foreach(var p in cells)
            {
                int x=!cells.Contains(p+Vector2Int.left)?512:!cells.Contains(p+Vector2Int.right)?576:544;
                int top=!cells.Contains(p+Vector2Int.up)?320:!cells.Contains(p+Vector2Int.down)?384:352;
                Paint(ground,new Vector3Int(p.x,p.y,0),NecTile("NecEarth"+x+"_"+top));
            }
        }
        static void NecGravePlot(int x,int y)
        {
            var earth=new HashSet<Vector2Int>();for(int i=x;i<x+4;i++)for(int j=y;j<y+4;j++)earth.Add(new Vector2Int(i,j));NecEarth(earth);
            NecObject("NecGrave",x+1,y+2);NecObject("NecGrave",x+3,y+2);
            NecObject("NecBrokenGrave",x,y);NecObject("NecGrave",x+2,y);
            NecObject("NecBush",x>0?x+4:x-1,y-1);NecObject("NecStones",x>0?x:x+3,y-1);
        }
        static void NecropolisLayout()
        {
            for(int x=-12;x<12;x++)for(int y=-10;y<14;y++)Paint(floor,new Vector3Int(x,y,0),NecTile(((x+y)&1)==0?"NecGrassA":"NecGrassB"));
            foreach(var cell in necropolisWallReference.cellBounds.allPositionsWithin)
                if(cell.x<=-12||cell.x>=11||cell.y<=-10||cell.y>=13)NecCopyWall(cell,cell);
            var approach=new HashSet<Vector2Int>();for(int y=-9;y<9;y++)for(int x=-1;x<=0;x++)approach.Add(new Vector2Int(x,y));NecEarth(approach);
            var paving=Map("03 Ritual court paving",-549);var markings=Map("03 Ritual floor markings",-548);
            for(int x=-3;x<3;x++)for(int y=-1;y<5;y++){Paint(paths,new Vector3Int(x,y,0),NecTile("NecCourtBase"));Paint(paving,new Vector3Int(x,y,0),NecTile("NecPaving"));}
            NecObject("NecSigil",0,2,markings);
            foreach(int x in new[]{-3,2})foreach(int y in new[]{-1,4})NecObject("NecFlame",x,y);
            NecWall(-5,9,3);NecWall(2,9,3,true);NecObject("NecGate",0,9,structures);
            NecGravePlot(-9,5);NecGravePlot(5,5);NecGravePlot(-9,-5);NecGravePlot(5,-5);
            foreach(int side in new[]{-1,1})
            {
                NecObject("NecBush",side<0?-9:8,11);NecObject("NecBush",side<0?-10:9,10);
                NecObject("NecBush",side<0?-9:8,-8);NecObject("NecBush",side<0?-10:9,-9);
                NecObject("NecAmberBrazier",side<0?-7:6,10);NecObject("NecAmberBrazier",side<0?-10:9,0);
                NecObject("NecStones",side<0?-3:2,-7);
            }
        }
        public static void BuildNecropolis()
        {
            if(File.Exists(Rooms+"/AncientNecropolis.reference.txt")){Debug.Log("Preserving completed AncientNecropolis visual and manual edits.");return;}
            if(EditorApplication.isPlayingOrWillChangePlaymode||BuildPipeline.isBuildingPlayer)throw new InvalidOperationException("Edit Mode only.");
            const string path=Rooms+"/AncientNecropolis.prefab";
            var stage=PrefabStageUtility.GetCurrentPrefabStage();
            if(stage&&stage.assetPath==path&&stage.scene.isDirty){PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot,path);File.Copy(path,"Temp/AncientNecropolisBefore/Room-from-open-stage.prefab",true);}
            LoadArt();LoadNecropolisArt();used.Clear();theme="AncientNecropolis";necropolisUsed.Clear();
            necropolisWallReference=AssetDatabase.LoadAssetAtPath<GameObject>(Rooms+"/AbandonedCemetery.prefab").transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var previous=root.transform.Find("Visuals");if(previous)Object.DestroyImmediate(previous.gameObject);
                var visual=new GameObject("Visuals");visual.transform.SetParent(root.transform,false);
                gridRoot=new GameObject("Grid",typeof(Grid)).transform;gridRoot.SetParent(visual.transform,false);gridRoot.GetComponent<Grid>().cellSize=new Vector3(1,1,0);
                floor=Map("01 Ground base",-600);ground=Map("02 Terrain and water",-570);paths=Map("03 Paths and paving",-550);structures=Map("04 Walls and buildings",-30);props=Map("05 Objects and planting",-20);canopy=Map("06 Foreground",210);
                NecropolisLayout();
                var environment=root.GetComponent<RoomEnvironment>();if(environment&&environment.AuraRing){var c=environment.AuraRing.color;c.a=0;environment.AuraRing.color=c;}
                foreach(var map in visual.GetComponentsInChildren<Tilemap>())map.CompressBounds();PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.StartAssetEditing();try{foreach(var tile in tiles.Values)AssetDatabase.SaveAssetIfDirty(tile);}finally{AssetDatabase.StopAssetEditing();}
            MakePalette("03 AncientNecropolis",necropolisUsed.OrderBy(t=>t.name).ToArray());AssetDatabase.SaveAssets();
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(path);int count=0,missing=0;
            foreach(var map in saved.transform.Find("Visuals").GetComponentsInChildren<Tilemap>())foreach(var cell in map.cellBounds.allPositionsWithin){if(!map.HasTile(cell))continue;count++;if(!map.GetSprite(cell))missing++;}
            File.WriteAllLines(Review+"/AncientNecropolis-v2/Editor-inspection.txt",new[]{"Edit Mode visual authoring only","Tiles="+count+"; missing sprites="+missing,"Native sprite density: 16 PPU; no stretching","Existing gameplay components, aura references and collider positions retained; gameplay, Play Mode and player builds not run.","Prefab GUID="+AssetDatabase.AssetPathToGUID(path)});
            if(missing>0)throw new Exception("Necropolis has missing sprites.");OpenNecropolisView();
        }
        public static void OpenNecropolisView()
        {
            const string path=Rooms+"/AncientNecropolis.prefab";var stage=PrefabStageUtility.GetCurrentPrefabStage();if(stage&&stage.scene.isDirty)return;
            if(stage&&stage.assetPath==path)StageUtility.GoToMainStage();PrefabStageUtility.OpenPrefab(path);
            var view=SceneView.lastActiveSceneView;if(view){view.in2DMode=true;view.orthographic=true;view.pivot=new Vector3(0,2.5f,0);view.size=17;view.drawGizmos=false;view.Repaint();}Selection.activeObject=null;
        }
    }
}
