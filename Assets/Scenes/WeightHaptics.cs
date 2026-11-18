using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class WeightHaptics : MonoBehaviour
{
    [Tooltip("Weight (mass x gravity, in newtons) that gives full-strength haptics.")]
    [SerializeField] float maxWeightNewtons = 20f;

    [Tooltip("Lightest buzz, so very light shapes are still felt.")]
    [SerializeField] float minAmplitude = 0.1f;

    [SerializeField] float duration = 0.15f;

    XRGrabInteractable interactable;
    Rigidbody rb;

    void Awake()
    {
        interactable = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
    }

    void OnEnable()  => interactable.selectEntered.AddListener(OnGrabbed);
    void OnDisable() => interactable.selectEntered.RemoveListener(OnGrabbed);

    void OnGrabbed(SelectEnterEventArgs args)
    {
        // Read gravity at grab time so changes to Physics.gravity are respected.
        float weight = rb.mass * Physics.gravity.magnitude;
        if (weight <= 0f) return; // zero gravity = no weight = no buzz

        float amplitude = Mathf.Clamp(weight / maxWeightNewtons, minAmplitude, 1f);

        var player = args.interactorObject.transform
            .GetComponentInParent<HapticImpulsePlayer>();
        if (player != null){
            player.SendHapticImpulse(amplitude, duration);
            Debug.Log($"{name}: weight {weight:F1} N, haptic amplitude {amplitude:F2}", this);
        }
        else
            Debug.LogWarning("No HapticImpulsePlayer found on the interactor's controller.", this);
    }
}