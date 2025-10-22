using UnityEngine;
public class Board : MonoBehaviour
{
    public int width = 50, height = 30;
    public float cellSize = 0.3f;
    public Cell cellPrefab;
    public Cell[,] cells;
    bool[,] nextAlive;
    Owner[,] nextOwner;
    public void Build()
    {
        ClearChildren();
        cells = new Cell[width, height];
        nextAlive = new bool[width, height];
        nextOwner = new Owner[width, height];
        for (int x=0; x<width; x++)
        for (int y=0; y<height; y++)
        {
            var c = Instantiate(cellPrefab, IndexToWorld(x,y), Quaternion.identity, transform);
            c.x=x; c.y=y;
            c.SetForSetup(false, Owner.None);
            cells[x,y]=c;
        }
    }
    public void ClearAll()
    {
        for (int x=0; x<width; x++)
            for (int y=0; y<height; y++)
                cells[x,y].SetForSetup(false, Owner.None);
    }
    Vector3 IndexToWorld(int x, int y) => transform.position + new Vector3((x + 1.4f)*cellSize, (y + 1.4f)*cellSize, 0f);
    public bool WorldToIndex(Vector3 world, out int x, out int y)
    {
        var local = world - transform.position;
        x = Mathf.FloorToInt(local.x/cellSize);
        y = Mathf.FloorToInt(local.y/cellSize);
        if (x<0 || x>=width || y<0 || y>=height) return false;
        return true;
    }
    public void Randomize(float density, System.Func<Owner> ownerPicker = null)
    {
        for (int x=0; x<width; x++)
        for (int y=0; y<height; y++)
        {
            if (Random.value < density)
            {
                var owner = ownerPicker != null ? ownerPicker() : Owner.White;
                cells[x,y].SetForSetup(true, owner);
            }
            else cells[x,y].SetForSetup(false, Owner.None);
        }
    }
    (int total, int white, int blue) CountNeighbors(int x, int y)
    {
        int total=0, w=0, b=0;
        for (int dx=-1; dx<=1; dx++)
        for (int dy=-1; dy<=1; dy++)
        {
            if (dx==0 && dy==0) continue;
            int nx = x+dx, ny = y+dy;
            if (nx<0||nx>=width||ny<0||ny>=height) continue;
            var n = cells[nx,ny];
            if (n.Alive)
            {
                total++;
                if (n.Owner==Owner.White) w++; else b++;
            }
        }
        return (total,w,b);
    }
    public int Step(out int whiteBirths, out int blueBirths)
    {
        whiteBirths=0; blueBirths=0;
        int changes=0;
        for (int x=0; x<width; x++)
        for (int y=0; y<height; y++)
        {
            var c = cells[x,y];
            var (tot,w,b) = CountNeighbors(x,y);
            bool aliveNext = c.Alive ? (tot==2 || tot==3) : (tot==3);
            Owner ownNext = c.Owner;
            if (!c.Alive && aliveNext)
            {
                ownNext = (w>b) ? Owner.White : Owner.Blue;
                if (ownNext==Owner.White) whiteBirths++; else blueBirths++;
            }
            nextAlive[x,y]=aliveNext;
            nextOwner[x,y]= aliveNext ? ownNext : Owner.None;
        }
        for (int x=0; x<width; x++)
        for (int y=0; y<height; y++)
        {
            var c = cells[x,y];
            if (c.Alive!=nextAlive[x,y] || c.Owner!=nextOwner[x,y]) changes++;
            c.SetFromSim(nextAlive[x,y], nextOwner[x,y]);
        }
        return changes;
    }
    void ClearChildren()
    {
        for (int i=transform.childCount-1; i>=0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }
}