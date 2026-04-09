using UnityEngine;

/// <summary>
/// When the player touches an obstacle, loses one life via <see cref="LifeSystem"/>.
/// Works with <see cref="Collider2D"/> as trigger or non-trigger.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerHazardContact : MonoBehaviour
{
    [SerializeField] private LifeSystem _lifeSystem;

    [Tooltip("Seconds before another hit can count (avoids multiple contacts in one bump).")]
    [SerializeField] private float _invincibilitySeconds = 0.75f;

    [Tooltip("While invincible (after a hit) or while shield is active, player colliders are forced to Trigger so obstacles don't block movement.")]
    [SerializeField] private bool _passThroughWhileInvincible = true;

    [Tooltip("If not Nothing, any collider on these layers counts as an obstacle (no ObstacleHazard / tag needed).")]
    [SerializeField] private LayerMask _obstacleLayers;

    private PlayerDamageBlink _damageBlink;
    private PlayerShield _shield;

    private Collider2D[] _colliders;
    private bool[] _defaultIsTrigger;

    private float _invincibleUntil;

    private void Awake()
    {
        if (_lifeSystem == null)
            _lifeSystem = Object.FindAnyObjectByType<LifeSystem>();

        if (_lifeSystem == null)
            Debug.LogWarning("PlayerHazardContact: No LifeSystem in scene. Assign one or add a GameSystems object with LifeSystem.", this);

        _damageBlink = GetComponent<PlayerDamageBlink>();
        _shield = GetComponent<PlayerShield>();

        _colliders = GetComponentsInChildren<Collider2D>(true);
        _defaultIsTrigger = new bool[_colliders.Length];
        for (int i = 0; i < _colliders.Length; i++)
            _defaultIsTrigger[i] = _colliders[i].isTrigger;
    }

    private void Update()
    {
        if (_invincibleUntil > 0f)
            _invincibleUntil -= Time.unscaledDeltaTime;

        ApplyPassThroughColliders();
    }

    private void ApplyPassThroughColliders()
    {
        if (!_passThroughWhileInvincible || _colliders == null)
            return;

        bool invinc = _invincibleUntil > 0f;
        bool shielded = _shield != null && _shield.IsActive;
        bool forceTrigger = invinc || shielded;

        for (int i = 0; i < _colliders.Length; i++)
        {
            if (_colliders[i] == null)
                continue;

            _colliders[i].isTrigger = forceTrigger || _defaultIsTrigger[i];
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryDamage(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamage(other);
    }

    private void TryDamage(Collider2D other)
    {
        if (_lifeSystem == null || _lifeSystem.IsGameOver)
            return;

        if (other != null && other.GetComponentInParent<Collectible>() != null)
            return;

        if (_invincibleUntil > 0f)
            return;

        PlayerShield shield = GetComponent<PlayerShield>();
        if (shield != null && shield.IsActive)
            return;

        if (!IsObstacle(other))
            return;

        _invincibleUntil = _invincibilitySeconds;
        _lifeSystem.LoseLife(1);

        if (_damageBlink != null)
            _damageBlink.Play();
    }

    private bool IsObstacle(Collider2D other)
    {
        if (other == null)
            return false;

        ObstacleHazard hazard = other.GetComponentInParent<ObstacleHazard>();
        if (hazard != null && hazard.enabled)
            return true;

        if (other.CompareTag("Obstacle"))
            return true;

        if (_obstacleLayers.value != 0 && (_obstacleLayers.value & (1 << other.gameObject.layer)) != 0)
            return true;

        return false;
    }
}
