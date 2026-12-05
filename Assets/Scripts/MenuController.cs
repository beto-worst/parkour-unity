using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pause menu (Esc) and death screen panels. Button handlers are public so the
/// scene builder can wire them as persistent onClick listeners.
/// </summary>
public class MenuController : MonoBehaviour
{
    public GameObject pausePanel;
    public GameObject deathPanel;
    public Text feedbackText;

    float feedbackUntil;

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame
            && GameManager.Instance != null)
        {
            GameManager.Instance.TogglePause();
        }

        // Uses unscaled time because the game is paused while this shows.
        if (feedbackText != null && feedbackText.enabled && Time.unscaledTime > feedbackUntil)
            feedbackText.enabled = false;
    }

    public void ShowPausePanel(bool show)
    {
        if (pausePanel != null) pausePanel.SetActive(show);
        if (!show && feedbackText != null) feedbackText.enabled = false;
    }

    public void ShowDeathPanel(bool show)
    {
        if (deathPanel != null) deathPanel.SetActive(show);
    }

    // ---- Button handlers ----

    public void OnResumeClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.Resume();
    }

    public void OnSaveClicked()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.SaveGame();
        ShowFeedback("Game saved!");
    }

    public void OnLoadClicked()
    {
        if (GameManager.Instance == null) return;
        if (!SaveSystem.HasSave())
        {
            ShowFeedback("No save file found.");
            return;
        }
        GameManager.Instance.LoadGame();
    }

    public void OnRestartClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.RestartGame();
    }

    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void ShowFeedback(string message)
    {
        if (feedbackText == null) return;
        feedbackText.text = message;
        feedbackText.enabled = true;
        feedbackUntil = Time.unscaledTime + 2f;
    }
}
