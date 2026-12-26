using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "ResourceData", menuName = "Resources/ResourceData")]
public class ResourceData : InitializableHolder<ResourceTypeCategory, ResourceType>
{
    public new const string PATH = "ResourceData";
#if UNITY_EDITOR
    public new const string EDITOR_PATH = "Assets/Game Data/ResourceData.asset";

#endif

    public override void Init()
    {
        flatWrappers = new();
        DataAssignMap = new();

        int i = 0;
        foreach (var categ in Categories.Skip(1))
        {
            foreach (var wrapper in categ.Objects)
            {
                DataAssignMap.Add(new(categ.id, wrapper.id), i);
                flatWrappers.Add(wrapper);
                i++;
            }
        }
    }
}