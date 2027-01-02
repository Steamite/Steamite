using Unity.Entities;

[InternalBufferCapacity(3)]
public struct EntryPointBuffer : IBufferElementData
{
    public int position;
}