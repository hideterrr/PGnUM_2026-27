using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ArcticPenguin2D
{
    /// <summary>
    /// Top-down 2D controller for the penguin hero using Unity's new Input System.
    /// Supports WASD, Arrow keys, Gamepad stick/dpad, and optional virtual input.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6.5f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float waddleFrequency = 10f;
        [SerializeField] private float waddleAngle = 7f;

        [Header("Hazard / Respawn")]
        [SerializeField] private float invulnerabilityDuration = 1.6f;
        [SerializeField] private float splashDuration = 0.45f;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private Vector2 _moveInput;
        private Vector2 _virtualInput;
        private float _speedMultiplier = 1f;
        private int _slowZoneCount;
        private bool _canMove = true;
        private bool _isInvulnerable;
        private float _waddleTimer;
        private float _facingAngle;
        private Vector3 _baseScale;

        public bool IsInvulnerable => _isInvulnerable;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sr = GetComponent<SpriteRenderer>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _baseScale = transform.localScale;
        }

        public void SetCanMove(bool canMove)
        {
            _canMove = canMove;
            if (!canMove && _rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        public void SetVirtualInput(Vector2 input)
        {
            _virtualInput = Vector2.ClampMagnitude(input, 1f);
        }

        public void EnterSlowZone(float multiplier)
        {
            _slowZoneCount++;
            _speedMultiplier = Mathf.Clamp(multiplier, 0.25f, 1f);
        }

        public void ExitSlowZone()
        {
            _slowZoneCount = Mathf.Max(0, _slowZoneCount - 1);
            if (_slowZoneCount == 0)
            {
                _speedMultiplier = 1f;
            }
        }

        public void ResetState(Vector3 spawnPosition)
        {
            StopAllCoroutines();
            transform.position = spawnPosition;
            transform.localScale = _baseScale;
            transform.rotation = Quaternion.identity;
            _facingAngle = 0f;
            _slowZoneCount = 0;
            _speedMultiplier = 1f;
            _isInvulnerable = false;
            _canMove = true;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = 1f;
                _sr.color = c;
            }
        }

        public void PlayHitAndRespawn(Vector3 safeSpawnPosition, bool isGameOver)
        {
            if (_isInvulnerable) return;
            StopAllCoroutines();
            StartCoroutine(HitSequenceRoutine(safeSpawnPosition, isGameOver));
        }

        private IEnumerator HitSequenceRoutine(Vector3 safeSpawnPosition, bool isGameOver)
        {
            _isInvulnerable = true;
            _canMove = false;
            _rb.linearVelocity = Vector2.zero;

            // Shrink + spin into the ice hole
            float elapsed = 0f;
            while (elapsed < splashDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / splashDuration;
                transform.localScale = Vector3.Lerp(_baseScale, _baseScale * 0.15f, t);
                transform.Rotate(0f, 0f, 540f * Time.deltaTime);
                yield return null;
            }

            if (isGameOver)
            {
                yield break;
            }

            // Respawn at safe point
            transform.position = safeSpawnPosition;
            transform.localScale = _baseScale;
            transform.rotation = Quaternion.Euler(0f, 0f, _facingAngle);
            _slowZoneCount = 0;
            _speedMultiplier = 1f;
            _canMove = true;

            // Blink during brief invulnerability
            float invulnTimer = 0f;
            bool visible = true;
            while (invulnTimer < invulnerabilityDuration)
            {
                invulnTimer += 0.12f;
                visible = !visible;
                Color c = _sr.color;
                c.a = visible ? 1f : 0.35f;
                _sr.color = c;
                yield return new WaitForSeconds(0.12f);
            }

            Color finalColor = _sr.color;
            finalColor.a = 1f;
            _sr.color = finalColor;
            _isInvulnerable = false;
        }

        private void Update()
        {
            if (!_canMove)
            {
                _moveInput = Vector2.zero;
                return;
            }

            Vector2 input = ReadInput();
            _moveInput = input.sqrMagnitude > 1f ? input.normalized : input;

            if (_moveInput.sqrMagnitude > 0.01f)
            {
                // Top-down sprite faces up (+Y) at 0 degrees
                float targetAngle = Mathf.Atan2(_moveInput.y, _moveInput.x) * Mathf.Rad2Deg - 90f;
                _facingAngle = Mathf.LerpAngle(_facingAngle, targetAngle, rotationSpeed * Time.deltaTime);

                _waddleTimer += Time.deltaTime * waddleFrequency;
                float waddle = Mathf.Sin(_waddleTimer) * waddleAngle;
                transform.rotation = Quaternion.Euler(0f, 0f, _facingAngle + waddle);
            }
            else
            {
                _waddleTimer = 0f;
                transform.rotation = Quaternion.Euler(0f, 0f, _facingAngle);
            }
        }

        private void FixedUpdate()
        {
            if (!_canMove)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            _rb.linearVelocity = _moveInput * (moveSpeed * _speedMultiplier);
        }

        private Vector2 ReadInput()
        {
            Vector2 input = _virtualInput;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                float x = 0f;
                float y = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
                if (x != 0f || y != 0f)
                {
                    input = new Vector2(x, y);
                }
            }

            Gamepad gp = Gamepad.current;
            if (gp != null && input.sqrMagnitude < 0.01f)
            {
                Vector2 stick = gp.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                {
                    input = stick;
                }
            }

            return input;
        }
    }
}
