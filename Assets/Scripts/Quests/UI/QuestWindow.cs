using System;
using UnityEngine.UIElements;

[UnityEngine.RequireComponent(typeof(QuestController))]
public class QuestWindow : FullscreenWindow, IGameDatacontrollerWindow
{
    IUIElement questCatalog;
    IUIElement orderCatalog;

    QuestController questController;


    public void UIInit(object obj)
    {
        questController = (QuestController)obj;
    }

    protected override void OnUIReload()
    {
        base.OnUIReload();

        questCatalog = Root.Q("QuestCatalog") as IUIElement;
        (Root[0][1] as Button).clicked += CloseWindow;

        orderCatalog = Root.Q("OrderInterface") as IUIElement;
    }
    protected override void OnDataLoadLogic()
    {
        throw new NotImplementedException();
    }

    public override void OpenWindow()
    {
        base.OpenWindow();
        questCatalog.Open(questController);

        orderCatalog.Open(questController.orderController);
    }

    public override void CloseWindow()
    {
        base.CloseWindow();
    }
}
