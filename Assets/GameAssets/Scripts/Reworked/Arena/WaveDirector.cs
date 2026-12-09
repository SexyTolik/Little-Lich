using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class WaveDirector : MonoBehaviour
    {
        ArenaSession session;
        public int Wave { get; private set; }
        public int Alive { get; private set; }
        public int Pending { get; private set; }

        public void Initialize(ArenaSession value) => session = value;

        public void StartWave()
        {
            if (session.Phase != ArenaPhase.Intermission || session.Paused) return;

            var balance = session.Balance;
            int next = Wave + 1;
            if(balance.Encounters)
            {
                var lineup=balance.Encounters.Compose(next);
                if(lineup.Count>0&&session.SpawnPoints.Length>0)
                {
                    Wave=next;Pending=lineup.Count;Alive=0;
                    session.SetPhase(ArenaPhase.Spawning);session.ShowNotice("wave.started",Wave);
                    StartCoroutine(SpawnEncounter(lineup));return;
                }
            }
            var enemies = balance.Enemies.Where(entry => entry.Unit && entry.FirstWave <= next).ToArray();
            if (enemies.Length == 0 || session.SpawnPoints.Length == 0)
            {
                session.ShowNotice("wave.invalid");
                return;
            }

            int scalingWaves = Mathf.Max(0, next - balance.Enemies.Max(entry => entry.FirstWave));
            Wave = next;
            Pending = Mathf.Clamp(Mathf.CeilToInt(balance.FirstWaveSize + balance.EnemiesPerWave * (Wave - 1)), 1, balance.MaxWaveSize);
            Alive = 0;
            session.SetPhase(ArenaPhase.Spawning);
            session.ShowNotice("wave.started", Wave);
            var debut = enemies.Where(entry => entry.FirstWave == next).ToArray();
            StartCoroutine(SpawnWave(enemies, debut, scalingWaves));
        }

        IEnumerator SpawnEncounter(List<UnitDefinition> lineup)
        {
            var balance=session.Balance;var encounters=balance.Encounters;
            int scaling=Mathf.Max(0,Wave-8);
            while(lineup.Count>0)
            {
                int index=lineup.FindIndex(unit=>encounters.CanSpawn(unit,session));
                if(Alive>=encounters.MaxAlive||index<0){yield return null;continue;}
                var definition=lineup[index];lineup.RemoveAt(index);
                var entry=balance.Enemies.FirstOrDefault(x=>x.Unit==definition);
                var point=session.SpawnPoints[Random.Range(0,session.SpawnPoints.Length)].position;
                var unit=session.Spawn(definition,(Vector2)point+Random.insideUnitCircle*.25f,Allegiance.Enemy);
                unit.Vitals.Initialize(definition.Health*Mathf.Min(encounters.MaxHealthMultiplier,1+scaling*encounters.HealthGrowth));
                unit.WaveDamage=1+scaling*encounters.DamageGrowth;unit.SoulReward=entry==null?1:entry.Souls;
                Alive++;Pending=lineup.Count;session.Refresh();
                if(Pending>0)yield return new WaitForSeconds(balance.SpawnInterval);
            }
            session.SetPhase(ArenaPhase.Combat);CheckComplete();
        }
        public void ResetProgress(){StopAllCoroutines();Wave=Alive=Pending=0;}
        public void StartTestWave(int number)
        {
            if(!session.IsContentLab)return;
            ResetProgress();Wave=Mathf.Max(0,number-1);session.SetPhase(ArenaPhase.Intermission);StartWave();
        }

        IEnumerator SpawnWave(GameBalance.EnemyEntry[] enemies, GameBalance.EnemyEntry[] debut, int scalingWaves)
        {
            var balance = session.Balance;
            var interval = new WaitForSeconds(balance.SpawnInterval);
            int spawned = 0;
            while (Pending > 0)
            {
                if (Alive >= balance.MaxEnemiesAlive)
                {
                    yield return null;
                    continue;
                }

                var point = session.SpawnPoints[Random.Range(0, session.SpawnPoints.Length)].position;
                var entry = spawned < debut.Length ? debut[spawned] : enemies[Random.Range(0, enemies.Length)];
                spawned++;
                var enemy = session.Spawn(entry.Unit, (Vector2)point + Random.insideUnitCircle * .35f, Allegiance.Enemy);
                enemy.Vitals.Initialize(entry.Unit.Health * (1 + scalingWaves * balance.HealthGrowth));
                enemy.WaveDamage = 1 + scalingWaves * balance.DamageGrowth;
                enemy.SoulReward = entry.Souls;
                Alive++;
                Pending--;
                session.Refresh();
                if (Pending > 0) yield return interval;
            }
            session.SetPhase(ArenaPhase.Combat);
            CheckComplete();
        }

        public void EnemyDied()
        {
            Alive = Mathf.Max(0, Alive - 1);
            CheckComplete();
        }

        public void RegisterRoomEnemy(){Alive++;session.Refresh();}
        public void RecheckCompletion()=>CheckComplete();
        void CheckComplete()
        {
            if(session.Ritual)return;
            if (Pending == 0 && Alive == 0 && session.Phase == ArenaPhase.Combat &&
                (!session.Rooms||!session.Rooms.Current.Environment||!session.Rooms.Current.Environment.BlocksExit))
            {
                if (session.Rooms) session.Rooms.Cleared();
                else session.Shadow.Arrive();
            }
        }
    }
}
