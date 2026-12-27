using ResourceInterface;
using Unity.Entities;

/// <summary>Parsed data used directly for displaying.<br/>
/// Parsed using binding convertors.</summary>
public class UIResource
{
    /// <summary>Resource ammount.</summary>
    public int ammount;
    /// <summary>Resource type.</summary>
    public ResourceType type;

    /// <summary>
    /// For resources.
    /// </summary>
    /// <param name="_ammount"></param>
    /// <param name="_type"></param>
    public UIResource(int _ammount, ResourceType _type)
    {
        ammount = _ammount;
        type = _type;
    }

    /// <summary>
    /// For money.
    /// </summary>
    /// <param name="_ammount"></param>
    public UIResource(int _ammount)
    {
        ammount = _ammount;
        type = ResFluidTypes.None;
    }

    public UIResource(IResourceElementData item)
    {
        ammount = item.Ammount;
        type = ResFluidTypes.GetResByIndex(item.Type);
    }

    public override string ToString()
    {
        return $"{ammount}";
    }
}

/// <summary>
/// <inheritdoc/> <br\>
/// Adds a second ammount.(for costs)
/// </summary>
public class DoubleUIResourceNew : UIResource
{
    public int secondAmmount;
    bool isCost;

    public DoubleUIResourceNew(IDoubleResourceElementData doubleResourceElementData, bool _isCost) : base(doubleResourceElementData)
    {
        secondAmmount = doubleResourceElementData.SecondAmmount;
        isCost = _isCost;
    }

    public DoubleUIResourceNew(IResourceElementData doubleResourceElementData, IResourceElementData doubleResourceElementData1, bool _isCost) : base(doubleResourceElementData)
    {
        secondAmmount = doubleResourceElementData1.Ammount;
        isCost = _isCost;
    }


    public override string ToString()
    {
        if(isCost)
            return $"{ammount}/{secondAmmount}";
        else
            return $"{ammount} ({secondAmmount})";
    }
}
