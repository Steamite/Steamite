using InfoWindowViews;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// A temporary binding context that only exists for the time of inspection.<br/>
/// Used by ALL <see cref="InfoWindow"/> bindings.
/// </summary>
public class BindingContext
{
    public VisualElement context;
    public BindingId bindingId;
    public bool clearDataSource;

    public BindingContext(VisualElement _context, string _bindingId, bool _clearDataSource = false)
    {
        context = _context;
        bindingId = new(_bindingId);
        clearDataSource = _clearDataSource;
    }

    public void ClearBinding()
    {
        context.ClearBinding(bindingId);
        if (clearDataSource)
            context.dataSource = null;
    }
}


/// <summary>Inspection window for everything in <see cref="InfoMode</summary>
public class InfoWindow : PanelRendererRoot, IUIInfoWindow
{
    #region Variables
    /// <summary>Info window text header.</summary>
    public IUIElement header;
    /// <summary>Info window itself.</summary>
    VisualElement window;
    VisualElement windowBody;

    public VisualElement SecondWindow => secondWindow;
    VisualElement secondWindow;
    VisualElement secondBody;

    VisualElement newWindow;

    VisualElement secondWindowAnchor;

    TabView TabView;

    /// <summary>List containing all temp bindings, are destroyed with object.</summary>
    List<BindingContext> activeBindings = new();

    public Action<Building> buildingCostChange;

    [SerializeField] InfoWindowControlHolder controls;


    static InfoWindow instance;
    public static InfoWindow Window => instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void ClearInstance() => instance = null;
    private void Awake()
    {
        instance = this;
    }
    #endregion

    public void CreateSecondWindow(string labelTitle, Rect pos)
    {
        secondWindowAnchor.style.bottom = 1080 - pos.y;
        secondWindowAnchor.style.left = pos.x + pos.width / 2;
        (secondWindow[0][0] as Label).text = labelTitle;
        secondWindow.style.display = DisplayStyle.Flex;
    }
    public void CloseSecondWindow()
    {
        secondWindow.style.display = DisplayStyle.None;
        secondBody.Clear();
    }

    protected override void OnUIReload()
    {
        window = Root.Q<VisualElement>("Info-Window");
        windowBody = window[1];

        secondWindowAnchor = Root[1];
        secondWindow = Root[1][0];

        secondBody = secondWindow[1];
        secondBody.MarkElementAsMouseObscurer();
        (secondWindow[0][1] as Button).clicked += CloseSecondWindow;

        window.style.display = DisplayStyle.None;

        VisualElement bar = window[0];
        header = bar[0] as IUIElement;

        bar.Q<Button>("Close").RegisterCallback<ClickEvent>(CloseButton);

        buildingInfo = windowBody.Q<BuildingInfo>();
        assignInfo = windowBody.Q<AssignInfo>();
        rockInfo = windowBody.Q<RockInfo>();
        chunkInfo = windowBody.Q<ChunkInfo>();
        humanInfo = windowBody.Q<HumanInfo>();
    }
    BuildingInfo buildingInfo;
    AssignInfo assignInfo;
    RockInfo rockInfo;
    ChunkInfo chunkInfo;
    HumanInfo humanInfo;


    void CloseButton(ClickEvent ev)
    {
        Close();
    }

    #region Reseting Bindings
    /// <summary>
    /// Unbinds and hides the last opened view.
    /// </summary>
    /// <param name="hide">Defauly true, if true hide the window.</param>
    public void Close(bool hide = true)
    {
        window.MarkElementAsMouseObscurer();

        if (hide)
        {
            SceneRefs.MouseController.DeselectObjects();
            window.style.display = DisplayStyle.None;
        }

        secondWindow.style.display = DisplayStyle.None;

        // TODO create function
        //SceneRefs.Overlays.overlay.ClearTileOverlay();
        activeBindings.Clear();


        if (mainControler != null)
            mainControler.style.display = DisplayStyle.None;
        mainControler = null;

        /*foreach (var item in additionalContolers)
            item.style.display = DisplayStyle.None;*/

        //additionalContolers.Clear();

        deltaTime = updateInterval;
    }
    #endregion

    #region Opening
    /// <summary>
    /// Displays the Info window and attaches dataSource to the selected category.
    /// </summary>
    /// <param name="dataSource">Datasource to assign.</param>
    /// <param name="active">Where to assign the datasource.</param>
    /// <exception cref="NotImplementedException"><paramref name="active"/> was out of range.</exception>
    public void Open(object dataSource, InfoMode active)
    {
        firstUpdate = true;
        Close(false);

        window.style.display = DisplayStyle.Flex;
        TabView = null;

        switch (active)
        {
            case InfoMode.Building:
                mainControler = buildingInfo;
                int amm = SceneRefs.World.currentLevel.renderGrid[(int)dataSource].Amount;
                buildingInfo.Select(new()
                {
                    LocalIndex = amm,
                });
                ///additionalContolers.Add(assignInfo);
                break;
            case InfoMode.Rock:
                mainControler = rockInfo;
                rockInfo.Select(new() { LocalIndex = (int)dataSource });
                break;
            case InfoMode.Chunk:
                mainControler = chunkInfo;
                chunkInfo.Select(new() { entity = (Entity)dataSource });
                break;
            case InfoMode.Human:
                mainControler = humanInfo;
                humanInfo.Select(new() { entity = (Entity)dataSource });
                break;
            default:
                Close();
                break;
        }
    }
    InfoWindowControl mainControler;/*
    List<InfoWindowControl> additionalContolers;*/



    [SerializeField] float updateInterval;
    [SerializeField] float deltaTime;
    bool firstUpdate;

    private void LateUpdate()
    {
        if (mainControler != null)
        {
            deltaTime += Time.deltaTime;
            if (deltaTime >= updateInterval)
            {
                deltaTime = 0;

                if (!mainControler.Update(firstUpdate))
                    Close();

                /*foreach (var controls in additionalContolers)
                    controls.Update(firstUpdate);*/

                firstUpdate = false;
            }
        }
    }

    public void CreateTabbedView(Dictionary<string, List<string>> controlsToCreate, System.Object building)
    {
        windowBody.Add(TabView = new TabView()
        {
            name = "Tab Info",
            style =
            {
                flexGrow = 1
            }
        });
        foreach (var key in controlsToCreate.Keys)
        {
            Tab activeTab;
            TabView.Add(activeTab = new Tab(key)
            {
                style =
                {
                    flexGrow = 1
                }
            });
            VisualElement tabContentContainer = activeTab.hierarchy.Children().ElementAt(0);
            //float f = 100 / (float)controlsToCreate[key].Count;
            //window.style.width = new Length(25 * controlsToCreate[key].Count, LengthUnit.Percent);
            foreach (var control in controlsToCreate[key])
            {
                controls.CreateElementByName(control, tabContentContainer, building);
            }
        }
        if (controlsToCreate.Keys.Count == 1)
        {
            TabView.hierarchy.Children().ElementAt(0).style.display = DisplayStyle.None;
        }
    }
    #endregion

    #region Binding Creation
    /// <summary>
    /// Adds temporary binding, doesn't attach a datasource, because Info window has already attached it to the needed module.
    /// </summary>
    /// <param name="context"></param>
    /// <param name="binding"></param>
    /// <param name="dataObject"></param>
    /// <exception cref="NotSupportedException">Forgeting to unregister bindings.</exception>
    public void RegisterTempBinding(BindingContext context, DataBinding binding, object dataObject)
    {
        // DEBUG_Binding Binding register
        // Creates the binding with passed paremeters.
        /*if (activeBindings.FindIndex(q => q.context == context.context && q.bindingId == context.bindingId) > -1)
            throw new NotSupportedException("This object already has a binding! Clear it first.");*/
        context.context.SetBinding(context.bindingId, binding);
        BindingResult res;
        context.context.TryGetLastBindingToUIResult(context.bindingId, out res);
        if (res.status == BindingStatus.Failure)
            Debug.Log(res.message);
        context.context.schedule.Execute(() =>
        {
            activeBindings.Add(context);
            ((IUpdatable)dataObject).UIUpdate(binding.dataSourcePath.ToString());
        });
    }

    public void ClearTempBindings()
    {
        foreach (var item in activeBindings)
        {
            item.ClearBinding();
        }
        activeBindings.Clear();
    }
    #endregion

}