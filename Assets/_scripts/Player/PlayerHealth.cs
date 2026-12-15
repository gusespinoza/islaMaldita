using Fusion;
using UnityEngine;

public class PlayerHealth : NetworkBehaviour
{
    [SerializeField] private NetworkPrefabRef _bodyPrefab;

    [Networked] public NetworkBool IsEliminated { get; private set; }

    public void Eliminate()
    {
        if (!Object.HasStateAuthority) return;
        if (IsEliminated) return; // evita spawnear un segundo cuerpo si Eliminate() se llama más de una vez

        IsEliminated = true;
        Debug.Log($"Jugador {Object.InputAuthority} fue eliminado.");

        if (_bodyPrefab.IsValid)
        {
            Runner.Spawn(_bodyPrefab, transform.position, transform.rotation);
        }
        else
        {
            Debug.LogWarning("PlayerHealth: falta asignar _bodyPrefab en el Inspector, no se spawneó cuerpo.");
        }
    }
}