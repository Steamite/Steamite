using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;

[UxmlElement]
public partial class InterestInfo : VisualElement
{
    public Label label;
    public InterestSelector selector;


    public InterestInfo()
    {
        style.flexDirection = FlexDirection.Row;
        style.justifyContent = Justify.SpaceBetween;
        style.alignItems = Align.Center;

        Add(label = new());
        Add(selector = new() {style = {width = new Length(30, LengthUnit.Percent), unitySliceScale = new StyleFloat(0.25f)}});
    }
}

