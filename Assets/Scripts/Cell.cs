using UnityEngine;
public enum Owner { None, White, Blue }
public class Cell : MonoBehaviour
{
    public int x, y;
    public bool Alive;
    public Owner Owner = Owner.None;
    SpriteRenderer sr;
    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        SetVisual();
    }
    public void SetFromSim(bool alive, Owner owner)
    {
        Alive = alive;
        Owner = alive ? owner : Owner.None;
        SetVisual();
    }
    public void SetForSetup(bool alive, Owner owner)
    {
        Alive = alive;
        Owner = alive ? owner : Owner.None;
        SetVisual();
    }
    void SetVisual()
    {
        if (!Alive)
        {
            sr.color = new Color(0.22f, 0.22f, 0.22f, 1f);
        }
        else
        {
            sr.color = (Owner == Owner.White) ? Color.white : Color.cyan;
        }
    }
}
