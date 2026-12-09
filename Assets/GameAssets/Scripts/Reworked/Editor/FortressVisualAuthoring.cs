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
        static Tilemap fortressWallReference;
        static readonly HashSet<Tile> fortressUsed=new();
        static void LoadFortressArt()
        {
            var main=Texture("01_tILESET_NEcro_and_deco.png");
            Crop("FortGrassA",main,960,496,16,16,true);Crop("FortGrassB",main,976,496,16,16,true);
            Crop("FortCrate",main,352,64,16,16);Crop("FortCrateStack",main,352,112,32,32);
            Crop("FortBarrel",main,432,128,16,16);Crop("FortRubble",main,432,96,16,16);
            Crop("FortColumn",main,400,96,16,16);Crop("FortBrokenColumn",main,400,128,16,16);
            Crop("FortPier",main,16,288,16,32);
            foreach(int x in new[]{512,544,576})foreach(int top in new[]{320,352,384})Crop("FortEarth"+x+"_"+top,main,x,top,16,16,true);
            foreach(var pair in new[]{("FortBush","CemBush"),("FortStones","CemStones"),("FortArch","CemArch"),("FortBrazier","CemFlame")})
            {
                var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Slices+"/"+pair.Item2+".asset");
                if(!sprite)throw new InvalidOperationException("Missing accepted-style sprite: "+pair.Item2);
                art[pair.Item1]=sprite;
            }
        }
        static Tile FortTile(string id)
        {
            var tile=Tile(id);tile.transform=art[id].pivot.y>1?Matrix4x4.identity:Matrix4x4.Translate(Vector3.down*.5f);
            tile.color=id.StartsWith("FortEarth")?new Color(.62f,.68f,.70f):Color.white;
            tile.colliderType=UnityEngine.Tilemaps.Tile.ColliderType.None;
            sizes[tile.name]=new Vector2Int(Mathf.Max(1,Mathf.CeilToInt(art[id].bounds.size.x)),Mathf.Max(1,Mathf.CeilToInt(art[id].bounds.size.y)));
            fortressUsed.Add(tile);EditorUtility.SetDirty(tile);return tile;
        }
        static void FortObject(string id,int x,int y,Tilemap target=null)
        {
            var map=target?target:props;var cell=new Vector3Int(x,y,0);
            if(map.HasTile(cell))map=Map("Detail "+id+" "+x+" "+y,map.GetComponent<TilemapRenderer>().sortingOrder+1);
            Paint(map,cell,FortTile(id));
        }
        static void CopyFortWall(Vector3Int source,Vector3Int destination,bool mirror=false)
        {
            var sprite=fortressWallReference.GetSprite(source);if(!sprite)return;
            var matrix=fortressWallReference.GetTransformMatrix(source);
            if(mirror)matrix=Matrix4x4.Scale(new Vector3(-1,1,1))*matrix;
            string key="FortMasonry_"+sprite.name+"_"+Hash128.Compute(JsonUtility.ToJson(matrix)).ToString().Substring(0,8);
            if(!tiles.TryGetValue(key,out var tile))
            {
                string path=Tiles+"/"+key+".asset";tile=AssetDatabase.LoadAssetAtPath<Tile>(path);
                if(!tile){tile=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(tile,path);}
                tile.name=key;tile.sprite=sprite;tile.transform=matrix;tile.color=fortressWallReference.GetColor(source);tile.flags=TileFlags.LockColor;tile.colliderType=UnityEngine.Tilemaps.Tile.ColliderType.None;
                tiles[key]=tile;EditorUtility.SetDirty(tile);
            }
            Paint(structures,destination,tile);
            fortressUsed.Add(tile);sizes[tile.name]=Vector2Int.one;
        }
        static void FortWallSection(int x,int y,int width,int height=3,bool mirror=false)
        {
            for(int ix=0;ix<width;ix++)for(int iy=0;iy<3;iy++)
            {
                int sample=ix==0?-10:ix==width-1?-7:-9;
                CopyFortWall(new Vector3Int(sample,-6+iy,0),new Vector3Int(x+(mirror?width-1-ix:ix),y+iy,0),mirror);
            }
            if(height>3)FortObject("FortPier",x+(mirror?width-1:0),y+3,structures);
        }
        static void FortressLayout()
        {
            floor.ClearAllTiles();
            for(int x=-12;x<12;x++)for(int y=-10;y<14;y++)Paint(floor,new Vector3Int(x,y,0),FortTile(((x+y)&1)==0?"FortGrassA":"FortGrassB"));
            // The continuous perimeter is copied cell-for-cell from the accepted room.
            foreach(var cell in fortressWallReference.cellBounds.allPositionsWithin)
                if(cell.x<=-12||cell.x>=11||cell.y<=-10||cell.y>=13)CopyFortWall(cell,cell);

            var soil=new HashSet<Vector2Int>();
            for(int y=-9;y<=12;y++)for(int x=-1;x<=0;x++)soil.Add(new Vector2Int(x,y));
            for(int x=0;x<=2;x++)for(int y=1;y<6;y++)soil.Add(new Vector2Int(x,y));
            foreach(var cell in soil)
            {
                int sx=!soil.Contains(cell+Vector2Int.left)?512:!soil.Contains(cell+Vector2Int.right)?576:544;
                int sy=!soil.Contains(cell+Vector2Int.up)?320:!soil.Contains(cell+Vector2Int.down)?384:352;
                Paint(ground,new Vector3Int(cell.x,cell.y,0),FortTile("FortEarth"+sx+"_"+sy));
            }
            // Four coherent masonry quarters frame the yard. Native-size arches join the north quarters.
            FortWallSection(-10,8,5,5);FortWallSection(6,8,5,5,true);
            FortWallSection(-10,-7,5,5);FortWallSection(6,-7,5,5,true);
            FortObject("FortArch",-5,8,structures);FortObject("FortArch",5,8,structures);
            FortWallSection(-4,1,4,5);FortWallSection(2,3,3,3,true);
            FortObject("FortRubble",-3,6);FortObject("FortStones",3,6);
            FortObject("FortColumn",-7,2);FortObject("FortBrokenColumn",7,-1);
            foreach(int side in new[]{-1,1})
            {
                FortObject("FortBush",side*9,11);FortObject("FortBush",side*10,10);
                FortObject("FortBush",side*9,-9);FortObject("FortBush",side*10,-8);
                FortObject("FortBarrel",side*7,7);FortObject("FortBarrel",side*8,7);
                FortObject("FortCrateStack",side<0?-8:7,-8);
                FortObject("FortBrazier",side*5,7);FortObject("FortBrazier",side*5,-5);
                FortObject("FortStones",side*7,0);FortObject("FortRubble",side*9,5);
            }
            FortObject("FortBarrel",-2,0);FortObject("FortCrate",-1,0);
            FortObject("FortStones",2,-6);FortObject("FortRubble",-3,9);
        }
        public static void BuildFortress()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||BuildPipeline.isBuildingPlayer)throw new InvalidOperationException("Edit Mode only.");
            const string path=Rooms+"/AbandonedFortress.prefab";
            if(File.Exists(Rooms+"/AbandonedFortress.reference.txt")){Debug.Log("Preserving the user's manually refined AbandonedFortress.");return;}
            var stage=PrefabStageUtility.GetCurrentPrefabStage();
            if(stage&&stage.assetPath==path&&stage.scene.isDirty)
            {
                PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot,path);
                File.Copy(path,"Temp/AbandonedFortressBefore/Room-from-open-stage.prefab",true);
            }
            LoadArt();LoadFortressArt();used.Clear();theme="AbandonedFortress";fortressUsed.Clear();
            var reference=AssetDatabase.LoadAssetAtPath<GameObject>(Rooms+"/AbandonedCemetery.prefab");
            fortressWallReference=reference.transform.Find("Visuals/Grid/04 Walls and buildings").GetComponent<Tilemap>();
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var previous=root.transform.Find("Visuals");if(previous)Object.DestroyImmediate(previous.gameObject);
                var visuals=new GameObject("Visuals");visuals.transform.SetParent(root.transform,false);
                gridRoot=new GameObject("Grid",typeof(Grid)).transform;gridRoot.SetParent(visuals.transform,false);gridRoot.GetComponent<Grid>().cellSize=new Vector3(1,1,0);
                floor=Map("01 Ground base",-600);ground=Map("02 Terrain and water",-570);paths=Map("03 Paths and paving",-550);
                structures=Map("04 Walls and buildings",-30);props=Map("05 Objects and planting",-20);canopy=Map("06 Foreground",210);
                FortressLayout();
                // These legacy health bars are runtime UI; keep their components, hide them in the visual prefab.
                foreach(var destructible in root.GetComponentsInChildren<RoomDestructible>(true))
                {if(destructible.HealthTrack)destructible.HealthTrack.enabled=false;if(destructible.HealthFill)destructible.HealthFill.enabled=false;}
                foreach(var map in visuals.GetComponentsInChildren<Tilemap>())map.CompressBounds();
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.StartAssetEditing();try{foreach(var tile in tiles.Values)AssetDatabase.SaveAssetIfDirty(tile);}finally{AssetDatabase.StopAssetEditing();}
            MakePalette("09 AbandonedFortress",fortressUsed.OrderBy(t=>t.name).ToArray());AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Review+"/AbandonedFortress-v2");
            var saved=AssetDatabase.LoadAssetAtPath<GameObject>(path);int count=0,missing=0;
            foreach(var map in saved.transform.Find("Visuals").GetComponentsInChildren<Tilemap>())foreach(var cell in map.cellBounds.allPositionsWithin){if(!map.HasTile(cell))continue;count++;if(!map.GetSprite(cell))missing++;}
            File.WriteAllLines(Review+"/AbandonedFortress-v2/Editor-inspection.txt",new[]{"Edit Mode visual authoring only", "Tiles="+count+"; missing sprites="+missing,"Native sprite density: 16 PPU, no stretching", "Existing gameplay components and collider positions retained; gameplay, Play Mode and player builds not run.","Prefab GUID="+AssetDatabase.AssetPathToGUID(path)});
            if(missing>0)throw new Exception("Fortress has missing sprites.");
            reviewThemes=new[]{"AbandonedFortress"};StartPreviews();
            OpenFortressView();
        }
        public static void OpenFortressView()
        {
            const string path=Rooms+"/AbandonedFortress.prefab";
            var stage=PrefabStageUtility.GetCurrentPrefabStage();
            if(stage&&stage.scene.isDirty)return;
            if(stage&&stage.assetPath==path)StageUtility.GoToMainStage();
            PrefabStageUtility.OpenPrefab(path);
            var view=SceneView.lastActiveSceneView;
            if(view){view.in2DMode=true;view.orthographic=true;view.pivot=new Vector3(0,2.5f,0);view.size=17;view.drawGizmos=false;view.Repaint();}
            Selection.activeObject=null;
        }
    }
}
