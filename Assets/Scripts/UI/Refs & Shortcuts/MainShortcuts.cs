using Assets.Scripts.UI.Refs___Shortcuts;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class MainShortcuts : MonoBehaviour, IBeforeLoad
{
    InputActionMap bindingMap => inputAsset.actionMaps[1];

    InputAction dig;
    InputAction upgrade;
    InputAction deconstruction;
    InputAction buildRotate;
    InputAction menu;
    InputAction shift;
    InputAction research;
    InputAction trade;
    InputAction quests;
    InputAction humans;

    [SerializeField] public InputActionAsset inputAsset;
    public static bool handleGrid;
    static bool handleWindows;
    static MainShortcuts instance;

    public void BeforeInit()
    {
        dig = bindingMap.FindAction("Dig");
        upgrade = bindingMap.FindAction("Upgrade");
        deconstruction = bindingMap.FindAction("Deconstruct");
        buildRotate = bindingMap.FindAction("Build Rotate");
        menu = bindingMap.FindAction("Menu");
        shift = bindingMap.FindAction("Shift");
        research = bindingMap.FindAction("Research");
        trade = bindingMap.FindAction("Trade");
        quests = bindingMap.FindAction("Quests");
        humans = bindingMap.FindAction("Humans");

        instance = this;
        enabled = false;
    }


    public static void FirstStart()
    {
        instance.enabled = true;
        EnableInput();
    }

    public static void DisableInput(bool win = true)
    {
        handleGrid = false;
        handleWindows = win;
        if (win)
            instance.MapWindows();
        else
        {
            instance.ClearActions();
            instance.menu.performed += ShotcutActions.Menu_performed;
        }

        UIRefs.LevelCamera.enabled = false;
        SceneRefs.MouseController.ToggleMouse(handleGrid);// = false;
        //SceneRefs.GridTiles.ActiveObject = null;
    }
    public static void EnableInput()
    {
        instance.ClearActions();
        instance.MapActions();
        handleGrid = true;
        handleWindows = true;
        UIRefs.LevelCamera.enabled = true;
        SceneRefs.MouseController.ToggleMouse(handleGrid);
    }

    private void OnEnable()
    {
        bindingMap.Enable();
        MapActions();
    }

    private void OnDisable()
    {
        bindingMap.Disable();
        ClearActions();
    }

    void MapActions()
    {
        dig.performed += ShotcutActions.Dig_performed;
        upgrade.performed += ShotcutActions.Upgrade_performed;
        deconstruction.performed += ShotcutActions.Deconstruction_performed;
        buildRotate.performed += ShotcutActions.BuildRotate_performed;
        /*shift.performed += ShotcutActions.Shift_performed;
        shift.canceled += ShotcutActions.Shift_canceled;*/

        research.performed += ShotcutActions.Research_performed;
        trade.performed += ShotcutActions.Trade_performed;
        quests.performed += ShotcutActions.Quests_performed;
        humans.performed += ShotcutActions.Human_performed;

        menu.performed += ShotcutActions.Menu_performed;
    }

    void ClearActions()
    {
        dig.performed -= ShotcutActions.Dig_performed;
        upgrade.performed -= ShotcutActions.Upgrade_performed;
        deconstruction.performed -= ShotcutActions.Deconstruction_performed;
        buildRotate.performed -= ShotcutActions.BuildRotate_performed;
        /*shift.performed -= ShotcutActions.Shift_performed;
        shift.canceled -= ShotcutActions.Shift_canceled;
*/
        research.performed -= ShotcutActions.Research_performed;
        trade.performed -= ShotcutActions.Trade_performed;
        quests.performed -= ShotcutActions.Quests_performed;
        humans.performed -= ShotcutActions.Human_performed;

        menu.performed -= ShotcutActions.Menu_performed;
    }

    void MapWindows()
    {
        ClearActions();
        research.performed += ShotcutActions.Research_performed;
        trade.performed += ShotcutActions.Trade_performed;
        quests.performed += ShotcutActions.Quests_performed;
        menu.performed += ShotcutActions.Menu_performed;
    }

    public static void DisableAll()
    {
        IAfterLoad[] load = instance.GetComponents<IAfterLoad>();
        foreach (var item in load)
        {
            (item as MonoBehaviour).enabled = false;
        }
        UIRefs.LevelCamera.enabled = false;
    }

    public static void EnableAll()
    {
        IAfterLoad[] load = instance.GetComponents<IAfterLoad>();
        foreach (var item in load)
        {
            (item as MonoBehaviour).enabled = true;
        }
        UIRefs.LevelCamera.enabled = true;
    }

    public static string ParseDescription(string description)
    {
        foreach (var action in instance.bindingMap.actions)
        {
            string newString = action.controls.First().displayName.Replace(":", "");
            description = description.Replace(action.name, $"\"{newString}\"");
        }
        return description;
    }
}