using UnityEngine;
using DeadZone.Player;

namespace DeadZone.UI
{
    public class MobileActionButtons : MonoBehaviour
    {
        [Header("Target Player")]
        [SerializeField] private PlayerController playerController;

        private void OnDisable()
        {
            if (playerController != null)
            {
                playerController.SetSprintInput(false);
            }
        }

        public void SetSprinting(bool isSprinting)
        {
            if (playerController != null)
            {
                playerController.SetSprintInput(isSprinting);
            }
        }

        public void TriggerDodge()
        {
            if (playerController != null)
            {
                playerController.TriggerDodge();
            }
        }
    }
}
