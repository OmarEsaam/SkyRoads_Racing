using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using SkyRoadsRacing.Core;

namespace SkyRoadsRacing.Vehicle
{
    /// <summary>
    /// Reads shared-keyboard input AND local Gamepad / DirectInput USB Joystick (e.g., Point controllers)
    /// for a split-screen player using Unity's Input System.
    /// Player 1 uses WASD+Space+LShift or Controller 1; Player 2 uses Arrows+Ctrl/Enter+RShift or Controller 2.
    /// </summary>
    public class PlayerKeyboardInput : MonoBehaviour
    {
        [SerializeField] private PlayerSlot playerSlot = PlayerSlot.Player1;
        [SerializeField] private float stickDeadzone = 0.18f;

        public PlayerSlot Slot => playerSlot;
        public float Throttle { get; private set; }
        public float Steer { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool PowerUpPressed { get; private set; }

        public void SetPlayerSlot(PlayerSlot slot) => playerSlot = slot;

        private void Update()
        {
            ResetInputs();

            // 1. Read Keyboard
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (playerSlot == PlayerSlot.Player1)
                {
                    ReadKeys(kb.wKey, kb.sKey, kb.dKey, kb.aKey, kb.spaceKey, null, kb.leftShiftKey);
                }
                else
                {
                    ReadKeys(kb.upArrowKey, kb.downArrowKey, kb.rightArrowKey, kb.leftArrowKey,
                        kb.rightCtrlKey, kb.enterKey, kb.rightShiftKey);
                }
            }

            // 2. Read Standard XInput / Gamepad (if recognized as Gamepad)
            int index = (int)playerSlot;
            if (Gamepad.all.Count > index)
            {
                ReadGamepad(Gamepad.all[index]);
                return;
            }

            // 3. Fallback: Read DirectInput USB Joystick (common for Point / generic PC dual-shock controllers)
            if (Joystick.all.Count > index)
            {
                ReadJoystick(Joystick.all[index]);
            }
        }

        private void ReadKeys(
            KeyControl forward,
            KeyControl backward,
            KeyControl right,
            KeyControl left,
            KeyControl jumpPrimary,
            KeyControl jumpSecondary,
            KeyControl powerUp)
        {
            Throttle = (forward.isPressed ? 1f : 0f) - (backward.isPressed ? 1f : 0f);
            Steer = (right.isPressed ? 1f : 0f) - (left.isPressed ? 1f : 0f);

            bool primaryJump = jumpPrimary != null && jumpPrimary.wasPressedThisFrame;
            bool secondaryJump = jumpSecondary != null && jumpSecondary.wasPressedThisFrame;
            JumpPressed = primaryJump || secondaryJump;

            PowerUpPressed = powerUp != null && powerUp.wasPressedThisFrame;
        }

        private void ReadGamepad(Gamepad pad)
        {
            if (pad == null) return;

            float steerX = ApplyDeadzone(pad.leftStick.x.ReadValue());
            float dpadX = pad.dpad.x.ReadValue();
            if (Mathf.Abs(dpadX) > Mathf.Abs(steerX)) steerX = dpadX;
            if (Mathf.Abs(steerX) > Mathf.Abs(Steer)) Steer = Mathf.Clamp(steerX, -1f, 1f);

            // Both R2/L2 triggers AND Left Stick / D-Pad Y work for throttle
            float trigThrottle = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
            float stickY = ApplyDeadzone(pad.leftStick.y.ReadValue());
            float dpadY = pad.dpad.y.ReadValue();
            float padThrottle = Mathf.Abs(trigThrottle) > 0.1f
                ? trigThrottle
                : (Mathf.Abs(dpadY) > Mathf.Abs(stickY) ? dpadY : stickY);
            if (Mathf.Abs(padThrottle) > Mathf.Abs(Throttle)) Throttle = Mathf.Clamp(padThrottle, -1f, 1f);

            // Point Button 3 (buttonSouth) or R1 (rightShoulder) = Jump
            if (pad.buttonSouth.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame)
            {
                JumpPressed = true;
            }

            // Point Button 4 (buttonWest), Button 2 (buttonEast), or L1 (leftShoulder) = Power-Up
            if (pad.buttonWest.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame)
            {
                PowerUpPressed = true;
            }
        }

        private void ReadJoystick(Joystick joy)
        {
            if (joy == null) return;

            float sx = joy.stick != null ? ApplyDeadzone(joy.stick.x.ReadValue()) : 0f;
            float sy = joy.stick != null ? ApplyDeadzone(joy.stick.y.ReadValue()) : 0f;

            DpadControl hatCtrl = joy.TryGetChildControl<DpadControl>("hat");
            if (hatCtrl != null)
            {
                Vector2 hatVal = hatCtrl.ReadValue();
                if (Mathf.Abs(hatVal.x) > Mathf.Abs(sx)) sx = hatVal.x;
                if (Mathf.Abs(hatVal.y) > Mathf.Abs(sy)) sy = hatVal.y;
            }

            if (Mathf.Abs(sx) > Mathf.Abs(Steer)) Steer = Mathf.Clamp(sx, -1f, 1f);
            if (Mathf.Abs(sy) > Mathf.Abs(Throttle)) Throttle = Mathf.Clamp(sy, -1f, 1f);

            // Generic USB PS-style mapping: buttons[2]=3(Jump), buttons[3]=4 / buttons[1]=2(PowerUp), buttons[5]=R1, buttons[4]=L1, buttons[7]=R2, buttons[6]=L2
            if (WasJoyButtonPressed(joy, 2) || WasJoyButtonPressed(joy, 5)) JumpPressed = true;
            if (WasJoyButtonPressed(joy, 3) || WasJoyButtonPressed(joy, 1) || WasJoyButtonPressed(joy, 4)) PowerUpPressed = true;

            if (IsJoyButtonHeld(joy, 7)) Throttle = 1f;
            else if (IsJoyButtonHeld(joy, 6)) Throttle = -1f;
        }

        private static bool WasJoyButtonPressed(Joystick joy, int idx)
        {
            if (idx < 0 || idx >= joy.allControls.Count) return false;
            int btnCount = 0;
            foreach (var c in joy.allControls)
            {
                if (c is ButtonControl btn && btn.name.StartsWith("button"))
                {
                    if (btnCount == idx) return btn.wasPressedThisFrame;
                    btnCount++;
                }
            }
            return false;
        }

        private static bool IsJoyButtonHeld(Joystick joy, int idx)
        {
            int btnCount = 0;
            foreach (var c in joy.allControls)
            {
                if (c is ButtonControl btn && btn.name.StartsWith("button"))
                {
                    if (btnCount == idx) return btn.isPressed;
                    btnCount++;
                }
            }
            return false;
        }

        private float ApplyDeadzone(float value)
        {
            return Mathf.Abs(value) < stickDeadzone ? 0f : value;
        }

        private void ResetInputs()
        {
            Throttle = 0f;
            Steer = 0f;
            JumpPressed = false;
            PowerUpPressed = false;
        }
    }
}
