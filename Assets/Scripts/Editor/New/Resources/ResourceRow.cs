using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Assets.Scripts.Editor.New.Resources
{
    public class ResourceRow : BindableElement
    {
        DataAssignRow<ResourceData, ResourceTypeCategory, ResourceType> assignField;
        IntegerField integerField;

        public ResourceRow()
        {
            style.flexDirection = FlexDirection.Row;
            style.justifyContent = Justify.SpaceBetween;
            Add(assignField = new()
            {
            });
            Add(integerField = new()
            {
                label = "",
                maxLength = 3,
                style =
                {
                    width = 35
                }
            });
        }

        public void Bind(SerializedProperty resource)
        {
            assignField.Bind(ResFluidTypes.Data, resource.FindPropertyRelative(nameof(ResourceNew.assign)));
            integerField.BindProperty(resource.FindPropertyRelative(nameof(ResourceNew.amount)));
        }
    }
}
