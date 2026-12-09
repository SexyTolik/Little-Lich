using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LittleLich.Reworked
{
    [Serializable]
    public sealed class PlayerProfile
    {
        const string Key = "LittleLich.Reworked.Profile";
        public const int CurrentVersion = 2;
        public int Version;
        public bool TutorialCompleted, MetaHelpSeen;
        public bool Ascended;
        public bool MetaHelpPending;
        public int TutorialRoom;
        public int Souls;
        public string Weapon, SlotOne, SlotTwo;
        public List<string> PurchasedWeapons = new List<string>();
        public List<string> PurchasedMinions = new List<string>();
        static readonly int StatCount = Enum.GetValues(typeof(MetaStat)).Length;
        public int[] UpgradeLevels = new int[StatCount];
        public static event Action ProgressReset;
        static object sandboxOwner;
        static PlayerProfile sandbox;
        internal static void BeginSandbox(object owner,PlayerProfile profile){sandboxOwner=owner;sandbox=profile;}
        internal static void EndSandbox(object owner){if(ReferenceEquals(owner,sandboxOwner)){sandboxOwner=null;sandbox=null;}}

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetEvents(){ProgressReset=null;sandboxOwner=null;sandbox=null;}

        public static void ResetProgress()
        {
            if(sandboxOwner!=null){sandbox=new PlayerProfile{Version=CurrentVersion,TutorialCompleted=true};ProgressReset?.Invoke();return;}
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
            ProgressReset?.Invoke();
        }

        public static PlayerProfile Load()
        {
            if(sandboxOwner!=null)return sandbox;
            var json = PlayerPrefs.GetString(Key);
            var profile = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<PlayerProfile>(json);
            profile ??= new PlayerProfile { Version = CurrentVersion };
            if (!string.IsNullOrEmpty(json) && profile.Version < CurrentVersion)
            {
                profile.TutorialCompleted = true;
                profile.TutorialRoom = 0;
            }
            profile.Version = CurrentVersion;
            profile.PurchasedWeapons ??= new List<string>();
            profile.PurchasedMinions ??= new List<string>();
            if (profile.UpgradeLevels == null || profile.UpgradeLevels.Length != StatCount)
            {
                var levels = new int[StatCount];
                if (profile.UpgradeLevels != null) Array.Copy(profile.UpgradeLevels, levels, Math.Min(StatCount, profile.UpgradeLevels.Length));
                profile.UpgradeLevels = levels;
            }
            return profile;
        }

        public int UpgradeLevel(MetaStat stat) => Mathf.Clamp(UpgradeLevels[(int)stat], 0, 10);

        public bool BuyUpgrade(MetaUpgradeBalance.Upgrade upgrade)
        {
            int level = UpgradeLevel(upgrade.Stat);
            if (level >= upgrade.MaxLevel || upgrade.Prices[level] < 0 || Souls < upgrade.Prices[level]) return false;
            Souls -= upgrade.Prices[level];
            UpgradeLevels[(int)upgrade.Stat] = level + 1;
            Save();
            return true;
        }

        public void Save()
        {
            Version = CurrentVersion;
            if(sandboxOwner!=null){sandbox=this;return;}
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public bool Owns(GameBalance balance, StaffDefinition weapon) =>
            weapon == balance.StarterWeapon || PurchasedWeapons.Contains(weapon.Id);

        public bool Owns(GameBalance balance, UnitDefinition unit) =>
            unit == balance.StarterMinion || PurchasedMinions.Contains(unit.Id);

        public StaffDefinition StartingWeapon(GameBalance balance) =>
            balance.Weapons.FirstOrDefault(weapon => weapon && weapon.Id == Weapon && Owns(balance, weapon))
            ?? balance.StarterWeapon;

        public UnitDefinition StartingMinion(GameBalance balance, int slot)
        {
            string id = slot == 0 ? SlotOne : SlotTwo;
            return balance.Minions.Select(entry => entry.Unit)
                .FirstOrDefault(unit => unit && unit.Id == id && Owns(balance, unit)) ?? balance.StarterMinion;
        }

        public void Deposit(int amount)
        {
            Souls = (int)Math.Min(int.MaxValue, (long)Souls + amount);
            Save();
        }

        public bool Buy(string id, int price, List<string> purchases)
        {
            if (purchases.Contains(id) || price < 0 || Souls < price) return false;
            Souls -= price;
            purchases.Add(id);
            Save();
            return true;
        }
    }
}
