using Unity.Entities;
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