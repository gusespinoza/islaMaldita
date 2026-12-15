using Fusion;
using UnityEngine;

namespace FusionDemo
{
    public class ToolPickup : NetworkBehaviour, IInteractable
    {
        [SerializeField] private ToolType _toolType;

        public void Interact(NetworkRunner runner, PlayerRef playerInteracting)
        {
            if (!Object.HasStateAuthority) return;

            var playerObj = runner.GetPlayerObject(playerInteracting);
            if (playerObj != null && playerObj.TryGetBehaviour<PlayerTool>(out var tool))
            {
                tool.EquipTool(_toolType);
                Runner.Despawn(Object);
            }
        }
    }
}