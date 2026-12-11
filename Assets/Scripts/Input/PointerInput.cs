// PointerInput.cs
// ------------------------------------------------------------
// A small helper that hides the difference between a MOUSE (in the Unity
// Editor / on PC) and a TOUCHSCREEN (on iPhone / Android).
//
// Other scripts just ask simple questions like:
//   "Was the pointer pressed this frame?"  "Where is it on screen?"
// and this file works out the answer for mouse OR finger.
//
// Uses Unity's (new) Input System package, which is installed by default
// in Unity 6 projects. You do NOT put this script on any GameObject.
// ------------------------------------------------------------
using UnityEngine;
using UnityEngine.InputSystem;

public static class PointerInput
{
    // How many pixels a finger/mouse must move before we treat it as a DRAG
    // instead of a TAP. Shared by the camera and the commander script so
    // they agree with each other.
    public const float DragThresholdPixels = 15f;

    // ---------- Touch helpers ----------

    // Number of fingers currently touching the screen.
    public static int TouchCount
    {
        get
        {
            if (Touchscreen.current == null) return 0;
            int count = 0;
            foreach (var touch in Touchscreen.current.touches)
                if (touch.press.isPressed) count++;
            return count;
        }
    }

    // Screen position of the Nth finger that is touching (0 = first, 1 = second).
    public static Vector2 GetTouchPosition(int index)
    {
        int found = 0;
        foreach (var touch in Touchscreen.current.touches)
        {
            if (!touch.press.isPressed) continue;
            if (found == index) return touch.position.ReadValue();
            found++;
        }
        return Vector2.zero;
    }

    static bool UsingTouch => Touchscreen.current != null &&
                              (TouchCount > 0 || Touchscreen.current.primaryTouch.press.wasReleasedThisFrame);

    // ---------- "Primary pointer" = left mouse button or first finger ----------

    public static bool PressedThisFrame
    {
        get
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        }
    }

    public static bool IsHeld
    {
        get
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed) return true;
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
        }
    }

    public static bool ReleasedThisFrame
    {
        get
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame) return true;
            return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
        }
    }

    public static Vector2 Position
    {
        get
        {
            if (UsingTouch) return Touchscreen.current.primaryTouch.position.ReadValue();
            if (Mouse.current != null) return Mouse.current.position.ReadValue();
            return Vector2.zero;
        }
    }

    // Mouse wheel: +1 when scrolling up (zoom in), -1 when scrolling down, 0 otherwise.
    public static float ScrollDirection
    {
        get
        {
            if (Mouse.current == null) return 0f;
            float y = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(y) < 0.01f) return 0f;
            return Mathf.Sign(y);
        }
    }
}
