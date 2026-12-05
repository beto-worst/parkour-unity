using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Updates the health bar, stamina bar, score text and ammo counter every frame.
/// </summary>
public class HUDController : MonoBehaviour
{
    public PlayerHealth playerHealth;
    public PlayerController playerController;
    public PlayerGun playerGun;
    public Image healthFill;
    public Image staminaFill;
    public Text scoreText;
    public Text ammoText;

    void Update()
    {
        if (playerHealth != null && healthFill != null)
            healthFill.fillAmount = playerHealth.CurrentHealth / playerHealth.maxHealth;

        if (playerController != null && staminaFill != null)
            staminaFill.fillAmount = playerController.Stamina / playerController.maxStamina;

        if (scoreText != null && GameManager.Instance != null)
            scoreText.text = $"Score: {GameManager.Instance.Score}";

        if (playerGun != null && ammoText != null)
        {
            if (playerGun.IsReloading)
                ammoText.text = "Recargando...";
            else
                ammoText.text = $"Balas: {playerGun.AmmoInMag} / {playerGun.ReserveAmmo}";

            // Rojo cuando ya no queda nada.
            ammoText.color = (playerGun.AmmoInMag == 0 && playerGun.ReserveAmmo == 0)
                ? new Color(1f, 0.35f, 0.35f)
                : Color.white;
        }
    }
}
