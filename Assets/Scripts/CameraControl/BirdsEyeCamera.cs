// BirdsEyeCamera.cs
// ------------------------------------------------------------
// Put this on your Main Camera.
//
// The camera looks down at an angle at a "focus point" on the ground,
// like a bird circling over the village.
//
// Controls:
//   PC / Editor : mouse wheel = zoom,  left-click + drag = pan
//   Phone       : pinch with two fingers = zoom,  one-finger drag = pan
//
// Panning works by "grabbing the ground": the spot under your finger stays
// under your finger while you drag, which feels natural on a phone.
// ------------------------------------------------------------
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class BirdsEyeCamera : MonoBehaviour
{
    [Header("Angle")]
    [Tooltip("How steeply the camera looks down. 90 = straight down, 45 = more from the side.")]
    [Range(30f, 89f)] public float pitch = 55f;
    [Tooltip("Which compass direction the camera faces (spin around the village).")]
    public float yaw = 45f;

    [Header("Zoom")]
    public float distance = 35f;      // how far the camera is from the focus point right now
    public float minDistance = 8f;    // closest zoom
    public float maxDistance = 80f;   // farthest zoom
    public float wheelZoomStep = 4f;  // how much one mouse-wheel click zooms
    public float zoomSmoothing = 10f; // higher = snappier zoom

    [Header("Map limits")]
    [Tooltip("The camera focus can't leave this square (half size). Set by KinfolkBootstrap to match the map.")]
    public float mapHalfSize = 40f;

    // The point on the ground the camera is looking at.
    Vector3 focus = Vector3.zero;
    float targetDistance;

    // Drag (pan) state
    bool dragging;           // true once the finger has moved far enough to count as a drag
    bool pressStartedHere;   // true while the primary pointer is held
    Vector2 pressStartScreen;
    Vector3 grabWorldPoint;  // the ground point we "grabbed"

    // Pinch state
    float lastPinchDistance;

    Camera cam;
    static readonly Plane Ground = new Plane(Vector3.up, Vector3.zero); // flat ground at height 0

    void Awake()
    {
        cam = GetComponent<Camera>();
        targetDistance = distance;
        ApplyTransform();
    }

    void LateUpdate()
    {
        HandleZoom();
        HandlePan();

        // Smoothly move towards the wanted zoom.
        // unscaledDeltaTime = real time, so the camera still works while the game is paused.
        distance = Mathf.Lerp(distance, targetDistance, 1f - Mathf.Exp(-zoomSmoothing * Time.unscaledDeltaTime));
        ApplyTransform();
    }

    // ---------------- Zoom ----------------
    void HandleZoom()
    {
        // Mouse wheel (ignored while the mouse is over a panel)
        float scroll = UIBlocker.IsOverUI(PointerInput.Position) ? 0f : PointerInput.ScrollDirection;
        if (scroll != 0f)
            targetDistance -= scroll * wheelZoomStep;

        // Two-finger pinch
        if (PointerInput.TouchCount == 2)
        {
            float pinch = Vector2.Distance(PointerInput.GetTouchPosition(0), PointerInput.GetTouchPosition(1));
            if (lastPinchDistance > 0f && pinch > 0f)
            {
                // Fingers moving apart (pinch grows) = zoom in (smaller distance).
                targetDistance *= lastPinchDistance / pinch;
            }
            lastPinchDistance = pinch;
        }
        else
        {
            lastPinchDistance = 0f;
        }

        targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);
    }

    // ---------------- Pan ----------------
    void HandlePan()
    {
        // While pinching, don't pan, and forget any drag in progress.
        if (PointerInput.TouchCount >= 2)
        {
            dragging = false;
            pressStartedHere = false;
            return;
        }

        if (PointerInput.PressedThisFrame)
        {
            // A press that starts on a UI panel (buttons, info panel) never pans the camera.
            pressStartedHere = !UIBlocker.IsOverUI(PointerInput.Position);
            dragging = false;
            pressStartScreen = PointerInput.Position;
        }

        if (pressStartedHere && PointerInput.IsHeld)
        {
            Vector2 now = PointerInput.Position;

            // Only start panning once the pointer has really moved,
            // so a simple tap (used to select villagers) doesn't wiggle the camera.
            if (!dragging && Vector2.Distance(now, pressStartScreen) > PointerInput.DragThresholdPixels)
            {
                dragging = true;
                TryGetGroundPoint(now, out grabWorldPoint);
            }

            if (dragging && TryGetGroundPoint(now, out Vector3 pointUnderFinger))
            {
                // Move the focus so the grabbed point slides back under the finger.
                focus += grabWorldPoint - pointUnderFinger;
                focus.x = Mathf.Clamp(focus.x, -mapHalfSize, mapHalfSize);
                focus.z = Mathf.Clamp(focus.z, -mapHalfSize, mapHalfSize);
                ApplyTransform();
            }
        }

        if (!PointerInput.IsHeld)
        {
            pressStartedHere = false;
            dragging = false;
        }
    }

    // Is the player currently dragging the camera?
    public bool IsDragging => dragging;

    // Finds where a screen position hits the flat ground.
    bool TryGetGroundPoint(Vector2 screenPos, out Vector3 point)
    {
        Ray ray = cam.ScreenPointToRay(screenPos);
        if (Ground.Raycast(ray, out float enter))
        {
            point = ray.GetPoint(enter);
            return true;
        }
        point = Vector3.zero;
        return false;
    }

    // Places the camera based on focus, angle and distance.
    void ApplyTransform()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.rotation = rotation;
        transform.position = focus - rotation * Vector3.forward * distance;
    }

    // Lets other scripts jump the camera to a spot (e.g. a selected villager later on).
    public void LookAt(Vector3 worldPoint)
    {
        focus = new Vector3(worldPoint.x, 0f, worldPoint.z);
    }
}
