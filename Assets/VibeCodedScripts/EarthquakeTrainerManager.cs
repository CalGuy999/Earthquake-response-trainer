using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

public class EarthquakeTrainerManager : MonoBehaviour
{
    [Header("References")]
    public Earthquake earthquake;
    public PlayerHealth health;
    public Transform xrOrigin;          // XR Origin Hands (XR Rig)
    public Transform head;              // Main Camera
    public TaskObject emergencyKit;
    public TaskObject phone;
    public SafeZone[] safeZones;
    public HapticImpulsePlayer[] hapticPlayers;   // left + right controller/hand

    [Header("UI (all optional)")]
    public TMP_Text phaseText;
    public TMP_Text instructionText;
    public TMP_Text timerText;
    public TMP_Text resultText;

    [Header("Timers (seconds)")]
    public float beforeTime = 30f;
    public float duringTime = 60f;
    public float afterTime = 60f;
    public float aftershockWait = 20f;
    public float aftershockDuration = 5f;

    [Header("Quake strength")]
    public float mainMagnitude = 0.03f;
    public float aftershockMagnitude = 0.015f;

    [Header("Rules")]
    public float hideGraceSeconds = 10f;       // time to get into position after shaking starts
    public float crouchHeight = 0.9f;          // head must be below this for drop/cover/hold
    public float unprotectedTolerance = 0.75f; // forgives tracking jitter
    public float moveTolerance = 0.4f;         // meters allowed before the aftershock
    public float restartDelay = 6f;

    bool failed;
    bool finished;

    void OnEnable()
    {
        DisplacedObject.Touched += OnDisplacedTouched;
        if (health) health.onDeath.AddListener(OnPlayerDied);
    }

    void OnDisable()
    {
        DisplacedObject.Touched -= OnDisplacedTouched;
        if (health) health.onDeath.RemoveListener(OnPlayerDied);
    }

    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        yield return RunBefore();  if (failed) yield break;
        yield return RunDuring();  if (failed) yield break;
        yield return RunAfter();   if (failed) yield break;
        Finish("Well done! You followed the earthquake safety steps.");
    }

    // ---------------- BEFORE ----------------
    IEnumerator RunBefore()
    {
        SetPhase("BEFORE", "Grab the emergency kit and find a safe spot in the apartment.");
        float t = beforeTime;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            ShowTimer(t);
            yield return null;
        }
        if (!emergencyKit.Grabbed) Fail("You didn't grab the emergency kit.");
    }

    // ---------------- DURING ----------------
    IEnumerator RunDuring()
    {
        SetPhase("DURING", "EARTHQUAKE! Get away from heavy objects and windows. Drop, cover and hold, or hide under furniture.");

        foreach (var d in FindObjectsByType<DisplacedObject>(FindObjectsSortMode.None)) d.RecordStart();
        health.ResetHealth();
        health.SetActive(true);
        FireQuake(duringTime, mainMagnitude, 0.6f);

        float t = duringTime, elapsed = 0f, unprotected = 0f;
        bool hasHidden = false;

        while (t > 0f && !failed)
        {
            float dt = Time.deltaTime;
            t -= dt;
            elapsed += dt;
            ShowTimer(t);

            if (IsProtected())
            {
                hasHidden = true;
                unprotected = 0f;
            }
            else if (hasHidden)
            {
                unprotected += dt;
                if (unprotected > unprotectedTolerance)
                {
                    Fail("You moved away or stood up while the earthquake was still happening.");
                    break;
                }
            }
            else if (elapsed > hideGraceSeconds)
            {
                Fail("You didn't hide under furniture or drop, cover and hold in a safe spot.");
                break;
            }
            yield return null;
        }

        health.SetActive(false);
        if (failed) yield break;

        foreach (var d in FindObjectsByType<DisplacedObject>(FindObjectsSortMode.None)) d.EvaluateDisplacement();
    }

    // ---------------- AFTER ----------------
    IEnumerator RunAfter()
    {
        SetPhase("AFTER", "Stay where you are and wait for the aftershock.");
        emergencyKit.ResetUsed();
        phone.ResetUsed();

        Vector3 startPos = Flat(head.position);
        float t = afterTime, elapsed = 0f;
        bool aftershockFired = false, canAct = false;

        while (t > 0f && !failed)
        {
            float dt = Time.deltaTime;
            t -= dt;
            elapsed += dt;
            ShowTimer(t);

            if (!aftershockFired && elapsed >= aftershockWait)
            {
                aftershockFired = true;
                FireQuake(aftershockDuration, aftershockMagnitude, 0.3f);
                SetInstruction("Aftershock! Stay put until it stops.");
            }
            if (aftershockFired && !canAct && elapsed >= aftershockWait + aftershockDuration)
            {
                canAct = true;
                SetInstruction("Use the emergency kit, check if the phone works, and stay away from fallen objects.");
            }

            if (!canAct)
            {
                if (Vector3.Distance(Flat(head.position), startPos) > moveTolerance ||
                    emergencyKit.Used || phone.Used)
                {
                    Fail("You moved too soon. Wait for the aftershock to finish.");
                    break;
                }
            }
            else if (emergencyKit.Used && phone.Used)
            {
                break;   // both tasks done, finish early
            }
            yield return null;
        }

        if (failed) yield break;
        if (!emergencyKit.Used) Fail("You didn't use the emergency kit.");
        else if (!phone.Used) Fail("You didn't check if the phone works.");
    }

    // ---------------- Helpers ----------------
    bool IsProtected()
    {
        Vector3 p = head.position;
        float headHeight = p.y - xrOrigin.position.y;   // assumes Floor tracking origin
        foreach (var z in safeZones)
        {
            if (!z || !z.Contains(p)) continue;
            if (z.type == SafeZone.Type.UnderFurniture || headHeight < crouchHeight) return true;
        }
        return false;
    }

    void FireQuake(float duration, float magnitude, float hapticStrength)
    {
        earthquake.duration = duration;
        earthquake.magnitude = magnitude;
        earthquake.StartQuake();
        StartCoroutine(HapticRumble(duration, hapticStrength));
    }

    IEnumerator HapticRumble(float duration, float strength)
    {
        float t = 0f;
        while (t < duration)
        {
            float envelope = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
            foreach (var h in hapticPlayers)
                if (h) h.SendHapticImpulse(strength * envelope, 0.1f);
            t += 0.1f;
            yield return new WaitForSeconds(0.1f);
        }
    }

    void OnDisplacedTouched(DisplacedObject d) { Fail("You touched a displaced object."); }
    void OnPlayerDied() { Fail("You were hit by too many falling objects."); }

    void Fail(string reason)
    {
        if (failed || finished) return;
        failed = true;
        Finish("FAILED: " + reason);
    }

    void Finish(string message)
    {
        finished = true;
        Set(phaseText, failed ? "TRY AGAIN" : "COMPLETE");
        Set(instructionText, "");
        Set(resultText, message);
        Invoke(nameof(Restart), restartDelay);
    }

    void Restart() { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    void SetPhase(string phase, string instruction) { Set(phaseText, phase); Set(instructionText, instruction); }
    void SetInstruction(string s) { Set(instructionText, s); }
    void ShowTimer(float t) { Set(timerText, Mathf.CeilToInt(Mathf.Max(0f, t)).ToString()); }
    static void Set(TMP_Text label, string s) { if (label) label.text = s; }
}
