using System;
using UnityEngine;

/// <summary>
/// Tracks player lives and game-over state. Place one instance in the scene (e.g. on a GameSystems object).
/// </summary>
public class LifeSystem : MonoBehaviour
{
    public static LifeSystem Instance { get; private set; }

    [SerializeField] private int _startingLives = 3;

    [Tooltip("Caps lives from Extra Life pickups.")]
    [SerializeField] private int _maxLives = 3;

    [Tooltip("Freeze gameplay when lives hit 0.")]
    [SerializeField] private bool _pauseTimeOnGameOver = true;

    [Tooltip("Pauses this source when game over (audio ignores Time.timeScale by default).")]
    [SerializeField] private AudioSource _musicToPauseOnGameOver;

    public int Lives { get; private set; }
    public bool IsGameOver { get; private set; }
    public int LivesLost { get; private set; }

    public event Action<int> LivesChanged;
    public event Action GameOver;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Lives = Mathf.Min(_startingLives, _maxLives);
        IsGameOver = false;
        LivesLost = 0;
        GameOverInputBlocker.BlockInput = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void LoseLife(int amount = 1)
    {
        if (IsGameOver || amount <= 0)
            return;

        Lives = Mathf.Max(0, Lives - amount);
        LivesLost += amount;
        LivesChanged?.Invoke(Lives);

        if (Lives <= 0)
        {
            IsGameOver = true;
            GameOverInputBlocker.BlockInput = true;
            GameOver?.Invoke();
            if (_pauseTimeOnGameOver)
                Time.timeScale = 0f;

            if (_musicToPauseOnGameOver != null && _musicToPauseOnGameOver.isPlaying)
                _musicToPauseOnGameOver.Pause();
        }
    }

    /// <summary>Adds lives up to <see cref="_maxLives"/> (e.g. Extra Life pickup).</summary>
    public void GainLife(int amount = 1)
    {
        if (IsGameOver || amount <= 0)
            return;

        Lives = Mathf.Min(_maxLives, Lives + amount);
        LivesChanged?.Invoke(Lives);
    }

    /// <summary>
    /// For restart flows; does not reset Time.timeScale unless you set it elsewhere.
    /// </summary>
    public void ResetLives()
    {
        IsGameOver = false;
        GameOverInputBlocker.BlockInput = false;
        Lives = Mathf.Min(_startingLives, _maxLives);
        LivesLost = 0;
        LivesChanged?.Invoke(Lives);

        if (_musicToPauseOnGameOver != null && _musicToPauseOnGameOver.clip != null)
            _musicToPauseOnGameOver.UnPause();
    }
}
