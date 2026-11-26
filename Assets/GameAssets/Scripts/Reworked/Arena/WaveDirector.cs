using System.Collections;
using System.Linq;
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

        void CheckComplete()
        {
            if (Pending == 0 && Alive == 0 && session.Phase == ArenaPhase.Combat)
            {
                if (session.Rooms) session.Rooms.Cleared();
                else session.Shadow.Arrive();
            }
        }
    }
}
