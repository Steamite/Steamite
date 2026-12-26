using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Editor.New.Resources;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

public partial class RecipeRegister : DataGridWindow<ProductionRecipeCategory, ProductionRecipe>
{
    [AutoStaticsCleanup] static List<Type> types = TypeCache.GetTypesDerivedFrom(typeof(ProductionRecipe)).Prepend(typeof(ProductionRecipe)).ToList();
    [AutoStaticsCleanup] static List<string> choices = types.Select(q => q.Name).ToList();

    [MenuItem("Custom Editors/Recipe register %u", priority = 14)]
    public static void Open()
    {
        RecipeRegister wnd = GetWindow<RecipeRegister>();
        wnd.titleContent = new("Recipe Register");
        wnd.minSize = new(800, 400);
    }
    protected override void CreateGUI()
    {
        Holder = AssetDatabase.LoadAssetAtPath<ProductionRecipeHolder>(ProductionRecipeHolder.EDITOR_PATH);
        base.CreateGUI();
        rootVisualElement.Q<Button>("Rebind-Create").clicked += () => ResFluidTypes.EditorInit();
        categorySelector.index = 0;
    }
    protected override void CreateColumns()
    {
        base.CreateColumns();
        dataGrid.columns.Add(new()
        {
            name = "time",
            title = "Time (in ticks)",
            minWidth = 80,
            makeCell = () =>
            {
                return new FloatField();
            },
            bindCell = (el, i) =>
            {
                FloatField field = (FloatField)el;
                field.BindProperty(GetWrapperAt(i).FindPropertyRelative(nameof(ProductionRecipe.timeInTicks)));
            },
            unbindCell = (el, i) =>
            {
                ((IntegerField)el).Unbind();// UnregisterValueChangedCallback(TimeChange);
            }
        });
        
        dataGrid.columns.Add(new()
        {
            name = "cost",
            title = "Cost",
            minWidth = 250,
            makeCell = () =>
            {
                return new ResourceCellNew();// { allowedCategories = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8 } };
            },
            bindCell = (el, i) =>
            {
                ResourceCellNew cell = (ResourceCellNew)el;
                cell.Bind(GetWrapperAt(i).FindPropertyRelative(nameof(ProductionRecipe.resourceCost)));
            }
        });

        dataGrid.columns.Add(new()
        {
            name = "yield",
            title = "Yield",
            minWidth = 250,
            makeCell = () =>
            {
                return new ResourceCellNew();// { allowedCategories = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8 } };
            },
            bindCell = (el, i) =>
            {
                ResourceCellNew cell = (ResourceCellNew)el;
                cell.Bind(GetWrapperAt(i).FindPropertyRelative(nameof(ProductionRecipe.resourceYield)));
            }
        });
    }
}

