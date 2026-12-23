using System.Linq;
using Grid.New;
using Unity.Collections;
using Unity.Mathematics;

public class OverlayNew : GridTilesModeNew
{
    public override void ExitMod()
    {
        SceneRefs.Overlays.overlay.ChangeOverlay(-1);
    }

    public override void DownObject()
    {
        /* var MousePos = SceneRefs.Overlays.overlay.MouseHitPoint;
        if (MousePos.x < 0 && MousePos.y < 0)
            return;

        var tile = MyGrid.GetGridTile(MousePos.x, MousePos.y).TileBase;
        if (tile is IStabilitySupport stability)
        {
            RadiusScanUtil util = new(MousePos, stability.SupportValue);
            SceneRefs.Overlays.overlay.SetSelectedTiles(util.DoRadius());
        }
        else if (tile is IEffectObject effect)
        {
            SceneRefs.Overlays.overlay.SetSelectedTiles(
                effect.EffectRoads.Select(q => q.GetPos().ToVecInt()).ToList());
        }
        else
            SceneRefs.Overlays.overlay.ClearSelectedTiles(); */
    }

    protected override bool CheckObstructions(int2 tilefloat3ition, int tileLocalIndex, LevelGridTile tile, float3 nextPos, ref NativeList<int3> visitedChunks)
    {
        throw new System.NotImplementedException();
    }
}