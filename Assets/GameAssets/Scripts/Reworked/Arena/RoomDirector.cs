using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class RoomDirector : MonoBehaviour
    {
        readonly Dictionary<ArenaRoom, Stack<ArenaRoom>> pool = new();
        ArenaSession session;
        ArenaRoom activePrefab;
        public ArenaRoom Current { get; private set; }
        public RoomPortal Portal { get; private set; }

        public void Initialize(ArenaSession owner)
        {
            session = owner;
            var portal = new GameObject("Room Portal");
            portal.transform.SetParent(transform, false);
            Portal = portal.AddComponent<RoomPortal>();
            Portal.Initialize(this, session);
            Portal.gameObject.SetActive(false);
            LoadRoom();
        }

        public void Cleared()
        {
            Portal.transform.position = Current.PortalPoint.position;
            Portal.gameObject.SetActive(true);
            session.Shadow.Arrive();
        }

        public void EnterPortal()
        {
            if (!session.CanAct || session.Phase != ArenaPhase.Intermission || !Portal.gameObject.activeSelf) return;
            Portal.gameObject.SetActive(false);
            session.Shadow.LeaveRoom();
            foreach (var unit in session.Units.ToArray())
            {
                if (!unit || unit.Team == Allegiance.Player || (unit.Team == Allegiance.Minion && unit.Vitals.Alive)) continue;
                session.Unregister(unit);
                unit.gameObject.SetActive(false);
                Destroy(unit.gameObject);
            }
            foreach (var drop in FindObjectsByType<StaffPickup>(FindObjectsSortMode.None))
            {
                drop.gameObject.SetActive(false);
                Destroy(drop.gameObject);
            }
            foreach (var projectile in FindObjectsByType<WeaponProjectile>(FindObjectsSortMode.None)) Destroy(projectile.gameObject);
            foreach (var projectile in FindObjectsByType<CombatProjectile>(FindObjectsSortMode.None)) Destroy(projectile.gameObject);
            foreach (var rune in FindObjectsByType<ConversionRune>(FindObjectsSortMode.None)) Destroy(rune.gameObject);
            session.Player.GetComponent<StaffEquipment>().CancelAttacks();
            session.Effects.ClearRoom();
            LoadRoom();
            session.Waves.StartWave();
            session.Player.Vitals.RestoreMana(session.Player.Vitals.MaxMana);
            session.Refresh();
        }

        void LoadRoom()
        {
            if (Current)
            {
                Current.gameObject.SetActive(false);
                pool[activePrefab].Push(Current);
            }
            var rooms = session.Balance.Rooms;
            activePrefab = rooms[Random.Range(0, rooms.Length)];
            if (!pool.TryGetValue(activePrefab, out var available))
            {
                available = new Stack<ArenaRoom>();
                pool.Add(activePrefab, available);
            }
            Current = available.Count > 0 ? available.Pop() : Instantiate(activePrefab, transform);
            Current.gameObject.SetActive(true);
            session.SpawnPoints = Current.EnemyEntries;
            session.Navigation.Obstacles = Current.Obstacles;
            session.Navigation.Gate = null;
            Physics2D.SyncTransforms();
            session.Navigation.Initialize();
            session.Shadow.Merchant.position = Current.MerchantPoint.position;
            Vector2 arrival = Current.Arrival.position;
            int index = 0;
            foreach (var unit in session.Units)
            {
                if (!unit || !unit.Vitals.Alive || unit.Team == Allegiance.Enemy) continue;
                unit.Move(Vector2.zero);
                if (unit.TryGetComponent<UnitBrain>(out var brain)) brain.ResetForRoom();
                unit.Body.linearVelocity = Vector2.zero;
                unit.Body.position = arrival + (unit.Team == Allegiance.Player ? Vector2.zero :
                    new Vector2((index++ % 3 - 1) * .65f, 1 + index / 3 * .6f));
                unit.transform.position = unit.Body.position;
            }
            Physics2D.SyncTransforms();
        }
    }
}
