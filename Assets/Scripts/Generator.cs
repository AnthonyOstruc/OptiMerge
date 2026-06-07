using UnityEngine;

[RequireComponent(typeof(Tile))]
public class Generator : MonoBehaviour
{
    public Tile tile;
    public int currentCharges;
    public int maxCharges = 5;
    public float rechargeSeconds = 6f;
    public int outputLevel = 1;

    private float rechargeTimer;

    public void Initialize(Tile owningTile)
    {
        tile = owningTile;
        TileData d = tile.data;
        maxCharges = Mathf.Max(1, d.maxCharges);
        rechargeSeconds = Mathf.Max(0.1f, d.rechargeSeconds);
        outputLevel = Mathf.Max(1, d.outputLevel);
        currentCharges = maxCharges;
        rechargeTimer = 0f;
        ApplyChargeVisual();
    }

    void Update()
    {
        if (currentCharges >= maxCharges) return;
        rechargeTimer += Time.deltaTime;
        if (rechargeTimer >= rechargeSeconds)
        {
            rechargeTimer = 0f;
            currentCharges = Mathf.Min(maxCharges, currentCharges + 1);
            ApplyChargeVisual();
            Debug.Log($"Generator recharged: {currentCharges}/{maxCharges}");
        }
    }

    public void SetCharges(int charges)
    {
        currentCharges = Mathf.Clamp(charges, 0, maxCharges);
        rechargeTimer = 0f;
        ApplyChargeVisual();
    }

    public bool TryGenerate()
    {
        if (currentCharges <= 0)
        {
            float wait = rechargeSeconds - rechargeTimer;
            Debug.Log($"Generator empty. Next charge in {wait:0.0}s");
            return false;
        }

        Cell target = FindNearestEmptyCell();
        if (target == null)
        {
            Debug.Log("Generator: no empty cells on the board");
            return false;
        }

        Tile spawned = TileFactory.Instance.SpawnTile(outputLevel, target);
        if (spawned == null) return false;

        spawned.PlayPopAnimation();
        currentCharges--;
        ApplyChargeVisual();
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySpawn();
        Debug.Log($"Generator spawned {spawned.data.displayName} at {target.gridX},{target.gridY} ({currentCharges}/{maxCharges} left)");
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        return true;
    }

    Cell FindNearestEmptyCell()
    {
        Cell[] cells = Object.FindObjectsByType<Cell>();
        Cell best = null;
        float bestDist = float.MaxValue;
        Vector3 origin = transform.position;
        foreach (var c in cells)
        {
            if (!c.IsEmpty) continue;
            if (c == tile.currentCell) continue;
            float d = (c.transform.position - origin).sqrMagnitude;
            if (d < bestDist)
            {
                bestDist = d;
                best = c;
            }
        }
        return best;
    }

    void ApplyChargeVisual()
    {
        if (tile == null) return;
        float ratio = (float)currentCharges / maxCharges;
        Color full = tile.data.bodyColor;
        Color empty = Color.Lerp(full, Color.gray, 0.75f);
        tile.SetBodyColor(Color.Lerp(empty, full, ratio));

        Color glowFull = tile.data.glowColor;
        glowFull.a = Mathf.Clamp01(0.35f * tile.data.glowIntensity * Mathf.Max(0.3f, ratio));
        tile.SetGlowColor(glowFull);

        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.SetCharges(currentCharges, maxCharges);
        }
    }
}
