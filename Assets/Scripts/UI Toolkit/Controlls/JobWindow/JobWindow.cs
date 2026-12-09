using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.UI_Toolkit.Controlls.JobWindow
{
    class JobWindow : PanelRendererRoot
    {
        ListView view;
        protected override void OnUIReload()
        {
            view = Root.Q<ListView>();
            view.makeItem = () => new Label();
        }


    }
}
