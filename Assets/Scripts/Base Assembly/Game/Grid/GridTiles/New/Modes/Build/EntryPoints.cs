using Unity.Entities;

[InternalBufferCapacity(3)]
public struct EntryPoints : IBufferElementData
{
    public int position;
}