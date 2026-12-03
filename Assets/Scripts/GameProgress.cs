using System;
using UnityEngine;

[DisallowMultipleComponent]
public class GameProgress : MonoBehaviour
{
    public static GameProgress Instance { get; private set; }

    [SerializeField] private int totalFactories = 3;
    [SerializeField] private int totalTurbines = 3;
    [SerializeField] private int totalSentinels = 6;

    public event Action Changed;
    public int FactoriesDestroyed { get; private set; }
    public int TurbinesBuilt { get; private set; }
    public int SentinelsNeutralized { get; private set; }
    public int TotalFactories => totalFactories;
    public int TotalTurbines => totalTurbines;
    public int TotalSentinels => totalSentinels;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void RegisterFactoryDestroyed()
    {
        FactoriesDestroyed = Mathf.Min(totalFactories, FactoriesDestroyed + 1);
        Changed?.Invoke();
    }

    public void RegisterTurbineBuilt()
    {
        TurbinesBuilt = Mathf.Min(totalTurbines, TurbinesBuilt + 1);
        Changed?.Invoke();
        if (TurbinesBuilt >= totalTurbines)
        {
            FindFirstObjectByType<GameFlowController>()?.TriggerVictory();
        }
    }

    public void RegisterSentinelNeutralized()
    {
        SentinelsNeutralized = Mathf.Min(totalSentinels, SentinelsNeutralized + 1);
        Changed?.Invoke();
    }
}
