using Fusion;
using UnityEngine;

namespace FusionDemo
{
    public class ResourceNode : NetworkBehaviour, IInteractable
    {
        [SerializeField] private MaterialType _materialType;
        [SerializeField] private int _amountPerHit = 1;
        [SerializeField] private int _hitsToDeplete = 3;
        [SerializeField] private float _respawnTime = 15f;
        [SerializeField] private bool _canRespawn = true;
        [SerializeField] private Collider _collider; // se asigna sola en Spawned() si la dejas vacía

        [Networked] private int _hitsRemaining { get; set; }
        [Networked] private bool _isDepleted { get; set; }
        [Networked] private TickTimer _respawnTimer { get; set; }
        [Networked] private NetworkBool _lastHitBonus { get; set; }

        public int HitsRemaining => Object != null && Object.IsValid ? _hitsRemaining : 0;
        public int HitsToDeplete => _hitsToDeplete;
        public bool IsDepleted => _isDepleted;
        public bool LastHitWasBonus => _lastHitBonus;

        public override void Spawned()
        {
            _hitsRemaining = _hitsToDeplete;

            if (_collider == null)
            {
                _collider = GetComponent<Collider>();
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (_canRespawn && _isDepleted && _respawnTimer.Expired(Runner))
            {
                _isDepleted = false;
                _hitsRemaining = _hitsToDeplete;
            }
        }

        public override void Render()
        {
            // Puramente visual/físico, no afecta la simulación en sí — por eso va en Render()
            // y no en FixedUpdateNetwork(). Cubre ambos sentidos: se apaga al agotarse,
            // se prende solo cuando FixedUpdateNetwork() lo vuelve a poner disponible.
            if (_collider != null)
            {
                _collider.enabled = !_isDepleted;
            }
        }

        public void Interact(NetworkRunner runner, PlayerRef playerInteracting)
        {
            if (_isDepleted) return;

            var playerObj = runner.GetPlayerObject(playerInteracting);
            int amount = _amountPerHit;
            bool hasBonus = false;

            if (playerObj != null && playerObj.TryGetBehaviour<PlayerTool>(out var tool))
            {
                hasBonus = (_materialType == MaterialType.Wood && tool.EquippedTool == ToolType.Axe)
                         || ((_materialType == MaterialType.Liana || _materialType == MaterialType.Fiber) && tool.EquippedTool == ToolType.Machete);

                if (hasBonus) amount *= 2;
            }

            if (playerObj != null && playerObj.TryGetBehaviour<PlayerInventory>(out var inventory))
            {
                inventory.AddMaterial(_materialType, amount);
            }

            _hitsRemaining--;
            _lastHitBonus = hasBonus;

            if (_hitsRemaining <= 0)
            {
                _isDepleted = true;
                _respawnTimer = TickTimer.CreateFromSeconds(Runner, _respawnTime);
            }
        }
    }
}