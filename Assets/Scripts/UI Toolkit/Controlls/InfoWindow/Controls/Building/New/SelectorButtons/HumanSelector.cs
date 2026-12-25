public partial class HumanSelector : EntitySelector
{
    protected override void SelectObject()
    {
        SceneRefs.MouseController.ForcedHumanSelect(target);
    }
}