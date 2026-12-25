using ResourceInterface;
using System;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine.UIElements;

[UxmlElement]
public partial class DoubleResourceInfoNew<T> : ResourceInfoNew<T> 
where T : unmanaged, IBufferElementData, IDoubleResourceElementData
{

    readonly bool isCost;
    
    /// <summary>
    /// Default is false
    /// </summary>
    public DoubleResourceInfoNew() : this(false) {}


    public DoubleResourceInfoNew(bool _isCost) : base()
    {
        isCost = _isCost;
    }


    


    public override bool Update()
    {
        EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;

        resources.Clear();
        /* if (!manager.HasBuffer<T>(buildingEntity))
        {
            return true;
        } */

        var resourceBuffer = manager.GetBuffer<T>(buildingEntity);
        foreach (var item in resourceBuffer)
        {
            resources.Add(new DoubleUIResourceNew(item, isCost));
        }
        RefreshItems();
        return true;
    }
}
