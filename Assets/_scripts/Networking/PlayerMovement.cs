using Fusion;
using UnityEngine;

public class PlayerMovement : NetworkBehaviour
{
    [Header("Velocidad")]
    [SerializeField] private float walkSpeed = 9f;
    [SerializeField] private float sprintSpeed = 14f;
    [SerializeField] private float acceleration = 40f;
    [SerializeField] private float deceleration = 50f;

    [Header("Salto y gravedad")]
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private float gravity = -18f;
    [SerializeField] private float fallGravityMultiplier = 1.5f;
    [SerializeField] private float lowJumpGravityMultiplier = 2.8f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.15f;

    [Header("Control en el aire")]
    [SerializeField] private float _airControlFactor = 0.4f;

    [Header("Grounded check")]
    [SerializeField] private float _groundCheckDistance = 0.3f;
    [SerializeField] private float _maxWalkableSlopeAngle = 50f;
    [SerializeField] private LayerMask _groundLayers = ~0; // ajusta a tus layers reales de terreno/rocas

    [Header("Agachado")]
    [SerializeField] private float crouchSpeedMultiplier = 0.5f;

    [SerializeField] private CharacterController characterController;
    [SerializeField] private Animator animator;
    [SerializeField] private float rotationSpeed = 10f;

    private NetworkMecanimAnimator _networkAnimator;

    [Networked] private float _verticalVelocity { get; set; }
    [Networked] private float _currentSpeed { get; set; }
    [Networked] private Vector3 _horizontalVelocity { get; set; }
    [Networked] private float _coyoteTimer { get; set; }
    [Networked] private float _jumpBufferTimer { get; set; }
    [Networked] private NetworkButtons _previousButtons { get; set; }

    public override void Spawned()
    {
        _networkAnimator = GetComponent<NetworkMecanimAnimator>();
        if (_networkAnimator == null || _networkAnimator.Animator == null)
        {
            Debug.LogError(
                $"{nameof(PlayerMovement)} on '{name}' requires a {nameof(NetworkMecanimAnimator)} with its Animator assigned.",
                this);
        }

        if (Object.HasInputAuthority)
        {
            var cameraFollow = FindFirstObjectByType<CameraFollow>();
            if (cameraFollow != null)
            {
                cameraFollow.SetTarget(transform);
            }
        }
    }

    private bool CheckReallyGrounded()
    {
        // characterController.isGrounded no es confiable contra superficies en ángulo
        // (rocas, pendientes): puede reportar true mientras el Move() te va "deslizando"
        // hacia arriba por la cara inclinada. Este chequeo valida además el ángulo real
        // de la superficie contra la que estás apoyado.
        Vector3 origin = transform.position + characterController.center;
        float castRadius = characterController.radius * 0.9f;
        float castDistance = characterController.center.y + _groundCheckDistance;

        if (Physics.SphereCast(origin, castRadius, Vector3.down, out RaycastHit hit, castDistance, _groundLayers, QueryTriggerInteraction.Ignore))
        {
            float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
            return slopeAngle <= _maxWalkableSlopeAngle;
        }

        return false;
    }

    public override void FixedUpdateNetwork()
    {
        if (IsProxy) return;
        NetworkInputData input;
        bool hasInput = GetInput(out input);
        if (!hasInput)
        {
            input = default;
        }

        Vector3 rawMoveDir = new Vector3(input.MoveDirection.x, 0, input.MoveDirection.y);
        Vector3 moveDir = Vector3.ClampMagnitude(rawMoveDir, 1f); // fix: evita el boost diagonal

        bool wasGrounded = characterController.isGrounded;
        bool groundCheckBeforeMove = CheckReallyGrounded();
        bool jumpPressed = hasInput && input.Buttons.WasPressed(_previousButtons, InputButton.Jump);
        bool jumpHeld = hasInput && input.Buttons.IsSet(InputButton.Jump);
        bool isCrouching = hasInput && input.Buttons.IsSet(InputButton.Crouch);
        bool isSprinting = hasInput && input.Buttons.IsSet(InputButton.Sprint) && !isCrouching; // no se puede sprintar agachado

        // --- Coyote time y jump buffer ---
        // Se mantienen como estado de simulacion de Fusion para que el rollback reproduzca el mismo salto.
        bool trulyGrounded = groundCheckBeforeMove && _verticalVelocity <= 0.1f;
        _coyoteTimer = trulyGrounded ? coyoteTime : Mathf.Max(0f, _coyoteTimer - Runner.DeltaTime);
        _jumpBufferTimer = isCrouching
            ? 0f
            : jumpPressed ? jumpBufferTime : Mathf.Max(0f, _jumpBufferTimer - Runner.DeltaTime);

        // La gravedad se acumula cada tick; el salto solo reemplaza la velocidad en el despegue.
        float currentGravity = gravity;
        if (_verticalVelocity < 0f)
        {
            currentGravity *= fallGravityMultiplier;
        }
        else if (_verticalVelocity > 0f && !jumpHeld)
        {
            currentGravity *= lowJumpGravityMultiplier;
        }
        _verticalVelocity += currentGravity * Runner.DeltaTime;

        if (wasGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }

        bool wantsToJump = _jumpBufferTimer > 0f;
        bool canJump = wasGrounded && !isCrouching && _coyoteTimer > 0f;

        if (wantsToJump && canJump)
        {
            _verticalVelocity = jumpForce;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;

            if (_networkAnimator != null && _networkAnimator.Animator != null)
            {
                _networkAnimator.Animator.ResetTrigger("IsJump");
                _networkAnimator.SetTrigger("IsJump", true);
            }
        }

        // --- Horizontal: acelera y frena la velocidad real, no solo su magnitud ---
        float baseSpeed = isSprinting ? sprintSpeed : walkSpeed;
        if (isCrouching)
        {
            baseSpeed *= crouchSpeedMultiplier;
        }

        Vector3 targetHorizontalVelocity = moveDir * baseSpeed;
        // En el aire se conserva el impulso, pero la entrada cambia la velocidad con menos fuerza.
        float rate = moveDir.sqrMagnitude > 0f
            ? acceleration * (wasGrounded ? 1f : _airControlFactor)
            : deceleration;
        _horizontalVelocity = Vector3.MoveTowards(
            _horizontalVelocity,
            targetHorizontalVelocity,
            rate * Runner.DeltaTime
        );
        _currentSpeed = _horizontalVelocity.magnitude;

        Vector3 finalMove = _horizontalVelocity + Vector3.up * _verticalVelocity;

        // --- Rotación ---
        if (moveDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Runner.DeltaTime);
        }

        characterController.Move(finalMove * Runner.DeltaTime);
        // Move actualiza el grounded que se refleja en el Animator.
        bool isGrounded = characterController.isGrounded;

        // --- Animator ---
        if (animator != null)
        {
            animator.SetFloat("State", isSprinting ? 1f : 0f);
            animator.SetFloat("Hor", 0f);
            // Mismo criterio que ya usabas: Vert se normaliza contra la velocidad máxima
            // REAL del momento (incluyendo el multiplicador de crouch), no siempre walkSpeed,
            // para no reintroducir el patinaje que ya habías arreglado.
            animator.SetFloat("Vert", baseSpeed > 0f ? _currentSpeed / baseSpeed : 0f);
            animator.SetBool("IsCrouching", isCrouching);
            animator.SetBool("IsGrounded", isGrounded);
        }

        if (hasInput)
        {
            _previousButtons = input.Buttons;
        }
    }

    // TEMPORAL - solo para diagnosticar la pared invisible. Bórralo después de encontrarla.
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        //Debug.Log($"CharacterController chocó con: {hit.collider.name} (en GameObject: {hit.collider.gameObject.name}, padre: {hit.collider.transform.parent?.name}), punto de contacto: {hit.point}");
    }

}