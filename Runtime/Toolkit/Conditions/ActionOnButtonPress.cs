using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ECDA.VRTutorialKit
{
    public class ActionOnButtonPress : ConditionSourceBase
    {
        [SerializeField] private List<InputActionReference> buttonsToWatch = new List<InputActionReference>();

        public static event Action<ActionOnButtonPress, string> AnyButtonPressed;

        private int held;

        private void OnEnable()
        {
            foreach (var button in buttonsToWatch)
            {
                if (button == null) continue;
                button.action.performed += OnButtonPressed;
                button.action.canceled += OnButtonReleased;
                button.action.Enable();
            }
        }

        private void OnDisable()
        {
            foreach (var button in buttonsToWatch)
            {
                if (button == null) continue;
                button.action.performed -= OnButtonPressed;
                button.action.canceled -= OnButtonReleased;
            }
            held = 0;
            SetConditionState(false);
        }

        private void OnButtonPressed(InputAction.CallbackContext context)
        {
            held++;
            SetConditionState(true);
            InvokeConditionAction();
            AnyButtonPressed?.Invoke(this, context.action.name);
        }

        private void OnButtonReleased(InputAction.CallbackContext context)
        {
            held = Mathf.Max(0, held - 1);
            if (held == 0) SetConditionState(false);
        }
    }
}
