using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class PaletteItem : MonoBehaviour
{
    //holds and renders the data of palette
   public PaletteData Data { get; private set; }

   private SpriteRenderer _spriteRenderer;

   

   private void Awake()
   {
       _spriteRenderer = GetComponent<SpriteRenderer>();
   }


    //when palette is created ensures it holds the data 
   public void Initialize(PaletteData data, float emptyPalVal)
   {
       if (data != null)
           {
               Data = data;
           }
       else
           {
               Data = new PaletteData(emptyPalVal);
           }
       RefreshVisual();
   }
    //tries to add color into data and reports back if succeeded
    public bool TryAddColor(ColorType colour, float StampBV)
    {
        //if (Data == null) Data = new PaletteData();
        bool added = Data.TryAddColor(colour, StampBV);
        if (added) RefreshVisual();
        return added;
    }

    public void RefreshVisual()
    {
        if (_spriteRenderer != null && Data != null)
        {
            _spriteRenderer.color = Data.GetPreviewColor();
        }
    }
}
