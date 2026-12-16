using Fusion;
using UnityEngine;

public class PlayerInteract : NetworkBehaviour
{
    [SerializeField] private float _interactRadius = 1.25f;
    [SerializeField] private Animator _animator;
    [SerializeField] private float _harvestCooldown = 0.9f;
    [SerializeField, Range(-1f, 1f)] private float _interactMinFacingDot = 0.4f; // ~66°: qué tan de frente hay que estar mirando el objetivo

    [Networked] private NetworkButtons _prevInputButtons { get; set; }
    private Collider[] _interactQueryResult = new Collider[16];

    [Networked] private float _harvestCooldownTimer { get; set; }

    [Networked] private int _harvestEventId { get; set; }
    private int _lastRenderedHarvestEventId;

    private bool IsMatchPlaying =>
        RoundManager.Instance != null && RoundManager.Instance.State == MatchState.Playing;

    public override void FixedUpdateNetwork()
    {
        if (Object.HasStateAuthority && Runner.GetPlayerObject(Object.InputAuthority) != Object) return;

        if (GetInput<NetworkInputData>(out var input))
        {
            bool interactPressed = input.Buttons.WasPressed(_prevInputButtons, InputButton.Interact);

            if (_harvestCooldownTimer > 0f)
            {
                _harvestCooldownTimer -= Runner.DeltaTime;
            }

            bool isEliminated = TryGetBehaviour<PlayerHealth>(out var health) && health.IsEliminated;
            if (interactPressed && IsMatchPlaying && !isEliminated)
            {
                int hits;
                bool bufferFull;
                do
                {
                    hits = Runner.GetPhysicsScene().OverlapSphere(transform.position, _interactRadius,
                        _interactQueryResult, -1, QueryTriggerInteraction.UseGlobal);
                    bufferFull = hits == _interactQueryResult.Length;
                    if (bufferFull) System.Array.Resize(ref _interactQueryResult, _interactQueryResult.Length * 2);
                }
                while (bufferFull);

                FusionDemo.IInteractable closest = null;
                Vector3 closestDirection = Vector3.zero;
                float closestDistance = float.PositiveInfinity;
                bool closestIsResource = false;
                for (int i = 0; i < hits; i++)
                {
                    Collider hitCollider = _interactQueryResult[i];
                    if (hitCollider == null || hitCollider.transform.IsChildOf(transform)) continue;

                    var interactable = hitCollider.GetComponentInParent<FusionDemo.IInteractable>();
                    if (interactable == null) continue;

                    bool isResource = hitCollider.GetComponentInParent<FusionDemo.ResourceNode>() != null;
                    if (isResource && _harvestCooldownTimer > 0f) continue;

                    Vector3 toTarget = hitCollider.transform.position - transform.position;
                    toTarget.y = 0f;
                    Vector3 direction = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector3.zero;
                    if (direction != Vector3.zero && Vector3.Dot(transform.forward, direction) < _interactMinFacingDot)
                        continue;

                    float distance = (hitCollider.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
                    if (distance >= closestDistance) continue;
                    closest = interactable;
                    closestDirection = direction;
                    closestDistance = distance;
                    closestIsResource = isResource;
                }

                if (closest != null)
                {
                    if (closestDirection != Vector3.zero)
                        transform.rotation = Quaternion.LookRotation(closestDirection, Vector3.up);

                    // Solo la autoridad aplica efectos; el cliente conserva la respuesta visual.
                    if (Object.HasStateAuthority) closest.Interact(Runner, Object.InputAuthority);

                    if (closestIsResource)
                    {
                        _harvestCooldownTimer = _harvestCooldown;
                        _harvestEventId++;
                    }
                }
            }

            _prevInputButtons = input.Buttons;
        }
    }

    public override void Render()
    {
        if (_animator == null) return;

        if (_lastRenderedHarvestEventId != _harvestEventId)
        {
            _lastRenderedHarvestEventId = _harvestEventId;
            _animator.SetTrigger("IsHarvesting");
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawSphere(transform.position + transform.forward * 1.5f, _interactRadius);
    }
}