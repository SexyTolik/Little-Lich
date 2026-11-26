using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LittleLich.Reworked
{
    public enum ArenaPhase { Loadout, Intermission, Spawning, Combat, Defeated }

    [DefaultExecutionOrder(-100)]
    public sealed class ArenaSession : MonoBehaviour
    {
        public GameBalance Balance;
        public UnitActor Player;
        public UnitDefinition[] EnemyTypes, MinionTypes;
        public StaffDefinition[] ShopStaffs;
        public Transform[] SpawnPoints;
        public BoxCollider2D Gate;
        public Animator GateAnimator;
        public Vector2 BattleStart = new Vector2(0, -5);
        public Vector2 HealerPosition = new Vector2(-4,10), StaffShopPosition = new Vector2(4,10);
        public Sprite ArrowSprite;
        public AudioClip Music;
        public bool IsWeaponLab;

        public ArenaPhase Phase { get; private set; } = ArenaPhase.Loadout;
        public bool Paused { get; private set; }
        public bool CanAct => Phase != ArenaPhase.Loadout && Phase != ArenaPhase.Defeated && !Paused && !InventoryModal && (!Shadow || !Shadow.IsModal);
        public int Kills { get; private set; }
        public int BankedSouls { get; private set; }
        public string Message { get; private set; }
        public string NoticeKey { get; private set; }
        public object[] NoticeArguments { get; private set; }
        public Wallet Wallet { get; } = new Wallet();
        public List<UnitActor> Units { get; } = new List<UnitActor>();
        public ProgressionState PlayerProgression { get; } = new ProgressionState();
        public Dictionary<string, ProgressionState> MinionProgression { get; } = new Dictionary<string, ProgressionState>();
        public event Action Changed;
        public SummoningService Summoning { get; private set; }
        public WaveDirector Waves { get; private set; }
        public ArenaNavigation Navigation { get; private set; }
        public ArenaEffects Effects { get; private set; }
        public ArenaShop Shadow { get; private set; }
        public RoomDirector Rooms { get; private set; }
        public bool InventoryModal { get; set; }
        bool banked;
        public float CorpseRadiusBonus { get; private set; }
        public JuiceSettings Feedback => Balance && Balance.Feedback != null ? Balance.Feedback : JuiceSettings.Default;
        float hitStopUntil, nextHitStop;
        float resumeScale = 1;
        bool freezeOwned;
        int pendingHitStop, hitStopThroughFrame;

        void Start()
        {
            Time.timeScale = 1;
            Summoning = GetComponent<SummoningService>();
            Waves = GetComponent<WaveDirector>();
            Navigation = GetComponent<ArenaNavigation>();
            Effects = GetComponent<ArenaEffects>();
            if (!Effects) Effects = gameObject.AddComponent<ArenaEffects>();
            Effects.Initialize(this);
            if (Balance && !IsWeaponLab)
            {
                EnemyTypes = Balance.Enemies.Select(entry => entry.Unit).ToArray();
                MinionTypes = Balance.Minions.Select(entry => entry.Unit).ToArray();
                Shadow = GetComponent<ArenaShop>();
                Shadow.Initialize(this);
            }

            var profile = PlayerProfile.Load();
            ApplyMetaUpgrades(profile);
            Player.Initialize(this, null, Allegiance.Player, PlayerProgression);
            if (Balance && Balance.MetaUpgrades)
            {
                Player.Vitals.ManaRegen += MetaBonus(profile, MetaStat.ManaRegen);
                Player.Vitals.HealthRegen = MetaBonus(profile, MetaStat.HealthRegen);
            }
            Summoning.Initialize(this);
            Waves.Initialize(this);
            Navigation.Initialize();
            if (Music)
            {
                var audio = gameObject.AddComponent<AudioSource>();
                audio.clip = Music;
                audio.loop = true;
                audio.volume = .25f * AudioPreferences.Music;
                audio.Play();
            }

            if (Balance && !IsWeaponLab)
            {
                var equipment = Player.GetComponent<StaffEquipment>();
                equipment.Equip(profile.StartingWeapon(Balance), false);
                Player.Vitals.RestoreMana(Player.Vitals.MaxMana);
                Summoning.Select(0, profile.StartingMinion(Balance, 0));
                Summoning.Select(1, profile.StartingMinion(Balance, 1));
                if (Balance.Rooms != null && Balance.Rooms.Length > 0)
                {
                    Rooms = gameObject.AddComponent<RoomDirector>();
                    Rooms.Initialize(this);
                }
                Begin();
                Waves.StartWave();
            }
            Refresh();
        }

        public void Register(UnitActor unit)
        {
            if (Units.Contains(unit)) return;
            foreach (var other in Units)
                if (other && ((other.Team == Allegiance.Player && unit.Team == Allegiance.Minion) ||
                    (unit.Team == Allegiance.Player && other.Team == Allegiance.Minion)))
                    Physics2D.IgnoreCollision(unit.GetComponent<Collider2D>(), other.GetComponent<Collider2D>());
            Units.Add(unit);
        }

        public void Unregister(UnitActor unit) => Units.Remove(unit);

        public void Begin()
        {
            if (Phase == ArenaPhase.Loadout) SetPhase(ArenaPhase.Intermission);
        }

        public void SetPhase(ArenaPhase phase)
        {
            Phase = phase;
            if (Gate) Gate.enabled = phase == ArenaPhase.Combat || phase == ArenaPhase.Spawning;
            if (GateAnimator) GateAnimator.SetTrigger("Lever");
            Refresh();
        }

        public UnitActor Spawn(UnitDefinition definition, Vector2 position, Allegiance team)
        {
            var unit = Instantiate(definition.Prefab, position, Quaternion.identity).GetComponent<UnitActor>();
            ProgressionState progression = null;
            if (team == Allegiance.Minion && !MinionProgression.TryGetValue(definition.Id, out progression))
            {
                progression = new ProgressionState();
                MinionProgression.Add(definition.Id, progression);
            }
            unit.Initialize(this, definition, team, progression);
            return unit;
        }

        public void UnitDied(UnitActor unit)
        {
            if (Effects) Effects.Death(unit);
            if (Phase == ArenaPhase.Defeated) return;
            if (unit.Team == Allegiance.Minion && unit.Definition.Ability == UnitAbility.DeathExplosion)
            {
                Vector2 center = unit.transform.position;
                float radius = unit.Definition.AbilityRadius;
                Effects.Explosion(center, radius);
                for (int i = 0; i < Units.Count; i++)
                {
                    var enemy = Units[i];
                    if (!enemy || enemy.Team != Allegiance.Enemy ||
                        Vector2.Distance(center, enemy.transform.position) > radius) continue;
                    WeaponCombatRules.Deal(unit, enemy, unit.Definition.ExplosionDamage * unit.Progression.Modifiers.Damage,
                        triggerPassives: false, allowDeadSource: true);
                }
            }
            if (unit.Team == Allegiance.Player)
            {
                Paused = false;
                InventoryModal = false;
                if (Shadow) Shadow.LeaveRoom();
                Waves.StopAllCoroutines();
                BankSouls();
                SetPhase(ArenaPhase.Defeated);
                return;
            }

            if (unit.Team == Allegiance.Enemy)
            {
                Kills++;
                Wallet.Add(unit.SoulReward);
                if (unit.SoulReward > 0) Effects.Soul(unit.transform.position);
                PlayerProgression.AddExperience(1);
                var rewarded = new HashSet<ProgressionState>();
                foreach (var ally in Units)
                    if (ally && ally.Team == Allegiance.Minion && ally.Vitals.Alive && rewarded.Add(ally.Progression))
                        ally.Progression.AddExperience(1);
                Waves.EnemyDied();
            }
            Refresh();
        }

        void ApplyMetaUpgrades(PlayerProfile profile)
        {
            if (!Balance || IsWeaponLab || !Balance.MetaUpgrades) return;
            PlayerProgression.Modifiers.Damage = 1 + MetaBonus(profile, MetaStat.Damage);
            PlayerProgression.Modifiers.Health = 1 + MetaBonus(profile, MetaStat.Health);
            PlayerProgression.Modifiers.Mana = 1 + MetaBonus(profile, MetaStat.Mana);
            PlayerProgression.Modifiers.Speed = 1 + MetaBonus(profile, MetaStat.Speed);
            CorpseRadiusBonus = MetaBonus(profile, MetaStat.CorpseRadius);
        }

        float MetaBonus(PlayerProfile profile, MetaStat stat)
        {
            var upgrade = Balance.MetaUpgrades.Find(stat);
            return upgrade == null ? 0 : upgrade.Bonus(profile.UpgradeLevel(stat));
        }

        void BankSouls()
        {
            if (banked || !Balance || IsWeaponLab) return;
            banked = true;
            BankedSouls = Wallet.Coins;
            PlayerProfile.Load().Deposit(BankedSouls);
        }

        public void EndRun()
        {
            if (!Player || !Player.Vitals.Alive) return;
            Paused = false;
            InventoryModal = false;
            if (Shadow) Shadow.LeaveRoom();
            Player.Vitals.Kill();
            ApplyTimeScale();
        }

        public bool ConvertEnemy(UnitActor enemy)
        {
            if (!enemy || !enemy.Vitals.Alive || enemy.Team != Allegiance.Enemy ||
                !enemy.CanBeConverted || Summoning.Count >= Summoning.Capacity) return false;
            var ghoul = Array.Find(MinionTypes, x => x.Id == "GhoulData");
            if (!ghoul) return false;

            Vector2 position = enemy.transform.position;
            Unregister(enemy);
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
            Spawn(ghoul, position, Allegiance.Minion);
            Waves.EnemyDied();
            if (Effects) Effects.Summon(position);
            Refresh();
            return true;
        }

        public void TogglePause()
        {
            if (Phase == ArenaPhase.Defeated || Phase == ArenaPhase.Loadout || (Shadow && Shadow.IsModal)) return;
            Paused = !Paused;
            ApplyTimeScale();
            Refresh();
        }

        internal void RequestHitStop(int frames)
        {
            if (frames > 0 && CanAct && Time.unscaledTime >= nextHitStop)
                pendingHitStop = Mathf.Max(pendingHitStop, Mathf.Clamp(frames, 1, 3));
        }

        void LateUpdate()
        {
            if (pendingHitStop > 0)
            {
                if (!Paused && (!Shadow || !Shadow.IsModal))
                {
                    hitStopUntil = Time.unscaledTime + pendingHitStop / 60f;
                    hitStopThroughFrame = Time.frameCount + pendingHitStop;
                    nextHitStop = Time.unscaledTime + .14f;
                }
                pendingHitStop = 0;
            }
            ApplyTimeScale();
        }

        internal void ApplyTimeScale()
        {
            bool impact = Time.frameCount < hitStopThroughFrame && Time.unscaledTime < hitStopUntil;
            bool frozen = Paused || InventoryModal || (Shadow && Shadow.IsModal) || impact;
            if (frozen)
            {
                if (Time.timeScale > 0) resumeScale = Time.timeScale;
                freezeOwned = true;
                Time.timeScale = 0;
            }
            else if (freezeOwned)
            {
                freezeOwned = false;
                Time.timeScale = resumeScale;
            }
        }

        public void Notify(string message)
        {
            Message = message;
            NoticeKey = null;
            Refresh();
        }

        public void ShowNotice(string key, params object[] arguments)
        {
            NoticeKey = key;
            NoticeArguments = arguments;
            Refresh();
        }

        public void Refresh() => Changed?.Invoke();
        public void Restart() { Time.timeScale = 1; SceneManager.LoadScene(gameObject.scene.name); }
        public void Menu() { EndRun(); Time.timeScale = 1; SceneManager.LoadScene("ReworkedMenu"); }
        void OnDestroy() => Time.timeScale = 1;
    }
}
