using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;


public enum ColorType
{
   // BLANK,
    RED,
    GREEN,
    BLUE
}


//Holds the result of a colour mixing process
[Serializable]
public struct ColorMixResult
{
    public string label;
    public Color32 previewColor;
    public float baseSellValue;

    public ColorMixResult(string label, Color32 previewColor, float baseSellValue)
    {
        this.label = label;
        this.previewColor = previewColor;
        this.baseSellValue = baseSellValue;
    }
}

[Serializable]
public class PaletteData
{
    //creating the 4 slots the palette holds
    public const int maxSlots = 4;
    public List<ColorType> slots = new List<ColorType>(maxSlots);

    public int FilledCount => slots.Count;
    public bool IsFull => slots.Count >= maxSlots;

    //Separated slots for the value of each stamp, so different nodes are able to produce different value stamps of the same color
    //public float[] SlotValue = new float[maxSlots];
    public List<float> SlotValues = new List<float>(maxSlots+1);

    // //adding an initial color to palette when it is created/instatiated
    public PaletteData(float emptyPaletteValue)
     {
        SlotValues.Add(emptyPaletteValue);
        //TryAddColor(initialColor);
     }

    public bool TryAddColor(ColorType color, float value)
    {
        if(IsFull) return false;
        slots.Add(color);
        SlotValues.Add(value);
        return true;
    }


    //checking list for amount of colors and outputting the amounts through parameters
    public void GetSlotsCounts(out int blanks, out int reds, out int greens, out int blues)
    {
        blanks = 0;
        reds = 0;
        greens = 0;
        blues = 0;

        for(int i = 0; i < slots.Count;i++)
        {
            switch(slots[i])
            {
                //case ColorType.BLANK: blanks++; break;
                case ColorType.RED: reds++; break;
                case ColorType.GREEN: greens++; break;
                case ColorType.BLUE: blues++; break;
            }
        }
    }

    public int GetUniqueColorCount()
    {
        GetSlotsCounts(out int blanks, out int reds, out int greens, out int blues);
        int unique = 0;
        //if (blanks > 0) unique++;
        if (reds > 0) unique++;
        if (greens > 0) unique++;
        if (blues > 0) unique++;
        return unique;
    }

    //Gets the count of colors in palette's slots and outputs struct with new color
    public ColorMixResult CheckMix()
    {
        GetSlotsCounts(out _, out int reds, out int greens, out int blues);

        // All slots are blank
        if (reds == 0 && greens == 0 && blues == 0)
            return new ColorMixResult("Blank", new Color32(217, 217, 217, 255), SlotValues.Sum());

        //red and green color mixes
        if (blues == 0 && reds > 0 && greens > 0)
        {
            if (reds >= 3 && greens == 1) return new ColorMixResult("Orange", new Color32(255, 115, 0, 255), SlotValues.Sum());
            if (reds == 2 && greens == 1) return new ColorMixResult("Gold", new Color32(255, 200, 0, 255), SlotValues.Sum());
            if (reds == 2 && greens == 2) return new ColorMixResult("Yellow", new Color32(255, 242, 0, 255), SlotValues.Sum());
            if (reds == 1 && greens == 1) return new ColorMixResult("Yellow", new Color32(255, 242, 0, 255), SlotValues.Sum());
            if (reds == 1 && greens == 2) return new ColorMixResult("Chartreuse", new Color32(204, 255, 0, 255), SlotValues.Sum());
            if (reds == 1 && greens >= 3) return new ColorMixResult("Lime", new Color32(140, 255, 13, 255), SlotValues.Sum());
        }

        //red and blue color mixes
        if (greens == 0 && reds > 0 && blues > 0)
        {
            if (reds >= 3 && blues == 1) return new ColorMixResult("Crimson", new Color32(224, 13, 64, 255), SlotValues.Sum());
            if (reds == 2 && blues == 1) return new ColorMixResult("Rose", new Color32(255, 31, 140, 255), SlotValues.Sum());
            if (reds == 2 && blues == 2) return new ColorMixResult("Magenta", new Color32(255, 0, 255, 255), SlotValues.Sum());
            if (reds == 1 && blues == 1) return new ColorMixResult("Magenta", new Color32(255, 0, 255, 255), SlotValues.Sum());
            if (reds == 1 && blues == 2) return new ColorMixResult("Violet", new Color32(166, 38, 255, 255), SlotValues.Sum());
            if (reds == 1 && blues >= 3) return new ColorMixResult("Indigo", new Color32(82, 26, 217, 255), SlotValues.Sum());
        }

        //blue and green color mixes
        if (reds == 0 && blues > 0 && greens > 0)
        {
            if (blues >= 3 && greens == 1) return new ColorMixResult("Azure", new Color32(0, 140, 255, 255), SlotValues.Sum());
            if (blues == 2 && greens == 1) return new ColorMixResult("Aqua", new Color32(0, 217, 255, 255), SlotValues.Sum());
            if (blues == 2 && greens == 2) return new ColorMixResult("Cyan", new Color32(0, 255, 255, 255), SlotValues.Sum());
            if (blues == 1 && greens == 1) return new ColorMixResult("Cyan", new Color32(0, 255, 255, 255), SlotValues.Sum());
            if (blues == 1 && greens == 2) return new ColorMixResult("Turquoise", new Color32(13, 242, 191, 255), SlotValues.Sum());
            if (blues == 1 && greens >= 3) return new ColorMixResult("Spring Green", new Color32(13, 255, 140, 255), SlotValues.Sum());
        }

        //all 3 colors
        if (reds > 0 && greens > 0 && blues > 0)
        {
            if (reds == 1 && greens == 1 && blues == 1) return new ColorMixResult("White", new Color32(245, 245, 245, 255), SlotValues.Sum());
            if (greens > reds && greens >= blues) return new ColorMixResult("Light Green", new Color32(199, 242, 199, 255), SlotValues.Sum());
            if (blues > reds && blues >= greens) return new ColorMixResult("Light Blue", new Color32(199, 224, 250, 255), SlotValues.Sum());
            return new ColorMixResult("Light Red", new Color32(250, 204, 204, 255), SlotValues.Sum());
        }

        // Single-Colour Dominance
        if (reds > 0) return new ColorMixResult("Red", new Color32(255, 0, 0, 255), SlotValues.Sum());
        if (greens > 0) return new ColorMixResult("Green", new Color32(0, 255, 0, 255), SlotValues.Sum());
        if (blues > 0) return new ColorMixResult("Blue", new Color32(0, 0, 255, 255), SlotValues.Sum());

        return new ColorMixResult("Blank", new Color32(217, 217, 217, 255), 1f);
    }
    //methods to get the data of the palette
    public Color GetPreviewColor() => CheckMix().previewColor;
    public string GetResultLabel() => CheckMix().label;
    public float GetSellValue() => CheckMix().baseSellValue;

   // public List<ColorType> getSlots = 
    
}

