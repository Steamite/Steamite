using System;
using System.Collections.Generic;

public abstract class InitializableHolder<CATEG_T, WRAPPER_T> : DataHolder<CATEG_T, WRAPPER_T> where CATEG_T : DataCategory<WRAPPER_T> where WRAPPER_T : DataObject
{

    protected Dictionary<DataAssign, int> DataAssignMap;


    [NonSerialized] protected List<WRAPPER_T> flatWrappers;
    public List<WRAPPER_T> FlatWrappers
    {
        get
        {
            if (flatWrappers == null || flatWrappers.Count == 0)
                Init();
            return flatWrappers;
        }
    }
    
    /// <summary>
    /// Initialize Modifiers
    /// </summary>
    public virtual void Init()
    {
        flatWrappers = new();
        DataAssignMap = new();

        int i = 0;
        foreach (var categ in Categories)
        {
            foreach (var wrapper in categ.Objects)
            {
                DataAssignMap.Add(new(categ.id, wrapper.id), i);
                flatWrappers.Add(wrapper);
                i++;
            }
        }
    }

    public short GetFlatId(int categoryIndex, int objectIndex)
    {
        int offset = 0;
        for (int i = 0; i < categoryIndex; i++)
        {
            offset += Categories[i].Objects.Count;
        }
        return (short)(offset + objectIndex);
    }
    
    public int GetFlatIndex(DataAssign dataAssign)
    {
        return DataAssignMap[dataAssign];
    }

    public WRAPPER_T GetWrapper(DataAssign dataAssign)
    {
        return flatWrappers[DataAssignMap[dataAssign]];
    }

    public WRAPPER_T GetWrapper(short buildingIndex)
    {
        return flatWrappers[buildingIndex];
    }
}

