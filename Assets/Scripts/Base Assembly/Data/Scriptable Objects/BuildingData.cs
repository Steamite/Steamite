using Assets.Scripts.Systems.Buildings;
using Levels;
using ResourceInterface;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;



[Serializable]
public class ResourceNew
{
    public DataAssign assign;

    public byte amount;
}

[Serializable]
public class MoneyNew
{
    public List<ResourceNew> resource;
    public short moneyCost;



    public ICollection<DoubleBaseResource> ConvertToDoubleComponent(bool fillStored = false, byte mult = 1)
    {
        DoubleBaseResource[] buildingInventories = new DoubleBaseResource[resource.Count];

        for (int i = 0; i < resource.Count; i++)
        {
            ResourceNew item = resource[i];

            buildingInventories[i] = new()
            {
                type = ResFluidTypes.GetRuntimeIndex(item.assign),
                ammount = fillStored ? (byte)(item.amount*mult) : (byte)0,
                secondAmmount = (byte)(item.amount * mult),
            };
        }

        return buildingInventories;
    }
    public ICollection<BaseResource> ConvertToBasicComponent(byte mult = 1)
    {
        BaseResource[] buildingInventories = new BaseResource[resource.Count];

        for (int i = 0; i < resource.Count; i++)
        {
            ResourceNew item = resource[i];

            buildingInventories[i] = new()
            {
                type = ResFluidTypes.GetRuntimeIndex(item.assign),
                ammount = (byte)(item.amount * mult),
            };
        }

        return buildingInventories;
    }
}

public struct BaseResource : IResourceElementData
{
    public byte type;
    public byte ammount;

    public byte Ammount => ammount;

    public byte Type => type;
}

public struct DoubleBaseResource : IDoubleResourceElementData
{
    public byte type;
    public byte ammount;
    public byte secondAmmount;

    public byte Ammount => ammount;
    public byte SecondAmmount => secondAmmount;

    public byte Type => type;
}


/// <summary>
/// Editor mask for selecting components on the building
/// </summary>
[Flags]
public enum BuildingComponenents
{
    Storage = 1,
    Assign = 1 << 1,
    Fulltime = 1 << 2,

    /// <summary>
    /// Might be redundant
    /// </summary>
    Home = 1 << 3,


    InputResources = 1 << 6,
    /// <summary>
    /// Might be redundant
    /// </summary>
    InputSourceTiles = 1 << 7,
    Range = 1 << 8,
    Research = 1 << 9,
    Stability = 1 << 10
}

[Serializable]
public class BuildingWrapper : DataObject
{
    public List<BuildingModifications> modifications;

    public MoneyNew cost;

#if UNITY_EDITOR
    public int selectedLevel;
#endif

    public BuildingComponenents components;

    public Sprite preview;

    public BuildingGrid blueprint;

    [NonSerialized] public bool unlocked = true;


    public byte assignLimit;
    public int canStore;

    public int stabilitySupport;
    public int range;

    public DataAssign recipe;


    public BuildingWrapper(int _id) : base(_id)
    {
    }

    public BuildingWrapper() { }
}

/// <summary>Helps serialize build categories.</summary>
[Serializable]
public class BuildCategWrapper : DataCategory<BuildingWrapper>
{
    /// <summary>Hold editor data for showing columns.</summary>
    [NonSerialized] public List<bool> columnStates;
    public BuildCategWrapper() { }

    public BuildCategWrapper(string _name, VectorImage _categIcon)
    {
        Name = _name;
        Icon = _categIcon;
        Objects = new();
    }
}

///<summary>Holds all buildable building, creates builds buttons from this, and is linked to research.</summary>
[CreateAssetMenu(fileName = "BuildButtonCategory", menuName = "UI Data/BuildButton Holder", order = 1)]
public class BuildingData : InitializableHolder<BuildCategWrapper, BuildingWrapper>
{
    public Mesh defaultMesh;
    public new const string PATH = "Build Data";
    #region Editor
#if UNITY_EDITOR
    public new const string EDITOR_PATH = "Assets/Game Data/Research and Building/Build Data.asset";
#endif
    #endregion

    public override void Init()
    {
        base.Init();
        
        foreach (var item in flatWrappers)
        {
            if(item.blueprint.mesh == null)
                item.blueprint.mesh = defaultMesh;
        }
    }
}