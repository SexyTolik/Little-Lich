using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

[CreateAssetMenu(fileName = "PlayerInputService", menuName = "GameServices/PlayerInputServiceSO")]
public class PlayerInputService : ScriptableObject
{
    [SerializeField]
    InputActionAsset _inputActions;

    private InputAction _moveAction,_lookAction,_primaryAttakAction,_secondaryAttakAction,_1castSpelAction,_2castSpellAction;

    public event UnityAction<Vector2> MoveEvent;
    public event UnityAction<Vector2> LookEvent;
    public event UnityAction PrimaryAttakEvent;
    public event UnityAction SecondaryAttakEvent;
    public event UnityAction Cast1SpellEvent;
    public event UnityAction Cast2SpellEvent;

    void OnEnable()
    {
        if (!_inputActions || _inputActions.actionMaps.Count == 0) return;
        _moveAction = _inputActions.FindAction("Move");
        _lookAction = _inputActions.FindAction("Look");
        _primaryAttakAction = _inputActions.FindAction("PrimaryAttak");
        _secondaryAttakAction = _inputActions.FindAction("SecondaryAttak");
        _1castSpelAction = _inputActions.FindAction("CastSpel1");
        _2castSpellAction = _inputActions.FindAction("CastSpel2");

        _moveAction.started += OnMove;
        _moveAction.performed += OnMove;
        _moveAction.canceled += OnMove;

        _lookAction.started += OnLook;
        _lookAction.performed += OnLook;
        _lookAction.canceled += OnLook;

        _primaryAttakAction.started += OnPrimaryAttak;
        _primaryAttakAction.performed += OnPrimaryAttak;
        _primaryAttakAction.canceled += OnPrimaryAttak;

        _secondaryAttakAction.started += OnSecondaryAttak;
        _secondaryAttakAction.performed += OnSecondaryAttak;
        _secondaryAttakAction.canceled += OnSecondaryAttak;

        _1castSpelAction.started += OnCast1Spell;
        _1castSpelAction.performed += OnCast1Spell;
        _1castSpelAction.canceled += OnCast1Spell;

        _2castSpellAction.started += OnCast2Spell;
        _2castSpellAction.performed += OnCast2Spell;
        _2castSpellAction.canceled += OnCast2Spell;

        _moveAction.Enable();
        _lookAction.Enable();
        _primaryAttakAction.Enable();
        _secondaryAttakAction.Enable();
        _1castSpelAction.Enable();
        _2castSpellAction.Enable();
    }

    void OnDisable()
    {
        if (_moveAction == null) return;
        _moveAction.started -= OnMove;
        _moveAction.performed -= OnMove;
        _moveAction.canceled -= OnMove;

        _lookAction.started -= OnLook;
        _lookAction.performed -= OnLook;
        _lookAction.canceled -= OnLook;

        _primaryAttakAction.started -= OnPrimaryAttak;
        _primaryAttakAction.performed -= OnPrimaryAttak;
        _primaryAttakAction.canceled -= OnPrimaryAttak;

        _secondaryAttakAction.started -= OnSecondaryAttak;
        _secondaryAttakAction.performed -= OnSecondaryAttak;
        _secondaryAttakAction.canceled -= OnSecondaryAttak;

        _1castSpelAction.started -= OnCast1Spell;
        _1castSpelAction.performed -= OnCast1Spell;
        _1castSpelAction.canceled -= OnCast1Spell;

        _2castSpellAction.started -= OnCast2Spell;
        _2castSpellAction.performed -= OnCast2Spell;
        _2castSpellAction.canceled -= OnCast2Spell;

        _moveAction.Disable();
        _lookAction.Disable();
        _primaryAttakAction.Disable();
        _secondaryAttakAction.Disable();
        _1castSpelAction.Disable();
        _2castSpellAction.Disable();
    }

    private void OnMove(InputAction.CallbackContext context)
    {
        MoveEvent?.Invoke(context.ReadValue<Vector2>());
    }

    private void OnLook(InputAction.CallbackContext context)
    {
        LookEvent?.Invoke(context.ReadValue<Vector2>());
    }

    private void OnPrimaryAttak(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            PrimaryAttakEvent?.Invoke();
        }
    }

    private void OnSecondaryAttak(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            SecondaryAttakEvent?.Invoke();
        }
    }

    private void OnCast1Spell(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            Cast1SpellEvent?.Invoke();
        }
    }
    private void OnCast2Spell(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            Cast2SpellEvent?.Invoke();
        }
    }
}
