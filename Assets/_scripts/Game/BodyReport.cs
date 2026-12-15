using Fusion;
using UnityEngine;

namespace FusionDemo
{
    // Va en el prefab del cuerpo: requiere NetworkObject + un Collider (no-trigger
    // o trigger según cómo filtres en PlayerInteract) para que el OverlapSphere
    // de PlayerInteract lo detecte igual que a un ResourceNode.
    [RequireComponent(typeof(NetworkObject))]
    public class BodyReport : NetworkBehaviour, IInteractable
    {
        public void Interact(NetworkRunner runner, PlayerRef player)
        {
            var roundManager = RoundManager.Instance;
            if (roundManager == null) return;

            roundManager.RPC_ReportBody(player, Object.Id);
        }
    }
}