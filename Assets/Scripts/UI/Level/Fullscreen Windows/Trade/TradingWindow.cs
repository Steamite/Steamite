using TradeData.Locations;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(Trading))]
public class TradingWindow : FullscreenWindow, IGameDatacontrollerWindow
{
    public VisualElement Map { get; private set; }

    VisualElement colonyView;

    Trading trading;


    public void UIInit(object obj)
    {
        trading = (Trading)obj;
        SetupReload();
    }
    
    protected override void OnUIReload()
    {
        Map = Root.Q<VisualElement>("Map");
        colonyView = Root.Q<VisualElement>("Colony")[0];
        base.OnUIReload();
    }

    protected override void OnDataLoadLogic()
    {
        ((IInitiableUI)Map).Init();
        ((IInitiableUI<ColonyLocation>)colonyView).Init(trading.ColonyLocation);
    }


    #region Window
    public override void OpenWindow()
    {
        base.OpenWindow();
        ((IClosableElement)Map).Open(trading.Convoys);
    }

    public override void CloseWindow()
    {
        base.CloseWindow();
        ((IClosableElement)Map).Close();
    }
    #endregion

}
