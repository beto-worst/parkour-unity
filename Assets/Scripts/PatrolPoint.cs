using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Punto de patrulla para los zombies (equivalente a los Target Points de Unreal).
/// Ponlos sobre el piso; los zombies caminan entre ellos usando el NavMesh.
/// </summary>
public class PatrolPoint : MonoBehaviour
{
    static readonly List<PatrolPoint> all = new List<PatrolPoint>();
    static readonly List<PatrolPoint> candidates = new List<PatrolPoint>();

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    /// <summary>Elige un punto al azar dentro del radio (si no hay ninguno cerca, cualquiera).</summary>
    public static PatrolPoint GetRandomNear(Vector3 from, float radius)
    {
        if (all.Count == 0) return null;

        candidates.Clear();
        foreach (PatrolPoint p in all)
        {
            float d = Vector3.Distance(from, p.transform.position);
            if (d > 1.5f && d <= radius) candidates.Add(p); // > 1.5 para no elegir el mismo donde ya está
        }

        if (candidates.Count == 0) return all[Random.Range(0, all.Count)];
        return candidates[Random.Range(0, candidates.Count)];
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.9f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.5f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 2f);
    }
}
