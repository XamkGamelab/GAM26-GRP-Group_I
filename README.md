# Color Factory - Implementation Documentation
This project is an implementation of an incremental colour combining factory game.   It was made for Game Analytics & Monetization course and the assignment was to mainly design an incremental game, its economy, the telemetry of the game and then try to implement them. 



## Core Gameplay Loop & Economy
### Gameplay Loop
Players build a 2D colour palette factory on a 23x11 tile grid using the mouse and R key.

* Mouse Left: Interact/Inspect, Select and Place
* R: Rotate selected item
* Mouse Right: Sell item or cancel selection
* Mouse Middle: drag to move

Colour palettes are spawned by `PaletteGenerator` blank, they are carried by `ConveyorBelt`, then stamped by either a red, green or blue `ColorStamper` until delivered into `SellArea` to be sold for **Money**

**Money** is used to buy more machines, upgrading individual or universally machines via `MachineInspectorUI` or `SkillTreeUI` respectively, or adding `PowerGenerator`machines that give the player **Power**.

**Power** constrains the player initially to spend their **Money** wisely. It is used for the A/B testing and is configured by `GameSessionManager`. Placing a `PowerGenerator` adds either *+100* max power capacity or *+8/s* power regen depending on testing group.

**Grid Space** is the last resource that does not have a faucet. It is a finite resource meant to force the player to think about efficinecy. 


## Player ID:ing and A/B assignment

Player identification and experiment assignment are handled by `GameSessionManager.LoadOrCreatePlayer()`:

1. **Existing Profile Check:** On startup, `GameSessionManager` checks `PlayerPrefs.HasKey("PlayerID")` and `PlayerPrefs.HasKey("ABGroup")`.
2. **Returning Players:** If both keys exist, the saved `PlayerID` and `AssignedGroup` (`"A"` or `"B"`) are loaded and `IsNewAssignment` is set to `false`. The group is never re-randomized between sessions.
3. **New Players:** If no saved profile exists:
   * A unique id is generated: `"player_" + Guid.NewGuid().ToString().Substring(0, 16)`.
   * The player is assigned to Group `"A"` or Group `"B"` via a 50/50 split (`UnityEngine.Random.Range(0, 2) == 0 ? "A" : "B"`).
   * `IsNewAssignment` is set to `true`, and both `"PlayerID"` and `"ABGroup"` are immediately saved with `PlayerPrefs.Save()`.
4. **Analytics Attribution:** `AnalyticsManager.RecordEvent()` attaches `player_id`, `experiment_id` (`"power_system_ab_v1"`), and `experiment_group` (`"A"` or `"B"`) from `GameSessionManager.Instance` to every logged event.
## Runtime config
In `GameSessionManager.Start()` (after `ResourceManager.Awake()`), `ApplyGroupConfig()` loads saved balances (or group defaults) and configures `ResourceManager` with the active `PowerMode`:

| Parameter / Behavior | Group A — Control (`CapacityCeiling`) | Group B — Variant (`DrainablePool`) |
| :--- | :--- | :--- |
| **Starting Money** | `$100` (`groupAStartingMoney`) | `$100` (`groupBStartingMoney`) |
| **Starting Max Power** | `100` (`groupAStartingMaxPower`) | `100` (`groupBStartingMaxPower`) |
| **Power Regeneration** | `0/s` (static ceiling) | `8/s` (`groupBStartingRegen`), restored continuously in `ResourceManager.Update()` |
| **Placement Check** | `CanPlaceWithPower()` blocks placement when `UsedPower + powerCost > MaxPower`; `FactoryGridManager.SyncPowerLoad()` keeps `UsedPower` synced with placed machines | Placement is not blocked by static power capacity (`CanPlaceWithPower()` always returns `true`) |
| **Machine Operation** | `TryConsumePower()` always returns `true` (no per-action drain) | `PaletteGenerator` (`20` power) and `ColorStamper` (`20` power) call `TryConsumePower()`; actions stall when `CurrentPower < cost` |
| **HUD Display (`ResourceHUD`)** | `Power: {UsedPower} / {MaxPower}` | `Power: {CurrentPower} / {MaxPower}` |
| **Energy Limit Trigger** | Logs `energy_limit_reached` when `UsedPower` hits `MaxPower` or placement is blocked by capacity | Logs `energy_limit_reached` when a machine stalls on an empty pool or 1-second consumption exceeds `PowerRegenPerSecond` |

## Funnel implementation
The funnels are baked into normal gameplay, as each funnel step and requirement is inherently part of unlocking game mechanics, such as colour stampers and using them.

## Analytics
All telemetry is managed by `AnalyticsManager.cs`.

### Event Construction
Every event inherits from `[Serializable] AnalyticsEvent`, which supplies six common envelope fields populated in `RecordEvent()`:
* `event_name`
* `player_id` (from `GameSessionManager.Instance.PlayerID`)
* `session_id` (generated per run in `Awake()` as `"sess_" + 8-char GUID`)
* `timestamp` (UTC ISO-8601: `yyyy-MM-ddTHH:mm:ssZ`)
* `experiment_id` (`"power_system_ab_v1"`)
* `experiment_group` (`"A"` or `"B"`)

Unity's `JsonUtility.ToJson(evt)` serializes each event into a single flat JSON line. 

Mandatory Events and Custom events then add their own data, which they require.
## Deviations from design
Scrapped prestige and prisms.
## Testing, resetting and experimenting
Can use A/B Testing window on top-left corner to reset player data and reassign group. To verify same group stays, stop and start Play mode again.

It's also possible to print analytics to JSONL into the console, though the window directly under the A/B testing window.


