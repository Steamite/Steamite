using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

public class QuestPenaltyEditor : QuestCompositorList<QuestPenalty>
{
    public QuestPenaltyEditor() : base()
    {
        columns.Add(new Column()
        {
            name = "ammount",
            title = "Ammount",
            bindingPath = nameof(QuestPenalty.penaltyAmmount),
            /*
            makeCell = () => new IntegerField(),
            bindCell = (el, i) =>
            {
                IntegerField field = el as IntegerField;
                var item = GetItemAt(i);
                if (item.type == nameof(QuestPenalty))
                {
                    field.style.display = DisplayStyle.Flex;
                    field.BindProperty(item.FindPropertyRelative());
                }
                else
                    field.style.display = DisplayStyle.None;
            },
            unbindCell = (el, i) =>
            {
                IntegerField field = el as IntegerField;
                field.Unbind();
            },*/
            resizable = false,
            width = 100,
        });
    }

    public override void Bind(SerializedProperty _data, List<Type> _types)
    {
        base.Bind(_data.FindPropertyRelative(nameof(Quest.penalties)), _types);
    }
}
