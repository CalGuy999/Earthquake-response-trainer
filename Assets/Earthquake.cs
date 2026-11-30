using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-10000)]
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
    public Transform effectOrigin;

    Vector3 startPos;
    bool running;
    ParticleSystem fallingDust;
    ParticleSystem fallingDebris;
    Material dustMaterial;
    Material debrisMaterial;
    Texture2D dustTexture;

    void Awake()
    {
        PrepareRumbleSound();
    }

    public void StartQuake()
    {
        if (!running) StartCoroutine(Quake());
    }

    // A subtle warning cue only: no rumble audio, debris, dust, or object forces.
    public void StartWarningTremor(float tremorDuration, float tremorMagnitude)
    {
        if (!running && worldRoot)
            StartCoroutine(WarningTremor(tremorDuration, tremorMagnitude));
    }

    public void StopQuake()
    {
        if (running)
        {
            StopAllCoroutines();
            running = false;
            if (worldRoot) worldRoot.position = startPos;
        }
        if (rumbleSound) rumbleSound.Stop();
        StopFallingEffects(true);
    }

    void PrepareRumbleSound()
    {
        if (!rumbleSound) return;

        // The scene has a Play On Awake copy of this clip as well as the
        // disabled source assigned here. Silence all copies, then keep an
        // active source available for StartQuake.
        AudioClip quakeClip = rumbleSound.clip;
        AudioSource activeSource = null;
        foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!source || (source != rumbleSound && (!quakeClip || source.clip != quakeClip))) continue;

            source.playOnAwake = false;
            source.Stop();
            if (source != rumbleSound && source.isActiveAndEnabled)
                activeSource = source;
        }

        if (activeSource)
            rumbleSound = activeSource;
        else if (rumbleSound)
        {
            if (!rumbleSound.gameObject.activeSelf)
                rumbleSound.gameObject.SetActive(true);
            rumbleSound.enabled = true;
        }

        if (rumbleSound)
        {
            rumbleSound.playOnAwake = false;
            rumbleSound.loop = false;
            rumbleSound.Stop();
        }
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
        StartFallingEffects();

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
        StopFallingEffects(false);
        running = false;
    }

    IEnumerator WarningTremor(float tremorDuration, float tremorMagnitude)
    {
        running = true;
        startPos = worldRoot.position;
        float t = 0f;

        while (t < tremorDuration)
        {
            t += Time.deltaTime;
            float pulse = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(t * 2.2f));
            float n = Time.time * Mathf.Min(frequency, 5f);
            Vector3 offset = new Vector3(
                Mathf.PerlinNoise(n, 0f) - 0.5f,
                (Mathf.PerlinNoise(0f, n) - 0.5f) * 0.35f,
                Mathf.PerlinNoise(n, n) - 0.5f) * 2f * tremorMagnitude * pulse;
            worldRoot.position = startPos + offset;
            yield return null;
        }

        worldRoot.position = startPos;
        running = false;
    }

    void StartFallingEffects()
    {
        if (!fallingDust) fallingDust = CreateFallingParticles("Earthquake Dust", false);
        if (!fallingDebris) fallingDebris = CreateFallingParticles("Earthquake Debris", true);

        Transform origin = effectOrigin;
        if (!origin && Camera.main) origin = Camera.main.transform;
        if (!origin) origin = worldRoot ? worldRoot : transform;

        Vector3 overhead = origin.position + Vector3.up * 0.65f;
        fallingDust.transform.position = overhead;
        fallingDebris.transform.position = overhead + Vector3.up * 0.08f;
        fallingDust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        fallingDebris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        fallingDust.Play(true);
        fallingDebris.Play(true);
    }

    ParticleSystem CreateFallingParticles(string objectName, bool debris)
    {
        GameObject effectObject = new GameObject(objectName);
        effectObject.SetActive(false);
        effectObject.transform.SetParent(transform, false);

        var particles = effectObject.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = debris
            ? new ParticleSystem.MinMaxCurve(1.2f, 2.2f)
            : new ParticleSystem.MinMaxCurve(1.0f, 1.7f);
        main.startSpeed = 0f;
        main.startSize = debris
            ? new ParticleSystem.MinMaxCurve(0.025f, 0.085f)
            : new ParticleSystem.MinMaxCurve(0.045f, 0.13f);
        main.startColor = Color.white;
        main.gravityModifier = debris ? 0.25f : 0.04f;
        main.maxParticles = debris ? 24 : 110;

        var emission = particles.emission;
        emission.rateOverTime = debris ? 3.2f : 22f;

        var shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(5.5f, 0.04f, 5.5f);

        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.16f, 0.16f);
        velocity.y = debris
            ? new ParticleSystem.MinMaxCurve(-1.8f, -0.65f)
            : new ParticleSystem.MinMaxCurve(-0.8f, -0.28f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.16f, 0.16f);

        var colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(CreateEffectGradient(debris));

        var sizeOverLifetime = particles.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
            1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        if (debris)
        {
            if (!debrisMaterial)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) shader = Shader.Find("Standard");
                if (shader) debrisMaterial = new Material(shader) { name = "Quake Debris Material" };
            }

            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (cube && debrisMaterial)
            {
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = cube;
                renderer.sharedMaterial = debrisMaterial;
            }
            else
            {
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.sharedMaterial = GetDustMaterial();
            }
        }
        else
        {
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = GetDustMaterial();
        }

        effectObject.SetActive(true);
        return particles;
    }

    Material GetDustMaterial()
    {
        if (dustMaterial) return dustMaterial;

        Shader shader = Shader.Find("Sprites/Default");
        if (!shader) return null;

        dustTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false, true)
        {
            name = "Quake Soft Dust Texture",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color[32 * 32];
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++)
        {
            float dx = (x + 0.5f) / 16f - 1f;
            float dy = (y + 0.5f) / 16f - 1f;
            float alpha = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)), 1.7f);
            pixels[y * 32 + x] = new Color(1f, 1f, 1f, alpha);
        }
        dustTexture.SetPixels(pixels);
        dustTexture.Apply();

        dustMaterial = new Material(shader) { name = "Quake Dust Material", mainTexture = dustTexture };
        return dustMaterial;
    }

    static Gradient CreateEffectGradient(bool debris)
    {
        var gradient = new Gradient();
        Color start = debris ? new Color(0.36f, 0.33f, 0.29f) : new Color(0.68f, 0.65f, 0.59f);
        Color end = debris ? new Color(0.20f, 0.19f, 0.17f) : new Color(0.48f, 0.46f, 0.42f);
        float alpha = debris ? 0.95f : 0.3f;
        gradient.SetKeys(
            new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
            new[]
            {
                new GradientAlphaKey(alpha, 0f),
                new GradientAlphaKey(alpha * 0.65f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            });
        return gradient;
    }

    void StopFallingEffects(bool clear)
    {
        var behavior = clear
            ? ParticleSystemStopBehavior.StopEmittingAndClear
            : ParticleSystemStopBehavior.StopEmitting;
        if (fallingDust) fallingDust.Stop(true, behavior);
        if (fallingDebris) fallingDebris.Stop(true, behavior);
    }

    void OnDestroy()
    {
        if (dustMaterial) Destroy(dustMaterial);
        if (debrisMaterial) Destroy(debrisMaterial);
        if (dustTexture) Destroy(dustTexture);
    }
}
