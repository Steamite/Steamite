

using System;

[Serializable]
public class ProductionRecipe : DataObject
{
    public MoneyNew resourceCost = new();
    public MoneyNew resourceYield = new();
    public float timeToFinish;

    public ProductionRecipe(ProductionRecipe recipe) : base(recipe)
    {
        resourceCost = recipe.resourceCost;
        resourceYield = recipe.resourceYield;
        timeToFinish = recipe.timeToFinish;
    }

    public ProductionRecipe(int _id) : base(_id) { }
    public ProductionRecipe() { }
}

[Serializable]
public class ProductionRecipeCategory : DataCategory<ProductionRecipe>
{

}