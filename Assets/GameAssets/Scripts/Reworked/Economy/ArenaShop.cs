using System;
using System.Collections;
using PrimeTween;
using System.Collections.Generic;
using UnityEngine;

namespace LittleLich.Reworked
{
    public sealed class ArenaShop : MonoBehaviour
    {
        public enum Stage { Hidden, Available, Open, Spinning, ChoosingSlot }

        public readonly struct Reward
        {
            public readonly StaffDefinition Weapon;
            public readonly UnitDefinition Minion;
            public Reward(StaffDefinition weapon) { Weapon = weapon; Minion = null; }
            public Reward(UnitDefinition minion) { Weapon = null; Minion = minion; }
        }

        public Transform Merchant;
        public Stage State { get; private set; }
        public IReadOnlyList<Reward> Sectors => sectors;
        public int Winner { get; private set; } = -1;
        public float Rotation { get; private set; }
        Tween spinMotion;
        public int Price => (int)Math.Min(int.MaxValue, session.Balance.SpinPrice +
            (long)(session.Waves.Wave - 1) * session.Balance.SpinPricePerWave);
        public bool IsModal => State >= Stage.Open;
        public bool InRange => State == Stage.Available && !session.Paused && !session.InventoryModal &&
            Vector2.Distance(session.Player.transform.position, Merchant.position) <= session.Balance.InteractDistance;

        readonly List<Reward> sectors = new List<Reward>(4);
        ArenaSession session;

        public void Initialize(ArenaSession arena)
        {
            session = arena;
            Merchant.gameObject.SetActive(false);
        }

        public void Arrive()
        {
            State = Stage.Available;
            sectors.Clear();
            Rotation = 0;
            Winner = -1;
            Merchant.gameObject.SetActive(true);
            session.SetPhase(ArenaPhase.Intermission);
            session.ShowNotice("shadow.arrived");
        }

        public bool Open()
        {
            if (!InRange) return false;
            sectors.Clear();
            var equipment = session.Player.GetComponent<StaffEquipment>();
            var pool = new List<Reward>();
            foreach (var weapon in session.Balance.Weapons)
                if (weapon && weapon != equipment.Current) pool.Add(new Reward(weapon));
            foreach (var entry in session.Balance.Minions)
                if (entry.Unit && Array.IndexOf(session.Summoning.Slots, entry.Unit) < 0) pool.Add(new Reward(entry.Unit));

            var options = new List<Reward>(pool);
            while (sectors.Count < 4 && pool.Count > 0)
            {
                if (options.Count == 0) options.AddRange(pool);
                int i = UnityEngine.Random.Range(0, options.Count);
                sectors.Add(options[i]);
                options.RemoveAt(i);
            }
            State = Stage.Open;
            session.ApplyTimeScale();
            session.Refresh();
            return true;
        }

        public void Spin()
        {
            if (State != Stage.Open || sectors.Count != 4 || !session.Wallet.Spend(Price)) return;
            State = Stage.Spinning;
            Winner = UnityEngine.Random.Range(0, 4);
            session.Refresh();
            StartCoroutine(Animate());
        }

        IEnumerator Animate()
        {
            float duration = Mathf.Max(.1f, session.Balance.SpinSeconds);
            float target = -(360 * 3 + Winner * 90);
            spinMotion = Tween.Custom(this, 0f, target, duration, (shop, angle) => shop.Rotation = angle,
                Ease.OutCubic, useUnscaledTime: true);
            while (spinMotion.isAlive) yield return null;
            Rotation = target;
            session.Effects.Play(JuiceSound.Pickup, .55f);
            yield return new WaitForSecondsRealtime(.45f);
            if (!session.Player.Vitals.Alive) yield break;
            Merchant.gameObject.SetActive(false);

            var reward = sectors[Winner];
            if (reward.Minion)
            {
                State = Stage.ChoosingSlot;
                session.Refresh();
                yield break;
            }
            if (reward.Weapon)
            {
                Continue();
                session.Player.GetComponent<StaffEquipment>().ReceiveReward(reward.Weapon);
                yield break;
            }
            Continue();
        }

        public void Skip()
        {
            if (State != Stage.Open) return;
            State = Stage.Available;
            session.ApplyTimeScale();
            session.Refresh();
        }

        public void ChooseSlot(int slot)
        {
            if (State != Stage.ChoosingSlot || slot < -1 || slot > 1) return;
            if (slot >= 0) session.Summoning.EquipReward(slot, sectors[Winner].Minion);
            Continue();
        }

        void Continue()
        {
            State = Stage.Hidden;
            Merchant.gameObject.SetActive(false);
            session.ApplyTimeScale();
            session.Refresh();
        }

        public void LeaveRoom()
        {
            StopAllCoroutines();
            if (spinMotion.isAlive) spinMotion.Stop();
            State = Stage.Hidden;
            sectors.Clear();
            Merchant.gameObject.SetActive(false);
            session.ApplyTimeScale();
        }

        void OnDestroy()
        {
            if (spinMotion.isAlive) spinMotion.Stop();
        }
    }
}
