using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace StartMenu
{
    public class MyMainMenu : PanelRendererRoot, IInitiableUI
    {
        VisualElement elements;
        VisualElement blocker;

        [SerializeReference] public List<MonoBehaviour> toolkitControllers;
        int lastMove;
        VisualElement menu;
        int2[] moves = 
        {
            new(-105, 0),
            new(0, -105),
            new(105, 0),
        };
        List<VisualElement> windows = new();

        bool instaLoad = false;

        protected override async void OnUIReload()
        {
            elements = Root.Q<VisualElement>("Elements");
            menu = elements[0];

            windows.Clear();
            foreach (var item in elements.Children())
            {
                if(item.ClassListContains("window"))
                    windows.Add(item);
            }
            lastMove = -1;

            blocker = Root.Q<VisualElement>("Main-Blocker");

#if UNITY_EDITOR
            if (instaLoad)
            {
                LoadGameMenu menu = toolkitControllers.Find(q => q is LoadGameMenu) as LoadGameMenu;
                await menu.Continue();
                return;
            }
#endif

            foreach (IToolkitController controller in toolkitControllers)
            {
                controller.Init(Root);
            }

            // opening load menu
            Button button = Root.Q<Button>("Exit-Button");
            button.RegisterCallback<ClickEvent>((_) => Application.Quit());

            menu.RegisterCallback<TransitionEndEvent>(
                (eve) => 
                { 
                    if (eve.target == menu)
                    {
                        blocker.pickingMode = PickingMode.Ignore;// .display = DisplayStyle.None;
                        if(prevWindow > -1)
                        {
                            windows[prevWindow].visible = false;//.display = DisplayStyle.None;
                            prevWindow = -1;
                        }
                    }
                });
        }

        int prevWindow = -1;
        public void OpenWindow(int number)
        {
            blocker.pickingMode = PickingMode.Position;
            int2 move = moves[number];
            menu.style.translate = new Translate(new(move.x, LengthUnit.Percent), new(move.y, LengthUnit.Percent));

            windows[number].visible = true;
            windows[number].style.translate = new Translate(0, 0);

            lastMove = number;
        }


        public void CloseWindow()
        {
            if (lastMove == -1)
                return;
            blocker.style.display = DisplayStyle.Flex;
            menu.style.translate = new Translate(0, 0);
            windows[lastMove].style.translate = new Translate(new(-moves[lastMove].x, LengthUnit.Percent), new(-moves[lastMove].y, LengthUnit.Percent));
            prevWindow = lastMove;

            lastMove = -1;
        }

        public void Init()
        {
            instaLoad = true;
        }
    }
}