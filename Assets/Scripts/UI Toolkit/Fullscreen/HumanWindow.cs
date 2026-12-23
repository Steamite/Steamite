using JobFind;
using ResearchUI;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class HumanWindow : FullscreenWindow
{
    HumanList humanList;

    private void Awake()
    {
        //AddOnLoad(ref research.OnLoad);
    }

    protected override void OnUIReload()
    {
        humanList = Root.Q<HumanList>();
        base.OnUIReload();
    }

    protected override void OnDataLoadLogic()
    {
        
    }

    public override void OpenWindow()
    {
        base.OpenWindow();
        
        
        //JobOfferManager.instance.
        //humanList.Select();
    }

}
