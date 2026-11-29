using Unity.Mathematics;

public interface IMousePosSetter
{
    void SetPos(int2 worldPos);
    void SetBuilding(int index);
}