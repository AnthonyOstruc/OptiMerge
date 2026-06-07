using UnityEngine;

public class GridManager : MonoBehaviour
{
    [Header("Grid Settings")]
    public int columns = 6;
    public int rows = 8;
    public float cellSize = 90f;
    public float borderThickness = 2f;
    public float pixelsPerUnit = 100f;

    [Header("Camera")]
    public bool fitCameraToGrid = true;
    public float cameraPadding = 0.5f;

    [Header("Background")]
    public bool useResourceBackground = true;
    public string backgroundResourcePath = "OptiMerge/Backgrounds/OptiMerge_Background_Main";
    public Sprite backgroundSprite;
    public Color backgroundTint = Color.white;
    public float backgroundPadding = 1.2f;

    [Header("Colors")]
    public Color cellColor = new Color(1f, 1f, 1f, 0.14f);
    public Color borderColor = new Color(0.72f, 0.92f, 1f, 0.35f);

    [Header("Generator Placement")]
    public bool spawnGeneratorOnStart = true;
    public Vector2Int generatorCell = new Vector2Int(0, 0);

    private Cell[,] grid;
    private GameObject backgroundObject;

    void Start()
    {
        GenerateGrid();

        if (SaveManager.Instance != null && SaveManager.Instance.hasSavedData)
        {
            SaveManager.Instance.ApplyState(this);
        }
        else
        {
            TrySpawnInitialGenerator();
        }
    }

    void TrySpawnInitialGenerator()
    {
        if (!spawnGeneratorOnStart) return;
        if (TileFactory.Instance == null) return;
        int gx = Mathf.Clamp(generatorCell.x, 0, columns - 1);
        int gy = Mathf.Clamp(generatorCell.y, 0, rows - 1);
        TileFactory.Instance.SpawnGenerator(grid[gx, gy]);
    }

    public Cell GetCell(int x, int y)
    {
        if (grid == null) return null;
        if (x < 0 || x >= columns || y < 0 || y >= rows) return null;
        return grid[x, y];
    }

    void GenerateGrid()
    {
        grid = new Cell[columns, rows];

        float worldCellSize = cellSize / pixelsPerUnit;
        float worldBorder = borderThickness / pixelsPerUnit;
        float totalWidth = columns * worldCellSize;
        float totalHeight = rows * worldCellSize;

        if (fitCameraToGrid && Camera.main != null)
        {
            Camera cam = Camera.main;
            float requiredSizeForHeight = totalHeight / 2f + cameraPadding;
            float requiredSizeForWidth = (totalWidth / 2f) / cam.aspect + cameraPadding;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(requiredSizeForHeight, requiredSizeForWidth);
        }

        BuildBackground(totalWidth, totalHeight);

        float startX = -totalWidth / 2f + worldCellSize / 2f;
        float startY = -totalHeight / 2f + worldCellSize / 2f;

        for (int x = 0; x < columns; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                Vector3 pos = new Vector3(startX + x * worldCellSize, startY + y * worldCellSize, 0f);
                GameObject cellGO = CreateCell(x, y, pos, worldCellSize, worldBorder);
                Cell cell = cellGO.GetComponent<Cell>();
                cell.gridX = x;
                cell.gridY = y;
                cell.level = 0;
                grid[x, y] = cell;
            }
        }
    }

    GameObject CreateCell(int x, int y, Vector3 position, float worldCellSize, float worldBorder)
    {
        GameObject border = new GameObject($"Cell_{x}_{y}");
        border.transform.SetParent(transform);
        border.transform.position = position;

        SpriteRenderer borderRenderer = border.AddComponent<SpriteRenderer>();
        borderRenderer.sprite = CreateSquareSprite();
        borderRenderer.color = borderColor;
        borderRenderer.sortingOrder = 0;
        border.transform.localScale = new Vector3(worldCellSize, worldCellSize, 1f);

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(border.transform);
        fill.transform.localPosition = Vector3.zero;

        SpriteRenderer fillRenderer = fill.AddComponent<SpriteRenderer>();
        fillRenderer.sprite = CreateSquareSprite();
        fillRenderer.color = cellColor;
        fillRenderer.sortingOrder = 1;
        float innerScale = (worldCellSize - 2f * worldBorder) / worldCellSize;
        fill.transform.localScale = new Vector3(innerScale, innerScale, 1f);

        BoxCollider2D collider = border.AddComponent<BoxCollider2D>();
        collider.size = Vector2.one;

        border.AddComponent<Cell>();

        return border;
    }

    void BuildBackground(float totalWidth, float totalHeight)
    {
        Sprite sprite = backgroundSprite;
        if (sprite == null && useResourceBackground)
        {
            sprite = Resources.Load<Sprite>(backgroundResourcePath);
            if (sprite == null)
            {
                Sprite[] sprites = Resources.LoadAll<Sprite>(backgroundResourcePath);
                if (sprites.Length > 0) sprite = sprites[0];
            }
        }

        if (sprite == null) return;

        if (backgroundObject != null)
        {
            Destroy(backgroundObject);
        }

        backgroundObject = new GameObject("Background");
        backgroundObject.transform.SetParent(transform);
        backgroundObject.transform.localPosition = new Vector3(0f, 0f, 0.5f);

        SpriteRenderer renderer = backgroundObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = backgroundTint;
        renderer.sortingOrder = -20;

        Vector2 spriteSize = sprite.bounds.size;
        if (spriteSize.x <= 0f || spriteSize.y <= 0f) return;

        float targetWidth = totalWidth + backgroundPadding * 2f;
        float targetHeight = totalHeight + backgroundPadding * 2f;

        if (Camera.main != null)
        {
            Camera cam = Camera.main;
            targetHeight = cam.orthographicSize * 2f + backgroundPadding * 2f;
            targetWidth = targetHeight * cam.aspect + backgroundPadding * 2f;
        }

        float scale = Mathf.Max(targetWidth / spriteSize.x, targetHeight / spriteSize.y);
        backgroundObject.transform.localScale = Vector3.one * scale;
    }

    static Sprite cachedSquareSprite;
    Sprite CreateSquareSprite()
    {
        if (cachedSquareSprite != null) return cachedSquareSprite;

        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        cachedSquareSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return cachedSquareSprite;
    }
}
