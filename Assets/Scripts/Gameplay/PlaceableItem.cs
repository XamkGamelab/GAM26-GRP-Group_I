using UnityEngine;

public class PlaceableItem : MonoBehaviour
{

    public string itemName = "";
    public float moneyCost = 10f;
    public float powerCost = 5f;

    public Vector2Int gridPos;
    public Vector2Int facingDirection;

    public FactoryGridManager Grid;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
