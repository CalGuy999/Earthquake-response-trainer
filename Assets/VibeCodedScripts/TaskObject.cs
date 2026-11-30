using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Put on the emergency kit and the phone (both need an XR Grab Interactable).
// Grabbed = picked up. Used = player pressed the trigger/activate button while holding it.
[RequireComponent(typeof(XRGrabInteractable))]
public class TaskObject : MonoBehaviour
{
    public bool Grabbed { get; private set; }
    public bool Used { get; private set; }
    public UnityEvent onGrabbed = new UnityEvent();
    public UnityEvent onUsed = new UnityEvent();   // hook phone ring/dial tone or kit sound here

    void Awake()
    {
        var grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(_ =>
        {
            if (Grabbed) return;
            Grabbed = true;
            onGrabbed.Invoke();
        });
        grab.activated.AddListener(_ =>
        {
            if (Used) return;
            Used = true;
            onUsed.Invoke();
        });
    }

    public void ResetUsed() { Used = false; }
}
