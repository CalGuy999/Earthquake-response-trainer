using System.Collections;
using UnityEngine;

public class Earthquake : MonoBehaviour
{
    [Header("What to shake")]
    public Transform worldRoot;          // parent object of your apartment
    public bool rattleRigidbodies = true;

    [Header("Settings")]
    public float duration = 8f;
    public float magnitude = 0.03f;      // meters, keep small for VR comfort
    public float frequency = 12f;
    public float rigidbodyForce = 1.5f;
    public AudioSource rumbleSound;

    Vector3 startPos;
    bool running;

    public void StartQuake()
    {
        if (!running) StartCoroutine(Quake());
    }

    [ContextMenu("Test Quake")]
    void TestQuake() { StartQuake(); }

    IEnumerator Quake()
    {
        running = true;
        startPos = worldRoot.position;
        var bodies = rattleRigidbodies
            ? FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)
            : new Rigidbody[0];

        if (rumbleSound) rumbleSound.Play();

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            // fade in and out so it ramps up and dies down
            float envelope = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
            float n = Time.time * frequency;
            Vector3 offset = new Vector3(
                Mathf.PerlinNoise(n, 0f) - 0.5f,
                (Mathf.PerlinNoise(0f, n) - 0.5f) * 0.5f,
                Mathf.PerlinNoise(n, n) - 0.5f) * 2f * magnitude * envelope;
            worldRoot.position = startPos + offset;

            foreach (var rb in bodies)
            {
                if (rb && !rb.isKinematic && Random.value < 0.1f)
                    rb.AddForce(Random.insideUnitSphere * rigidbodyForce * envelope, ForceMode.Impulse);
            }
            yield return null;
        }

        worldRoot.position = startPos;
        if (rumbleSound) rumbleSound.Stop();
        running = false;
    }
}