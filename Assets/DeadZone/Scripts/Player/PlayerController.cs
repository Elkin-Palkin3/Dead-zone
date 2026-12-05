using System;
using UnityEngine;
using DeadZone.Core;

namespace DeadZone.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Speeds")]
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private float sprintSpeed = 7.8f;
        [SerializeField] private float rotationSmoothTime = 0.1f;

        [Header("Dodge / Roll Settings")]
        [SerializeField] private float dodgeSpeed = 11.5f;
        [SerializeField] private float dodgeDuration = 0.45f;
        [SerializeField] private float dodgeCooldown = 1.1f;

        [Header("Gravity & Grounding")]
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float groundedStickForce = -2.5f;

        [Header("References")]
        [SerializeField] private Transform cameraTransform;

        private CharacterController _controller;
        private Vector2 _moveInput;
        private bool _sprintRequested;

        private float _verticalVelocity;
        private float _turnSmoothVelocity;
        private float _dodgeTimer;
        private float _dodgeCooldownTimer;
        private Vector3 _dodgeDirection;

        public bool IsDodging => _dodgeTimer > 0f;
        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public float CurrentNormalizedSpeed { get; private set; }
        public bool IsSprinting { get; private set; }

        public event Action OnDodgeStarted;
        public event Action OnDodgeEnded;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            ResolveCameraReference();
        }

        private void OnEnable()
        {
            ResolveCameraReference();
        }

        private void Update()
        {
            if (_dodgeCooldownTimer > 0f)
            {
                _dodgeCooldownTimer -= Time.deltaTime;
            }

            if (!CanProcessGameplayInput())
            {
                CurrentNormalizedSpeed = 0f;
                IsSprinting = false;
                ApplyGravityOnly();
                return;
            }

            ReadFallbackKeyboardInput();
            UpdateDodgeState();
            UpdateMovementAndRotation();
            ApplyGravityOnly();
        }

        public void SetMoveInput(Vector2 input)
        {
            _moveInput = Vector2.ClampMagnitude(input, 1f);
        }

        public void SetSprintInput(bool isSprinting)
        {
            _sprintRequested = isSprinting;
        }

        public void TriggerDodge()
        {
            if (!CanProcessGameplayInput()) return;
            if (IsDodging || _dodgeCooldownTimer > 0f) return;

            ResolveCameraReference();

            Vector3 flatInput = new Vector3(_moveInput.x, 0f, _moveInput.y);
            if (flatInput.sqrMagnitude > 0.01f)
            {
                float yaw = cameraTransform != null ? cameraTransform.eulerAngles.y : transform.eulerAngles.y;
                float targetAngle = Mathf.Atan2(flatInput.x, flatInput.z) * Mathf.Rad2Deg + yaw;
                transform.rotation = Quaternion.Euler(0f, targetAngle, 0f);
                _dodgeDirection = (Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward).normalized;
            }
            else
            {
                _dodgeDirection = transform.forward;
            }

            _dodgeTimer = dodgeDuration;
            _dodgeCooldownTimer = dodgeCooldown;
            IsSprinting = false;
            OnDodgeStarted?.Invoke();
        }

        public void SetCameraTransform(Transform newCameraTransform)
        {
            cameraTransform = newCameraTransform;
        }

        private bool CanProcessGameplayInput()
        {
            if (GameManager.Instance == null) return true;
            return GameManager.Instance.CurrentState == GameState.Playing;
        }

        private void ReadFallbackKeyboardInput()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount == 0)
            {
                float h = Input.GetAxisRaw("Horizontal");
                float v = Input.GetAxisRaw("Vertical");
                Vector2 kbMove = new Vector2(h, v);

                if (kbMove.sqrMagnitude > 0.01f || _moveInput.sqrMagnitude < 0.01f)
                {
                    _moveInput = Vector2.ClampMagnitude(kbMove, 1f);
                }

                _sprintRequested = Input.GetKey(KeyCode.LeftShift);

                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftControl))
                {
                    TriggerDodge();
                }
            }
#endif
        }

        private void UpdateDodgeState()
        {
            if (!IsDodging) return;

            _dodgeTimer -= Time.deltaTime;
            _controller.Move(_dodgeDirection * (dodgeSpeed * Time.deltaTime));
            CurrentNormalizedSpeed = 1f;

            if (_dodgeTimer <= 0f)
            {
                _dodgeTimer = 0f;
                OnDodgeEnded?.Invoke();
            }
        }

        private void UpdateMovementAndRotation()
        {
            if (IsDodging) return;

            ResolveCameraReference();

            Vector3 inputDir = new Vector3(_moveInput.x, 0f, _moveInput.y);
            float magnitude = Mathf.Clamp01(inputDir.magnitude);

            bool wantsMove = magnitude > 0.05f;
            IsSprinting = wantsMove && _sprintRequested;

            float targetSpeed = IsSprinting ? sprintSpeed : walkSpeed;

            if (wantsMove)
            {
                float yawReference = cameraTransform != null ? cameraTransform.eulerAngles.y : transform.eulerAngles.y;
                float targetAngle = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + yawReference;
                float smoothAngle = Mathf.SmoothDampAngle(
                    transform.eulerAngles.y,
                    targetAngle,
                    ref _turnSmoothVelocity,
                    rotationSmoothTime
                );

                transform.rotation = Quaternion.Euler(0f, smoothAngle, 0f);

                Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
                _controller.Move(moveDir.normalized * (targetSpeed * magnitude * Time.deltaTime));
                CurrentNormalizedSpeed = IsSprinting ? 1f : Mathf.Lerp(0f, 0.5f, magnitude);
            }
            else
            {
                CurrentNormalizedSpeed = 0f;
                IsSprinting = false;
            }
        }

        private void ApplyGravityOnly()
        {
            if (_controller == null) return;

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickForce;
            }

            _verticalVelocity += gravity * Time.deltaTime;
            _controller.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
        }

        private void ResolveCameraReference()
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }
    }
}
