using System;
using UnityEngine;
namespace LittleLich.Reworked
{
    public enum TutorialGoal { MoveAndAttack, SummonFirst, SecondaryAttack, SummonSecond, InventoryAndWheel }
    [CreateAssetMenu(menuName="Little Lich/Tutorial sequence")]
    public sealed class TutorialSequence : ScriptableObject
    {
        [Serializable] public sealed class Lesson
        {
            public string Id;
            public ArenaRoom Room;
            public TutorialGoal Goal;
            public UnitDefinition[] Enemies;
            public int StartingSouls;
            public int Zombies, Skeletons;
        }
        public Lesson[] Lessons;
        public StaffDefinition StarterWeapon, TrialWeapon;
        public UnitDefinition Zombie,Skeleton;
        public float EnemyDamageMultiplier=.35f;
        public float MoveDistance=1.5f;
    }
    public static class RunLaunch
    {
        public static bool ReplayTutorial, ReturningFromReplay;
        static bool ritualPending;
        public static bool ConsumeRitual(){bool value=ritualPending;ritualPending=false;return value;}
        public static bool BeginRitual(GameBalance balance)
        {
            var profile=PlayerProfile.Load();
            if(ritualPending||!balance||!balance.Ascension||!balance.Ascension.Temple||!balance.Ascension.Knight||!profile.TutorialCompleted||profile.Souls<balance.Ascension.EntrySouls)return false;
            profile.Souls-=balance.Ascension.EntrySouls;profile.Save();ritualPending=true;ReplayTutorial=false;
            try{UnityEngine.SceneManagement.SceneManager.LoadScene("ReworkedArena");}
            catch{ritualPending=false;profile.Deposit(balance.Ascension.EntrySouls);throw;}
            return true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){ReplayTutorial=ReturningFromReplay=ritualPending=false;}
        public static void Replay(){ReplayTutorial=true;UnityEngine.SceneManagement.SceneManager.LoadScene("ReworkedArena");}
    }
}
