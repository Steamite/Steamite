using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

/// <summary>A util library for resource operations</summary>
public static partial class MyRes
{
    #region Variables
    /// <summary>Used for faster determening new jobs faster.</summary>
    [AutoStaticsCleanup] public static int globalStorageSpace;
    /// <summary>All storage buildings.</summary>
    //static List<IStorage> storage;
    /// <summary>Reference to global resource storage counter.</summary>
    [AutoStaticsCleanup] public static ResourceDisplay resDataSource;
    #endregion

    #region Getters
    /// <summary>Reference to global money.</summary>
    public static int Money => resDataSource.Money;
    #endregion

    #region Init

    public static void PreLoad()
    {
        resDataSource = SceneRefs.Stats.GetComponent<ResourceDisplay>();
    }
    /// <summary>
    /// Starting function for the resource system, fills the display resources from storages, chunks and human Inventories.
    /// </summary>
    /// <param name="setupStorages"></param>
    public static void ActivateResources()
    {
        // Update text, or display error
        try
        {
            resDataSource.InitializeResources();
            globalStorageSpace = 0;

           /*  foreach (IStorage _s in SceneRefs.JobQueue.Storages)
            {
                globalStorageSpace += _s.LocalResources.capacity - _s.LocalResources.Sum();
            } */
            // TODO change resource system
            /*foreach (Chunk chunk in GridWorld.worldInstance.chunks)
            {
                UpdateResource(chunk.LocalRes, true);
            }*/
            /* foreach (Human human in SceneRefs.Humans.GetHumans())
            {
                UpdateResource(human.Inventory, true);
            } */
            /*foreach (BuildingDataNew building in GridWorld.worldInstance.Buildings)
            {
                if (!building.IsConstructing)
                    UpdateResource(building.resources, true);
                else
                    UpdateResource(building.resources - building.resources, false);
            }*/
            resDataSource.UIUpdate(nameof(ResourceDisplay.GlobalResources));
            resDataSource.UIUpdate(nameof(ResourceDisplay.Money));
        }
        catch (Exception e)
        {
            Debug.LogError("Idiote!, zapomel jsi zadat nejaky parametr do 'Resources'");
            Debug.LogError(e);
        }
    }
    #endregion

    #region UI Updates
    /// <summary>
    /// Updates Global resource(JUST UI, and comparing) and forces an update.
    /// </summary>
    /// <param name="cost"><inheritdoc cref="ManageRes(Resource, Resource, float)" path="/param[@name='source']"/></param>
    /// <param name="mod"><inheritdoc cref="ManageRes(Resource, Resource, float)" path="/param[@name='mod']"/></param>
    public static void UpdateResource(Resource cost, bool add)
    {
        resDataSource.GlobalResources.Manage(cost, add);
        resDataSource.UIUpdate(nameof(ResourceDisplay.GlobalResources));
    }
    #endregion

    #region Resource moving


    /// <summary>
    /// moves resource from "source" to "destination"
    /// </summary>
    /// <param name="destination">resource to add to</param>
    /// <param name="source">resource to remove from</param>
    /// <param name="diff">resource to exchange</param>
    /// <param name="ammountToTransfer">ammount to transfer(how many resources to be moved this tick)</param>
    /// <param name="ingoreCapacity">Used when constructing to eliminate the resource cap.</param>
    /// <returns>true = continue exchange, false = stop exchange</returns>
    public static bool MoveRes(
        CapacityResource destination,
        Resource source,
        Resource diff,
        int ammountToTransfer,
        bool ingoreCapacity = false)
    {
        try
        {
            for (int i = 0; i < diff.types.Count; i++)
            {
                if (diff.ammounts[i] == 0)
                {
                    diff.ammounts.RemoveAt(i);
                    diff.types.RemoveAt(i);
                    continue;
                }
                int dIndex = destination.types.IndexOf(diff.types[i]);
                int sIndex = source.types.IndexOf(diff.types[i]);
                if (sIndex == -1 || source.ammounts[sIndex] == 0)
                {
                    Debug.LogWarning($"source is missing: {diff.ammounts[i]} units of {diff.types[i]}");
                    continue;
                }
                if (dIndex == -1)
                {
                    dIndex = destination.types.Count;
                    destination.ammounts.Add(0);
                    destination.types.Add(diff.types[i]);
                }
                // can Transfer setting
                int canTransfer = source.ammounts[sIndex] > diff.ammounts[i]
                    ? diff.ammounts[i] : source.ammounts[sIndex];
                if (!ingoreCapacity)
                    canTransfer = canTransfer > destination.FreeSpace
                        ? destination.FreeSpace
                        : canTransfer;

                if (ammountToTransfer > -1)
                {
                    canTransfer = canTransfer > ammountToTransfer
                        ? ammountToTransfer : canTransfer;
                }

                // moving the resource
                if (canTransfer > 0)
                {
                    destination.ammounts[dIndex] += canTransfer;
                    source.ammounts[sIndex] -= canTransfer;
                    ammountToTransfer -= canTransfer;
                    diff.ammounts[i] -= canTransfer;
                    if (ammountToTransfer == 0)
                        return true; // max transfer this tick reached wait for the next one
                }
                if (destination.FreeSpace < 1)
                {
                    return false; // leave this storage and find another one
                }
            }
            return false; // leave this storage, either there's no diff or source
        }
        catch (Exception e)
        {
            Debug.LogError($"{destination}, {e}");
            return false;
        }

    }
    #endregion

    #region Comparing
    
    /// <summary>
    /// Compares against global resources.
    /// </summary>
    /// <param name="cost">Asking cost.</param>
    /// <returns>If the cost can be afforded.</returns>
    public static bool CanAfford(MoneyResource cost)
    {
        return cost.Money <= Money && resDataSource.GlobalResources.Diff(cost).Sum() == 0;
    }
    #endregion

    #region Magical actions
    /// <summary>
    /// Removes one unit of <see cref="ResourceType.Food"/> from a random storage.
    /// </summary>
    /// <param name="human">Human that is effected by result.</param>
    /* public static void EatFood(Human human)
    {
        ResourceType food = ResFluidTypes.GetResByName("Meat");
        IStorage store = SceneRefs.JobQueue.Storages.FirstOrDefault(q => q.LocalResources.ammounts[q.LocalResources.Future(true).types.IndexOf(food)] > 0);
        if (store != null)
        {
            store.DestroyResource(food, 1);
            UpdateResource(new Resource(new() { food }, new() { 1 }), false);
            human.ModifyEfficiencyState(ModType.Food, true);
        }
        else
        {
            human.ModifyEfficiencyState(ModType.Food, false);
        }
    } */

    /// <summary>
    /// Passive production or trade, just resources that come from the outside and "Magicly spawn".<br/>
    /// Deposited to main elevator regardles of capacity.
    /// </summary>
    /// <param name="resource">Resources to add.</param>
    public static void DeliverToElevator(Resource resource)
    {
        throw new NotImplementedException();
        /* IStorage store = MyGrid.GetLevelElevator(0);
        if (store != null)
        {
            UpdateResource(resource, true);
            MoveRes(store.LocalResources, resource, resource, resource.Sum());
        }
        else
        {
            Debug.LogError("find a way to store over capacity.");
        } */
    }

    /// <summary>
    /// Paying for trade or outposts, takes resources from any storage.
    /// </summary>
    /// <param name="cost">Cost to pay.</param>
    static void RemoveFromStorageGlobal(Resource cost)
    {
        /* UpdateResource(cost, false);
        Resource toRemove = new(cost);
        List<IStorage> storages = SceneRefs.JobQueue.Storages;
        for (int i = 0; i < storages.Count; i++)
        {
            storages[i].LocalResources.TakeResource(toRemove);
            if (toRemove.types.Count == 0)
                break;
        } */
    }

    /// <summary>
    /// Changes the ammount of money.
    /// </summary>
    /// <param name="change">Ammount to add(if negative subtracts).</param>
    public static void ManageMoneyGlobal(int change)
    {
        resDataSource.Money += change;
    }

    /// <summary>
    /// Removes resources from storages globaly.
    /// And pays the money cost from <paramref name="cost"/>.capacity.
    /// </summary>
    /// <param name="cost">Resource and money cost.</param>
    public static void PayCostGlobal(MoneyResource cost)
    {
        PayCostGlobal(cost, cost.Money.currentValue);
    }

    /// <summary>
    /// Removes resources from storages globaly.
    /// And pays the money cost from <paramref name="moneyCost"/>.
    /// </summary>
    /// <param name="cost">Resource cost.</param>
    /// <param name="moneyCost">Money cost - needs to be positive.</param>
    public static void PayCostGlobal(Resource cost, int moneyCost)
    {
        RemoveFromStorageGlobal(cost);
        if (moneyCost < 0)
        {
            Debug.LogError("carefull the cost is negative, converting to positive");
            moneyCost = -moneyCost;
        }
        ManageMoneyGlobal(-moneyCost);
    }
    #endregion
}
