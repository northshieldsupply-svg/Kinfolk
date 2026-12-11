// TapTracker.cs
// ------------------------------------------------------------
// Works out, once per frame, whether the player TAPPED the world
// (pressed and let go without dragging, and not on a UI panel).
//
// Other scripts just read:
//    TapTracker.TapThisFrame   (true for one frame after a tap)
//    TapTracker.TapPosition    (where on screen)
//    TapTracker.PressStartedOnUI (the current press began on a panel)
//
// DefaultExecutionOrder(-100) makes this run before the other scripts.
// ------------------------------------------------------------
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class TapTracker : MonoBehaviour
{
    public static bool TapThisFrame { get; private set; }
    public static Vector2 TapPosition { get; private set; }
    public static bool PressStartedOnUI { get; private set; }

    Vector2 pressStart;
    bool couldBeTap;

    void Update()
    {
        TapThisFrame = false;

        // Two fingers = pinch zoom, never a tap.
        if (PointerInput.TouchCount >= 2) couldBeTap = false;

        if (PointerInput.PressedThisFrame)
        {
            pressStart = PointerInput.Position;
            PressStartedOnUI = UIBlocker.IsOverUI(pressStart);
            couldBeTap = !PressStartedOnUI;
        }

        if (couldBeTap && PointerInput.IsHeld &&
            Vector2.Distance(PointerInput.Position, pressStart) > PointerInput.DragThresholdPixels)
        {
            couldBeTap = false; // it became a drag (camera pan)
        }

        if (PointerInput.ReleasedThisFrame)
        {
            if (couldBeTap)
            {
                TapThisFrame = true;
                TapPosition = PointerInput.Position;
            }
            couldBeTap = false;
        }
    }

    // Helper: what did the tap hit in the world? (Buildings, villagers, ground.)
    public static bool RaycastWorld(Vector2 screenPos, out RaycastHit hit)
    {
        Camera cam = Camera.main;
        hit = default;
        if (cam == null) return false;
        return Physics.Raycast(cam.ScreenPointToRay(screenPos), out hit, 500f);
    }
}
