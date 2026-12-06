using Assets.Scripts.Systems.Buildings;
using Assets.Scripts.Systems.Human.JobFind;
using Humans;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.Jobs
{
    public partial struct JobSystem : ISystem
    {
        bool Supply(
            BufferLookup<ConstructionInventory> storageLookup,
            ref HumanInventory inventory,
            Entity destinationInterest,
            RefRW<RemainingTime> time, 
            out bool finished)
        {
            byte invType = inventory.type;

            var storageComponent = storageLookup[destinationInterest];
            finished = true;

            for (int i = 0; i < storageComponent.Length; i++)
            {
                var storage = storageComponent[i];
                if (storage.resourceType == invType)
                {
                    storage.stored += inventory.ordered;

                    storageComponent[i] = storage;
                }

                if (storage.stored != storage.cost)
                    finished = false;
            }

            inventory.stored -= inventory.ordered;

            return true;
        }
    }
}
