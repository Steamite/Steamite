using JobFind;
using System.Text;
using Unity.Entities;
using UnityEngine.UIElements;

[UxmlElement]
public partial class ChunkInfo : InfoWindowControl
{
    HumanListSimple assigned;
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
        Add(assigned = new ());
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
        var humanList = JobOfferManager.instance.GetAssignedHumans(chunkEntity);
        assigned.Select(humanList);
        
        storage.Update();
    }
}
