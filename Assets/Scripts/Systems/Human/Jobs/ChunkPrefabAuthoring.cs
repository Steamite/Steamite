using JobFind;
using Unity.Entities;
using UnityEngine;

public struct ChunkPrefab : IComponentData
{
    public Entity entity;
}

public struct ChunkTag : IComponentData
{

}

public class ChunkPrefabAuthoring : MonoBehaviour
{
    class ChunkBaker : Baker<ChunkPrefabAuthoring>
    {
        public override void Bake(ChunkPrefabAuthoring authoring)
        {
            var chunkPrefab = GetEntity(TransformUsageFlags.Renderable | TransformUsageFlags.WorldSpace);

            AddComponent<Prefab>(chunkPrefab);

            AddBuffer<StorageComponent>(chunkPrefab);
            AddBuffer<EntryPoints>(chunkPrefab);
            AddComponent<ChunkTag>(chunkPrefab);

            var prefHandle = CreateAdditionalEntity(TransformUsageFlags.None);
            AddComponent<ChunkPrefab>(prefHandle, new() { entity = chunkPrefab });
        }
    }
}
