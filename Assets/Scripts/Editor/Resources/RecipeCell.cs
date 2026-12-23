using System.Collections.Generic;
using Assets.Scripts.Editor.New;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class RecipeCell : ListView
{
    SerializedProperty dataAssign;

    public RecipeCell(){}
    public RecipeCell(ProductionRecipeHolder holder)
    {
        makeItem = () => new DataAssignRow<ProductionRecipeHolder, ProductionRecipeCategory, ProductionRecipe>();
        bindItem = (el, i) =>
        {
            var row = el as DataAssignRow<ProductionRecipeHolder, ProductionRecipeCategory, ProductionRecipe>;
            row.Bind(holder, dataAssign.GetArrayElementAtIndex(i));
        };
        /* 
        allowAdd = true;
        allowRemove = true;
        showAddRemoveFooter = true; */
    }
    public void Bind(SerializedProperty property)
    {
        dataAssign = property;
        this.BindProperty(property);
    }
}
