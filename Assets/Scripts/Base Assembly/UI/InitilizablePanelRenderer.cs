

using System;
using UnityEngine.UIElements;

public abstract class InitilizablePanelRenderer : PanelRendererRoot
{
    void OnDataLoad(PanelRenderer panelRenderer, VisualElement rootElement, int version) => OnDataLoadLogic();

    protected abstract void OnDataLoadLogic();

    public void SetupReload() => RegisterReload(OnDataLoad);
}
