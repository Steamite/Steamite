
using System.Collections.Generic;
using Humans;
using Unity.Entities;
using UnityEngine.UIElements;

public partial class HumanList : MultiColumnListView
{
    List<Entity> entities;
    public HumanList()
    {
        style.flexDirection = FlexDirection.Row;
        style.justifyContent = Justify.SpaceBetween;

        EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;

        columns.Add(new()
        {
           title = "id",
           makeCell = () => new Label(),
           bindCell = (el, i) =>
           {
                (el as Label).text = entities[i].Index.ToString();
           }
        });
        columns.Add(new()
        {
           title = "job",
           makeCell = () => new Label(),
           bindCell = (el, i) =>
           {
               (el as Label).text = manager.GetComponentData<HumanJobData>(entities[i]).jobType.ToString();
           } 
        });

        entities = new();
        itemsSource = entities;
    }

    public void Select(List<Entity> entityList)
    {
        entities = entityList;
        RefreshItems();
    }

}