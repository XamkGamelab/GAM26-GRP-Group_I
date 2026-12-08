using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// --- Event Data Shapes (JsonUtility turns these straight into flat JSON lines) ---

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

// --- 3 Custom Factory Events (rename to match your GAM 3.2 doc if needed) ---

[Serializable]
public class MachinePlacedEvent : AnalyticsEvent
{
    public string item_id;
    public float money_cost;
    public float power_cost;
}

[Serializable]
public class PaletteStampedEvent : AnalyticsEvent
{
    public string stamp_color;
    public string result_color;
}

[Serializable]
public class PaletteSoldEvent : AnalyticsEvent
{
    public string result_color;
    public float payout;
}

// --- Manager ---

public class AnalyticsManager : MonoBehaviour
{
    public static AnalyticsManager Instance { get; private set; }

    [Header("Experiment Info")]
    public string experimentId = "power_system_ab_v1";

    [Header("Currency Aggregation")]
    [Tooltip("How often (in seconds) to bundle and log currency_earned events.")]
    public float flushIntervalSeconds = 5f;

    private string _sessionId;
    private float _flushTimer;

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
        // Runs after GameSessionManager.Awake() so PlayerId and AssignedGroup are ready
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

    public void TrackMachinePlaced(string itemId, float moneyCost, float powerCost)
    {
        RecordEvent(new MachinePlacedEvent
        {
            event_name = "machine_placed",
            item_id = itemId,
            money_cost = moneyCost,
            power_cost = powerCost
        });
    }

    public void TrackPaletteStamped(string stampColor, string resultColor)
    {
        RecordEvent(new PaletteStampedEvent
        {
            event_name = "palette_stamped",
            stamp_color = stampColor,
            result_color = resultColor
        });
    }

    public void TrackPaletteSold(string resultColor, float payout)
    {
        RecordEvent(new PaletteSoldEvent
        {
            event_name = "palette_sold",
            result_color = resultColor,
            payout = payout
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