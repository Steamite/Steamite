using Unity.Entities;

public struct ChunkPrefab : IComponentData
{
    public Entity prefab;
    public Entity bottom;
    public Entity top;
    public float lastId;
}

public struct ChunkTag : IComponentData
{

}


public struct ChunkLevel : IComponentData
{
    public byte levelIndex;
}