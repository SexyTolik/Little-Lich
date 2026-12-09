using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace LittleLich.Reworked.Editor
{
    public static class ReworkArenaBuilder
    {
        public const string Root="Assets/GameAssets/Reworked";
        public const string ScenePath="Assets/Scenes/ReworkedArena.unity";
        const string Tiles="Assets/GameAssets/Prefabs/Tilemaps/BattleMap/";
        static readonly List<BoxCollider2D> obstacles=new List<BoxCollider2D>();
        [MenuItem("Little Lich/Reworked/Build new arena")]
        public static void Build()
        {
            if(AssetDatabase.LoadAssetAtPath<GameBalance>(Root+"/Balance/GameBalance.asset"))
                throw new InvalidOperationException("The remake arena already exists. Edit its scene and prefabs directly.");
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before building the arena.");
            if(EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Current scene has unsaved changes. Save it first.");
            Directory.CreateDirectory(Root+"/Units");Directory.CreateDirectory(Root+"/Weapons");Directory.CreateDirectory(Root+"/Fonts");
            AssetDatabase.Refresh();obstacles.Clear();
            var sourceScene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/InfinityArena.unity");
            if(!sourceScene.isLoaded)sourceScene=EditorSceneManager.OpenScene("Assets/Scenes/InfinityArena.unity",OpenSceneMode.Additive);
            var sourceRoots=sourceScene.GetRootGameObjects();
            var sourceHealer=sourceRoots.First(x=>x.name=="HealSeller");
            var sellerSprites=sourceHealer.GetComponentsInChildren<SpriteRenderer>(true);
            var healerSprite=sellerSprites.FirstOrDefault(x=>x.name=="Seller") ?? sellerSprites.First();
            Sprite healerArt=healerSprite.sprite;
            var sourceGate=sourceRoots.SelectMany(x=>x.GetComponentsInChildren<OpenGate>(true)).FirstOrDefault();
            Sprite gateArt=sourceGate ? sourceGate.GetComponent<SpriteRenderer>()?.sprite : null;
            foreach(var loaded in Enumerable.Range(0,EditorSceneManager.sceneCount).Select(EditorSceneManager.GetSceneAt).ToArray())
                if((loaded.path==ScenePath || loaded.path=="Assets/Scenes/ReworkedMenu.unity") && !loaded.isDirty)EditorSceneManager.CloseScene(loaded,true);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);EditorSceneManager.SetActiveScene(scene);
            var systems=new GameObject("Reworked Arena — Systems");var session=systems.AddComponent<ArenaSession>();
            systems.AddComponent<WaveDirector>();systems.AddComponent<SummoningService>();var nav=systems.AddComponent<ArenaNavigation>();systems.AddComponent<ArenaShop>();
            var effects=systems.AddComponent<ArenaEffects>();
            effects.EnemyGhost=CleanEffect("GhostHolder");effects.PlayerGhost=CleanEffect("PlayerGhost");effects.DeathBurst=CleanEffect("DiedKaboom");effects.SummonBurst=CleanEffect("MogilaKaboom");
            var enemies=new List<UnitDefinition>();var minions=new List<UnitDefinition>();
            foreach(string id in new[]{"VillagerData","MinerData","ArcherData","KnightData","Brigadier","ZombieData","SceletonData","GhoulData"})
            {
                var old=AssetDatabase.LoadAssetAtPath<MobData>("Assets/Resources/Mobs/"+id+".asset");
                if(!old) continue;
                bool friend=id=="ZombieData"||id=="SceletonData"||id=="GhoulData";
                var data=Asset<UnitDefinition>(Root+"/Units/"+id+".asset");data.Id=id;
                data.DisplayName=id=="ZombieData"?"Зомби":id=="SceletonData"?"Скелет":id=="GhoulData"?"Гуль":id.Replace("Data","");
                data.Health=old._MaxHealth;data.Speed=old._Speed;data.Vision=old._VisionRange;data.Range=old._AttakRange;data.Damage=old._AttakDamage;data.AttackDelay=old._AttakDelay;
                data.Tier=old._Streanght;data.CorpseCost=old._CorpceCost;data.ManaCost=old._CastCost;data.SummonCooldown=old._CastDelay;data.Icon=old.TokenImage;data.Ranged=id=="ArcherData";
                var unit=VisualActor(old._MobPrefab);unit.gameObject.AddComponent<UnitBrain>();data.Prefab=PrefabUtility.SaveAsPrefabAsset(unit.gameObject,Root+"/Units/"+id+".prefab");UnityEngine.Object.DestroyImmediate(unit.gameObject);
                EditorUtility.SetDirty(data);if(friend)minions.Add(data);else enemies.Add(data);
            }
            session.EnemyTypes=enemies.ToArray();session.MinionTypes=minions.ToArray();
            var oldPlayer=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameAssets/Prefabs/Player.prefab");
            var player=VisualActor(oldPlayer);player.name="Player";player.transform.position=new Vector3(0,-5,0);player.Team=Allegiance.Player;
            var input=player.gameObject.AddComponent<ArenaPlayerInput>();input.Bindings=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/GameAssets/Scripts/Reworked/InputHandler/PlayerInputActions.inputactions");
            var equipment=player.gameObject.AddComponent<StaffEquipment>();session.Player=player;
            var projectile=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameAssets/Prefabs/Projectiles/BallOfDeath.prefab");var oldSpell=projectile.GetComponent<DeathBall>();
            var deathball=Asset<SpellDefinition>(Root+"/Weapons/DeathBall.asset");deathball.DisplayName="Шар смерти";deathball.Damage=10;deathball.ManaCost=22.5f;deathball.Cooldown=5;deathball.Radius=2;deathball.Speed=10;deathball.HealAllies=true;
            deathball.Sprite=projectile.GetComponent<SpriteRenderer>().sprite;deathball.Animator=projectile.GetComponent<Animator>().runtimeAnimatorController;
            var effect=PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(oldSpell.ExpEffect));
            foreach(var behavior in effect.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(behavior);
            deathball.ImpactEffect=PrefabUtility.SaveAsPrefabAsset(effect,Root+"/Weapons/DeathBallImpact.prefab");PrefabUtility.UnloadPrefabContents(effect);
            var greater=Asset<SpellDefinition>(Root+"/Weapons/GreaterDeathBall.asset");EditorUtility.CopySerialized(deathball,greater);greater.DisplayName="Большой шар смерти";greater.Damage=16;greater.ManaCost=25;greater.Radius=2.5f;
            var swift=Asset<SpellDefinition>(Root+"/Weapons/SwiftDeathBall.asset");EditorUtility.CopySerialized(deathball,swift);swift.DisplayName="Быстрый шар смерти";swift.Damage=8;swift.ManaCost=12;swift.Cooldown=2.5f;swift.Speed=13;swift.Radius=1.2f;
            EditorUtility.SetDirty(deathball);EditorUtility.SetDirty(greater);EditorUtility.SetDirty(swift);
            var staffSprite=player.HeldWeapon.sprite;
            var starter=Staff("Apprentice","Посох лича",staffSprite,deathball,0,5);
            var heavy=Staff("Ossuary","Костяной посох",staffSprite,greater,12,7);
            var fast=Staff("Whisper","Посох шёпота",staffSprite,swift,9,4);
            // Reuse authored staff sprites when present, without recoloring the source art.
            var weapons=AssetDatabase.LoadAllAssetsAtPath("Assets/GameAssets/Reworked/GFX/Sprites/Weapons/weapon_lol(0.05).png").OfType<Sprite>().ToArray();
            if(weapons.Length>1) {heavy.Sprite=weapons.FirstOrDefault(x=>x.rect.x==32&&x.rect.y==144)??staffSprite;fast.Sprite=weapons.FirstOrDefault(x=>x.rect.x==48&&x.rect.y==144)??staffSprite;}
            equipment.InitialStaff=starter;session.ShopStaffs=new[]{fast,heavy};
            session.ArrowSprite=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameAssets/Prefabs/Projectiles/SimpleArrow.prefab").GetComponent<SpriteRenderer>().sprite;
            session.Music=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/GameAssets/Sound/fight theme.ogg");
            BuildGeometry(session,gateArt,healerArt);
            nav.Obstacles=obstacles.ToArray();nav.Gate=session.Gate;
            var cameraGo=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(ArenaCamera));cameraGo.tag="MainCamera";var camera=cameraGo.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=6.75f;camera.backgroundColor=new Color(.025f,.035f,.055f);camera.clearFlags=CameraClearFlags.SolidColor;cameraGo.transform.position=new Vector3(0,-5,-10);cameraGo.GetComponent<ArenaCamera>().Target=player.transform;
            var hud=systems.AddComponent<ArenaHud>();hud.Session=session;
            var fontPath=AssetDatabase.FindAssets("t:Font").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(x=>x.EndsWith("LiberationSans.ttf"));
            if(fontPath==null) fontPath=AssetDatabase.FindAssets("t:Font").Select(AssetDatabase.GUIDToAssetPath).First(x=>x.EndsWith(".ttf"));
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root+"/Fonts/ArenaFont.asset");
            if(!font) {font=TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(fontPath));font.atlasPopulationMode=AtlasPopulationMode.Dynamic;AssetDatabase.CreateAsset(font,Root+"/Fonts/ArenaFont.asset");AssetDatabase.AddObjectToAsset(font.material,font);foreach(var atlas in font.atlasTextures)AssetDatabase.AddObjectToAsset(atlas,font);}
            hud.Font=font;
            WorldLabel("ЦЕЛИТЕЛЬ",session.HealerPosition+Vector2.down*1.2f,font);
            WorldLabel("ПОСОХИ",session.StaffShopPosition+Vector2.down*1.2f,font);
            EditorSceneManager.CloseScene(sourceScene,true);
            AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Could not save reworked arena");
            BuildMenu();EditorSceneManager.SetActiveScene(scene);
            foreach(var loaded in Enumerable.Range(0,EditorSceneManager.sceneCount).Select(EditorSceneManager.GetSceneAt).ToArray()) if(loaded!=scene)EditorSceneManager.CloseScene(loaded,true);
            var buildScenes=EditorBuildSettings.scenes.Where(x=>x.path!="Assets/Scenes/ReworkedMenu.unity").ToList();if(!buildScenes.Any(x=>x.path==ScenePath))buildScenes.Add(new EditorBuildSettingsScene(ScenePath,true));buildScenes.Insert(0,new EditorBuildSettingsScene("Assets/Scenes/ReworkedMenu.unity",true));EditorBuildSettings.scenes=buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            File.WriteAllText("Temp/rework-build.txt","Built "+ScenePath+"; enemies="+enemies.Count+" minions="+minions.Count+" obstacles="+obstacles.Count);
        }
        static void BuildMenu()
        {
            var menu=EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity",OpenSceneMode.Additive);
            var roots=menu.GetRootGameObjects();
            foreach(var behavior in roots.SelectMany(x=>x.GetComponentsInChildren<MonoBehaviour>(true)).ToArray()) if(behavior && behavior.GetType().Namespace==null)UnityEngine.Object.DestroyImmediate(behavior);
            var navigation=new GameObject("Reworked menu navigation").AddComponent<ReworkedMenuNavigation>();UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(navigation.gameObject,menu);
            foreach(var button in roots.SelectMany(x=>x.GetComponentsInChildren<UnityEngine.UI.Button>(true)))
                if(button.name=="ToTheArena")
                {
                    for(int i=button.onClick.GetPersistentEventCount()-1;i>=0;i--)UnityEditor.Events.UnityEventTools.RemovePersistentListener(button.onClick,i);
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick,navigation.LaunchArena);
                }
            foreach(var t in roots.SelectMany(x=>x.GetComponentsInChildren<Transform>(true)))
            {
                if(t.name=="LoadScreen"||t.name=="Loading")t.gameObject.SetActive(false);
                if(t.name=="version" && t.TryGetComponent<TMP_Text>(out var label)){label.text="REWORKED";label.enableAutoSizing=true;label.fontSizeMin=8;}
            }
            if(!EditorSceneManager.SaveScene(menu,"Assets/Scenes/ReworkedMenu.unity",true))throw new IOException("Could not save reworked menu");EditorSceneManager.CloseScene(menu,true);
        }
        static T Asset<T>(string path) where T:ScriptableObject {var value=AssetDatabase.LoadAssetAtPath<T>(path);if(!value) {value=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(value,path);}return value;}
        static GameObject CleanEffect(string name)
        {
            var effect=PrefabUtility.LoadPrefabContents("Assets/GameAssets/Prefabs/Effects/"+name+".prefab");
            foreach(var behavior in effect.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(behavior);
            var result=PrefabUtility.SaveAsPrefabAsset(effect,Root+"/Weapons/"+name+".prefab");PrefabUtility.UnloadPrefabContents(effect);return result;
        }
        static StaffDefinition Staff(string id,string name,Sprite sprite,SpellDefinition spell,int price,float melee)
        {var staff=Asset<StaffDefinition>(Root+"/Weapons/"+id+".asset");staff.Id=id;staff.DisplayName=name;staff.Sprite=sprite;staff.Spell=spell;staff.Price=price;staff.MeleeDamage=melee;staff.MeleeCooldown=.3f;EditorUtility.SetDirty(staff);return staff;}
        static UnitActor VisualActor(GameObject source)
        {
            var go=new GameObject(source.name);var actor=go.AddComponent<UnitActor>();
            var rb=go.GetComponent<Rigidbody2D>();rb.gravityScale=0;rb.freezeRotation=true;rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;rb.interpolation=RigidbodyInterpolation2D.Interpolate;rb.linearDamping=8;
            var col=go.AddComponent<CircleCollider2D>();col.radius=.23f;
            CopyVisuals(source.transform,go.transform,true);
            actor.Animator=go.GetComponent<Animator>();
            actor.HeldWeapon=go.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(x=>x.name=="Weaphon");
            actor.Graphics=go.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(x=>x!=actor.HeldWeapon);
            if(!actor.HeldWeapon) {var weapon=new GameObject("HeldStaff");weapon.transform.SetParent(go.transform,false);actor.HeldWeapon=weapon.AddComponent<SpriteRenderer>();}
            return actor;
        }
        static void CopyVisuals(Transform source,Transform dest,bool root)
        {
            var sprite=source.GetComponent<SpriteRenderer>();if(sprite)EditorUtility.CopySerialized(sprite,dest.gameObject.AddComponent<SpriteRenderer>());
            var animator=source.GetComponent<Animator>();if(root && animator)dest.gameObject.AddComponent<Animator>().runtimeAnimatorController=animator.runtimeAnimatorController;
            foreach(Transform child in source)
            {
                // Preserve animation paths, but never import old behavior, physics or UI.
                if(child.GetComponentsInChildren<SpriteRenderer>(true).Length==0)continue;
                var go=new GameObject(child.name);go.transform.SetParent(dest,false);go.transform.localPosition=child.localPosition;go.transform.localRotation=child.localRotation;go.transform.localScale=child.localScale;CopyVisuals(child,go.transform,false);
            }
        }
        static TileBase Tile(string name) => AssetDatabase.LoadAssetAtPath<TileBase>(Tiles+name+".asset");
        static void BuildGeometry(ArenaSession session,Sprite gateArt,Sprite healerArt)
        {
            var grid=new GameObject("Arena — Courtyard of Bones",typeof(Grid));
            var floorGo=new GameObject("Floor",typeof(Tilemap),typeof(TilemapRenderer));floorGo.transform.SetParent(grid.transform,false);var floor=floorGo.GetComponent<Tilemap>();floorGo.GetComponent<TilemapRenderer>().sortingOrder=-1000;
            var a=Surface("DarkGrassA",new Vector2(464,64));var b=Surface("DarkGrassB",new Vector2(480,64));
            var stoneA=Surface("StoneA",new Vector2(336,240));var stoneB=Surface("StoneB",new Vector2(352,240));
            for(int x=-12;x<12;x++)for(int y=-10;y<14;y++)
            {
                bool path=Mathf.Abs(x)<2 || (y>=-2&&y<=0) || y>=8;
                floor.SetTile(new Vector3Int(x,y,0),path ? (((x+y)&1)==0?stoneA:stoneB) : (((x+y)&1)==0?a:b));
            }
            // Cross-shaped flagstone walkways and a raised northern sanctuary.
            var decoGo=new GameObject("Masonry",typeof(Tilemap),typeof(TilemapRenderer));decoGo.transform.SetParent(grid.transform,false);var deco=decoGo.GetComponent<Tilemap>();decoGo.GetComponent<TilemapRenderer>().sortingOrder=-900;
            var brick=Tile("TileAndMore(1.1)_539");var cap=Tile("TileAndMore(1.1)_531");
            for(int x=-12;x<12;x++){deco.SetTile(new Vector3Int(x,-10,0),cap);deco.SetTile(new Vector3Int(x,13,0),cap);if(x < -2 || x>=2) {deco.SetTile(new Vector3Int(x,7,0),cap);deco.SetTile(new Vector3Int(x,6,0),brick);}}
            for(int y=-10;y<14;y++){deco.SetTile(new Vector3Int(-12,y,0),brick);deco.SetTile(new Vector3Int(11,y,0),brick);}
            Obstacle("West boundary",new Vector2(-12,2),new Vector2(1,25));Obstacle("East boundary",new Vector2(12,2),new Vector2(1,25));Obstacle("South boundary",new Vector2(0,-10),new Vector2(24,1));Obstacle("North boundary",new Vector2(0,14),new Vector2(24,1));
            Obstacle("Sanctuary west wall",new Vector2(-7,7),new Vector2(10,1));Obstacle("Sanctuary east wall",new Vector2(7,7),new Vector2(10,1));
            foreach(var center in new[]{new Vector2(-5,1),new Vector2(5,1),new Vector2(-5,-5),new Vector2(5,-5)})
            {
                Obstacle("Ossuary plinth",center,new Vector2(1.5f,1.5f));
                for(int x=-1;x<=0;x++)for(int y=-1;y<=0;y++)deco.SetTile(new Vector3Int((int)center.x+x,(int)center.y+y,0),y==0?cap:brick);
            }
            var gate=new GameObject("Sanctuary gate");gate.transform.position=new Vector3(0,7,0);session.Gate=gate.AddComponent<BoxCollider2D>();session.Gate.size=new Vector2(4,1);session.Gate.enabled=false;
            if(gateArt){var r=gate.AddComponent<SpriteRenderer>();r.sprite=gateArt;r.sortingOrder=20;}
            var gateView=gate.AddComponent<ArenaGateView>();gateView.Session=session;
            var spawns=new List<Transform>();foreach(var point in new[]{new Vector2(-9,-7),new Vector2(9,-7),new Vector2(-9,4),new Vector2(9,4)}) {var go=new GameObject("Enemy entry");go.transform.position=point;spawns.Add(go.transform);}session.SpawnPoints=spawns.ToArray();
            Decoration("Целитель",healerArt,session.HealerPosition);Decoration("Торговец посохами",healerArt,session.StaffShopPosition);
            // The same tomb art used for minion selection now dresses the courtyard.
            foreach(var def in session.MinionTypes)
            {
                var legacy=AssetDatabase.LoadAssetAtPath<MobData>("Assets/Resources/Mobs/"+def.Id+".asset");
                Decoration("Ancient grave — "+def.DisplayName,legacy.GraveBought,new Vector2(-7+Array.IndexOf(session.MinionTypes,def)*7,12));
            }
        }
        static void Decoration(string name,Sprite sprite,Vector2 point) {var go=new GameObject(name,typeof(SpriteRenderer));go.transform.position=point;var r=go.GetComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=100-Mathf.RoundToInt(point.y*10);}
        static void WorldLabel(string text,Vector2 position,TMP_FontAsset font)
        {
            var label=new GameObject(text,typeof(TextMeshPro)).GetComponent<TextMeshPro>();label.transform.position=position;label.font=font;label.text=text;label.fontSize=3;label.alignment=TextAlignmentOptions.Center;label.color=new Color(.91f,.77f,.48f);label.rectTransform.sizeDelta=new Vector2(5,1);label.GetComponent<MeshRenderer>().sortingOrder=500;
        }
        static TileBase Surface(string id,Vector2 pixel)
        {
            var tile=Asset<Tile>(Root+"/Units/"+id+".asset");
            tile.sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/GameAssets/Reworked/GFX/Sprites/Tiles/TileAndMore(0.7).png").OfType<Sprite>().First(x=>x.rect.x==pixel.x&&x.rect.y==pixel.y);
            tile.colliderType=UnityEngine.Tilemaps.Tile.ColliderType.None;EditorUtility.SetDirty(tile);return tile;
        }
        static void Obstacle(string name,Vector2 point,Vector2 size) {var go=new GameObject(name,typeof(BoxCollider2D));go.transform.position=point;var col=go.GetComponent<BoxCollider2D>();col.size=size;obstacles.Add(col);}
    }
}
