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

    void Update()
    {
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