using System.Collections.Generic;
using UnityEngine;
using UnityEngine.PlayerLoop;
public enum ColorType { RED, GREEN, BLUE }

public class PaletteData
{
    //holds the info about the palette
    //has a list of the colors in the palette
    //can get the amount of color and the types of colors
   public const int MaxSlots = 4;

   public List<ColorType> Slots = new List<ColorType>(MaxSlots);

   public bool IsFull => Slots.Count >= MaxSlots;
   
    


}

public class PaletteItem : MonoBehaviour
{
    //renders the colour from palette data
    private SpriteRenderer _sprite;

    public PaletteData Data {get; private set;}

    void Awake()
    {
       _sprite = GetComponent<SpriteRenderer>();
    }

    public void Initialize(PaletteData data)
    {
        Data = data ?? new PaletteData();

    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
