using Unity.AI.Navigation;
using UnityEngine;

/// <summary>
/// Genera el NavMesh al iniciar el juego si todavía no se ha horneado (Bake).
/// El NavMeshSurface en modo "Volume" es el equivalente al NavMesh Bounds Volume de Unreal:
/// la caja define el área navegable de las entidades.
/// </summary>
[DefaultExecutionOrder(-500)]
[RequireComponent(typeof(NavMeshSurface))]
public class NavMeshBaker : MonoBehaviour
{
    void Awake()
    {
        NavMeshSurface surface = GetComponent<NavMeshSurface>();
        if (surface.navMeshData == null)
            surface.BuildNavMesh();
    }
}
