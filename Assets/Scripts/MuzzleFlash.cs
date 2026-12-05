using UnityEngine;

/// <summary>
/// Destello en la punta de la pistola: una forma brillante y una luz que se prenden
/// por un instante cada vez que disparas.
/// </summary>
public class MuzzleFlash : MonoBehaviour
{
    public GameObject flashVisual;   // forma amarilla brillante
    public Light flashLight;         // luz que ilumina alrededor
    public float duration = 0.06f;
    public float lightIntensity = 6f;

    float hideTime;
    Vector3 baseScale;

    void Awake()
    {
        if (flashVisual != null) baseScale = flashVisual.transform.localScale;
        Hide();
    }

    void Update()
    {
        if (Time.time >= hideTime) Hide();
        else if (flashLight != null)
            flashLight.intensity = lightIntensity * ((hideTime - Time.time) / duration); // se apaga gradualmente
    }

    public void Play()
    {
        hideTime = Time.time + duration;
        if (flashVisual != null)
        {
            flashVisual.SetActive(true);
            // Rotación y tamaño al azar para que cada destello se vea distinto.
            flashVisual.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            flashVisual.transform.localScale = baseScale * Random.Range(0.8f, 1.25f);
        }
        if (flashLight != null)
        {
            flashLight.enabled = true;
            flashLight.intensity = lightIntensity;
        }
    }

    void Hide()
    {
        if (flashVisual != null) flashVisual.SetActive(false);
        if (flashLight != null) flashLight.enabled = false;
    }
}
