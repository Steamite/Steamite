using Unity.Collections;
using Unity.Entities;

namespace Pathing
{
    public struct DestinationComponent : IComponentData
    {
        public NativeArray<int> positions;
        public int level;
    }
}
