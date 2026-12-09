using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using UnityEngine;

[Serializable]
[MaterialProperty("_TopColor")]
public struct TopColor : IComponentData
{
    public float4 Value;
}

public class ChunkTopAuthoring : MonoBehaviour
{
    [SerializeField] TopColor color;

    class ChunkTopBaker : Baker<ChunkTopAuthoring>
    {
        public override void Bake(ChunkTopAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, authoring.color);// new TopColor { Value =  });
            AddComponent(entity, new EntitySelectionId() { Value = -1});// new TopColor { Value =  });
        }
    }
}