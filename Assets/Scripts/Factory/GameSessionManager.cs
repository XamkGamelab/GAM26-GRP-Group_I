using UnityEngine;
using System;
using UnityEngine.SceneManagement;

public class GameSessionManager : MonoBehaviour
{
   public static GameSessionManager Instance { get; private set;}

   [Header("Group A - Control (capacity ceiling)")]
   public float groupAStartingMoney = 100f;
   public float groupAStartingMaxPower = 100f;
   [Header("Group B - Variant (Drainable Pool)")]
   public float groupBStartingMoney = 100f;
   public float groupBStartingMaxPower = 100f;
   public float groupBStartingRegen = 8f;

    //public properties so AnalyticsManager and debug UI can read them
    public string PlayerID{get; private set;}
    public string AssignedGroup {get; private set;}
    public bool IsNewAssignment {get; private set;}

    public void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        LoadOrCreatePlayer();
    }

    private void Start()
    {
        // Runs after ResourceManager.Awake() so we can safely apply settings
        ApplyGroupConfig();
    }

    private void LoadOrCreatePlayer()
    {
        //eturning player loads saved ID and group so it never re-randomizes
        if (PlayerPrefs.HasKey("PlayerID") && PlayerPrefs.HasKey("ABGroup"))
        {
            PlayerID = PlayerPrefs.GetString("PlayerID");
            AssignedGroup = PlayerPrefs.GetString("ABGroup");
            IsNewAssignment = false;
            return;
        }

        //New Player: generate ID, 
        PlayerID = "player_" + Guid.NewGuid().ToString(). Substring(0, 16);
        AssignedGroup = UnityEngine.Random.Range(0, 2) == 0 ? "A" : "B";
        IsNewAssignment = true;

        PlayerPrefs.SetString("PlayerID", PlayerID);
        PlayerPrefs.SetString("ABGroup", AssignedGroup);
        PlayerPrefs.Save();
    }
    private void ApplyGroupConfig()
    {
        var rm = ResourceManager.Instance;
        if (rm == null) return;

        bool isGroupB = AssignedGroup == "B";

        // Load saved balances if they exist, otherwise use the group's starting defaults
        float defaultMoney = isGroupB ? groupBStartingMoney : groupAStartingMoney;
        float defaultMaxPower = isGroupB ? groupBStartingMaxPower : groupAStartingMaxPower;
        float defaultRegen = isGroupB ? groupBStartingRegen : 0f;

        float money = PlayerPrefs.GetFloat("Money", defaultMoney);
        float maxPower = PlayerPrefs.GetFloat("MaxPower", defaultMaxPower);
        float regen = PlayerPrefs.GetFloat("PowerRegen", defaultRegen);

        rm.SetMoney(money);

        if (isGroupB)
        {
            rm.ConfigurePower(PowerMode.DrainablePool, maxPower, regen);
        }
        else
        {
            rm.ConfigurePower(PowerMode.CapacityCeiling, maxPower, 0f);
            FactoryGridManager.Instance?.SyncPowerLoad();
        }
    }

    public void SaveGame()
    {
        var rm = ResourceManager.Instance;
        if (rm == null) return;

        PlayerPrefs.SetFloat("Money", rm.Money);
        PlayerPrefs.SetFloat("MaxPower", rm.MaxPower);
        PlayerPrefs.SetFloat("PowerRegen", rm.PowerRegenPerSecond);
        PlayerPrefs.Save();
    }

    private void OnApplicationQuit() => SaveGame();

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveGame();
    }

    // Everything between #if and #endif is automatically deleted in final release builds
#if DEBUG
    public void ResetABAssignment()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        // Reload the scene so Awake() and Start() run fresh with a new assignment
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 260, 130), "Dev A/B Debug", GUI.skin.window);

        GUILayout.Label($"Player: {PlayerID}");
        GUILayout.Label($"Group: {AssignedGroup} ({(IsNewAssignment ? "NEW" : "LOADED")})");

        if (GUILayout.Button("Reset A/B & Restart"))
        {
            ResetABAssignment();
        }

        GUILayout.EndArea();
    }
#endif
}
