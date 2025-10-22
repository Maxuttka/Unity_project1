using UnityEngine;
public class InputHandler : MonoBehaviour
{
    public GameController game;
    public Camera cam;
    void Update()
    {
        if (game==null || cam==null) return;
        if (Input.GetMouseButton(0) || Input.GetMouseButton(1))
        {
            var world = cam.ScreenToWorldPoint(Input.mousePosition);
            bool erase = Input.GetMouseButton(1);
            game.ToggleAtWorld(world, true, erase);
        }
    }
}