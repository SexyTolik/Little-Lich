using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object=UnityEngine.Object;

namespace LittleLich.Reworked.Editor
{
    [InitializeOnLoad]
    public static class CorruptionCloudAuthoring
    {
        public const string RoomPath="Assets/GameAssets/Reworked/Rooms/Concepts/CorruptedFields.prefab";
        public const string SpritePath="Assets/GameAssets/Reworked/GFX/Sprites/Environment/Effects/CorruptionCloud.png";
        static CorruptionCloudAuthoring(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string request="Temp/corruption-cloud-command.txt";
            if(!File.Exists(request)||EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            File.Delete(request);
            try{Apply();File.WriteAllText("Temp/corruption-cloud-result.txt","OK "+DateTime.UtcNow.ToString("O"));}
            catch(Exception exception){File.WriteAllText("Temp/corruption-cloud-result.txt",exception.ToString());Debug.LogException(exception);}
        }
        [MenuItem("Little Lich/Rooms/Install CorruptedFields cloud")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            var sprite=ImportSprite();
            var frames=new[]{sprite,ImportFrame(1),ImportFrame(2)};
            var root=PrefabUtility.LoadPrefabContents(RoomPath);
            try
            {
                string before=RoomGameplayRepair.VisualHash(root);
                var environment=root.GetComponent<RoomEnvironment>();
                foreach(var source in environment.Props.Where(x=>x&&x.Objective).ToArray())
                {
                    // Keep the authored crystal, its tiles and its physical footprint as scenery.
                    if(source.HealthTrack)Object.DestroyImmediate(source.HealthTrack.gameObject);
                    if(source.HealthFill)Object.DestroyImmediate(source.HealthFill.gameObject);
                    environment.Props=environment.Props.Where(x=>x!=source).ToArray();Object.DestroyImmediate(source);
                }
                if(environment.Corruption){Object.DestroyImmediate(environment.Corruption.gameObject);environment.Corruption=null;}
                var cloud=environment.Cloud;
                bool created=!cloud;
                if(!cloud)
                {
                    var go=new GameObject("Moving corruption cloud");go.transform.SetParent(root.transform,false);
                    cloud=go.AddComponent<RoomCorruptionCloud>();environment.Cloud=cloud;
                    var art=new GameObject("Cloud sprite");art.transform.SetParent(go.transform,false);cloud.Graphics=art.AddComponent<SpriteRenderer>();
                }
                var boundaries=root.GetComponentsInChildren<BoxCollider2D>(true).Where(x=>x.name.EndsWith("stone boundary",StringComparison.Ordinal)).ToArray();
                float left=boundaries.Single(x=>x.name.StartsWith("West")).bounds.max.x;
                float right=boundaries.Single(x=>x.name.StartsWith("East")).bounds.min.x;
                float bottom=boundaries.Single(x=>x.name.StartsWith("South")).bounds.max.y;
                float top=boundaries.Single(x=>x.name.StartsWith("North")).bounds.min.y;
                Vector2 min=root.transform.InverseTransformPoint(new Vector3(left,bottom));Vector2 max=root.transform.InverseTransformPoint(new Vector3(right,top));
                if(created)cloud.ArenaBounds=Rect.MinMaxRect(min.x,min.y,max.x,max.y);
                cloud.transform.localPosition=cloud.ArenaBounds.center;
                cloud.Frames=frames;cloud.FramesPerSecond=4;
                cloud.Graphics.sprite=sprite;
                if(created){cloud.Graphics.color=new Color(1,1,1,.55f);cloud.Graphics.sortingOrder=220;}
                cloud.Graphics.transform.localScale=Vector3.one*(environment.Balance.CorruptionCloudDiameter/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y));
                cloud.Graphics.enabled=false;
                if(RoomGameplayRepair.VisualHash(root)!=before)throw new InvalidOperationException("Authored tilemap visuals changed; prefab was not saved.");
                PrefabUtility.SaveAsPrefabAsset(root,RoomPath);
                EditorUtility.SetDirty(environment.Balance);AssetDatabase.SaveAssetIfDirty(environment.Balance);
                File.WriteAllText("Documentation/Reworked/CorruptionCloud/Installation.txt","Tilemap visual hash unchanged: "+before+"\nArena local bounds: "+cloud.ArenaBounds+"\nSprite: "+sprite.rect+"; texture "+sprite.texture.width+"x"+sprite.texture.height+"; alpha multiplier .55\nSpeed: "+environment.Balance.CorruptionCloudSpeed+"; diameter: "+environment.Balance.CorruptionCloudDiameter+"; damage/s: "+environment.Balance.CorruptionDamagePerSecond);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        static Sprite ImportSprite()
        {
            AssetDatabase.ImportAsset(SpritePath,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit=16;importer.maxTextureSize=64;importer.npotScale=TextureImporterNPOTScale.None;importer.alphaIsTransparency=true;
            importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            // Trim transparent source margins in import metadata; the generated PNG stays intact.
            var image=new Texture2D(2,2,TextureFormat.RGBA32,false);image.LoadImage(File.ReadAllBytes(SpritePath));
            int left=image.width,right=0,bottom=image.height,top=0;
            var pixels=image.GetPixels32();
            for(int y=0;y<image.height;y++)for(int x=0;x<image.width;x++)if(pixels[y*image.width+x].a>12)
            {left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);}
            var rect=new Rect(left,bottom,right-left+1,top-bottom+1);Object.DestroyImmediate(image);
            var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
            var id=provider.GetSpriteRects().FirstOrDefault()?.spriteID??GUID.Generate();
            provider.SetSpriteRects(new[]{new SpriteRect{name="CorruptionCloud",rect=rect,pivot=new Vector2(.5f,.5f),alignment=SpriteAlignment.Center,spriteID=id}});
            var names=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();names.SetNameFileIdPairs(new[]{new SpriteNameFileIdPair("CorruptionCloud",id)});
            provider.Apply();importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(SpritePath).OfType<Sprite>().Single();
        }
        static Sprite ImportFrame(int frame)
        {
            string path="Assets/GameAssets/Reworked/GFX/Sprites/Environment/Effects/CorruptionCloudFrames/"+frame.ToString("00")+".png";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit=16;importer.maxTextureSize=64;importer.npotScale=TextureImporterNPOTScale.None;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            var factory=new SpriteDataProviderFactories();factory.Init();
            var reference=factory.GetSpriteEditorDataProviderFromObject(AssetImporter.GetAtPath(SpritePath));reference.InitSpriteEditorDataProvider();
            var rect=reference.GetSpriteRects().Single().rect;
            var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
            var id=provider.GetSpriteRects().FirstOrDefault()?.spriteID??GUID.Generate();string name="CorruptionCloud_"+frame.ToString("00");
            // Identical rects and pivots keep the three-frame silhouette aligned without size jumps.
            provider.SetSpriteRects(new[]{new SpriteRect{name=name,rect=rect,pivot=new Vector2(.5f,.5f),alignment=SpriteAlignment.Center,spriteID=id}});
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(new[]{new SpriteNameFileIdPair(name,id)});
            provider.Apply();importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single();
        }
    }
}
