using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DeadZone.UI
{
    public class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Look Sensitivity")]
        [SerializeField] private float horizontalSensitivity = 0.22f;
        [SerializeField] private float verticalSensitivity = 0.18f;
        [SerializeField] private bool invertY = false;

        private int _activePointerId = -1;
        private Vector2 _lastPointerPos;

        public event Action<Vector2> OnLookDelta;

        private void OnDisable()
        {
            _activePointerId = -1;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -1) return;

            _activePointerId = eventData.pointerId;
            _lastPointerPos = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;

            Vector2 rawDelta = eventData.position - _lastPointerPos;
            _lastPointerPos = eventData.position;

            float yawDelta = rawDelta.x * horizontalSensitivity;
            float pitchSign = invertY ? 1f : -1f;
            float pitchDelta = rawDelta.y * verticalSensitivity * pitchSign;

            OnLookDelta?.Invoke(new Vector2(yawDelta, pitchDelta));
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId)
            {
                _activePointerId = -1;
            }
        }
    }
}
