using UnityEngine;
public class CameraController2D : MonoBehaviour
{
    public float zoomSpeed = 10f;
    Camera cam;
    Vector3 lastMouse;
    void Awake()
    {
        cam = GetComponent<Camera>();
    }
    void Update()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f)
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize - scroll*zoomSpeed*Time.deltaTime, 1f, 100f);
        if (Input.GetMouseButtonDown(2)) lastMouse = Input.mousePosition;
        if (Input.GetMouseButton(2))
        {
            var delta = cam.ScreenToWorldPoint(lastMouse) - cam.ScreenToWorldPoint(Input.mousePosition);
            transform.position += delta;
            lastMouse = Input.mousePosition;
        }
    }
}