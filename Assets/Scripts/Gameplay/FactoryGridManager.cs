using System.Collections.Generic;
using JetBrains.Annotations;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class FactoryGridManager : MonoBehaviour
{
    //using grid object
   //needs dictionary to store objects in grid (vector2, placed item)
   //spawns prefabs
   //gets mouse position
        //read value from mouse. 
        //camera.screen to world
   //left click select prefab and right click sell prefab
   //checks for usable cells in the grid
   // min/max bounds
    //a singleton
    public static FactoryGridManager Instance {get; private set;}
    [Header("Grid")]
    public Grid grid;
    public Vector2Int minBounds = new Vector2Int(-5,-5);
    public Vector2Int maxBounds = new Vector2Int(5,5);

    public Camera mainCamera;
    public PlaceableItem selectedPrefab;

    [SerializeField]
    private GameObject _highlightCell;

    private Dictionary<Vector2Int, PlaceableItem> _placedItems = new Dictionary<Vector2Int, PlaceableItem>();
    private Vector2Int _currentDirection = Vector2Int.right;    


    void Awake()
    {
        if(Instance != this && Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if(mainCamera == null) mainCamera = Camera.main;       

    }

    void Update()
    {
        //getting 2d position of cell from mouse input
        Vector2 screenPos = Mouse.current.position.ReadValue();
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x,screenPos.y, -mainCamera.transform.position.z));        
        Vector2Int currentCell = WorldToCell2D(worldPos);

         if(IsInsideGrid(currentCell))
         {
             _highlightCell.SetActive(true);
             //selectedPrefab.transform.position = grid.GetCellCenterWorld(grid.WorldToCell(worldPos));
             //highlighting hovered over cell
             _highlightCell.transform.position = grid.GetCellCenterWorld(grid.WorldToCell(worldPos));
         }
         else
        {
            _highlightCell.SetActive(false);
        }
        
       if(Mouse.current.leftButton.wasPressedThisFrame)
        {
            PlaceableItem prefab = Instantiate(selectedPrefab, grid.GetCellCenterWorld(grid.WorldToCell(worldPos)), Quaternion.identity);
            _placedItems[currentCell] = prefab;
          
        }
        
    }

    //converting WorldToCell() vecotr3int to vector2int
    public Vector2Int WorldToCell2D(Vector3 worldPos)
    {
        Vector3Int cell = grid.WorldToCell(worldPos);
        return new Vector2Int(cell.x, cell.y);
    }
    //checking if inside grid bounds
    public bool IsInsideGrid(Vector2Int cell) =>
        cell.x >= minBounds.x && cell.y >= minBounds.y && cell.x <= maxBounds.x && cell.y <= maxBounds.y;

    

}
