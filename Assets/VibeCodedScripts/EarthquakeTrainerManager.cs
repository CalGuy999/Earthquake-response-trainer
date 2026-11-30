using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.UI;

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
    public Canvas trainingCanvas;

    [Header("Timers (seconds)")]
    public float beforeTime = 30f;
    public float duringTime = 60f;
    public float aftershockWait = 20f;
    public float aftershockDuration = 5f;
    public float firstAidUseTime = 45f;

    [Header("Quake strength")]
    public float mainMagnitude = 0.03f;
    public float aftershockMagnitude = 0.015f;
    public float warningTremorMagnitude = 0.008f;

    [Header("Rules")]
    public float hideGraceSeconds = 10f;       // time to get into position after shaking starts
    public float crouchHeight = 0.9f;          // head must be below this for drop/cover/hold
    public float unprotectedTolerance = 0.75f; // forgives tracking jitter
    public float moveTolerance = 0.4f;         // meters allowed before the aftershock
    public float restartDelay = 6f;

    bool failed;
    bool finished;
    bool trainingActive;
    bool firstAidDemoMode;
    bool firstAidKitUsed;
    bool firstAidTreatmentComplete;
    string currentPhase;
    Coroutine warningHapticRoutine;
    GameObject briefingPage;
    GameObject startPage;
    GameObject stopButtonObject;

    void OnEnable()
    {
        DisplacedObject.Touched += OnDisplacedTouched;
        if (health) health.onDeath.AddListener(OnPlayerDied);
        if (emergencyKit)
        {
            emergencyKit.onGrabbed.AddListener(OnKitGrabbed);
            emergencyKit.onUsed.AddListener(OnKitUsed);
        }
    }

    void OnDisable()
    {
        DisplacedObject.Touched -= OnDisplacedTouched;
        if (health) health.onDeath.RemoveListener(OnPlayerDied);
        if (emergencyKit)
        {
            emergencyKit.onGrabbed.RemoveListener(OnKitGrabbed);
            emergencyKit.onUsed.RemoveListener(OnKitUsed);
        }
    }

    void Start()
    {
        // Reuse the existing head/body hitbox so displaced props can detect player contact.
        if (health && health.GetComponent<Collider>() && !health.GetComponent<PlayerTouchCollider>())
            health.gameObject.AddComponent<PlayerTouchCollider>();

        BuildStartStopUI();
        ShowStartPage();
    }

    void BuildStartStopUI()
    {
        if (!trainingCanvas && head)
            trainingCanvas = head.GetComponentInChildren<Canvas>(true);
        if (!trainingCanvas)
            trainingCanvas = FindFirstObjectByType<Canvas>();
        if (!trainingCanvas) return;

        // XR pointers need the tracked-device raycaster to interact with world-space UI.
        var standardRaycaster = trainingCanvas.GetComponent<GraphicRaycaster>();
        if (standardRaycaster) Destroy(standardRaycaster);
        if (!trainingCanvas.GetComponent<TrackedDeviceGraphicRaycaster>())
            trainingCanvas.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();

        briefingPage = CreatePanel("Earthquake Safety Briefing", trainingCanvas.transform,
            Vector2.zero, new Vector2(540f, 540f),
            new Color(0.025f, 0.04f, 0.055f, 0.94f));
        CreateText("Briefing Heading", briefingPage.transform, "EARTHQUAKE SAFETY",
            new Vector2(0f, 225f), new Vector2(480f, 50f), 30f, FontStyles.Bold);
        CreateText("Briefing Instructions", briefingPage.transform,
            "<b>EARTHQUAKE WARNING</b>\nThis drill gives a mild tremor before stronger shaking. Real earthquakes may not provide that warning. Take cover as soon as you feel any shaking; don’t cross the room to collect belongings.\n\n" +
            "<b>WHEN SHAKING STARTS</b>\n<color=#F5C66A>Drop, Cover, Hold On.</color> Get under a sturdy table or desk nearby, cover your head and neck, and hold on. If no sturdy cover is close, crouch by an interior wall and protect your head and neck. Stay inside; avoid windows and objects that could fall.\n\n" +
            "<b>AFTER SHAKING</b>\nStay in cover through aftershocks. Once shaking stops, watch for fallen objects and check yourself and others for injuries.\n\n" +
            "<i>In this drill, practice at the marked living-room table. In a real earthquake, use sturdy cover if it is nearby.</i>",
            new Vector2(0f, -5f), new Vector2(470f, 395f), 18f, FontStyles.Normal,
            TextAlignmentOptions.TopLeft);
        CreateButton("Continue to Explore", briefingPage.transform, "CONTINUE TO EXPLORE",
            new Vector2(0f, -230f), new Vector2(300f, 58f), ShowExplorePage);

        startPage = CreatePanel("Training Start Page", trainingCanvas.transform,
            new Vector2(-205f, -100f), new Vector2(360f, 270f),
            new Color(0.025f, 0.04f, 0.055f, 0.9f));
        CreateText("Page Heading", startPage.transform, "CHOOSE YOUR SCENARIO",
            new Vector2(0f, 100f), new Vector2(340f, 36f), 24f, FontStyles.Bold);
        CreateText("Page Instructions", startPage.transform,
            "Explore the apartment, then choose a presentation scenario.",
            new Vector2(0f, 54f), new Vector2(330f, 38f), 16f, FontStyles.Normal);
        CreateButton("Start Earthquake Drill", startPage.transform, "EARTHQUAKE SAFETY DRILL",
            new Vector2(0f, -12f), new Vector2(290f, 54f), StartTraining);
        CreateButton("Start First Aid Demo", startPage.transform, "FIRST AID SHOWCASE",
            new Vector2(0f, -78f), new Vector2(290f, 54f), StartFirstAidDemo);

        stopButtonObject = CreateButton("Stop Training", trainingCanvas.transform,
            "STOP DRILL", new Vector2(285f, -155f), new Vector2(150f, 54f), StopTraining).gameObject;
        stopButtonObject.SetActive(false);
    }

    GameObject CreatePanel(string objectName, Transform parent, Vector2 position,
        Vector2 size, Color color)
    {
        var panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return panel;
    }

    void CreateText(string objectName, Transform parent, string value, Vector2 position,
        Vector2 size, float fontSize, FontStyles style,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var labelObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(parent, false);
        var rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var label = labelObject.GetComponent<TextMeshProUGUI>();
        label.text = value;
        label.font = phaseText ? phaseText.font : (instructionText ? instructionText.font : null);
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = alignment;
        label.color = Color.white;
        label.raycastTarget = false;
    }

    Button CreateButton(string objectName, Transform parent, string label, Vector2 position,
        Vector2 size, UnityEngine.Events.UnityAction action)
    {
        var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.12f, 0.35f, 0.48f, 1f);
        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        CreateText("Label", buttonObject.transform, label, Vector2.zero, size, 20f, FontStyles.Bold);
        return button;
    }

    void ShowStartPage()
    {
        trainingActive = false;
        if (briefingPage) briefingPage.SetActive(true);
        if (startPage) startPage.SetActive(false);
        if (stopButtonObject) stopButtonObject.SetActive(false);
        SetHudVisible(false);
    }

    void ShowExplorePage()
    {
        if (briefingPage) briefingPage.SetActive(false);
        if (startPage) startPage.SetActive(true);
    }

    void SetHudVisible(bool visible)
    {
        if (phaseText) phaseText.gameObject.SetActive(visible);
        if (instructionText) instructionText.gameObject.SetActive(visible);
        if (timerText) timerText.gameObject.SetActive(visible);
        if (resultText) resultText.gameObject.SetActive(visible);
    }

    public void StartTraining()
    {
        StartScenario(false);
    }

    public void StartFirstAidDemo()
    {
        StartScenario(true);
    }

    void StartScenario(bool showFirstAidDemo)
    {
        if (trainingActive || !startPage) return;
        trainingActive = true;
        firstAidDemoMode = showFirstAidDemo;
        firstAidKitUsed = false;
        firstAidTreatmentComplete = false;
        failed = false;
        finished = false;
        CancelInvoke(nameof(Restart));
        if (startPage) startPage.SetActive(false);
        if (stopButtonObject) stopButtonObject.SetActive(true);
        SetHudVisible(true);
        if (instructionText) instructionText.gameObject.SetActive(!firstAidDemoMode);
        Set(phaseText, "");
        Set(instructionText, "");
        Set(timerText, "");
        Set(resultText, "");
        StartCoroutine(Run());
    }

    public void StopTraining()
    {
        if (!trainingActive) return;
        trainingActive = false;
        CancelInvoke(nameof(Restart));
        StopAllCoroutines();
        if (health) health.SetActive(false);
        if (earthquake) earthquake.StopQuake();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    IEnumerator Run()
    {
        yield return RunBefore();  if (failed) yield break;
        yield return RunDuring();  if (failed) yield break;
        yield return RunAfter();   if (failed) yield break;
        if (firstAidDemoMode)
        {
            yield return RunFirstAidDemoStep();
            if (failed) yield break;
            Finish("FIRST AID DEMO COMPLETE — health restored.");
        }
        else
        {
            Finish("Well done! You stayed in cover through the earthquake and aftershock.");
        }
    }

    // ---------------- BEFORE ----------------
    IEnumerator RunBefore()
    {
        SetPhase("BEFORE", "Light shaking begins. Treat it as an earthquake and move into protective cover now. Take the kit only if it is right beside you; do not cross the room for it. The drill may intensify, but don't wait to protect yourself.");
        if (earthquake)
            earthquake.StartWarningTremor(beforeTime, warningTremorMagnitude);
        warningHapticRoutine = StartCoroutine(WarningHaptic(beforeTime));

        float t = beforeTime;
        bool reachedSafeLocation = false;
        while (t > 0f)
        {
            t -= Time.deltaTime;
            ShowTimer(t);
            if (IsProtected()) reachedSafeLocation = true;
            yield return null;
        }

        if (warningHapticRoutine != null)
        {
            StopCoroutine(warningHapticRoutine);
            warningHapticRoutine = null;
        }
        if (earthquake) earthquake.StopQuake();

        if (!reachedSafeLocation) Fail("You didn't find a safe location in time.");
    }

    // ---------------- DURING ----------------
    IEnumerator RunDuring()
    {
        SetPhase("DURING", "EARTHQUAKE! Get away from heavy objects and windows. Drop, cover and hold, or hide under furniture.");

        RecordMovableObjects();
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
        SetPhase("AFTER", "Stay in your safe spot and wait for a possible aftershock.");
        Vector3 startPos = Flat(head.position);
        float t = aftershockWait;
        while (t > 0f && !failed)
        {
            t -= Time.deltaTime;
            ShowTimer(t);
            if (Vector3.Distance(Flat(head.position), startPos) > moveTolerance)
            {
                Fail("You moved before the aftershock. Stay in your safe spot until it stops.");
                yield break;
            }
            yield return null;
        }

        if (failed) yield break;

        FireQuake(aftershockDuration, aftershockMagnitude, 0.3f);
        SetInstruction("Aftershock! Stay in your safe spot until the shaking stops.");
        t = aftershockDuration;
        while (t > 0f && !failed)
        {
            t -= Time.deltaTime;
            ShowTimer(t);
            if (Vector3.Distance(Flat(head.position), startPos) > moveTolerance)
            {
                Fail("You moved during the aftershock. Stay in your safe spot until it stops.");
                yield break;
            }
            yield return null;
        }
    }

    IEnumerator RunFirstAidDemoStep()
    {
        if (!health || !emergencyKit)
        {
            Fail("The first-aid showcase needs the health system and emergency kit.");
            yield break;
        }

        currentPhase = "FIRST AID KIT";
        Set(phaseText, currentPhase);
        SetInstruction("");
        emergencyKit.ResetUsed();
        health.SetActive(false);
        health.ApplyDamage(health.maxHealth * 0.65f);

        float t = firstAidUseTime;
        while (t > 0f && !firstAidTreatmentComplete && !failed)
        {
            t -= Time.deltaTime;
            ShowTimer(t);
            yield return null;
        }

        if (!firstAidTreatmentComplete && !failed)
            Fail("The first-aid kit was not used before the showcase timer expired.");
    }

    // ---------------- Helpers ----------------
    bool IsProtected()
    {
        Vector3 p = head.position;
        float headHeight = p.y - xrOrigin.position.y;   // assumes Floor tracking origin
        if (headHeight < crouchHeight)
            return true;

        if (safeZones != null)
        {
            foreach (var z in safeZones)
            {
                if (!z || !z.Contains(p)) continue;
                if (z.type == SafeZone.Type.UnderFurniture) return true;
            }
        }
        return false;
    }

    void RecordMovableObjects()
    {
        foreach (var body in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        {
            if (!body || body.isKinematic) continue;
            if (body.GetComponentInParent<TaskObject>()) continue;
            if (body.GetComponentInParent<PlayerTouchCollider>()) continue;

            if (!body.TryGetComponent(out DisplacedObject displaced))
                displaced = body.gameObject.AddComponent<DisplacedObject>();
            displaced.RecordStart();
        }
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

    IEnumerator WarningHaptic(float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            if (hapticPlayers != null)
                foreach (var h in hapticPlayers)
                    if (h) h.SendHapticImpulse(0.12f, 0.08f);
            yield return new WaitForSeconds(0.65f);
            t += 0.65f;
        }
    }

    void OnDisplacedTouched(DisplacedObject d) { Fail("You touched a displaced object."); }
    void OnPlayerDied() { Fail("You were hit by too many falling objects."); }

    void OnKitGrabbed()
    {
        if (trainingActive && currentPhase == "BEFORE")
            SetInstruction("Kit collected. Move into protective cover now; don't wait for stronger shaking.");
    }

    void OnKitUsed()
    {
        if (!trainingActive || !firstAidDemoMode || currentPhase != "FIRST AID KIT" || firstAidKitUsed)
            return;

        firstAidKitUsed = true;
        Set(resultText, "FIRST AID APPLIED");
        StartCoroutine(ShowFirstAidTreatment());
    }

    IEnumerator ShowFirstAidTreatment()
    {
        float startHealth = health.Health;
        float duration = 1.5f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            health.SetHealth(Mathf.Lerp(startHealth, health.maxHealth, Mathf.Clamp01(t / duration)));
            yield return null;
        }

        health.SetHealth(health.maxHealth);
        firstAidTreatmentComplete = true;
    }

    void Fail(string reason)
    {
        if (failed || finished) return;
        failed = true;
        Finish("FAILED: " + reason);
    }

    void Finish(string message)
    {
        if (finished) return;
        finished = true;
        trainingActive = false;
        if (health) health.SetActive(false);
        if (earthquake) earthquake.StopQuake();
        if (stopButtonObject) stopButtonObject.SetActive(false);
        Set(phaseText, failed ? "TRY AGAIN" : "COMPLETE");
        Set(instructionText, "");
        Set(resultText, message);
        Invoke(nameof(Restart), restartDelay);
    }

    void Restart() { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    void SetPhase(string phase, string instruction)
    {
        currentPhase = phase;
        Set(phaseText, phase);
        Set(instructionText, instruction);
    }
    void SetInstruction(string s)
    {
        if (firstAidDemoMode) return;
        Set(instructionText, s);
    }
    void ShowTimer(float t) { Set(timerText, Mathf.CeilToInt(Mathf.Max(0f, t)).ToString()); }
    static void Set(TMP_Text label, string s) { if (label) label.text = s; }
}
