using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using ModesNew;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

/// <summary>Holds references to the most important and frequented classes.</summary>
public partial class SceneRefs : MonoBehaviour
{
    #region Variables
    public static bool isInit => instance != null;
    [AutoStaticsCleanup]static SceneRefs instance;
    [Header("GridObjects")]
    [SerializeField] MouseController _mouseController;
    [SerializeField] UIOverlay _overlays;
    [SerializeField] HumanManager _humans;
    [SerializeField] Tick _tick;

    [Header("Canvas")]
    [SerializeField] Transform _stats;
    //[SerializeField] NotificationController _miscellaneous;

    [SerializeField] InfoWindowAdapter _infoWindow;
    [SerializeField] CameraSceneMovement _cameraSceneMover;

    [Header("Adapters")]
    [SerializeField] ResearchAdapter _researchAdapter;
    /// <summary>
    /// Should be of type IQuestController
    /// </summary>
    [SerializeField] MonoBehaviour _questController;

    [SerializeReference] List<MonoBehaviour> beforeLoadsAwaitable = new();
    [SerializeReference] List<MonoBehaviour> beforeLoads = new();
    [SerializeReference] List<MonoBehaviour> afterLoads = new();

    [SerializeField] GridWorld _world;
    

    [Header("Data")]
    [SerializeField] BuildingData _buildingDataPrefab;
    [AutoStaticsCleanup] public static BuildingData BuildingData;

    [SerializeField] ProductionRecipeHolder _recipeDataPrefab;
    [AutoStaticsCleanup] public static ProductionRecipeHolder RecipeData;

    #endregion

    #region Getters
    public static MouseController MouseController => instance._mouseController;
    public static UIOverlay Overlays => instance._overlays;
    public static HumanManager Humans => instance._humans;
    public static Tick Tick => instance._tick;

    public static GridWorld World => instance._world;

    public static Transform Stats => instance._stats;
    //public static InfoWindow InfoWindow => instance._infoWindow;
    public static CameraSceneMovement CameraSceneMover => instance._cameraSceneMover;

    public static ResearchAdapter ResearchAdapter => instance._researchAdapter;
    public static IQuestController QuestController => instance._questController as IQuestController;
    #endregion

    [RuntimeInitializeOnLoadMethod]
    static void ReloadDomain() => instance = null;

    /// <summary>Registers the <see cref="instance"/></summary>
    public async Awaitable BeforeLoad()
    {
        instance = this;

        BuildingData = Instantiate(_buildingDataPrefab);
        BuildingData.Init();

        RecipeData = Instantiate(_recipeDataPrefab);
        RecipeData.Init();

        _recipeDataPrefab = null;
        _buildingDataPrefab = null;

        foreach (IBeforeLoadAwaitable beforeLoad in instance.beforeLoadsAwaitable.Cast<IBeforeLoadAwaitable>())
            await beforeLoad.BeforeInit();
        foreach (IBeforeLoad beforeLoad in instance.beforeLoads.Cast<IBeforeLoad>())
            beforeLoad.BeforeInit();

        beforeLoads = null;
        beforeLoadsAwaitable = null;

        MyRes.PreLoad();
    }

    public static void FinishLoad()
    {
        foreach (IAfterLoad afterLoad in instance.afterLoads.Cast<IAfterLoad>())
            afterLoad.AfterLoad();
        instance.afterLoads = null;
    }

    private void OnValidate()
    {
        for (int i = beforeLoadsAwaitable.Count - 1; i >= 0; i--)
        {
            if (beforeLoadsAwaitable[i] is not IBeforeLoadAwaitable)
                beforeLoadsAwaitable.RemoveAt(i);
        }

        for (int i = beforeLoads.Count - 1; i >= 0; i--)
        {
            if (beforeLoads[i] is not IBeforeLoad)
                beforeLoads.RemoveAt(i);
        }

        for (int i = afterLoads.Count - 1; i >= 0; i--)
        {
            if (afterLoads[i] is not IAfterLoad)
                afterLoads.RemoveAt(i);
        }

    }
}