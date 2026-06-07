using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Tile : MonoBehaviour
{
    public TileData data;
    public Cell currentCell;

    private SpriteRenderer bodyRenderer;
    private SpriteRenderer glowRenderer;

    const int IdleBodyOrder = 4;
    const int IdleGlowOrder = 3;
    const int DraggingBodyOrder = 101;
    const int DraggingGlowOrder = 100;

    static Sprite cachedCircleSprite;
    static readonly Dictionary<int, Sprite> fallbackSpritesByLevel = new Dictionary<int, Sprite>();
    static bool fallbackSpritesLoaded;

    public Generator generator;
    public bool IsGenerator => generator != null;

    public void Setup(TileData newData, Cell cell)
    {
        data = newData;
        currentCell = cell;
        gameObject.name = data.isGenerator
            ? $"Generator_{data.displayName}"
            : $"Tile_L{data.level}_{data.displayName}";

        BuildVisuals();
        ApplyData();

        if (data.isGenerator)
        {
            generator = gameObject.AddComponent<Generator>();
            generator.Initialize(this);
        }
    }

    public void SetBodyColor(Color c)
    {
        if (bodyRenderer != null) bodyRenderer.color = c;
    }

    public void SetGlowColor(Color c)
    {
        if (glowRenderer != null) glowRenderer.color = c;
    }

    void BuildVisuals()
    {
        Sprite circle = GetCircleSprite();

        GameObject glow = new GameObject("Glow");
        glow.transform.SetParent(transform);
        glow.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        glowRenderer = glow.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = circle;
        glowRenderer.sortingOrder = IdleGlowOrder;

        GameObject body = new GameObject("Body");
        body.transform.SetParent(transform);
        body.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        bodyRenderer = body.AddComponent<SpriteRenderer>();
        bodyRenderer.sprite = circle;
        bodyRenderer.sortingOrder = IdleBodyOrder;
    }

    void ApplyData()
    {
        Sprite tileSprite = SpriteForData(data);
        if (tileSprite != null)
        {
            bodyRenderer.sprite = tileSprite;
            bodyRenderer.color = Color.white;

            float fill = Mathf.Clamp(data.spriteFillFactor, 0.35f, 1f);
            float scale = Mathf.Clamp(data.bodyScale / fill, 0.62f, 0.98f);
            bodyRenderer.transform.localScale = Vector3.one * scale;
        }
        else
        {
            bodyRenderer.sprite = GetCircleSprite();
            bodyRenderer.color = data.bodyColor;
            bodyRenderer.transform.localScale = Vector3.one * data.bodyScale;
        }

        Color g = data.glowColor;
        g.a = Mathf.Clamp01(0.35f * data.glowIntensity);
        glowRenderer.color = g;
        glowRenderer.transform.localScale = Vector3.one * data.glowScale;
    }

    public void SetDragging(bool dragging)
    {
        if (bodyRenderer != null) bodyRenderer.sortingOrder = dragging ? DraggingBodyOrder : IdleBodyOrder;
        if (glowRenderer != null) glowRenderer.sortingOrder = dragging ? DraggingGlowOrder : IdleGlowOrder;
    }

    public void PlayPopAnimation()
    {
        StopAllCoroutines();
        StartCoroutine(PopRoutine());
    }

    IEnumerator PopRoutine()
    {
        Vector3 startScale = Vector3.one;
        Vector3 peakScale = startScale * 1.35f;
        float halfDuration = 0.1f;

        transform.localScale = startScale;

        float t = 0f;
        while (t < halfDuration)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(startScale, peakScale, t / halfDuration);
            yield return null;
        }
        t = 0f;
        while (t < halfDuration)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(peakScale, startScale, t / halfDuration);
            yield return null;
        }
        transform.localScale = startScale;
    }

    static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite != null) return cachedCircleSprite;

        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        float radius = size / 2f;
        Vector2 center = new Vector2(radius, radius);
        float edge = 1.5f;

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float alpha;
                if (dist <= radius - edge) alpha = 1f;
                else if (dist >= radius) alpha = 0f;
                else alpha = 1f - (dist - (radius - edge)) / edge;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedCircleSprite;
    }

    static Sprite SpriteForData(TileData tileData)
    {
        if (tileData == null) return null;
        if (tileData.sprite != null) return tileData.sprite;

        EnsureFallbackSpritesLoaded();
        int spriteLevel = tileData.isGenerator ? 0 : tileData.level;
        return fallbackSpritesByLevel.TryGetValue(spriteLevel, out Sprite sprite) ? sprite : null;
    }

    static void EnsureFallbackSpritesLoaded()
    {
        if (fallbackSpritesLoaded) return;
        fallbackSpritesLoaded = true;

        Sprite[] sprites = Resources.LoadAll<Sprite>("OptiMerge/Tiles");
        for (int i = 0; i < sprites.Length; i++)
        {
            Sprite sprite = sprites[i];
            if (sprite == null || sprite.name.Length < 7 || !sprite.name.StartsWith("Tile_")) continue;

            string levelText = sprite.name.Substring(5, 2);
            if (int.TryParse(levelText, out int level))
            {
                fallbackSpritesByLevel[level] = sprite;
            }
        }
    }
}
