using Assets.Scripts.Editor.New.Resources;
using Objectives;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

public class QuestRewardEditor : QuestCompositorList<QuestReward>
{
    public QuestRewardEditor() : base()
    {
        columns.Add(new()
        {
            name = "resource",
            title = "Resource",
            width = 200,
            makeCell = () => new(),
            bindCell = (el, i) =>
            {
                var item = GetItemAt(i);
                Button button;
                switch (item.ReferencedType())
                {
                    case nameof(QuestResourceReward):
                        ResourceCellNew cell = new();

                        button = new Button() { text = "set resources" };
                        el.Add(button);
                        button.clicked += () => ButtonClick(i, cell);


                        cell.Bind(item.FindPropertyRelative(nameof(QuestResourceReward.resource)));
                        break;
                    case nameof(TrustReward):
                        IntegerField integerField;
                        el.Add(integerField = new());
                        integerField.BindProperty(item.FindPropertyRelative(nameof(TrustReward.gainAmmount)));
                        break;
                    default:
                        el.style.display = DisplayStyle.None;
                        break;
                }
            },
            unbindCell = (el, i) =>
            {
                el.style.display = DisplayStyle.Flex;
                el.Clear();
            }

        });
    }

    public override void Bind(SerializedProperty _data, List<Type> _types)
    {
        base.Bind(_data.FindPropertyRelative(nameof(Quest.rewards)), _types);
    }
}