using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Paused, Dead }

/// <summary>
/// Scene-scoped game manager: score, pause/death state, cursor lock, save/load flow.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("References")]
    public PlayerController player;
    public PlayerHealth playerHealth;
    public PlayerGun playerGun;
    public MenuController menu;

    public int Score { get; private set; }
    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (SaveSystem.PendingLoad)
        {
            SaveSystem.PendingLoad = false;
            ApplySave(SaveSystem.Load());
        }
        SetCursorLocked(true);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void AddScore(int amount)
    {
        Score += amount;
    }

    public void SetScore(int value) => Score = value;

    // ---- Pause ----

    public void TogglePause()
    {
        if (State == GameState.Dead) return;
        if (State == GameState.Playing) Pause();
        else Resume();
    }

    public void Pause()
    {
        State = GameState.Paused;
        Time.timeScale = 0f;
        SetCursorLocked(false);
        if (menu != null) menu.ShowPausePanel(true);
    }

    public void Resume()
    {
        State = GameState.Playing;
        Time.timeScale = 1f;
        SetCursorLocked(true);
        if (menu != null) menu.ShowPausePanel(false);
    }

    // ---- Death ----

    public void OnPlayerDied()
    {
        State = GameState.Dead;
        SetCursorLocked(false);
        if (menu != null) menu.ShowDeathPanel(true);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---- Save / Load ----

    public void SaveGame()
    {
        if (player == null || playerHealth == null) return;
        SaveSystem.Save(new SaveData
        {
            posX = player.transform.position.x,
            posY = player.transform.position.y,
            posZ = player.transform.position.z,
            rotY = player.transform.eulerAngles.y,
            health = playerHealth.CurrentHealth,
            stamina = player.Stamina,
            score = Score,
            hasAmmo = playerGun != null,
            ammoInMag = playerGun != null ? playerGun.AmmoInMag : 0,
            reserveAmmo = playerGun != null ? playerGun.ReserveAmmo : 0,
        });
    }

    /// <summary>Reloads the scene, then applies the save file once the fresh scene starts.</summary>
    public void LoadGame()
    {
        if (!SaveSystem.HasSave()) return;
        SaveSystem.PendingLoad = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void ApplySave(SaveData data)
    {
        if (data == null || player == null || playerHealth == null) return;
        player.Teleport(new Vector3(data.posX, data.posY, data.posZ), data.rotY);
        player.SetStamina(data.stamina);
        playerHealth.SetHealth(data.health);
        Score = data.score;
        if (data.hasAmmo && playerGun != null)
            playerGun.SetAmmo(data.ammoInMag, data.reserveAmmo);
    }

    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
