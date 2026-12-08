using UnityEngine;

namespace ArcticPenguin2D
{
    /// <summary>
    /// Snowdrift / frozen bush that slows the penguin down while walking through it.
    /// </summary>
    public class SlowZone : MonoBehaviour
    {
        [SerializeField] private float speedMultiplier = 0.55f;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent<PlayerController2D>(out var player))
            {
                player.EnterSlowZone(speedMultiplier);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent<PlayerController2D>(out var player))
            {
                player.ExitSlowZone();
            }
        }
    }
}
