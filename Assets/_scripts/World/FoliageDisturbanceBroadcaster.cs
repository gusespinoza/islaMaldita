using Fusion;
using UnityEngine;

// Va en el mismo GameObject que PlayerMovement (o cualquiera con Object.HasInputAuthority).
// Publica posición Y si te estás moviendo como propiedades GLOBALES de shader: cualquier
// material en la escena puede leerlas sin que tengas que asignar referencias a mano.
public class FoliageDisturbanceBroadcaster : NetworkBehaviour
{
    [SerializeField] private float _movementThreshold = 0.0001f; // filtra ruido de precisión float

    private static readonly int PlayerPositionId = Shader.PropertyToID("_PlayerPosition");
    private static readonly int PlayerMovingId = Shader.PropertyToID("_PlayerMoving");

    private Vector3 _lastPosition;

    public override void Render()
    {
        // Solo el jugador local necesita empujar esto — no tiene sentido que la posición
        // de jugadores remotos compita por la misma variable global de un solo valor.
        if (!Object.HasInputAuthority) return;

        Shader.SetGlobalVector(PlayerPositionId, transform.position);

        float movedSqr = (transform.position - _lastPosition).sqrMagnitude;
        float isMoving = movedSqr > _movementThreshold ? 1f : 0f;
        Shader.SetGlobalFloat(PlayerMovingId, isMoving);

        _lastPosition = transform.position;
    }
}