using InfoWindowElements;
using JobFind;
using NUnit.Framework.Interfaces;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Entities;
using UnityEngine.UIElements;

[UxmlElement]
public partial class ChunkInfo : InfoWindowControl
{
    Label assigned;
    Label contains;
    //ResourceList contains;

    /*public override void Open(object data)
    {
        // Assigned Binding
        DataBinding binding = BindingUtil.CreateBinding(nameof(Chunk.LocalRes));
        binding.sourceToUiConverters.AddConverter(
            (ref StorageResource res) =>
            $"{res.Requests.FirstOrDefault()?.carrier.Name ?? "None"}");
        InfoWindow.Window.RegisterTempBinding(new(assigned, "text"), binding, dataSource);


        contains.Open(data);
    }
*/
    public override void Open(object data)
    {
        throw new System.NotImplementedException();
    }
    public ChunkInfo()
    {
        // Assigned
        //VisualElement element = new() { name = "Group" };

        //VisualElement secElement = new() { name = "Line-Container" }; ;
        //secElement.Add(new Label("Assigned"));
        /*secElement.Add(assigned = new Label("Unknown"));
        element.Add(secElement);
        Add(element);*/

        //inventory
        Add(assigned = new Label("Assigned") { name = "" });
        Add(contains = new Label("Contains") { name = "" });
        /*Add(contains = new ResourceList());
        contains.verticalPadding = 2;*/
    }


    Entity chunkEntity;
    public override void Select(SelectionData data)
    {
        chunkEntity = data.entity;
        base.Select(data);
    }
    

    public override bool Update()
    {
        EntityManager manager = World.DefaultGameObjectInjectionWorld.EntityManager;
        if (!manager.Exists(chunkEntity))
            return false;

        UpdateData(ref manager);

        return true;
    }

    private void UpdateData(ref EntityManager manager)
    {
        StringBuilder textBuilder = new();

        textBuilder.AppendLine();
        foreach (var item in JobOfferManager.instance.GetAssignedHumans(chunkEntity))
        {
            textBuilder.AppendLine(item.human.Index.ToString());
        }
        assigned.text = textBuilder.ToString();
        
        
        textBuilder.Clear();
        textBuilder.AppendLine("Stored resources (available): ");
        var resourceComponent = manager.GetBuffer<StorageComponent>(chunkEntity);
        foreach (var item in resourceComponent)
        {
            textBuilder.AppendLine(item.ToString());
        }
        contains.text = textBuilder.ToString();
    }
}
