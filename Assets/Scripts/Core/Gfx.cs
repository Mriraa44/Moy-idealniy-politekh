using UnityEngine;
using UnityEngine.UI;

// Графика "квадратиками" в мировых координатах + подписи в мире.
// Модельки рисуются кодом в Art.cs; Gfx.Spr / Gfx.Tile / Gfx.Stretch выставляют их в мир.
// Gfx.Box остался для простых цветных блоков.
public static class Gfx
{
    static Sprite square;

    public static Sprite Square
    {
        get
        {
            if (square == null)
            {
                var tex = new Texture2D(2, 2);
                tex.SetPixels(new Color[] { Color.white, Color.white, Color.white, Color.white });
                tex.filterMode = FilterMode.Point;
                tex.Apply();
                square = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f); // 1x1 юнит
            }
            return square;
        }
    }

    public static SpriteRenderer Box(Transform parent, Vector2 center, Vector2 size, Color color, int order = 0)
    {
        var go = new GameObject("Box");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Square;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    // Спрайт в натуральную величину (scale — множитель). Центр рисунка = center.
    public static SpriteRenderer Spr(Transform parent, Vector2 center, Sprite s, int order = 0, float scale = 1f, bool flip = false)
    {
        var go = new GameObject("Spr");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.sortingOrder = order; sr.flipX = flip;
        return sr;
    }

    // Повторяющийся узор на прямоугольнике size
    public static SpriteRenderer Tile(Transform parent, Vector2 center, Vector2 size, Sprite tile, int order = 0)
    {
        var sr = Spr(parent, center, tile, order);
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = size;
        return sr;
    }

    // Растягивает рисунок до размера size
    public static SpriteRenderer Stretch(Transform parent, Vector2 center, Vector2 size, Sprite s, int order = 0)
    {
        var sr = Spr(parent, center, s, order);
        var b = s.bounds.size;
        sr.transform.localScale = new Vector3(size.x / b.x, size.y / b.y, 1f);
        return sr;
    }

    public static SpriteRenderer Box(Transform parent, Rect r, Color color, int order = 0)
    {
        return Box(parent, r.center, r.size, color, order);
    }

    // Текстовая подпись в игровом мире (над предметами)
    public static Text Label(Transform parent, Vector2 pos, string s, int size = 36, Color? color = null, int order = 50)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        var cv = go.AddComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace;
        cv.overrideSorting = true;
        cv.sortingOrder = order;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(600, 120);
        rt.localScale = Vector3.one * 0.01f;
        return UI.Label(rt, 0, 0, 600, 120, s, size, true, TextAnchor.MiddleCenter, color);
    }
}
