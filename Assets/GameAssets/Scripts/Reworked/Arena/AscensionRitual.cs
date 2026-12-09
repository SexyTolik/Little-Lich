using System.Linq;
using UnityEngine;
namespace LittleLich.Reworked
{
    public sealed class AscensionRitual:MonoBehaviour
    {
        ArenaSession session;
        public AscensionBalance Balance {get;private set;}
        public float Progress {get;private set;}
        public UnitActor Boss {get;private set;}
        public bool Completed {get;private set;}
        public bool Credits {get;private set;}
        public bool CanEarnSouls {get;private set;}
        public bool Inside=>Vector2.Distance(session.Player.transform.position,Balance.Centre)<=Balance.Radius;
        float spawnAt,celebrateAt;
        UnitDefinition bossDefinition;
        public void Initialize(ArenaSession owner)
        {
            session=owner;Balance=session.Balance.Ascension;CanEarnSouls=PlayerProfile.Load().Ascended;
            session.Waves.ResetProgress();session.Rooms.LoadRoom(Balance.Temple);session.Rooms.HideExit();
            session.SetPhase(ArenaPhase.Combat);spawnAt=Time.time+2;
            gameObject.AddComponent<AscensionRitualView>().Initialize(this,session);
        }
        void Update()
        {
            if(Completed)
            {
                float elapsed=Time.unscaledTime-celebrateAt;
                if(elapsed>=Balance.CelebrationSeconds){Credits=true;session.SetPhase(ArenaPhase.Ascended);}
                if(elapsed>=Balance.CelebrationSeconds+Balance.CreditsSeconds)session.FinishAscension();
                return;
            }
            if(!session.CanAct||!session.Player.Vitals.Alive)return;
            if(Boss)return;
            if(Inside)Progress=Mathf.Min(Balance.RitualSeconds,Progress+Time.deltaTime);
            if(Progress>=Balance.RitualSeconds){SpawnBoss();return;}
            int alive=session.Units.Count(x=>x&&x.Team==Allegiance.Enemy&&x.Vitals.Alive);
            if(Time.time<spawnAt||alive>=Balance.MaxAlive)return;
            spawnAt=Time.time+Balance.SpawnInterval*Mathf.Lerp(1,.6f,Progress/Balance.RitualSeconds);
            var candidates=session.Balance.Enemies.Where(x=>x.Unit&&x.FirstWave<=1+Mathf.FloorToInt(Progress/10)).ToArray();
            if(candidates.Length==0)return;var entry=candidates[Random.Range(0,candidates.Length)];
            var unit=session.Spawn(entry.Unit,SpawnPoint(),Allegiance.Enemy);unit.SoulReward=CanEarnSouls?entry.Souls:0;
        }
        Vector2 SpawnPoint()=>session.SpawnPoints[Random.Range(0,session.SpawnPoints.Length)].position;
        void SpawnBoss()
        {
            bossDefinition=Instantiate(Balance.Knight);bossDefinition.Health*=Balance.BossHealthMultiplier;bossDefinition.Damage*=Balance.BossDamageMultiplier;
            Boss=session.Spawn(bossDefinition,SpawnPoint(),Allegiance.Enemy);Boss.name="Crowned ritual guardian";
            Boss.CanBeConverted=Boss.CanBeAnnihilated=false;Boss.SoulReward=CanEarnSouls?10:0;
            Boss.gameObject.AddComponent<AscensionCrown>();Boss.Killed+=BossKilled;
            // End the endless phase, leaving the surviving escorts with their guardian.
            session.ShowNotice("ritual.guardian");
        }
        void BossKilled(UnitActor actor)
        {
            if(Completed)return;Completed=true;celebrateAt=Time.unscaledTime;
            session.Player.Vitals.Invulnerable=true;session.Player.Statuses.Clear();session.GrantAscension();
            session.Player.Vitals.Heal(session.Player.Vitals.MaxHealth);session.Player.Vitals.RestoreMana(session.Player.Vitals.MaxMana);
            foreach(var unit in session.Units.ToArray())
                if(unit&&unit.Team==Allegiance.Enemy&&unit!=actor){session.Unregister(unit);unit.gameObject.SetActive(false);Destroy(unit.gameObject);}
            foreach(var projectile in FindObjectsByType<CombatProjectile>(FindObjectsSortMode.None))Destroy(projectile.gameObject);
            session.ShowNotice("ritual.ascended");
        }
        void OnDestroy(){if(Boss)Boss.Killed-=BossKilled;if(bossDefinition)Destroy(bossDefinition);}
    }
}
