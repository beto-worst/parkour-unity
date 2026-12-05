using UnityEngine;

/// <summary>
/// Spinning, bobbing coin. Collecting it adds score, plays a VFX burst, and destroys it.
/// </summary>
public class Coin : MonoBehaviour
{
    public int value = 10;
    public AudioClip pickupSound;
    public float spinSpeed = 120f;
    public float bobAmplitude = 0.15f;
    public float bobFrequency = 2f;

    Vector3 basePosition;
    float phase;

    void Start()
    {
        basePosition = transform.position;
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobFrequency + phase) * bobAmplitude);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (GameManager.Instance != null)
            GameManager.Instance.AddScore(value);
        VFX.CoinBurst(transform.position);
        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, 0.9f);
        Destroy(gameObject);
    }
}
