using UnityEngine;
using UnityEngine.Events;

// Put on a child of the Main Camera with a small trigger Sphere Collider (about 0.25 radius)
// and a Rigidbody set to Is Kinematic, so falling objects register as hits.
public class PlayerHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public float minImpactSpeed = 1.5f;   // ignore slow nudges
    public float damagePerSpeed = 8f;
    public float hitCooldown = 0.3f;

    public UnityEvent<float> onHealthChanged;  // 0..1, hook to a Slider's value
    public UnityEvent onHit;                   // hook haptics / hit sound here
    public UnityEvent onDeath;

    public float Health { get; private set; }

    bool active;
    float lastHitTime = -10f;

    void Awake() { Health = maxHealth; }

    public void SetActive(bool value) { active = value; }

    public void ResetHealth()
    {
        SetHealth(maxHealth);
    }

    public void SetHealth(float value)
    {
        Health = Mathf.Clamp(value, 0f, maxHealth);
        onHealthChanged.Invoke(maxHealth > 0f ? Health / maxHealth : 0f);
    }

    public void ApplyDamage(float amount)
    {
        if (amount <= 0f || Health <= 0f) return;

        SetHealth(Health - amount);
        onHit.Invoke();
        if (Health <= 0f) onDeath.Invoke();
    }

    public void Heal(float amount)
    {
        if (amount > 0f) SetHealth(Health + amount);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!active || Health <= 0f || Time.time - lastHitTime < hitCooldown) return;

        var rb = other.attachedRigidbody;
        if (rb == null || rb.isKinematic) return;

        float speed = rb.linearVelocity.magnitude;
        if (speed < minImpactSpeed) return;

        lastHitTime = Time.time;
        ApplyDamage(speed * damagePerSpeed);
    }
}
