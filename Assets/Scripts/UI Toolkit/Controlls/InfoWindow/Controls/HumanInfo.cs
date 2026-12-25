using Humans;
using System.Text;
using Unity.Entities;
using UnityEngine.UIElements;

[UxmlElement]
public partial class HumanInfo : InfoWindowControl
{
    Label id;
    ResourceListElem resourceListElem;
    JobInfo jobInfo;
    //ResourceInfoNew<HumanInventory> resourceInfoNew;


    /*Label specialization, efficiency, jobType, jobPosition, jobObject, inventoryLabel;
    ResourceList inventory;*/
    /*public void Open(object data)
    {
        ((IUIElement)inventory).Open(dataSource);
        specialization.text = ((Human)dataSource).specialization.ToString();

        // Inventory size Binding
        DataBinding inventoryBinding = BindingUtil.CreateBinding(nameof(Human.Inventory));
        inventoryBinding.sourceToUiConverters.AddConverter((ref CapacityResource inventoryRes) => $"Inventory ({inventoryRes.Sum()}/{inventoryRes.capacity})");
        InfoWindow.Window.RegisterTempBinding(new(inventoryLabel, "text"), inventoryBinding, dataSource);
        // Efficiency Binding
        DataBinding efficiencyBinding = BindingUtil.CreateBinding(nameof(Human.Efficiency));
        efficiencyBinding.sourceToUiConverters.AddConverter((ref Efficiency efficiency) => $"{efficiency.efficiency * 100:0.#}%");
        InfoWindow.Window.RegisterTempBinding(new(efficiency, "text"), efficiencyBinding, dataSource);
    }*/

    Entity humanEntity;
    public override void Select(SelectionData data)
    {
        humanEntity = data.entity;
        base.Select(data);

        id.text = humanEntity.Index.ToString();
    }

    public override bool Update(bool firstUpdate)
    {
        EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;
        if (!manager.Exists(humanEntity))
            return false;

        var jobComponent = manager.GetComponentData<HumanJobData>(humanEntity);
        jobInfo.Update(jobComponent);

        var resourceComponent = manager.GetComponentData<HumanInventory>(humanEntity);
        if(resourceComponent.stored == 0)
            resourceListElem.style.display = DisplayStyle.None;
        else
        {
            resourceListElem.style.display = DisplayStyle.Flex;
            resourceListElem.SetTextIcon(new (resourceComponent));
        }


        return true;
    }

    public HumanInfo()
    {
        Add(id = new());
        Add(jobInfo = new());
        Add(resourceListElem = new(1));
    }
}