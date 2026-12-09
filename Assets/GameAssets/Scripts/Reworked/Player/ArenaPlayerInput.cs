using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace LittleLich.Reworked
{
    public sealed class ArenaPlayerInput : MonoBehaviour
    {
        public InputActionAsset Bindings;
        public Vector2 TouchMove;
        public bool UsingTouch { get; private set; }
        public bool TouchPrimaryHeld { get; set; }

        InputActionAsset actions;
        InputAction move, melee, spell, summon1, summon2;
        UnitActor actor;
        StaffEquipment equipment;
        Camera view;
        WeaponInventoryView inventory;

        void OnEnable()
        {
            actions = Instantiate(Bindings);
            move = actions.FindAction("Player/Move", true);
            melee = actions.FindAction("Player/PrimaryAttak", true);
            spell = actions.FindAction("Player/SecondaryAttak", true);
            summon1 = actions.FindAction("Player/CastSpel1", true);
            summon2 = actions.FindAction("Player/CastSpel2", true);
            actions.FindActionMap("Player").Enable();
        }

        void Start()
        {
            actor = GetComponent<UnitActor>();
            equipment = GetComponent<StaffEquipment>();
            view = Camera.main;
            UsingTouch = PlatformInputMode.TouchByDefault;
            inventory = FindFirstObjectByType<WeaponInventoryView>();
        }

        void Update()
        {
            if (!actor || !actor.Session) return;
            if (Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true) UsingTouch = true;
            if (Keyboard.current?.anyKey.wasPressedThisFrame == true || Mouse.current?.rightButton.wasPressedThisFrame == true ||
                Mouse.current?.leftButton.wasPressedThisFrame == true || Mouse.current?.delta.ReadValue().sqrMagnitude > 1 ||
                Gamepad.current?.rightStick.ReadValue().sqrMagnitude > .1f)
                UsingTouch = false;

            var session = actor.Session;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.startButton.wasPressedThisFrame == true)
            {
                if (inventory && inventory.IsOpen) { inventory.ClosePanel(); return; }
                if (equipment.HasPendingWeapon) { equipment.ReplaceSlot(-1); return; }
                session.TogglePause();
            }
            if (!session.CanAct || actor.IsStaggered)
            {
                actor.Move(Vector2.zero);
                TouchPrimaryHeld = false;
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) equipment.SelectSlot(0);
                else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) equipment.SelectSlot(1);
                else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) equipment.SelectSlot(2);
            }

            actor.Move(UsingTouch ? TouchMove : move.ReadValue<Vector2>());
            if (Time.deltaTime > 0 && actor.Body.linearVelocity.sqrMagnitude > .4f && actor.Motion.sqrMagnitude > .1f)
                session.Effects.Footstep(transform.position, actor.Motion);
            if (UsingTouch)
            {
                AimAtEnemy();
                if (TouchPrimaryHeld) equipment.Melee();
            }
            else
            {
                if (Gamepad.current != null && Gamepad.current.rightStick.ReadValue().sqrMagnitude > .1f)
                    actor.Aim(Gamepad.current.rightStick.ReadValue());
                else if (Mouse.current != null)
                {
                    var point = view.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                    actor.Aim(point - transform.position);
                }

                bool overUi = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
                if (!overUi && melee.IsPressed()) equipment.Melee();
                if (!overUi && spell.WasPressedThisFrame()) equipment.Cast();
            }

            if (summon1.WasPressedThisFrame()) session.Summoning.Summon(0);
            if (summon2.WasPressedThisFrame()) session.Summoning.Summon(1);
            if (Keyboard.current?.fKey.wasPressedThisFrame == true || Gamepad.current?.buttonWest.wasPressedThisFrame == true)
                Interact();
        }

        void AimAtEnemy()
        {
            UnitActor nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var unit in actor.Session.Units)
            {
                if (!unit || unit.Team != Allegiance.Enemy || !unit.Vitals.Alive) continue;
                float candidate = (unit.transform.position - transform.position).sqrMagnitude;
                if (candidate >= distance) continue;
                nearest = unit;
                distance = candidate;
            }
            if (nearest) actor.Aim(nearest.transform.position - transform.position);
        }

        public void TouchCast()
        {
            AimAtEnemy();
            equipment.Cast();
        }

        public void Interact()
        {
            if (!actor.Session.CanAct) return;
            var portal=actor.Session.Rooms?actor.Session.Rooms.Portal:null;
            if(portal&&portal.InRange){portal.Interact();return;}
            PickUpNearest();
        }

        public void PickUpNearest()
        {
            if (!actor.Session.CanAct) return;
            StaffPickup nearest = null;
            float distance = 1.4f * 1.4f;
            foreach (var pickup in FindObjectsByType<StaffPickup>(FindObjectsSortMode.None))
            {
                float candidate = (pickup.transform.position - transform.position).sqrMagnitude;
                if (candidate > distance || Time.time < pickup.AvailableAt) continue;
                nearest = pickup;
                distance = candidate;
            }
            if (!equipment.PickUp(nearest)) actor.Session.ShowNotice("notice.interact");
        }

        void OnDisable()
        {
            TouchMove = Vector2.zero;
            TouchPrimaryHeld = false;
            if (!actions) return;
            actions.Disable();
            Destroy(actions);
        }
    }
}
