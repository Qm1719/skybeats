using UnityEngine;

/// <summary>
/// Put on the player with a trigger collider. Collects <see cref="Collectible"/> on contact.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerCollectibleCollector : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        Collectible c = other.GetComponentInParent<Collectible>();
        if (c == null)
            return;

        c.ApplyPickup(gameObject);
    }
}
