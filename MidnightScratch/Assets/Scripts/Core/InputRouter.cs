using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace MidnightScratch
{
    /// <summary>
    /// Unified input router supporting hot-swapping between Mouse & Keyboard,
    /// Xbox Gamepad (with rumble & virtual coin cursor), and Touch (Android / iOS).
    /// </summary>
    public class InputRouter : MonoBehaviour
    {
        public InputDeviceMode ActiveMode { get; private set; } = InputDeviceMode.KeyboardMouse;
        public event Action<InputDeviceMode> OnDeviceModeChanged;

        // Screen-space virtual cursor for Xbox Gamepad / Mouse / Touch
        public Vector2 PointerScreenPos { get; private set; }
        public bool IsScratchHeld { get; private set; }
        public bool ScratchJustPressed { get; private set; }

        // Floor movement (-1..1)
        public float MoveHorizontal { get; private set; }

        // Action edges
        public bool InteractPressed { get; private set; }
        public bool ToggleViewPressed { get; private set; }
        public bool QuickBuyPressed { get; private set; }
        public bool MagnetPressed { get; private set; }
        public bool AlmanacPressed { get; private set; }
        public bool SettingsPressed { get; private set; }
        public bool CancelPressed { get; private set; }
        public bool AdvanceDialoguePressed { get; private set; }
        public int QuickBuySlotNumber { get; private set; } // 1..9 or 0 if none

        // Touch virtual floor walk overrides (set by on-screen mobile buttons)
        public float TouchWalkAxis { get; set; }
        private bool _touchInteractQueued;

        private SettingsManager _settings;
        private float _rumbleTimer;

        public void Init(SettingsManager settings)
        {
            _settings = settings;
            PointerScreenPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (Application.isMobilePlatform)
                SetMode(InputDeviceMode.Touch);
        }

        public void QueueTouchInteract() => _touchInteractQueued = true;

        public void TriggerRumble(float lowFreq, float highFreq, float duration)
        {
            if (_settings != null && !_settings.Data.gamepadRumble) return;
            var gp = Gamepad.current;
            if (gp == null || ActiveMode != InputDeviceMode.XboxGamepad) return;
            gp.SetMotorSpeeds(lowFreq, highFreq);
            _rumbleTimer = Mathf.Max(_rumbleTimer, duration);
        }

        private void SetMode(InputDeviceMode mode)
        {
            if (ActiveMode == mode) return;
            ActiveMode = mode;
            OnDeviceModeChanged?.Invoke(mode);
        }

        /// <summary>Scripted pointer used by the showcase/trailer recorder to scratch like a real player.</summary>
        public bool PuppetActive;
        public Vector2 PuppetPos;
        public bool PuppetHeld;
        public float PuppetMove;

        private void Update()
        {
            UpdateDevices();
            if (PuppetActive)
            {
                PointerScreenPos = PuppetPos;
                IsScratchHeld = PuppetHeld;
                if (PuppetMove != 0f) MoveHorizontal = PuppetMove;
            }
        }

        private void UpdateDevices()
        {
            // Clear per-frame edges
            ScratchJustPressed = false;
            InteractPressed = false;
            ToggleViewPressed = false;
            QuickBuyPressed = false;
            MagnetPressed = false;
            AlmanacPressed = false;
            SettingsPressed = false;
            CancelPressed = false;
            AdvanceDialoguePressed = false;
            QuickBuySlotNumber = 0;
            MoveHorizontal = TouchWalkAxis;

            float sens = _settings != null ? _settings.Data.cursorSensitivity : 1f;

            // 1. Touch Input (Android / iOS / Touchscreens)
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.isPressed)
            {
                SetMode(InputDeviceMode.Touch);
                PointerScreenPos = ts.primaryTouch.position.ReadValue();
                IsScratchHeld = true;
                if (ts.primaryTouch.press.wasPressedThisFrame)
                {
                    ScratchJustPressed = true;
                    AdvanceDialoguePressed = true;
                }
            }
            else if (ActiveMode == InputDeviceMode.Touch)
            {
                IsScratchHeld = false;
            }

            if (_touchInteractQueued)
            {
                InteractPressed = true;
                _touchInteractQueued = false;
            }

            // 2. Mouse & Keyboard Input
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                if (delta.sqrMagnitude > 1.5f || mouse.leftButton.wasPressedThisFrame)
                {
                    SetMode(InputDeviceMode.KeyboardMouse);
                }
                if (ActiveMode == InputDeviceMode.KeyboardMouse)
                {
                    PointerScreenPos = mouse.position.ReadValue();
                    IsScratchHeld = mouse.leftButton.isPressed;
                    if (mouse.leftButton.wasPressedThisFrame)
                        ScratchJustPressed = true;
                }
            }

            if (kb != null)
            {
                if (kb.anyKey.wasPressedThisFrame)
                    SetMode(InputDeviceMode.KeyboardMouse);

                float h = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
                if (Mathf.Abs(h) > 0.01f) MoveHorizontal = h;

                if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    InteractPressed = true;
                    AdvanceDialoguePressed = true;
                }
                if (kb.tabKey.wasPressedThisFrame) ToggleViewPressed = true;
                if (kb.rKey.wasPressedThisFrame) QuickBuyPressed = true;
                if (kb.qKey.wasPressedThisFrame) MagnetPressed = true;
                if (kb.bKey.wasPressedThisFrame) AlmanacPressed = true;
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    SettingsPressed = true;
                    CancelPressed = true;
                }

                // Number keys 1..9 for quick ticket buy
                KeyControl[] digits = {
                    kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key,
                    kb.digit6Key, kb.digit7Key, kb.digit8Key, kb.digit9Key
                };
                for (int i = 0; i < digits.Length; i++)
                {
                    if (digits[i].wasPressedThisFrame)
                        QuickBuySlotNumber = i + 1;
                }
            }

            // 3. Xbox / Standard Gamepad Input
            var gp = Gamepad.current;
            if (gp != null)
            {
                Vector2 ls = gp.leftStick.ReadValue();
                Vector2 rs = gp.rightStick.ReadValue();
                Vector2 dpad = gp.dpad.ReadValue();

                bool anyStick = ls.sqrMagnitude > 0.04f || rs.sqrMagnitude > 0.04f || dpad.sqrMagnitude > 0.04f;
                bool anyBtn = gp.buttonSouth.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame
                    || gp.buttonWest.wasPressedThisFrame || gp.buttonNorth.wasPressedThisFrame
                    || gp.leftShoulder.wasPressedThisFrame || gp.rightShoulder.wasPressedThisFrame
                    || gp.startButton.wasPressedThisFrame || gp.selectButton.wasPressedThisFrame
                    || gp.rightTrigger.ReadValue() > 0.25f;

                if (anyStick || anyBtn)
                    SetMode(InputDeviceMode.XboxGamepad);

                if (ActiveMode == InputDeviceMode.XboxGamepad)
                {
                    float walk = Mathf.Abs(ls.x) > 0.15f ? ls.x : dpad.x;
                    if (Mathf.Abs(walk) > 0.12f) MoveHorizontal = walk;

                    // Drive virtual coin cursor smoothly with Left Stick or Right Stick
                    Vector2 aim = rs.sqrMagnitude > ls.sqrMagnitude ? rs : ls;
                    if (aim.sqrMagnitude > 0.02f)
                    {
                        float speed = 980f * sens * Time.unscaledDeltaTime;
                        PointerScreenPos = new Vector2(
                            Mathf.Clamp(PointerScreenPos.x + aim.x * speed, 20f, Screen.width - 20f),
                            Mathf.Clamp(PointerScreenPos.y + aim.y * speed, 20f, Screen.height - 20f)
                        );
                    }

                    bool holdScratch = gp.rightTrigger.ReadValue() > 0.2f || gp.buttonSouth.isPressed;
                    bool wasHeld = IsScratchHeld;
                    IsScratchHeld = holdScratch;
                    if (holdScratch && !wasHeld) ScratchJustPressed = true;

                    if (gp.buttonSouth.wasPressedThisFrame)
                    {
                        InteractPressed = true;
                        AdvanceDialoguePressed = true;
                    }
                    if (gp.leftShoulder.wasPressedThisFrame || gp.rightShoulder.wasPressedThisFrame)
                        ToggleViewPressed = true;
                    if (gp.buttonWest.wasPressedThisFrame) QuickBuyPressed = true;
                    if (gp.buttonNorth.wasPressedThisFrame) MagnetPressed = true;
                    if (gp.selectButton.wasPressedThisFrame) AlmanacPressed = true;
                    if (gp.startButton.wasPressedThisFrame) SettingsPressed = true;
                    if (gp.buttonEast.wasPressedThisFrame) CancelPressed = true;
                }
            }

            // Rumble decay
            if (_rumbleTimer > 0f)
            {
                _rumbleTimer -= Time.unscaledDeltaTime;
                if (_rumbleTimer <= 0f && Gamepad.current != null)
                    Gamepad.current.SetMotorSpeeds(0f, 0f);
            }
        }

        private void OnDisable()
        {
            if (Gamepad.current != null)
                Gamepad.current.SetMotorSpeeds(0f, 0f);
        }

        public string GetPromptLabel(string kb, string xbox, string touch)
        {
            return ActiveMode switch
            {
                InputDeviceMode.XboxGamepad => xbox,
                InputDeviceMode.Touch => touch,
                _ => kb
            };
        }
    }
}
