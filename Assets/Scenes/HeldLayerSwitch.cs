using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
public class HeldLayerSwitch : MonoBehaviour
{
    [SerializeField] string heldLayerName = "Held";

    XRGrabInteractable grab;
    int heldLayer;
    Transform[] parts;
    int[] originalLayers;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        heldLayer = LayerMask.NameToLayer(heldLayerName);
        if (heldLayer < 0)
            Debug.LogError($"Layer '{heldLayerName}' doesn't exist. Add it in Project Settings > Tags and Layers.", this);

        parts = GetComponentsInChildren<Transform>(true);
        originalLayers = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
            originalLayers[i] = parts[i].gameObject.layer;
    }

    void OnEnable()
    {
        grab.selectEntered.AddListener(OnGrabbed);
        grab.selectExited.AddListener(OnReleased);
    }

    void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnGrabbed);
        grab.selectExited.RemoveListener(OnReleased);
    }

    void OnGrabbed(SelectEnterEventArgs args) => SetHeld(true);

    void OnReleased(SelectExitEventArgs args)
    {
        if (!grab.isSelected) SetHeld(false); // still held by the other hand? keep it ignored
    }

    void SetHeld(bool held)
    {
        if (heldLayer < 0) return;
        for (int i = 0; i < parts.Length; i++)
            parts[i].gameObject.layer = held ? heldLayer : originalLayers[i];
    }
}