using Humans;
using JobFind;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.Jobs
{
    public partial struct JobSystem : ISystem
    {
        void Pickup(
            BufferLookup<StorageComponent> storageLookup,
            ref HumanInventory inventory,

            Entity buildingInterest,
            RefRW<RemainingTime> time)
        {
            // TODO: use time to make the transfer take time

            byte invType = inventory.type;

            var storageComponent = storageLookup[buildingInterest];
            for (int i = 0; i < storageComponent.Length; i++)
            {
                if (storageComponent[i].resType == invType)
                {
                    var s = storageComponent[i];
                    s.amountReal -= inventory.ordered;
                    
                    storageComponent[i] = s;
                    break;
                }
            }

            inventory.stored += inventory.ordered;
        }
    }
}
