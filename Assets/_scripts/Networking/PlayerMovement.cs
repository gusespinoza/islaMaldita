using Fusion;
using UnityEngine;

public class PlayerMovement : NetworkBehaviour
{
    [Header("Velocidad")]
    [SerializeField] private float walkSpeed = 9f;
    [SerializeField] private float sprintSpeed = 14f;
    [SerializeField] private float acceleration = 40f;
    [SerializeField] private float deceleration = 50f;

    [Header("Animacion de locomocion")]
    [SerializeField, Min(0.01f)] private float _animatorSpeedReference = 5f;

    [Header("Salto y gravedad")]
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private float gravity = -18f;
    [SerializeField] private float fallGravityMultiplier = 1.5f;
    [SerializeField] private float lowJumpGravityMultiplier = 2.8f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.15f;

    [Header("Control en el aire")]
    [SerializeField] private float _airControlFactor = 0.4f;
    [SerializeField] private bool _rotateInAir = true;

    [Header("Grounded check")]
    [SerializeField] private float _groundCheckDistance = 0.3f;
    [SerializeField] private float _maxWalkableSlopeAngle = 50f;
    [SerializeField] private LayerMask _groundLayers = ~0; // ajusta a tus layers reales de terreno/rocas

    [Header("Agachado")]
    [SerializeField] private float crouchSpeedMultiplier = 0.5f;
    [SerializeField, Range(0.1f, 1f)] private float _crouchHeightRatio = 0.6f;
    [SerializeField] private float _crouchResizeSpeed = 3.6f;
    [SerializeField] private float _standingLookHeight = 1.5f;

    [SerializeField] private CharacterController characterController;
    [SerializeField] private Animator animator;
    [SerializeField] private float rotationSpeed = 10f;

    private NetworkMecanimAnimator _networkAnimator;
    private CameraFollow _cameraFollow;
    private float _standingHeight;
    private Vector3 _standingCenter;
    private readonly Collider[] _crouchOverlaps = new Collider[32];
    private RaycastHit[] _groundHits = new RaycastHit[16];
    private bool _crouchBufferWarningLogged;

    [Networked] private float _verticalVelocity { get; set; }
    [Networked] private float _currentSpeed { get; set; }
    [Networked] private Vector3 _horizontalVelocity { get; set; }
    [Networked] private float _coyoteTimer { get; set; }
    [Networked] private float _jumpBufferTimer { get; set; }
    [Networked] private NetworkButtons _previousButtons { get; set; }
    [Networked] private float _capsuleHeight { get; set; }
    [Networked] private bool _isGrounded { get; set; }

    public override void Spawned()
    {
        _standingHeight = characterController.height;
        _standingCenter = characterController.center;
        if (!IsProxy && _capsuleHeight <= 0f)
        {
            _capsuleHeight = _standingHeight;
        }

        _networkAnimator = GetComponent<NetworkMecanimAnimator>();
        if (_networkAnimator == null || _networkAnimator.Animator == null)
        {
            Debug.LogError(
                $"{nameof(PlayerMovement)} on '{name}' requires a {nameof(NetworkMecanimAnimator)} with its Animator assigned.",
                this);
        }
        if (_animatorSpeedReference <= 0f)
        {
            Debug.LogError($"{nameof(PlayerMovement)} on '{name}' requires a positive animator speed reference.", this);
        }

        if (Object.HasInputAuthority)
        {
            _cameraFollow = FindFirstObjectByType<CameraFollow>();
            if (_cameraFollow != null)
            {
                _cameraFollow.SetTarget(transform);
            }
        }
    }

    public override void Render()
    {
        if (IsProxy && _capsuleHeight > 0f)
        {
            ApplyCapsuleHeight(_capsuleHeight);
        }

        if (_networkAnimator != null && _networkAnimator.Animator != null)
        {
            Animator networkAnimator = _networkAnimator.Animator;
            bool locomotion = _isGrounded && networkAnimator.layerCount > 0
                && !networkAnimator.IsInTransition(0)
                && networkAnimator.GetCurrentAnimatorStateInfo(0).IsName("Movement");
            networkAnimator.speed = locomotion && _currentSpeed > 0.01f && _animatorSpeedReference > 0f
                ? Mathf.Clamp(_currentSpeed / _animatorSpeedReference, 0.5f, 3f)
                : 1f;
        }
    }

    private void ApplyCapsuleHeight(float height)
    {
        if (Mathf.Approximately(characterController.height, height)) return;

        Vector3 center = _standingCenter;
        center.y += (height - _standingHeight) * 0.5f;
        characterController.height = height;
        characterController.center = center;
    }

    private bool CanExpandCapsule(float currentHeight, float nextHeight)
    {
        float radius = Mathf.Max(0.001f, characterController.radius - characterController.skinWidth);
        float bottom = _standingCenter.y - _standingHeight * 0.5f;
        Vector3 currentTop = _standingCenter;
        currentTop.y = bottom + currentHeight - characterController.radius;
        Vector3 nextTop = currentTop;
        nextTop.y += nextHeight - currentHeight;
        Vector3 scale = transform.lossyScale;
        float worldRadius = radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        int count = Physics.OverlapCapsuleNonAlloc(transform.TransformPoint(currentTop),
            transform.TransformPoint(nextTop), worldRadius, _crouchOverlaps, _groundLayers,
            QueryTriggerInteraction.Ignore);
        if (count == _crouchOverlaps.Length)
        {
            if (!_crouchBufferWarningLogged)
            {
                Debug.LogWarning($"{nameof(PlayerMovement)} crouch collision buffer is full; standing is blocked.", this);
                _crouchBufferWarningLogged = true;
            }
            return false;
        }
        for (int i = 0; i < count; i++)
        {
            if (_crouchOverlaps[i] != null && !_crouchOverlaps[i].transform.IsChildOf(transform))
            {
                return false;
            }
        }
        return true;
    }

    private void UpdateCapsule(bool crouchRequested)
    {
        // La altura sincronizada se reaplica antes de simular un tick o rollback.
        float height = Mathf.Clamp(_capsuleHeight, characterController.radius * 2f, _standingHeight);
        ApplyCapsuleHeight(height);
        float crouchedHeight = Mathf.Max(characterController.radius * 2f, _standingHeight * _crouchHeightRatio);
        float targetHeight = crouchRequested ? crouchedHeight : _standingHeight;
        if (Mathf.Approximately(height, targetHeight))
        {
            if (!Mathf.Approximately(_capsuleHeight, height)) _capsuleHeight = height;
            return;
        }
        float nextHeight = Mathf.MoveTowards(height, targetHeight, Mathf.Max(0f, _crouchResizeSpeed) * Runner.DeltaTime);
        if (nextHeight <= height || CanExpandCapsule(height, nextHeight))
        {
            _capsuleHeight = nextHeight;
            ApplyCapsuleHeight(nextHeight);
        }
    }

    private bool CheckReallyGrounded()
    {
        // characterController.isGrounded no es confiable contra superficies en ángulo
        // (rocas, pendientes): puede reportar true mientras el Move() te va "deslizando"
        // hacia arriba por la cara inclinada. Este chequeo valida además el ángulo real
        // de la superficie contra la que estás apoyado.
        Vector3 origin = transform.TransformPoint(characterController.center);
        Vector3 scale = transform.lossyScale;
        float castRadius = characterController.radius * 0.9f * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float castDistance = Mathf.Max(0f, characterController.height * 0.5f * Mathf.Abs(scale.y) - castRadius) + _groundCheckDistance;

        int count;
        bool bufferFull;
        do
        {
            count = Runner.GetPhysicsScene().SphereCast(origin, castRadius, Vector3.down, _groundHits,
                castDistance, _groundLayers, QueryTriggerInteraction.Ignore);
            bufferFull = count == _groundHits.Length;
            if (bufferFull) System.Array.Resize(ref _groundHits, _groundHits.Length * 2);
        }
        while (bufferFull);

        bool found = false;
        float nearestDistance = float.PositiveInfinity;
        Vector3 nearestNormal = Vector3.zero;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _groundHits[i];
            if (hit.collider == null || hit.collider.transform.IsChildOf(transform) || hit.distance >= nearestDistance)
                continue;

            found = true;
            nearestDistance = hit.distance;
            nearestNormal = hit.normal;
        }

        return found && Vector3.Angle(nearestNormal, Vector3.up) <= _maxWalkableSlopeAngle;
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

        bool jumpPressed = hasInput && input.Buttons.WasPressed(_previousButtons, InputButton.Jump);
        bool jumpHeld = hasInput && input.Buttons.IsSet(InputButton.Jump);
        bool crouchRequested = hasInput && input.Buttons.IsSet(InputButton.Crouch);
        bool wasGrounded = _isGrounded;
        UpdateCapsule(crouchRequested);
        bool isCrouching = crouchRequested || _capsuleHeight < _standingHeight - 0.01f;
        bool isSprinting = hasInput && input.Buttons.IsSet(InputButton.Sprint) && !isCrouching; // no se puede sprintar agachado

        // --- Coyote time y jump buffer ---
        // Se mantienen como estado de simulacion de Fusion para que el rollback reproduzca el mismo salto.
        _coyoteTimer = wasGrounded ? coyoteTime : Mathf.Max(0f, _coyoteTimer - Runner.DeltaTime);
        _jumpBufferTimer = isCrouching
            ? 0f
            : jumpPressed ? jumpBufferTime : Mathf.Max(0f, _jumpBufferTimer - Runner.DeltaTime);

        // En suelo estable se conserva la presión descendente sin acumular gravedad.
        float currentGravity = gravity;
        if (_verticalVelocity < 0f)
        {
            currentGravity *= fallGravityMultiplier;
        }
        else if (_verticalVelocity > 0f && !jumpHeld)
        {
            currentGravity *= lowJumpGravityMultiplier;
        }
        if (!wasGrounded || _verticalVelocity >= 0f)
        {
            _verticalVelocity += currentGravity * Runner.DeltaTime;
        }

        if (wasGrounded && _verticalVelocity < 0f && _verticalVelocity != -2f)
        {
            _verticalVelocity = -2f;
        }

        bool wantsToJump = _jumpBufferTimer > 0f;
        bool canJump = !isCrouching && _coyoteTimer > 0f;

        if (wantsToJump && canJump)
        {
            _verticalVelocity = jumpForce;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;

            if (Runner.IsForward && _networkAnimator != null && _networkAnimator.Animator != null)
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
        Vector3 finalMove = _horizontalVelocity + Vector3.up * _verticalVelocity;

        // --- Rotación ---
        if (moveDir.sqrMagnitude > 0.01f && (wasGrounded || _rotateInAir))
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir);
            float rotationFactor = 1f - Mathf.Exp(-Mathf.Max(0f, rotationSpeed) * Runner.DeltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationFactor);
        }

        Vector3 positionBeforeMove = transform.position;
        characterController.Move(finalMove * Runner.DeltaTime);
        Vector3 displacement = transform.position - positionBeforeMove;
        displacement.y = 0f;
        _currentSpeed = displacement.magnitude / Runner.DeltaTime;
        // El contacto calculado tras Move se conserva para el siguiente tick y su rollback.
        bool isGrounded = characterController.isGrounded && CheckReallyGrounded();
        _isGrounded = isGrounded;

        // --- Animator ---
        if (Runner.IsForward && _networkAnimator != null && _networkAnimator.Animator != null)
        {
            _networkAnimator.Animator.SetFloat("State", isSprinting ? 1f : 0f);
            _networkAnimator.Animator.SetFloat("Hor", 0f);
            // Cada rama del Blend Tree usa Vert de 0 (reposo) a 1 (avance).
            _networkAnimator.Animator.SetFloat("Vert", baseSpeed > 0f ? Mathf.Clamp01(_currentSpeed / baseSpeed) : 0f);
            _networkAnimator.Animator.SetBool("IsCrouching", isCrouching);
            _networkAnimator.Animator.SetBool("IsGrounded", isGrounded);
        }

        if (Runner.IsForward && Object.HasInputAuthority && _cameraFollow != null)
        {
            _cameraFollow.SetLookHeight(_standingLookHeight * _capsuleHeight / _standingHeight);
            _cameraFollow.SetSprinting(isSprinting && moveDir.sqrMagnitude > 0.01f);
            if (!wasGrounded && isGrounded)
            {
                _cameraFollow.TriggerLandShake(Mathf.Clamp(-_verticalVelocity * 0.05f, 0.15f, 1f));
            }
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