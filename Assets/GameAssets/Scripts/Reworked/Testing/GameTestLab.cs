using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace LittleLich.Reworked
{
    // Owns only transient test state. Catalog assets and the regular profile stay untouched.
    [DefaultExecutionOrder(-200)]
    public sealed class GameTestLab : MonoBehaviour
    {
        public ArenaSession Session;
        public bool GodMode = true, InfiniteMana, NoCooldowns, FreezeAI;
        public float SimulationSpeed = 1;
        public bool KeepArmy = true;
        public int Quantity = 1, WaveNumber = 1;
        public bool Ready { get; private set; }
        public int RoomIndex { get; private set; }
        public string Status { get; private set; }
        public UnitDefinition Placement { get; private set; }
        public Allegiance PlacementTeam { get; private set; }
        public PlayerProfile Profile => PlayerProfile.Load();
        public StaffEquipment Equipment => Session.Player.GetComponent<StaffEquipment>();
        public StaffDefinition[] Weapons => Session.Balance.Weapons.Where(x=>x).Distinct().ToArray();
        public ArenaRoom[] Rooms => Session.Balance.Rooms.Where(x=>x).ToArray();
        public UnitDefinition[] Enemies => Session.EnemyTypes.Where(x=>x).Distinct().ToArray();
        public UnitDefinition[] Minions => Session.MinionTypes.Where(x=>x).Distinct().ToArray();
        public RunUpgradeDefinition[] Upgrades
        {
            get
            {
                var wheel=Session.Balance.WheelRewards;
                return wheel ? (wheel.Weapon??new RunUpgradeDefinition[0]).Concat(wheel.Army??new RunUpgradeDefinition[0])
                    .Concat(wheel.Runes??new RunUpgradeDefinition[0]).Append(wheel.Fallback).Where(x=>x).Distinct().ToArray() : new RunUpgradeDefinition[0];
            }
        }
        Behaviour playerInput;
        int restoreInputFrame;
        readonly HashSet<UnitActor> observed = new();
        void Awake()
        {
            if(!Session || !Session.Balance){enabled=false;return;}
            Session.IsContentLab=true;
            var profile=new PlayerProfile{Version=PlayerProfile.CurrentVersion,TutorialCompleted=true,MetaHelpSeen=true,Souls=100000};
            profile.PurchasedWeapons=Session.Balance.Weapons.Where(x=>x).Select(x=>x.Id).ToList();
            profile.PurchasedMinions=Session.Balance.Minions.Where(x=>x.Unit).Select(x=>x.Unit.Id).ToList();
            PlayerProfile.BeginSandbox(this,profile);
            playerInput=Session.Player.GetComponents<Behaviour>().FirstOrDefault(x=>x.GetType().Name=="ArenaPlayerInput");
        }
        IEnumerator Start()
        {
            while(Session.Rooms==null || Session.Summoning==null)yield return null;
            yield return null;
            Ready=true;SelectRoom(0);Refill();Tell("Готово. Сохранение игры изолировано. F1 — панель тестирования.");
        }
        void OnDestroy(){PlayerProfile.EndSandbox(this);Time.timeScale=1;}
        void Update()
        {
            if(!Ready)return;
            Session.Player.Vitals.Invulnerable=GodMode;
            Session.Player.Vitals.UnlimitedMana=InfiniteMana;
            if(NoCooldowns)ResetCooldowns();
            if(Session.CanAct && Time.timeScale>0)Time.timeScale=SimulationSpeed;
            foreach(var unit in Session.Units)if(unit && unit.Team!=Allegiance.Player && observed.Add(unit))SetBrain(unit);
            if(!Placement)return;
            if(Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame){CancelPlacement();return;}
            if(Mouse.current==null || !Mouse.current.leftButton.wasPressedThisFrame || (EventSystem.current && EventSystem.current.IsPointerOverGameObject()))return;
            var camera=Camera.main;
            var screen=Mouse.current.position.ReadValue();
            if(!camera || !camera.pixelRect.Contains(screen))return;
            Spawn(Placement,PlacementTeam,camera.ScreenToWorldPoint(screen),Quantity);
            CancelPlacement();
        }
        void LateUpdate()
        {
            if(!Placement && restoreInputFrame>0 && Time.frameCount>restoreInputFrame)
            {if(playerInput)playerInput.enabled=true;restoreInputFrame=0;}
        }
        public void Tell(string message){Status=message;Session.Notify(message);}
        void Resume()
        {
            if(Equipment.HasPendingWeapon)Equipment.ReplaceSlot(-1);
            Session.Shadow.LeaveRoom();Session.InventoryModal=false;
            if(Session.Paused)Session.TogglePause();
            Session.SetPhase(ArenaPhase.Intermission);Session.ApplyTimeScale();
        }
        public void SelectRoom(int index)
        {
            if(!Ready || index<0 || index>=Rooms.Length)return;
            CancelPlacement();Resume();Session.Waves.ResetProgress();ClearUnits(Allegiance.Enemy);
            if(!KeepArmy)ClearUnits(Allegiance.Minion);
            foreach(var unit in Session.Units.ToArray())if(unit && unit.Team==Allegiance.Minion && !unit.Vitals.Alive)
            {Session.Unregister(unit);observed.Remove(unit);unit.gameObject.SetActive(false);Destroy(unit.gameObject);}
            ClearTransient();Session.Rooms.HideExit();
            if(!Session.Player.Vitals.Alive)Session.Player.Revive();
            Session.Player.Statuses.Clear();Equipment.RefreshPassives();
            RoomIndex=index;Session.Rooms.LoadRoom(Rooms[index]);Refill();
            Tell("Комната: "+Rooms[index].name);
        }
        public void Refill()
        {
            if(!Ready)return;
            if(!Session.Player.Vitals.Alive)
            {
                Resume();Session.Waves.ResetProgress();ClearUnits(Allegiance.Enemy);ClearTransient();Session.Rooms.HideExit();
                Session.Player.Revive();Equipment.RefreshPassives();
            }
            foreach(var unit in Session.Units)if(unit && unit.Team!=Allegiance.Enemy && unit.Vitals.Alive)
            {unit.Vitals.Heal(unit.Vitals.MaxHealth);unit.Vitals.RestoreMana(unit.Vitals.MaxMana);}
            Session.Refresh();
        }
        public void ResetCooldowns(){Equipment.ResetCooldowns();Session.Summoning.ResetCooldowns();}
        public void Equip(StaffDefinition weapon)
        {
            CancelPlacement();Equipment.CancelAttacks();Equipment.Equip(weapon,false);Tell("Оружие: "+weapon.DisplayName);
        }
        public void SetFreezeAI(bool value)
        {
            FreezeAI=value;foreach(var unit in Session.Units)if(unit && unit.Team!=Allegiance.Player)SetBrain(unit);
        }
        void SetBrain(UnitActor unit)
        {
            var brain=unit.GetComponent<UnitBrain>();if(brain)brain.enabled=!FreezeAI;
            if(FreezeAI){unit.Move(Vector2.zero);unit.Body.linearVelocity=Vector2.zero;}
        }
        public void ArmPlacement(UnitDefinition definition,Allegiance team)
        {
            Placement=definition;PlacementTeam=team;if(playerInput)playerInput.enabled=false;
            Session.Player.Move(Vector2.zero);Session.Player.Body.linearVelocity=Vector2.zero;Equipment.CancelAttacks();
            Tell("ЛКМ по арене — поставить "+definition.DisplayName+". Esc — отмена.");
        }
        public void CancelPlacement(){Placement=null;restoreInputFrame=Time.frameCount;}
        public List<UnitActor> Spawn(UnitDefinition definition,Allegiance team,Vector2 preferred,int count=1)
        {
            var result=new List<UnitActor>();if(!Ready || !definition)return result;
            if(Session.Phase==ArenaPhase.Defeated)Refill();
            var occupied=Session.Units.Where(x=>x && x.Vitals.Alive).Select(x=>(Vector2)x.transform.position).ToList();
            for(int i=0;i<Mathf.Clamp(count,1,30);i++)
            {
                var point=Session.Navigation.FormationPosition(preferred+(i==0?Vector2.zero:Random.insideUnitCircle*2),Session.Rooms.Current.Arrival.position,occupied);
                var actor=Session.Spawn(definition,point,team);SetBrain(actor);observed.Add(actor);occupied.Add(point);result.Add(actor);
                if(team==Allegiance.Enemy)
                {
                    actor.SoulReward=Session.Balance.Enemies.FirstOrDefault(x=>x.Unit==definition)?.Souls??1;
                    Session.Waves.RegisterRoomEnemy();Session.SetPhase(ArenaPhase.Combat);
                }
            }
            Tell($"Создано: {definition.DisplayName} × {result.Count}");return result;
        }
        public void SpawnNearPlayer(UnitDefinition definition,Allegiance team)=>Spawn(definition,team,(Vector2)Session.Player.transform.position+Vector2.up*2,Quantity);
        public void SpawnCatalog(Allegiance team)
        {
            var catalog=team==Allegiance.Enemy?Enemies:Minions;
            foreach(var definition in catalog)Spawn(definition,team,(Vector2)Session.Player.transform.position+Random.insideUnitCircle*3,1);
        }
        public void ClearUnits(Allegiance team)
        {
            foreach(var unit in Session.Units.ToArray())if(unit && unit.Team==team)
            {Session.Unregister(unit);observed.Remove(unit);unit.gameObject.SetActive(false);Destroy(unit.gameObject);}
            Session.Refresh();
        }
        public void StopCombat()
        {
            Resume();Session.Waves.ResetProgress();ClearUnits(Allegiance.Enemy);ClearTransient();Session.Rooms.HideExit();Tell("Бой остановлен, противники убраны.");
        }
        public void StartWave(int number)
        {
            StopCombat();Refill();WaveNumber=Mathf.Clamp(number,1,999);Session.Waves.StartTestWave(WaveNumber);Tell("Тестовая волна "+WaveNumber);
        }
        public void MakeCorpses()
        {
            foreach(var enemy in Spawn(Enemies[0],Allegiance.Enemy,(Vector2)Session.Player.transform.position+Vector2.up,5))enemy.Vitals.Kill();
        }
        public void DamageParty()
        {
            foreach(var unit in Session.Units.ToArray())if(unit && unit.Team!=Allegiance.Enemy && unit.Vitals.Alive)
            {bool invulnerable=unit.Vitals.Invulnerable;unit.Vitals.Invulnerable=false;unit.Vitals.Damage(unit.Vitals.MaxHealth*.4f);unit.Vitals.Invulnerable=invulnerable;}
        }
        public void TestDefeat()
        {
            GodMode=false;Session.Player.Vitals.Invulnerable=false;Session.Player.Vitals.Kill();Tell("Поражение. «Восстановить» вернёт игрока в бой.");
        }
        void ClearTransient()
        {
            Equipment.CancelAttacks();
            foreach(var item in FindObjectsByType<StaffPickup>(FindObjectsSortMode.None))Destroy(item.gameObject);
            foreach(var item in FindObjectsByType<WeaponProjectile>(FindObjectsSortMode.None))Destroy(item.gameObject);
            foreach(var item in FindObjectsByType<CombatProjectile>(FindObjectsSortMode.None))Destroy(item.gameObject);
            foreach(var item in FindObjectsByType<ConversionRune>(FindObjectsSortMode.None))Destroy(item.gameObject);
            Session.Effects.ClearRoom();
        }
        public void OpenRewards(){Resume();Session.Shadow.LeaveRoom();Session.Shadow.Arrive();}
        public void CloseRewards(){Session.Shadow.LeaveRoom();Session.ApplyTimeScale();}
        public void SetMeta(MetaStat stat,int level)
        {
            var upgrade=Session.Balance.MetaUpgrades.Find(stat);if(upgrade==null)return;
            var profile=Profile;float before=upgrade.Bonus(profile.UpgradeLevel(stat));
            level=Mathf.Clamp(level,0,upgrade.MaxLevel);float after=upgrade.Bonus(level);
            var modifiers=Session.PlayerProgression.Modifiers;var previous=Copy(modifiers);
            switch(stat)
            {
                case MetaStat.Damage:modifiers.Damage*= (1+after)/(1+before);break;
                case MetaStat.Health:modifiers.Health*= (1+after)/(1+before);break;
                case MetaStat.Mana:modifiers.Mana*= (1+after)/(1+before);break;
                case MetaStat.Speed:modifiers.Speed*= (1+after)/(1+before);break;
                case MetaStat.ManaRegen:Session.Player.Vitals.ManaRegen=Session.Balance.ManaRegen+after;break;
                case MetaStat.HealthRegen:Session.Player.Vitals.HealthRegen=after;break;
                case MetaStat.CorpseRadius:Session.Summoning.Radius=Session.Balance.CorpseRange+after;break;
            }
            Session.Player.Vitals.ApplyModifiers(previous,modifiers);Equipment.RefreshPassives();
            profile.UpgradeLevels[(int)stat]=level;profile.Save();Session.Refresh();
        }
        public void ApplyUpgrade(RunUpgradeDefinition upgrade)
        {Tell(Session.Run.Apply(upgrade,Session)?"Усиление: "+upgrade.Kind:"Это уникальное усиление уже получено.");}
        public void ResetRunUpgrades()
        {
            float health=Session.Run.MinionHealth;
            foreach(var unit in Session.Units)if(unit && unit.Team==Allegiance.Minion && unit.Vitals.Alive)unit.Vitals.ScaleHealth(1/health);
            Session.Run.Clear();Session.Refresh();Tell("Усиления забега сброшены.");
        }
        public void SetMinionModifiers(UnitDefinition definition,float health,float damage,float speed)
        {
            if(!Session.MinionProgression.TryGetValue(definition.Id,out var progression))
            {progression=new ProgressionState();Session.MinionProgression.Add(definition.Id,progression);}
            var previous=Copy(progression.Modifiers);
            progression.Modifiers.Health=Mathf.Clamp(health,.1f,10);progression.Modifiers.Damage=Mathf.Clamp(damage,.1f,10);progression.Modifiers.Speed=Mathf.Clamp(speed,.1f,5);
            foreach(var unit in Session.Units)if(unit && unit.Team==Allegiance.Minion && unit.Definition==definition && unit.Vitals.Alive)
                unit.Vitals.ApplyModifiers(previous,progression.Modifiers);
            Session.Refresh();
        }
        static StatModifiers Copy(StatModifiers value)=>new StatModifiers{Health=value.Health,Damage=value.Damage,Speed=value.Speed,Mana=value.Mana};
    }
}
