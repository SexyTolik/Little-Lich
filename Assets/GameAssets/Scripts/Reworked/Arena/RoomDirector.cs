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
        public RoomVisualSorting VisualSorting {get;private set;}

        public void Initialize(ArenaSession owner)
        {
            session = owner;
            var portal = new GameObject("Room Portal");
            portal.transform.SetParent(transform, false);
            Portal = portal.AddComponent<RoomPortal>();
            Portal.Initialize(this, session);
            if(session.Balance.WheelRewards)
            {
                var beacon=portal.AddComponent<InteractionBeacon>();beacon.Icon=session.Balance.WheelRewards.PortalIcon;beacon.LabelKey="beacon.portal";beacon.Tint=new Color(.8f,.5f,1);
            }
            Portal.gameObject.SetActive(false);
            LoadRoom();
        }

        public void Cleared()
        {
            if(session.Ritual)return;
            ShowExit(!session.IsContentLab);
        }
        public void ShowExit(bool rewards)
        {
            Portal.transform.position = Current.PortalPoint.position;
            Portal.gameObject.SetActive(true);
            WeaponVfx.Burst(session.Effects.Root,"rune",Portal.transform.position,1.2f,new Color(.8f,.5f,1));
            session.SetPhase(ArenaPhase.Intermission);
            if(rewards)session.Shadow.Arrive();
        }

        public void EnterPortal()
        {
            if (!session.CanAct || session.Phase != ArenaPhase.Intermission || !Portal.gameObject.activeSelf) return;
            if(session.Training){session.Tutorial.EnterPortal();return;}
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

        public void LoadRoom(ArenaRoom requested = null)
        {
            if (Current)
            {
                Current.gameObject.SetActive(false);
                pool[activePrefab].Push(Current);
            }
            var previous=activePrefab;
            var rooms = session.Balance.Rooms.Where(x=>x&&(!session.Balance.Ascension||x!=session.Balance.Ascension.Temple)).ToArray();
            var eligible=rooms.Where(x=>x&&(!x.Environment||x.Environment.Balance.FirstRoom<=session.Waves.Wave+1)).ToArray();
            if(eligible.Length==0)eligible=new[]{rooms.OrderBy(x=>x.Environment?x.Environment.Balance.FirstRoom:1).First()};
            var choices=eligible.Where(x=>x!=previous).ToArray();if(choices.Length==0)choices=eligible;
            float total=choices.Sum(x=>x.Environment?x.Environment.Balance.Weight:1),roll=Random.value*total;
            activePrefab=choices[choices.Length-1];foreach(var choice in choices){roll-=choice.Environment?choice.Environment.Balance.Weight:1;if(roll<=0){activePrefab=choice;break;}}
            if(requested)activePrefab=requested;
            if (!pool.TryGetValue(activePrefab, out var available))
            {
                available = new Stack<ArenaRoom>();
                pool.Add(activePrefab, available);
            }
            Current = available.Count > 0 ? available.Pop() : Instantiate(activePrefab, transform);
            Current.gameObject.SetActive(true);
            VisualSorting=Current.GetComponent<RoomVisualSorting>();
            var camera=Camera.main?Camera.main.GetComponent<ArenaCamera>():null;
            if(camera)camera.SetDepthSorting(VisualSorting);
            foreach(var unit in session.Units)if(unit&&unit.VisualSorting)unit.VisualSorting.SetActive(VisualSorting);
            Portal.ConfigureSorting();
            if(Current.Environment)Current.Environment.Initialize(session);
            session.SpawnPoints = Current.EnemyEntries;
            session.Navigation.Obstacles = Current.Obstacles;
            session.Navigation.Gate = null;
            Physics2D.SyncTransforms();
            session.Navigation.Initialize();
            Vector2 arrival = Current.Arrival.position;
            int index = 0;
            var formation=new List<Vector2>();
            foreach (var unit in session.Units)
            {
                if (!unit || !unit.Vitals.Alive || unit.Team == Allegiance.Enemy) continue;
                unit.Move(Vector2.zero);
                if (unit.TryGetComponent<UnitBrain>(out var brain)) brain.ResetForRoom();
                unit.Body.linearVelocity = Vector2.zero;
                var point=arrival;
                if(unit.Team!=Allegiance.Player)
                {
                    var preferred=arrival+new Vector2((index++ % 3-1)*.65f,1+index/3*.6f);
                    point=session.Navigation.FormationPosition(preferred,arrival,formation);formation.Add(point);
                }
                unit.Body.position = point;
                unit.transform.position = unit.Body.position;
            }
            Physics2D.SyncTransforms();
        }
        public void HideExit(){if(Portal)Portal.gameObject.SetActive(false);}
    }
}
