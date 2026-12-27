using ResourceInterface;
using System;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine.UIElements;

[UxmlElement]
public partial class CompositeDoubleResourceInfoNew<T, T1> : ResourceInfoNew<T> 
where T : unmanaged, IBufferElementData, IResourceElementData
where T1 : unmanaged, IBufferElementData, IResourceElementData
{

    readonly bool isCost;
    
    /// <summary>
    /// Default is false
    /// </summary>
    public CompositeDoubleResourceInfoNew() : this(false) {}


    public CompositeDoubleResourceInfoNew(bool _isCost) : base()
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
        var resourceBuffer1 = manager.GetBuffer<T1>(buildingEntity);
        for (int i = 0; i < resourceBuffer.Length; i++)
        {
            resources.Add(new DoubleUIResourceNew(resourceBuffer[i], resourceBuffer1[i], isCost));            
        }
        RefreshItems();
        return true;
    }
}
