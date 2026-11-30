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
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){ReplayTutorial=ReturningFromReplay=false;}
        public static void Replay(){ReplayTutorial=true;UnityEngine.SceneManagement.SceneManager.LoadScene("ReworkedArena");}
    }
}
