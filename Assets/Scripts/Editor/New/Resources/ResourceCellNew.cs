using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Assets.Scripts.Editor.New.Resources
{
    public class ResourceCellNew : VisualElement
    {
        ListView view;
        IntegerField cost;
        public ResourceCellNew()
        {
            Add(view = new()
            {
                makeItem = () =>
                {
                    return new ResourceRow();
                },
                bindItem = (el, i) =>
                {
                    (el as ResourceRow).Bind(resourceProp.GetArrayElementAtIndex(i));
                },
                showAddRemoveFooter = true
            });

            Add(cost = new()
            {
            });

        }

        SerializedProperty resourceProp;

        public virtual void Bind(SerializedProperty property)
        {
            resourceProp = property.FindPropertyRelative(nameof(MoneyNew.resource));
            view.BindProperty(resourceProp);
            cost.BindProperty(property.FindPropertyRelative(nameof(MoneyNew.moneyCost)));
        }
    }
}

