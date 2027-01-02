using Humans;
using Unity.Collections;
using Unity.Entities;

namespace Assets.Scripts.Systems.Human.Jobs
{
    public partial struct JobSystem : ISystem
    {
        bool Supply(
            ref HumanInventory inventory,
            Entity destinationInterest,
            RefRW<RemainingTime> time,
            out bool finished)
        {
            byte invType = inventory.type;

            var storageComponent = _inputLookups[destinationInterest];
            finished = true;

            for (int i = 0; i < storageComponent.Length; i++)
            {
                var storage = storageComponent[i];
                if (storage.resourceType == invType)
                {
                    storage.stored += inventory.ordered;
                    storage.ordered -= inventory.ordered;
                    storageComponent[i] = storage;
                }

                if (storage.stored != storage.cost)
                    finished = false;
            }

            inventory.stored -= inventory.ordered;
            inventory.ordered = 0;
            inventory.type = byte.MaxValue;

            return true;
        }

        bool Supply(
            ref HumanInventory inventory,
            Entity destinationInterest,
            RefRW<RemainingTime> time,
            ref NativeParallelMultiHashMap<byte, Entity> supplyMap,
            out bool finished)
        {
            byte invType = inventory.type;

            var storageComponent = _storageLookup[destinationInterest];
            finished = true;

            for (int i = 0; i < storageComponent.Length; i++)
            {
                var storage = storageComponent[i];
                if (storage.resourceType == invType)
                {
                    if (storage.amountAvailable == 0)
                        supplyMap.Add(invType, destinationInterest);
                    storage.amountReal += inventory.ordered;
                    storage.amountAvailable += inventory.ordered;

                    storageComponent[i] = storage;
                    break;
                }
            }

            inventory.stored -= inventory.ordered;
            inventory.ordered = 0;

            return true;
        }
    }
}
