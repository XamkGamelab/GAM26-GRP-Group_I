using System;
using UnityEngine;

public interface IPaletteReceiver
{
    bool CanAcceptPalette {get;}
    bool AcceptPalette(PaletteItem item);

}

public class PlaceableItem : MonoBehaviour
{
[Header("Metadata")]
    public string itemId = "belt";
    public float moneyCost = 10;
    public float powerCost = 5;

    public Vector2Int GridPosition { get; private set; }
    public Vector2Int FacingDirection { get; private set; } = Vector2Int.right;
    public bool IsPlaced { get; private set; }
    public FactoryGridManager Grid { get; private set; }

    public event Action<Vector2Int, Vector2Int> OnPlacedEvent;
    public event Action OnRemovedEvent;
    public event Action<Vector2Int> OnDirectionChangedEvent;

    public void OnPlaced(FactoryGridManager grid, Vector2Int cell, Vector2Int direction)
    {
        Grid = grid;
        GridPosition = cell;
        IsPlaced = true;
        SetDirection(direction);

        OnPlacedEvent?.Invoke(cell, direction);
    }

    public void OnRemoved()
    {
        IsPlaced = false;
        OnRemovedEvent?.Invoke();
    }

    public void SetDirection(Vector2Int direction)
    {
        FacingDirection = direction;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        OnDirectionChangedEvent?.Invoke(direction);
    }

    public void RotateClockwise()
    {
        SetDirection(new Vector2Int(FacingDirection.y, -FacingDirection.x));
    }
}

