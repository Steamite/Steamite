using System;
using System.Collections.Generic;
using System.Text;
using Unity.Entities;
using Unity.Rendering;
using UnityEngine;


public class ChunkBottomAuthoring : MonoBehaviour
{
    class ChunkBottomBaker : Baker<ChunkBottomAuthoring>
    {
        public override void Bake(ChunkBottomAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new EntitySelectionId() { Value = -1 });// new TopColor { Value =  });
        }
    }
}