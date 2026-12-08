using UnityEngine;

namespace ArcticPenguin2D
{
    /// <summary>
    /// Ice hole with a sea lion lurking underneath.
    /// Stepping into the trigger costs the player 1 life and respawns them safely.
    /// </summary>
    public class HazardSeaLion : MonoBehaviour
    {
        [SerializeField] private float bobSpeed = 2.4f;
        [SerializeField] private float bobScale = 0.03f;

        private Vector3 _baseScale;
        private float _phase;

        private void Start()
        {
            _baseScale = transform.localScale;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            float s = 1f + Mathf.Sin(Time.time * bobSpeed + _phase) * bobScale;
            transform.localScale = _baseScale * s;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent<PlayerController2D>(out var player)) return;
            if (player.IsInvulnerable) return;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.HandleHazardHit();
            }
        }
    }
}
