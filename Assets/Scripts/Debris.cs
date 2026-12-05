using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pedazo de un objeto destruido. Después de "lifetime" segundos se encoge y desaparece.
/// Hay un máximo de pedazos en el mapa: si se pasa, los más viejos desaparecen antes (optimización).
/// </summary>
public class Debris : MonoBehaviour
{
    public static int MaxDebris = 150;
    public static int Alive { get; private set; }
    static readonly Queue<Debris> queue = new Queue<Debris>();

    public float lifetime = 4f;
    public float shrinkTime = 0.6f;

    float born;
    Vector3 startScale;
    bool expiring;

    void Start()
    {
        born = Time.time;
        startScale = transform.localScale;
        Alive++;
        queue.Enqueue(this);

        // Demasiados pedazos: el más viejo empieza a desaparecer ya.
        while (Alive > MaxDebris && queue.Count > 0)
        {
            Debris old = queue.Dequeue();
            if (old != null && !old.expiring) { old.ExpireNow(); break; }
        }
    }

    void OnDestroy() => Alive--;

    void ExpireNow()
    {
        expiring = true;
        lifetime = Time.time - born;
    }

    void Update()
    {
        float age = Time.time - born;
        if (age < lifetime) return;
        expiring = true;
        float t = (age - lifetime) / shrinkTime;
        if (t >= 1f) { Destroy(gameObject); return; }
        transform.localScale = startScale * (1f - t);
    }
}
