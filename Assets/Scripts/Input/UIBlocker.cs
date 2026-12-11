// UIBlocker.cs
// ------------------------------------------------------------
// Remembers where the on-screen panels and buttons are, so a tap on a
// button doesn't ALSO select something in the world behind it, and a drag
// that starts on a panel doesn't move the camera.
//
// UI scripts call  UIBlocker.Block(rect)  for every panel they draw.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public static class UIBlocker
{
    static readonly List<Rect> rects = new List<Rect>();
    static int frame = -1;

    // Call from OnGUI with a rect in UI coordinates (UIStyle.Begin already applied).
    public static void Block(Rect uiRect)
    {
        if (frame != Time.frameCount) { rects.Clear(); frame = Time.frameCount; }
        // Convert from scaled UI units to real screen pixels.
        float s = UIStyle.Scale;
        rects.Add(new Rect(uiRect.x * s, uiRect.y * s, uiRect.width * s, uiRect.height * s));
    }

    // Is this screen position (from the Input System, origin bottom-left) over any panel?
    public static bool IsOverUI(Vector2 screenPos)
    {
        // Panels from more than a couple of frames ago are stale (panel closed).
        if (Time.frameCount - frame > 2) return false;
        Vector2 guiPos = new Vector2(screenPos.x, Screen.height - screenPos.y); // GUI origin is top-left
        foreach (var r in rects)
            if (r.Contains(guiPos)) return true;
        return false;
    }
}
