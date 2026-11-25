using System;
using UnityEngine;

// Put on furniture/props that the quake can knock around (needs a Collider, usually a Rigidbody too).
// After the quake, if this object moved or rotated enough, touching it with the player's
// hands or body (any PlayerTouchCollider) counts as a fail.
// Do NOT put this on the emergency kit or the phone.
public class DisplacedObject : MonoBehaviour
{
    public static event Action<DisplacedObject> Touched;

    public float moveThreshold = 0.3f;   // meters
    public float angleThreshold = 30f;   // degrees

    public bool IsDisplaced { get; private set; }

    Vector3 startPos;
    Quaternion startRot;

    public void RecordStart()
    {
        startPos = transform.position;
        startRot = transform.rotation;
        IsDisplaced = false;
    }

    public void EvaluateDisplacement()
    {
        IsDisplaced = Vector3.Distance(transform.position, startPos) > moveThreshold
                   || Quaternion.Angle(transform.rotation, startRot) > angleThreshold;
    }

    // Player collider is a trigger (hands/body setup above)
    void OnTriggerEnter(Collider other) { CheckTouch(other); }

    // Player collider is solid
    void OnCollisionEnter(Collision collision) { CheckTouch(collision.collider); }

    void CheckTouch(Collider other)
    {
        if (!IsDisplaced) return;
        if (other.GetComponentInParent<PlayerTouchCollider>() == null) return;
        Touched?.Invoke(this);
    }
}
