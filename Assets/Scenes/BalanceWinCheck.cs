using JusticeScale.Scripts;
using JusticeScale.Scripts.Scales;
using UnityEngine;
using UnityEngine.Events;

public class BalanceWinCheck : MonoBehaviour
{
    [SerializeField] ScaleController controller;
    [SerializeField] Scale leftScale;
    [SerializeField] Scale rightScale;

    [Tooltip("Max weight difference that still counts as balanced.")]
    [SerializeField] float tolerance = 0.05f;

    [Tooltip("Each side must hold at least this much weight.")]
    [SerializeField] float minWeightPerSide = 0.1f;

    [Tooltip("Seconds it must stay balanced.")]
    [SerializeField] float holdTime = 1.5f;

    public UnityEvent onBalanced;
    public UnityEvent onUnbalanced;

    float timer;
    bool won;
void Awake()
{
    if (!controller) controller = GetComponent<ScaleController>();

    if (!leftScale || !rightScale)
    {
        var scales = GetComponentsInChildren<Scale>();
        if (scales.Length >= 2)
        {
            leftScale = scales[0];
            rightScale = scales[1];
        }
        else
        {
            Debug.LogError($"BalanceWinCheck expected 2 Scale components under {name}, found {scales.Length}.", this);
        }
    }
}

void Update()
{
    if (!controller || !leftScale || !rightScale)
    {
        Debug.LogError(
            $"BalanceWinCheck is missing references: " +
            $"controller={(controller ? "ok" : "EMPTY")}, " +
            $"leftScale={(leftScale ? "ok" : "EMPTY")}, " +
            $"rightScale={(rightScale ? "ok" : "EMPTY")}", this);
        enabled = false; // stop spamming the console every frame
        return;
    }

    bool bothLoaded = leftScale.TotalWeight >= minWeightPerSide
                   && rightScale.TotalWeight >= minWeightPerSide;

        bool level = bothLoaded
                  && Mathf.Abs(controller.WeightDifference) <= tolerance;

        if (level)
        {
            timer += Time.deltaTime;
            if (!won && timer >= holdTime)
            {
                won = true;
                onBalanced.Invoke();
            }
        }
        else
        {
            timer = 0f;
            if (won)
            {
                won = false;
                onUnbalanced.Invoke();
            }
        }
    }
}