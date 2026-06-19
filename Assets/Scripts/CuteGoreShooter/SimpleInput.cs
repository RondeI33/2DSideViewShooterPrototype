using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace CuteGoreShooter
{
public static class SimpleInput
    {
        public static Vector2 Move()
        {
            Vector2 move = Vector2.zero;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1f;
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                Vector2 dpad = pad.dpad.ReadValue();
                Vector2 padMove = stick.sqrMagnitude > dpad.sqrMagnitude ? stick : dpad;
                if (padMove.sqrMagnitude > move.sqrMagnitude)
                {
                    move = padMove;
                }
            }

            return Vector2.ClampMagnitude(move, 1f);
        }

        public static bool JumpPressed()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
        }

        public static bool JumpHeld()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (keyboard != null && keyboard.spaceKey.isPressed)
                || (pad != null && pad.buttonSouth.isPressed);
        }

        public static bool ShootHeld()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            return (keyboard != null && (keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed))
                || (mouse != null && mouse.leftButton.isPressed)
                || (pad != null && pad.rightTrigger.ReadValue() > 0.35f);
        }

        public static bool PausePressed()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                || (pad != null && pad.startButton.wasPressedThisFrame);
        }

        public static Vector2 FreeAimWorldDirection(Camera camera, Vector3 origin)
        {
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 right = pad.rightStick.ReadValue();
                if (right.sqrMagnitude > 0.12f)
                {
                    return right.normalized;
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && camera != null)
            {
                Vector3 world = camera.ScreenToWorldPoint(mouse.position.ReadValue());
                Vector2 dir = world - origin;
                if (dir.sqrMagnitude > 0.01f)
                {
                    return dir.normalized;
                }
            }

            return Vector2.zero;
        }
    }
}
