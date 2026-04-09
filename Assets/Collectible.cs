using UnityEngine;

/// <summary>
/// Pickup behavior for pooled collectibles (coin, extra life, shield).
/// <see cref="GameObjectPool"/> adds <see cref="PooledObject"/> at runtime; resolved on pickup.
/// </summary>
public class Collectible : MonoBehaviour
{
    [SerializeField] private CollectibleKind _kind = CollectibleKind.Coin;

    [Tooltip("How many coins to add when Kind is Coin (usually 1).")]
    [SerializeField] private int _coinsPerPickup = 1;

    [Tooltip("Shield duration in seconds (unscaled) when Kind is Shield.")]
    [SerializeField] private float _shieldDurationSeconds = 5f;

    /// <summary>Applies pickup and returns the instance to its pool.</summary>
    public void ApplyPickup(GameObject player)
    {
        if (LifeSystem.Instance != null && LifeSystem.Instance.IsGameOver)
            return;

        switch (_kind)
        {
            case CollectibleKind.Coin:
                if (CoinCounter.Instance != null)
                    CoinCounter.Instance.AddCoins(_coinsPerPickup);
                break;

            case CollectibleKind.ExtraLife:
                if (LifeSystem.Instance != null)
                    LifeSystem.Instance.GainLife(1);
                break;

            case CollectibleKind.Shield:
                if (player != null)
                {
                    PlayerShield shield = player.GetComponent<PlayerShield>();
                    if (shield != null)
                        shield.Activate(_shieldDurationSeconds);
                }
                break;
        }

        PooledObject pooled = GetComponent<PooledObject>();
        if (pooled != null)
            pooled.ReturnToPool();
    }
}
