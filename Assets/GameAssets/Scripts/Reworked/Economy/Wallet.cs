using System;
namespace LittleLich.Reworked
{
    public sealed class Wallet
    {
        public int Coins { get; private set; }
        public int Earned { get; private set; }
        public event Action Changed;
        public void Add(int amount) { if (amount <= 0) return; Coins += amount; Earned += amount; Changed?.Invoke(); }
        public bool Spend(int amount) { if (amount < 0 || Coins < amount) return false; Coins -= amount; Changed?.Invoke(); return true; }
        public void RestoreCheckpoint(int coins) { Coins=Math.Max(0,coins);Earned=Coins;Changed?.Invoke(); }
    }
}
