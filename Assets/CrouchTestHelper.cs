using UnityEngine;
using UnityEngine.InputSystem;

// TEMPORARY test helper for the XR Device Simulator. Delete before building for a headset.
// Put on any GameObject (e.g. the TrainerManager). Hold C to tell the manager you are crouching.
// It does not move the camera or rig, so it can't push you through the floor.
public class CrouchTestHelper : MonoBehaviour
{
    public static bool ForceCrouch { get; private set; }

    public Transform head;       // Main Camera
    public Transform xrOrigin;   // XR Origin Hands (XR Rig)

    void Update()
    {
        ForceCrouch = Keyboard.current != null && Keyboard.current.cKey.isPressed;
    }

    void OnGUI()
    {
        if (!head || !xrOrigin) return;
        GUI.Label(new Rect(10, 10, 500, 25),
            $"Head height: {head.position.y - xrOrigin.position.y:F2} m   Crouch (hold C): {ForceCrouch}");
    }
}
