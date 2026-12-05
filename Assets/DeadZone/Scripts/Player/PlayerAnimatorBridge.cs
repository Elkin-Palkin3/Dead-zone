using UnityEngine;

namespace DeadZone.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAnimatorBridge : MonoBehaviour
    {
        [Header("Animator Reference")]
        [Tooltip("Опционально: можно оставить пустым на этапе капсульного прототипа")]
        [SerializeField] private Animator targetAnimator;

        [Header("Parameter Names")]
        [SerializeField] private string speedParam = "Speed";
        [SerializeField] private string sprintParam = "IsSprinting";
        [SerializeField] private string groundedParam = "IsGrounded";
        [SerializeField] private string dodgeTrigger = "Dodge";

        private PlayerController _playerController;
        private int _speedHash;
        private int _sprintHash;
        private int _groundedHash;
        private int _dodgeHash;

        private bool _hasSpeedParam;
        private bool _hasSprintParam;
        private bool _hasGroundedParam;
        private bool _hasDodgeParam;

        private void Awake()
        {
            _playerController = GetComponent<PlayerController>();

            if (targetAnimator == null)
            {
                targetAnimator = GetComponentInChildren<Animator>();
            }

            CacheParameterHashes();
        }

        private void OnEnable()
        {
            if (_playerController != null)
            {
                _playerController.OnDodgeStarted += HandleDodgeStarted;
            }
        }

        private void OnDisable()
        {
            if (_playerController != null)
            {
                _playerController.OnDodgeStarted -= HandleDodgeStarted;
            }
        }

        private void Update()
        {
            if (targetAnimator == null || _playerController == null) return;

            if (_hasSpeedParam)
            {
                targetAnimator.SetFloat(_speedHash, _playerController.CurrentNormalizedSpeed);
            }

            if (_hasSprintParam)
            {
                targetAnimator.SetBool(_sprintHash, _playerController.IsSprinting);
            }

            if (_hasGroundedParam)
            {
                targetAnimator.SetBool(_groundedHash, _playerController.IsGrounded);
            }
        }

        private void HandleDodgeStarted()
        {
            if (targetAnimator != null && _hasDodgeParam)
            {
                targetAnimator.SetTrigger(_dodgeHash);
            }
        }

        private void CacheParameterHashes()
        {
            _speedHash = Animator.StringToHash(speedParam);
            _sprintHash = Animator.StringToHash(sprintParam);
            _groundedHash = Animator.StringToHash(groundedParam);
            _dodgeHash = Animator.StringToHash(dodgeTrigger);

            _hasSpeedParam = false;
            _hasSprintParam = false;
            _hasGroundedParam = false;
            _hasDodgeParam = false;

            if (targetAnimator == null) return;

            foreach (AnimatorControllerParameter param in targetAnimator.parameters)
            {
                if (param.nameHash == _speedHash) _hasSpeedParam = true;
                else if (param.nameHash == _sprintHash) _hasSprintParam = true;
                else if (param.nameHash == _groundedHash) _hasGroundedParam = true;
                else if (param.nameHash == _dodgeHash) _hasDodgeParam = true;
            }
        }
    }
}
