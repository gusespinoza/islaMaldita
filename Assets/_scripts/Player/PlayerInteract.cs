using Fusion;
using UnityEngine;

public class PlayerInteract : NetworkBehaviour
{
    [SerializeField] private float _interactRadius = 1.25f;
    [SerializeField] private Animator _animator;
    [SerializeField] private float _harvestCooldown = 0.9f;
    [SerializeField, Range(-1f, 1f)] private float _interactMinFacingDot = 0.4f; // ~66°: qué tan de frente hay que estar mirando el objetivo

    private NetworkButtons _prevInputButtons;
    private Collider[] _interactQueryResult = new Collider[5];

    [Networked] private float _harvestCooldownTimer { get; set; }

    [Networked] private int _harvestEventId { get; set; }
    private int _lastRenderedHarvestEventId;

    private bool IsMatchPlaying =>
        RoundManager.Instance != null && RoundManager.Instance.State == MatchState.Playing;

    public override void FixedUpdateNetwork()
    {
        if (GetInput<NetworkInputData>(out var input))
        {
            bool interactPressed = input.Buttons.WasPressed(_prevInputButtons, InputButton.Interact);
            bool harvestedResource = false;

            if (_harvestCooldownTimer > 0f)
            {
                _harvestCooldownTimer -= Runner.DeltaTime;
            }

            if (interactPressed && IsMatchPlaying) // bloqueado mientras se está en la sala de espera
            {
                var hits = Runner.GetPhysicsScene().OverlapSphere(
                    transform.position,
                    _interactRadius,
                    _interactQueryResult,
                    -1,
                    QueryTriggerInteraction.UseGlobal
                );

                if (hits > 0)
                {
                    for (int i = 0; i < hits && i < _interactQueryResult.Length; i++)
                    {
                        var hitCollider = _interactQueryResult[i];

                        if (hitCollider.TryGetComponent<FusionDemo.IInteractable>(out var interactable))
                        {
                            Vector3 toTarget = hitCollider.transform.position - transform.position;
                            toTarget.y = 0f; // solo importa la dirección horizontal hacia dónde miras

                            if (toTarget.sqrMagnitude > 0.0001f)
                            {
                                Vector3 toTargetDir = toTarget.normalized;

                                if (Vector3.Dot(transform.forward, toTargetDir) < _interactMinFacingDot)
                                {
                                    continue; // no está mirando hacia este objetivo, prueba con el siguiente candidato
                                }

                                transform.rotation = Quaternion.LookRotation(toTargetDir, Vector3.up); // encara al objetivo antes de golpear
                            }

                            bool isResource = hitCollider.GetComponent<FusionDemo.ResourceNode>() != null;

                            if (isResource && _harvestCooldownTimer > 0f)
                            {
                                break;
                            }

                            interactable.Interact(Runner, Object.InputAuthority);

                            if (isResource)
                            {
                                _harvestCooldownTimer = _harvestCooldown;
                                _harvestEventId++;
                            }

                            break;
                        }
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