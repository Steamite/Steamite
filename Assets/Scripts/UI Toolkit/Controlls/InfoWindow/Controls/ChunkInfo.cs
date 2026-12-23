using JobFind;
using System.Text;
using Unity.Entities;
using UnityEngine.UIElements;

[UxmlElement]
public partial class ChunkInfo : InfoWindowControl
{
    Label assigned;
    DoubleResourceInfoNew<StorageComponent> storage;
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

    public ChunkInfo()
    {
        Add(assigned = new Label("Assigned") { name = "" });
        Add(storage = new(false));
    }


    Entity chunkEntity;
    public override void Select(SelectionData data)
    {
        chunkEntity = data.entity;
        base.Select(data);
        storage.Select(chunkEntity);
    }


    public override bool Update(bool firstUpdate)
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

        textBuilder.AppendLine("Assigned: ");
        foreach (var item in JobOfferManager.instance.GetAssignedHumans(chunkEntity))
        {
            textBuilder.AppendLine($"{item}");
        }
        assigned.text = textBuilder.ToString();
        
        storage.Update();
/* 
        textBuilder.Clear();
        textBuilder.AppendLine("Stored resources (available): ");
        var resourceComponent = manager.GetBuffer<StorageComponent>(chunkEntity);
        foreach (var item in resourceComponent)
        {
            textBuilder.AppendLine(item.ToString());
        }
        contains.text = textBuilder.ToString(); */
    }
}
