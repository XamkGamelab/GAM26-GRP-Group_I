using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// --- Common Envelope ---

[Serializable]
public class AnalyticsEvent
{
    public string event_name;
    public string player_id;
    public string session_id;
    public string timestamp;
    public string experiment_id;
    public string experiment_group;
}

// --- Mandatory Events ---

[Serializable]
public class ExperimentStartedEvent : AnalyticsEvent
{
    public bool is_new_assignment;
}

[Serializable]
public class CurrencyEarnedEvent : AnalyticsEvent
{
    public string currency_type;
    public string source;
    public float amount;
    public float interval_seconds;
}

[Serializable]
public class UpgradePurchasedEvent : AnalyticsEvent
{
    public string upgrade_id;
    public int new_level;
    public float cost;
    public string currency_type;
}

[Serializable]
public class MilestoneCompletedEvent : AnalyticsEvent
{
    public string milestone_id;
    public string reward;
}

// --- 3 Custom Factory Events ---

[Serializable]
public class ColorMixedEvent : AnalyticsEvent
{
    public string result_color;
    public int slot_count;
    public float payout;
}

[Serializable]
public class EnergyLimitReachedEvent : AnalyticsEvent
{
    public string power_mode;
    public string reason;
    public float consumption_or_load;
    public float production_or_capacity;
}

[Serializable]
public class GridLimitReachedEvent : AnalyticsEvent
{
    public int placed_nodes;
    public int usable_cells;
}

// --- Manager ---

public class AnalyticsManager : MonoBehaviour
{
    public static AnalyticsManager Instance { get; private set; }

    [Header("Experiment Info")]
    public string experimentId = "power_system_ab_v1";

    [Header("Aggregation & Throttling")]
    [Tooltip("How often (in seconds) to bundle and log currency_earned events.")]
    public float flushIntervalSeconds = 5f;

    [Tooltip("Minimum seconds between energy_limit_reached or grid_limit_reached logs.")]
    public float limitEventCooldown = 3f;

    private string _sessionId;
    private float _flushTimer;
    private float _lastEnergyLimitTime = -999f;
    private float _lastGridLimitTime = -999f;

    // Stores pending earnings by "currency_type|source" until the interval timer fires
    private readonly Dictionary<string, float> _pendingEarnings = new Dictionary<string, float>();

    public string FilePath => Path.Combine(Application.persistentDataPath, "analytics_events.jsonl");

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _sessionId = "sess_" + Guid.NewGuid().ToString("N").Substring(0, 8);
    }

    private void Start()
    {
        // Runs after GameSessionManager.Awake() so PlayerID and AssignedGroup are ready
        var session = GameSessionManager.Instance;

        if (session != null && session.IsNewAssignment)
        {
            RecordEvent(new AnalyticsEvent { event_name = "player_created" });
        }

        RecordEvent(new ExperimentStartedEvent
        {
            event_name = "experiment_started",
            is_new_assignment = session != null && session.IsNewAssignment
        });

        RecordEvent(new AnalyticsEvent { event_name = "session_started" });
    }

    private void Update()
    {
        _flushTimer += Time.deltaTime;
        if (_flushTimer >= flushIntervalSeconds)
        {
            _flushTimer = 0f;
            FlushCurrencyEvents();
        }
    }

    // --- Mandatory Event Helpers ---

    public void QueueCurrencyEarned(string source, float amount, string currencyType = "money")
    {
        if (amount <= 0f) return;

        string key = $"{currencyType}|{source}";
        if (_pendingEarnings.ContainsKey(key))
            _pendingEarnings[key] += amount;
        else
            _pendingEarnings[key] = amount;
    }

    public void FlushCurrencyEvents()
    {
        if (_pendingEarnings.Count == 0) return;

        foreach (var entry in _pendingEarnings)
        {
            string[] parts = entry.Key.Split('|');
            RecordEvent(new CurrencyEarnedEvent
            {
                event_name = "currency_earned",
                currency_type = parts[0],
                source = parts[1],
                amount = entry.Value,
                interval_seconds = flushIntervalSeconds
            });
        }

        _pendingEarnings.Clear();
    }

    public void TrackUpgradePurchased(string upgradeId, int newLevel, float cost, string currencyType = "money")
    {
        RecordEvent(new UpgradePurchasedEvent
        {
            event_name = "upgrade_purchased",
            upgrade_id = upgradeId,
            new_level = newLevel,
            cost = cost,
            currency_type = currencyType
        });
    }

    public void TrackMilestoneCompleted(string milestoneId, string reward = "")
    {
        RecordEvent(new MilestoneCompletedEvent
        {
            event_name = "milestone_completed",
            milestone_id = milestoneId,
            reward = reward
        });
    }

    // --- 3 Custom Gameplay Event Helpers ---

    public void TrackColorMixed(string resultColor, int slotCount, float payout)
    {
        RecordEvent(new ColorMixedEvent
        {
            event_name = "color_mixed",
            result_color = resultColor,
            slot_count = slotCount,
            payout = payout
        });
    }

    public void TrackEnergyLimitReached(string reason, float consumptionOrLoad, float productionOrCapacity)
    {
        if (Time.time - _lastEnergyLimitTime < limitEventCooldown) return;
        _lastEnergyLimitTime = Time.time;

        string modeName = ResourceManager.Instance != null
            ? ResourceManager.Instance.Mode.ToString()
            : "Unknown";

        RecordEvent(new EnergyLimitReachedEvent
        {
            event_name = "energy_limit_reached",
            power_mode = modeName,
            reason = reason,
            consumption_or_load = consumptionOrLoad,
            production_or_capacity = productionOrCapacity
        });
    }

    public void TrackGridLimitReached(int placedNodes, int usableCells)
    {
        if (Time.time - _lastGridLimitTime < limitEventCooldown) return;
        _lastGridLimitTime = Time.time;

        RecordEvent(new GridLimitReachedEvent
        {
            event_name = "grid_limit_reached",
            placed_nodes = placedNodes,
            usable_cells = usableCells
        });
    }

    // --- Core Writer ---

    private void RecordEvent(AnalyticsEvent evt)
    {
        var session = GameSessionManager.Instance;

        evt.player_id = session != null ? session.PlayerID : "unknown";
        evt.session_id = _sessionId;
        evt.timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        evt.experiment_id = experimentId;
        evt.experiment_group = session != null ? session.AssignedGroup : "A";

        string jsonLine = JsonUtility.ToJson(evt);
        File.AppendAllText(FilePath, jsonLine + "\n");
    }

    private void OnApplicationQuit() => FlushCurrencyEvents();

    private void OnApplicationPause(bool paused)
    {
        if (paused) FlushCurrencyEvents();
    }

    // --- Debug Inspection ---

    [ContextMenu("Print Recorded Analytics to Console")]
    public void PrintEventsToConsole()
    {
        FlushCurrencyEvents();

        if (!File.Exists(FilePath))
        {
            Debug.Log($"[Analytics] No file yet at: {FilePath}");
            return;
        }

        string allLines = File.ReadAllText(FilePath);
        Debug.Log($"[Analytics] File: {FilePath}\n{allLines}");
    }

#if DEBUG
    private void OnGUI()
    {
        // Sits neatly right under the Dev A/B Debug box
        if (GUI.Button(new Rect(10, 150, 260, 30), "Print Analytics JSONL to Console"))
        {
            PrintEventsToConsole();
        }
    }
#endif
}