using System;
using UnityEngine;

/// <summary>
/// Total coins collected this run. One instance per scene (e.g. on GameManager).
/// </summary>
public class CoinCounter : MonoBehaviour
{
    public static CoinCounter Instance { get; private set; }

    public int Coins { get; private set; }

    public event Action<int> CoinsChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Coins = 0;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void AddCoins(int amount = 1)
    {
        if (amount <= 0)
            return;

        Coins += amount;
        CoinsChanged?.Invoke(Coins);
    }

    public void ResetCoins()
    {
        Coins = 0;
        CoinsChanged?.Invoke(Coins);
    }
}
