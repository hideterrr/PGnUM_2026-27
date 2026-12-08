using UnityEngine;

namespace ArcticPenguin2D
{
    /// <summary>
    /// Golden Fish collectible. Gently pulses on the snow so it's easy to spot,
    /// and notifies GameManager when picked up by the player.
    /// </summary>
    public class CollectibleFish : MonoBehaviour
    {
        [SerializeField] private float pulseSpeed = 3.2f;
        [SerializeField] private float pulseAmount = 0.08f;

        private Vector3 _baseScale;
        private float _phase;
        private bool _collected;

        private void Start()
        {
            _baseScale = transform.localScale;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (_collected) return;
            float s = 1f + Mathf.Sin(Time.time * pulseSpeed + _phase) * pulseAmount;
            transform.localScale = _baseScale * s;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;
            if (!other.TryGetComponent<PlayerController2D>(out _)) return;

            _collected = true;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CollectResource(gameObject);
            }
            Destroy(gameObject);
        }
    }
}
