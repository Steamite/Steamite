using Unity.Collections;

public class StabilityOverlay : GridTileOverlay, IAfterLoad
{
    public float MaxIntegrity { private set; get; }

    public void AfterLoad()
    {
        SceneRefs.World.AttachChange(UpdateGradientIntegrity);
    }

    public override void CalculateOverlay(NativeArray<float> overlay)
    {
        throw new System.NotImplementedException();
    }

    void UpdateGradientIntegrity(int _, int newLevel)
    {
        // TODO
        //MaxIntegrity = GridWorld.GetLevel(newLevel).movementAndStability.cavein.MaxIntegrity;
    }

    /* public override float Evaluate(GridTile tile)
    {
        return tile.Stability / MaxIntegrity;// MyGrid.GetGroundLevelData(MyGrid.currentLevel).stability.cavein.MaxIntegrity;// MaxIntegrity;
    } */
}

