using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraSceneMovement : MonoBehaviour
{    public AudioListener Listener { get; set; }

    public void MoveToPosition(float3 pos, bool setCursor = false)
    {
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
