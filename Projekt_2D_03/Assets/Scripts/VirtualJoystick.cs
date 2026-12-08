using UnityEngine;
using UnityEngine.EventSystems;

namespace ArcticPenguin2D
{
    /// <summary>
    /// On-screen virtual joystick for mobile landscape gameplay (also works with mouse drag in Editor).
    /// Sends normalized 2D movement direction to PlayerController2D.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float maxRadius = 72f;
        [SerializeField] private float deadzone = 0.08f;

        private PlayerController2D _targetPlayer;
        private Vector2 _currentInput;

        public void Setup(RectTransform bg, RectTransform knob, PlayerController2D player, float radius = 72f)
        {
            background = bg;
            handle = knob;
            _targetPlayer = player;
            maxRadius = radius;
            ResetJoystick();
        }

        public void SetTargetPlayer(PlayerController2D player)
        {
            _targetPlayer = player;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            UpdateStick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateStick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetJoystick();
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        public void ResetJoystick()
        {
            _currentInput = Vector2.zero;
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
            if (_targetPlayer != null)
            {
                _targetPlayer.SetVirtualInput(Vector2.zero);
            }
        }

        private void UpdateStick(PointerEventData eventData)
        {
            if (background == null || handle == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    background, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                return;
            }

            Vector2 clamped = Vector2.ClampMagnitude(localPoint, maxRadius);
            handle.anchoredPosition = clamped;

            Vector2 normalized = clamped / maxRadius;
            if (normalized.magnitude < deadzone)
            {
                normalized = Vector2.zero;
            }

            _currentInput = normalized;
            if (_targetPlayer != null)
            {
                _targetPlayer.SetVirtualInput(_currentInput);
            }
        }
    }
}
