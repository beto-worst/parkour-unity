using UnityEngine;

/// <summary>Lo implementan los NPCs que reaccionan cuando el jugador entra a su Trigger.</summary>
public interface IPlayerTriggerListener
{
    void OnPlayerEnter();
    void OnPlayerExit();
}

/// <summary>
/// Trigger Volume de interacción. Va en un hijo del NPC con un collider "Is Trigger"
/// y avisa al NPC (padre) cuando el jugador entra o sale.
/// </summary>
[RequireComponent(typeof(Collider))]
public class InteractTrigger : MonoBehaviour
{
    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        IPlayerTriggerListener listener = GetComponentInParent<IPlayerTriggerListener>();
        if (listener != null) listener.OnPlayerEnter();
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        IPlayerTriggerListener listener = GetComponentInParent<IPlayerTriggerListener>();
        if (listener != null) listener.OnPlayerExit();
    }

    void OnDrawGizmos()
    {
        SphereCollider sphere = GetComponent<SphereCollider>();
        if (sphere == null) return;
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.35f);
        Gizmos.DrawWireSphere(transform.TransformPoint(sphere.center),
            sphere.radius * transform.lossyScale.x);
    }
}
