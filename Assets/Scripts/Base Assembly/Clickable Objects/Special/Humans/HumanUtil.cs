

using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using UnityEngine;

/// <summary>"Util" class for managing humans.</summary>
public class HumanManager : MonoBehaviour
{
    #region Variables
    /// <summary>List of all s in game.</summary>
    [NonSerialized] public List<Entity> humans = new();

    /// <summary>Efficiency modifiers for all humans.</summary>
    public EfficencyModifiers modifiers;
    #endregion

    #region Getters
    /// <returns>Saved <see cref="humans"/>.</returns>
    //public HumanSave[] SaveHumans() => humans.Select(q => q.Save() as HumanSave).ToArray();

    #endregion

    #region Loading Levels
    /// <summary>
    /// Loads all Humans.
    /// </summary>
    /// <param name="progress">NOT USED.</param>
    /// <param name="humanSave">Humans to load.</param>
    /// <param name="humanActivation">Action to link.</param>
    public void LoadHuman(HumanSave humanSave, ref Action humanActivation)
    {
        /* Human human = SceneRefs.ObjectFactory.CreateSavedHuman(humanSave);
        AddHuman(human, ref humanActivation);

        if (humanSave.float3.y != 0)
        {
            human.gameObject.SetActive(false);
        } */
    }

    internal void SpawnHumans(int v)
    {
        Debug.LogWarning("Not Implemented");
        //throw new NotImplementedException();
    }
    #endregion
}
