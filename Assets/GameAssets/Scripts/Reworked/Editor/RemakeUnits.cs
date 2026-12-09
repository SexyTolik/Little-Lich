using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LittleLich.Reworked.Editor
{
    public static class RemakeUnits
    {
        const string Root = ReworkArenaBuilder.Root;
        const string Atlas = "Assets/GameAssets/Reworked/GFX/Sprites/Characters/NPCSheet(0.09)-Sheet.png";
        const string LegacyDeath = "Assets/GameAssets/GFX/Animations/Mobs/DeathAnim.anim";
        const string RootDeath = Root + "/Units/RootDeath.anim";

        [MenuItem("Little Lich/Reworked/Update unit death animations")]
        public static void UpdateDeathAnimations()
        {
            foreach (var id in new[] { "MageBlu", "MageRed", "CoolArcher", "Boomer", "CoolerSceleton", "T700" })
            {
                var unit = AssetDatabase.LoadAssetAtPath<UnitDefinition>(Root + "/Units/" + id + ".asset");
                if (!unit) throw new InvalidOperationException("Missing unit " + id);
                ConfigureDirectionalAnimations(unit, Root + "/Units/" + id + ".controller");
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Little Lich/Reworked/Install additional units")]
        public static void Install()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(Root + "/Balance/GameBalance.asset");
            if (!balance) throw new InvalidOperationException("Create GameBalance first.");

            var blue = Unit("MageBlu", "Blue Mage", UnitAbility.Fireball, 25, 2.8f, 6, 8, 2.1f, unit =>
            {
                unit.RetreatDistance = 2.7f;
                unit.AbilitySpeed = 7;
                unit.AbilityRadius = .8f;
            });
            var red = Unit("MageRed", "Red Mage", UnitAbility.ChainLightning, 38, 2, 6, 13, 3, unit =>
            {
                unit.ChargeSeconds = 2.25f;
                unit.AbilityRadius = 3.3f;
            });
            var archer = Unit("CoolArcher", "Elite Archer", UnitAbility.ArrowVolley, 32, 2.4f, 6.3f, 7, 1.9f);

            var boomer = Unit("Boomer", "Boomer", UnitAbility.DeathExplosion, 10, 1.65f, .85f, 3, 1.3f, unit =>
            {
                unit.AbilityRadius = 2.25f;
                unit.ExplosionDamage = 25;
            });
            var skeleton = Unit("CoolerSceleton", "Skeleton Archer", UnitAbility.None, 24, 2.35f, 5.6f, 8, 1.55f);
            var robot = Unit("T700", "T700", UnitAbility.Lunge, 145, 1.95f, 3.5f, 22, 2.9f, unit =>
            {
                unit.ChargeSeconds = 1.1f;
                unit.AbilitySpeed = 11;
                unit.AbilityRadius = .65f;
            });

            RegisterEnemy(balance, blue, 6, 4);
            RegisterEnemy(balance, archer, 7, 4);
            RegisterEnemy(balance, red, 8, 5);
            RegisterMinion(balance, boomer, 45, 24, 1, 6);
            RegisterMinion(balance, skeleton, 65, 34, 2, 7);
            RegisterMinion(balance, robot, 110, 48, 3, 12);
            EditorUtility.SetDirty(balance);
            AssetDatabase.SaveAssets();
            ReworkVerification.Run();
        }

        static UnitDefinition Unit(string id, string displayName, UnitAbility ability, float health, float speed,
            float range, float damage, float delay, Action<UnitDefinition> configure = null)
        {
            string path = Root + "/Units/" + id;
            var existing = AssetDatabase.LoadAssetAtPath<UnitDefinition>(path + ".asset");
            if (existing)
            {
                ConfigureDirectionalAnimations(existing, path + ".controller");
                return existing;
            }

            var sprites = AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>()
                .Where(sprite => sprite.name.StartsWith(id + "_", StringComparison.Ordinal))
                .ToDictionary(sprite => sprite.name.Substring(id.Length + 1));
            var front = sprites["f1"];
            var controller = CreateController(path + ".controller", sprites);

            var root = new GameObject(id, typeof(SpriteRenderer), typeof(Animator), typeof(CircleCollider2D),
                typeof(UnitActor), typeof(UnitBrain));
            try
            {
                var actor = root.GetComponent<UnitActor>();
                actor.Graphics = root.GetComponent<SpriteRenderer>();
                actor.Graphics.sprite = front;
                actor.Animator = root.GetComponent<Animator>();
                actor.Animator.runtimeAnimatorController = controller;
                if (ability == UnitAbility.ArrowVolley || id == "CoolerSceleton")
                {
                    var archer = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Units/ArcherData.prefab").GetComponent<UnitActor>();
                    var bow = new GameObject("Bow", typeof(SpriteRenderer));
                    bow.transform.SetParent(root.transform, false);
                    actor.HeldWeapon = bow.GetComponent<SpriteRenderer>();
                    actor.HeldWeapon.sprite = archer.HeldWeapon.sprite;
                }
                root.GetComponent<CircleCollider2D>().radius = .23f;
                var body = root.GetComponent<Rigidbody2D>();
                body.gravityScale = 0;
                body.constraints = RigidbodyConstraints2D.FreezeRotation;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                var unit = ScriptableObject.CreateInstance<UnitDefinition>();
                unit.Id = id;
                unit.DisplayName = displayName;
                unit.Ability = ability;
                unit.Health = health;
                unit.Speed = speed;
                unit.Range = range;
                unit.Vision = Mathf.Max(8, range + 2);
                unit.Damage = damage;
                unit.AttackDelay = delay;
                unit.Ranged = id == "CoolerSceleton";
                unit.Icon = sprites.TryGetValue("ebalo", out var portrait) ? portrait : front;
                configure?.Invoke(unit);
                unit.Prefab = PrefabUtility.SaveAsPrefabAsset(root, path + ".prefab");
                ConfigureDirectionalAnimations(unit, path + ".controller");
                AssetDatabase.CreateAsset(unit, path + ".asset");
                return unit;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static void ConfigureDirectionalAnimations(UnitDefinition unit, string controllerPath)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller) throw new InvalidOperationException("Missing animator for " + unit.Id);
            EnsureDeathState(controller);

            foreach (var state in controller.layers[0].stateMachine.states)
            {
                if (!(state.state.motion is BlendTree tree)) continue;
                var children = tree.children;
                int left = Array.FindIndex(children, child => child.position == Vector2.left);
                int right = Array.FindIndex(children, child => child.position == Vector2.right);
                if (left < 0 || right < 0 || children[left].motion == children[right].motion) continue;
                children[left].motion = children[right].motion;
                tree.children = children;
                EditorUtility.SetDirty(tree);
            }

            unit.MirrorLeftFacing = true;
            unit.DeathGhostAnimation = AssetDatabase.LoadAllAssetsAtPath(controllerPath)
                .OfType<AnimationClip>().Single(clip => clip.name == "Move g");
            EditorUtility.SetDirty(unit);
        }

        static AnimatorController CreateController(string path, System.Collections.Generic.Dictionary<string, Sprite> sprites)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing)
            {
                EnsureDeathState(existing);
                return existing;
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Horizontal", AnimatorControllerParameterType.Float);
            controller.AddParameter("Vertical", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            var idle = machine.AddState("Idle");
            var move = machine.AddState("Move");
            machine.defaultState = idle;
            idle.motion = DirectionalTree("Idle", 1);
            move.motion = DirectionalTree("Move", 4);
            Connect(idle, move, AnimatorConditionMode.If);
            Connect(move, idle, AnimatorConditionMode.IfNot);
            EnsureDeathState(controller);
            return controller;

            BlendTree DirectionalTree(string name, int frameCount)
            {
                var tree = new BlendTree
                {
                    name = name, blendType = BlendTreeType.SimpleDirectional2D,
                    blendParameter = "Horizontal", blendParameterY = "Vertical"
                };
                AssetDatabase.AddObjectToAsset(tree, controller);
                AddMotion("f", Vector2.down);
                AddMotion("r", Vector2.right);
                AddMotion("b", Vector2.up);
                AddMotion("g", Vector2.left);
                return tree;

                void AddMotion(string direction, Vector2 point)
                {
                    const int fps = 8;
                    var clip = new AnimationClip { name = name + " " + direction, frameRate = fps };
                    var frames = Enumerable.Range(1, frameCount).Select(frame => new ObjectReferenceKeyframe
                    {
                        time = (frame - 1f) / fps, value = sprites[direction + frame]
                    }).Append(new ObjectReferenceKeyframe { time = (float)frameCount / fps, value = sprites[direction + "1"] }).ToArray();
                    AnimationUtility.SetObjectReferenceCurve(clip,
                        EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), frames);
                    var settings = AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime = true;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);
                    AssetDatabase.AddObjectToAsset(clip, controller);
                    tree.AddChild(clip, point);
                }
            }
        }

        static void EnsureDeathState(AnimatorController controller)
        {
            var machine = controller.layers[0].stateMachine;
            if (machine.states.Any(child => child.state.name == "Death")) return;
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RootDeath);
            if (!clip)
            {
                var original = AssetDatabase.LoadAssetAtPath<AnimationClip>(LegacyDeath);
                if (!original) throw new InvalidOperationException("Missing shared death animation.");
                clip = new AnimationClip { name = "RootDeath", frameRate = original.frameRate };
                foreach (var binding in AnimationUtility.GetCurveBindings(original))
                {
                    if (binding.path != "Grafon" || binding.type != typeof(SpriteRenderer)) continue;
                    var rootBinding = binding;
                    rootBinding.path = "";
                    AnimationUtility.SetEditorCurve(clip, rootBinding, AnimationUtility.GetEditorCurve(original, binding));
                }
                foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(original))
                {
                    if (binding.path != "Grafon" || binding.type != typeof(SpriteRenderer)) continue;
                    var rootBinding = binding;
                    rootBinding.path = "";
                    AnimationUtility.SetObjectReferenceCurve(clip, rootBinding,
                        AnimationUtility.GetObjectReferenceCurve(original, binding));
                }
                AssetDatabase.CreateAsset(clip, RootDeath);
            }
            if (!controller.parameters.Any(parameter => parameter.name == "Death"))
                controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);
            var death = machine.AddState("Death");
            death.motion = clip;
            var transition = machine.AddAnyStateTransition(death);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = 0;
            transition.canTransitionToSelf = false;
            transition.AddCondition(AnimatorConditionMode.If, 0, "Death");
            EditorUtility.SetDirty(controller);
        }

        static void Connect(AnimatorState from, AnimatorState to, AnimatorConditionMode condition)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0;
            transition.AddCondition(condition, 0, "IsMoving");
        }

        static void RegisterEnemy(GameBalance balance, UnitDefinition unit, int wave, int souls)
        {
            if (balance.Enemies.Any(entry => entry.Unit == unit)) return;
            balance.Enemies = balance.Enemies.Append(new GameBalance.EnemyEntry { Unit = unit, FirstWave = wave, Souls = souls }).ToArray();
            EditorUtility.SetDirty(unit);
        }

        static void RegisterMinion(GameBalance balance, UnitDefinition unit, int price, float mana, int corpses, float cooldown)
        {
            if (balance.Minions.Any(entry => entry.Unit == unit)) return;
            unit.ManaCost = mana;
            unit.CorpseCost = corpses;
            unit.SummonCooldown = cooldown;
            balance.Minions = balance.Minions.Append(new GameBalance.MinionEntry { Unit = unit, Price = price }).ToArray();
            EditorUtility.SetDirty(unit);
        }
    }
}
