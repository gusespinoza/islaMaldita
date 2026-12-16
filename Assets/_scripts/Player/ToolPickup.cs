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
            if (_toolType != ToolType.Axe && _toolType != ToolType.Machete && _toolType != ToolType.Hammer)
            {
                Debug.LogError($"{nameof(ToolPickup)} on '{name}' has an invalid tool type.", this);
                return;
            }

            var playerObj = runner.GetPlayerObject(playerInteracting);
            if (playerObj != null && playerObj.TryGetBehaviour<PlayerTool>(out var tool))
            {
                if (!tool.Object.HasStateAuthority)
                {
                    Debug.LogWarning($"{nameof(ToolPickup)} cannot equip '{playerObj.name}' without its state authority.", this);
                    return;
                }
                tool.EquipTool(_toolType);
                Runner.Despawn(Object);
            }
        }
    }
}