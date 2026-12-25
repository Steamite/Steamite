using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public interface IUpdateCamera
{
    public void ForceCamMove();
}

public class CameraSceneMovement : MonoBehaviour
{    
    public AudioListener Listener { get; set; }
    IUpdateCamera camera;
    void Awake()
    {
        camera = GetComponent<IUpdateCamera>();
    }

    public void MoveToPosition(float3 pos, bool setCursor = false)
    {
        if(SceneRefs.World.CurrentLevelIndex != (int)pos.y)
            SceneRefs.World.SetLevel((int)pos.y);

        camera.ForceCamMove();
        transform.position = pos;
        if (setCursor)
            SetCursor(pos);
    }
    public void SetCursor(float3 pos)
    {
        Vector3 vector = Camera.main.WorldToScreenPoint(pos);
        Mouse.current.WarpCursorPosition(vector);
    }
}
