using UnityEngine;
using UnityEngine.InputSystem;

public class Cell : MonoBehaviour
{
    public int gridX;
    public int gridY;
    public int level;
    public Tile occupant;

    public bool IsEmpty => occupant == null;

    static Tile draggingTile;
    static Cell draggingFrom;

    void OnMouseDown()
    {
        if (IsEmpty) return;

        if (occupant.IsGenerator)
        {
            occupant.generator.TryGenerate();
            return;
        }

        draggingTile = occupant;
        draggingFrom = this;
        draggingTile.SetDragging(true);
        draggingTile.transform.SetParent(transform.parent, true);
    }

    void OnMouseDrag()
    {
        if (draggingFrom != this || draggingTile == null) return;
        Vector3 mouseWorld = GetPointerWorldPosition();
        draggingTile.transform.position = mouseWorld;
    }

    void OnMouseUp()
    {
        if (draggingFrom != this || draggingTile == null) return;

        Vector3 mouseWorld = GetPointerWorldPosition();
        Cell target = FindCellAt(mouseWorld);

        if (target == null || target == this)
        {
            ReturnToCell(draggingTile, this);
        }
        else if (target.IsEmpty)
        {
            MoveTileToCell(draggingTile, this, target);
        }
        else if (target.occupant.IsGenerator)
        {
            ReturnToCell(draggingTile, this);
        }
        else if (target.occupant.data.level == draggingTile.data.level)
        {
            MergeIntoTarget(this, target);
        }
        else
        {
            ReturnToCell(draggingTile, this);
        }

        if (draggingTile != null) draggingTile.SetDragging(false);
        draggingTile = null;
        draggingFrom = null;
    }

    static Vector3 GetPointerWorldPosition()
    {
        Vector2 screen = Vector2.zero;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            screen = Touchscreen.current.primaryTouch.position.ReadValue();
        else if (Mouse.current != null)
            screen = Mouse.current.position.ReadValue();

        Camera cam = Camera.main;
        if (cam == null) return Vector3.zero;
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        world.z = 0f;
        return world;
    }

    static Cell FindCellAt(Vector3 worldPos)
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
        foreach (var h in hits)
        {
            var c = h.GetComponent<Cell>();
            if (c != null) return c;
        }
        return null;
    }

    static void ReturnToCell(Tile tile, Cell cell)
    {
        tile.transform.SetParent(cell.transform, false);
        tile.transform.localPosition = Vector3.zero;
        tile.transform.localScale = Vector3.one;
    }

    static void MoveTileToCell(Tile tile, Cell from, Cell to)
    {
        from.occupant = null;
        from.level = 0;
        to.occupant = tile;
        to.level = tile.data.level;
        tile.currentCell = to;
        tile.transform.SetParent(to.transform, false);
        tile.transform.localPosition = Vector3.zero;
        tile.transform.localScale = Vector3.one;
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
    }

    static void MergeIntoTarget(Cell from, Cell to)
    {
        int currentLevel = from.occupant.data.level;
        int nextLevel = currentLevel + 1;
        string sourceName = from.occupant.data.displayName;

        TileData nextData = TileFactory.Instance.GetDataForLevel(nextLevel);
        if (nextData == null)
        {
            Debug.Log($"Max tier reached: {sourceName} (level {currentLevel}) cannot merge further");
            ReturnToCell(from.occupant, from);
            return;
        }

        Destroy(from.occupant.gameObject);
        Destroy(to.occupant.gameObject);
        from.occupant = null;
        from.level = 0;
        to.occupant = null;
        to.level = 0;

        Tile newTile = TileFactory.Instance.SpawnTile(nextLevel, to);
        if (newTile != null)
        {
            newTile.PlayPopAnimation();
            Debug.Log($"Merged 2x {sourceName} -> {newTile.data.displayName} (level {nextLevel})");
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnMerge(nextLevel, newTile.data.displayName);
            }
            if (SaveManager.Instance != null) SaveManager.Instance.Save();
        }
    }
}
