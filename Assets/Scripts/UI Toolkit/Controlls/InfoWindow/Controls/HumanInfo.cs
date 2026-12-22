using Humans;
using System.Text;
using Unity.Entities;
using UnityEngine.UIElements;

[UxmlElement]
public partial class HumanInfo : InfoWindowControl
{
    Label label;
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
    }

    public override bool Update(bool firstUpdate)
    {
        EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;
        if (!manager.Exists(humanEntity))
            return false;

        UpdateData(ref manager);

        return true;
    }

    private void UpdateData(ref EntityManager manager)
    {
        StringBuilder textBuilder = new();
        /*
                textBuilder.AppendLine("Assigned: ");


                foreach (var item in JobOfferManager.instance.getHuman.GetAssignedHumans(chunkEntity))
                {
                    textBuilder.AppendLine($"{item}");
                }
                assigned.text = textBuilder.ToString();

                textBuilder.Clear();*/
        textBuilder.AppendLine(humanEntity.Index.ToString());
        textBuilder.AppendLine("Stored resources (available): ");

        var resourceComponent = manager.GetComponentData<HumanInventory>(humanEntity);
        textBuilder.Append(resourceComponent);
        /*
        foreach (var item in resourceComponent)
        {
            textBuilder.AppendLine(item.ToString());
        }*/
        label.text = textBuilder.ToString();
    }

    public HumanInfo()
    {
        Add(label = new());
        /*VisualElement view = new();
        Add(view);
        // Stats
        VisualElement element = new() { name = "Group" };
        element.Add(new Label("Stats") { name = "Header" });

        VisualElement secElement = new() { name = "Line-Container", style = { marginLeft = new Length(5, LengthUnit.Percent) } }; ;
        secElement.Add(new Label("Specialization"));
        secElement.Add(specialization = new Label("Unknown") { name = "Specialization" });
        element.Add(secElement);

        secElement = new() { name = "Line-Container", style = { marginLeft = new Length(5, LengthUnit.Percent) } };
        secElement.Add(new Label("Efficiency"));
        secElement.Add(efficiency = new Label("###%") { name = "Efficiency" });
        element.Add(secElement);
        view.Add(element);

        //inventory
        element = new() { name = "Group" };
        element.Add(inventoryLabel = new Label("Inventory") { name = "Resource-Header" });
        element.Add(inventory = new ResourceList());
        inventory.verticalPadding = 2;
        Add(element);*/
    }
}