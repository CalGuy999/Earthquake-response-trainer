using UnityEngine;
using UnityEngine.SceneManagement;

public class WinPopup : MonoBehaviour
{
    [Tooltip("The child Panel that holds the text and buttons.")]
    [SerializeField] GameObject panel;

    [SerializeField] float distance = 1.2f;
    [SerializeField] float heightOffset = 0f;

    void Awake()
    {
        if (panel) panel.SetActive(false);
    }
    [ContextMenu("Test Show")]
    public void Show()
    {
        var cam = Camera.main;
        if (cam)
        {
            // Place the popup in front of where the player is looking, level with their head.
            Vector3 flatForward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            if (flatForward == Vector3.zero) flatForward = cam.transform.forward;

            transform.position = cam.transform.position + flatForward * distance + Vector3.up * heightOffset;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
        panel.SetActive(true);
    }

    public void Hide() => panel.SetActive(false);

    public void Restart() =>
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
}