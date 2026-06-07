using UnityEngine;

namespace MergEra
{
    /// Procedural sprites used while art assets are not yet imported.
    public static class MergeSprites
    {
        static Sprite circle;
        static Sprite square;
        static Sprite star;
        static Sprite lockIcon;
        static Sprite levelMapBackground;
        static System.Collections.Generic.Dictionary<int, Sprite> roundedCache = new System.Collections.Generic.Dictionary<int, Sprite>();

        /// 9-slice rounded rectangle for cards and buttons. Border is `radius` on each side,
        /// so stretching the Image to any size keeps the corners crisp.
        public static Sprite RoundedRect(int radius)
        {
            int r = Mathf.Max(1, radius);
            if (roundedCache.TryGetValue(r, out var cached) && cached != null) return cached;

            int center = 4; // small stretchable interior so 9-slice has room
            int size = r * 2 + center;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // distance from the nearest of the four corner centers (r, r), (size-r, r), etc.
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float dx = px - Mathf.Clamp(px, r, size - r);
                    float dy = py - Mathf.Clamp(py, r, size - r);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha;
                    if (dist <= r - 0.5f) alpha = 1f;
                    else if (dist >= r + 0.5f) alpha = 0f;
                    else alpha = (r + 0.5f) - dist;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            Vector4 border = new Vector4(r, r, r, r);
            // PPU 100 matches the default Canvas referencePixelsPerUnit so 9-slice borders
            // render at their actual pixel size in UI; pixelsPerUnitMultiplier on each Image
            // stays at 1.
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            roundedCache[r] = sprite;
            return sprite;
        }

        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                circle = BuildCircle(128);
                return circle;
            }
        }

        public static Sprite Square
        {
            get
            {
                if (square != null) return square;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                var px = new Color[] { Color.white, Color.white, Color.white, Color.white };
                tex.SetPixels(px);
                tex.filterMode = FilterMode.Bilinear;
                tex.Apply();
                square = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2);
                return square;
            }
        }

        public static Sprite Star
        {
            get
            {
                if (star != null) return star;
                star = BuildStar(128);
                return star;
            }
        }

        public static Sprite Lock
        {
            get
            {
                if (lockIcon != null) return lockIcon;
                lockIcon = BuildLock(128);
                return lockIcon;
            }
        }

        public static Sprite LevelMapBackground(Color[] eraTints)
        {
            if (levelMapBackground != null) return levelMapBackground;
            levelMapBackground = BuildLevelMapBackground(512, 1024, eraTints);
            return levelMapBackground;
        }

        static Sprite BuildCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float r = size * 0.5f;
            Vector2 c = new Vector2(r, r);
            const float edge = 1.5f;

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                    float a;
                    if (dist <= r - edge) a = 1f;
                    else if (dist >= r) a = 0f;
                    else a = 1f - (dist - (r - edge)) / edge;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            // pixelsPerUnit = size makes a unit-diameter sprite (radius 0.5).
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static Sprite BuildStar(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            var verts = new Vector2[10];
            for (int i = 0; i < verts.Length; i++)
            {
                float angle = (-90f + i * 36f) * Mathf.Deg2Rad;
                float radius = (i % 2 == 0) ? 0.47f : 0.21f;
                verts[i] = new Vector2(
                    0.5f + Mathf.Cos(angle) * radius,
                    0.5f + Mathf.Sin(angle) * radius);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            var p = new Vector2(
                                (x + 0.25f + sx * 0.5f) / size,
                                (y + 0.25f + sy * 0.5f) / size);
                            if (PointInPolygon(p, verts)) hits++;
                        }
                    }
                    float alpha = hits / 4f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static Sprite BuildLock(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) / size * 128f;
                    float py = (y + 0.5f) / size * 128f;

                    bool body = RoundedRectContains(px, py, 24f, 16f, 104f, 74f, 13f);
                    bool leftBar = RoundedRectContains(px, py, 37f, 56f, 51f, 88f, 7f);
                    bool rightBar = RoundedRectContains(px, py, 77f, 56f, 91f, 88f, 7f);

                    float ox = (px - 64f) / 35f;
                    float oy = (py - 80f) / 39f;
                    float ix = (px - 64f) / 22f;
                    float iy = (py - 77f) / 25f;
                    bool arch = (ox * ox + oy * oy <= 1f) && !(ix * ix + iy * iy <= 1f) && py >= 72f;

                    bool keyhole = (Mathf.Pow((px - 64f) / 7f, 2f) + Mathf.Pow((py - 46f) / 7f, 2f) <= 1f)
                        || RoundedRectContains(px, py, 59f, 27f, 69f, 47f, 4f);

                    float alpha = ((body || leftBar || rightBar || arch) && !keyhole) ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static Sprite BuildLevelMapBackground(int width, int height, Color[] eraTints)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            int count = eraTints != null && eraTints.Length > 0 ? eraTints.Length : 1;
            Color fallback = new Color(0.96f, 0.86f, 0.66f, 1f);
            for (int y = 0; y < height; y++)
            {
                float top01 = 1f - y / (float)(height - 1);
                float raw = top01 * Mathf.Max(1, count - 1);
                int a = Mathf.Clamp(Mathf.FloorToInt(raw), 0, count - 1);
                int b = Mathf.Clamp(a + 1, 0, count - 1);
                float blend = Mathf.SmoothStep(0f, 1f, raw - a);

                Color baseColor = eraTints == null || eraTints.Length == 0
                    ? fallback
                    : (count == 1 ? eraTints[0] : Color.Lerp(eraTints[a], eraTints[b], blend));
                for (int x = 0; x < width; x++)
                {
                    float x01 = x / (float)(width - 1);
                    float noiseA = Mathf.PerlinNoise(x * 0.018f, y * 0.012f) - 0.5f;
                    float noiseB = Mathf.PerlinNoise(x * 0.006f + 12.4f, y * 0.008f + 7.8f) - 0.5f;
                    float vignette = Mathf.Pow(Mathf.Abs(x01 - 0.5f) * 2f, 1.8f) * 0.08f;
                    float centerLight = Mathf.Clamp01(1f - Mathf.Abs(x01 - 0.5f) * 2f) * 0.045f;

                    Color c = baseColor;
                    c = Color.Lerp(c, Color.white, centerLight);
                    c = Color.Lerp(c, Color.black, vignette);
                    c.r = Mathf.Clamp01(c.r + noiseA * 0.035f + noiseB * 0.018f);
                    c.g = Mathf.Clamp01(c.g + noiseA * 0.030f + noiseB * 0.014f);
                    c.b = Mathf.Clamp01(c.b + noiseA * 0.025f + noiseB * 0.012f);
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        static bool RoundedRectContains(float px, float py, float minX, float minY, float maxX, float maxY, float radius)
        {
            float cx = Mathf.Clamp(px, minX + radius, maxX - radius);
            float cy = Mathf.Clamp(py, minY + radius, maxY - radius);
            float dx = px - cx;
            float dy = py - cy;
            return dx * dx + dy * dy <= radius * radius;
        }

        static bool PointInPolygon(Vector2 p, Vector2[] verts)
        {
            bool inside = false;
            for (int i = 0, j = verts.Length - 1; i < verts.Length; j = i++)
            {
                bool crosses = (verts[i].y > p.y) != (verts[j].y > p.y);
                if (crosses)
                {
                    float xAtY = (verts[j].x - verts[i].x) * (p.y - verts[i].y) / (verts[j].y - verts[i].y) + verts[i].x;
                    if (p.x < xAtY) inside = !inside;
                }
            }
            return inside;
        }
    }
}
