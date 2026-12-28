using System.Collections.Generic;
using UnityEngine;

// ============================================================================
//  Painter — крошечный "рисовальщик": рисует фигуры в текстуру прямо кодом,
//  поэтому никаких файлов с картинками не нужно. Координаты — в игровых единицах,
//  (0,0) — левый нижний угол рисунка, ось Y смотрит вверх.
// ============================================================================
public class Painter
{
    public const int DefaultPad = 6;                       // поля вокруг рисунка (для контура), px
    static readonly Dictionary<Sprite, int> pads = new Dictionary<Sprite, int>();
    public static int PadOf(Sprite s) { int p; return pads.TryGetValue(s, out p) ? p : 0; }

    public readonly int W, H, pad;
    public readonly float ppu, cw, ch;
    public Color strokeColor = new Color(0.122f, 0.145f, 0.278f);   // цвет обводки (тёмно-синий)
    readonly Color[] px;

    public Painter(float cw, float ch, float ppu, int pad = DefaultPad)
    {
        this.cw = cw; this.ch = ch; this.ppu = ppu; this.pad = pad;
        W = Mathf.RoundToInt(cw * ppu) + 2 * pad;
        H = Mathf.RoundToInt(ch * ppu) + 2 * pad;
        px = new Color[W * H];
    }

    delegate float Sdf(float u, float v);

    void Over(int ix, int iy, Color c, float cov)
    {
        int i = iy * W + ix;
        Color d = px[i];
        float a = c.a * cov;
        float oa = a + d.a * (1f - a);
        if (oa <= 0f) return;
        px[i] = new Color((c.r * a + d.r * d.a * (1f - a)) / oa,
                          (c.g * a + d.g * d.a * (1f - a)) / oa,
                          (c.b * a + d.b * d.a * (1f - a)) / oa, oa);
    }

    void Raw(Sdf f, float x0, float y0, float x1, float y1, Color c, float grow)
    {
        int ix0 = Mathf.Max(0, Mathf.FloorToInt((x0 - grow) * ppu) + pad - 1);
        int ix1 = Mathf.Min(W - 1, Mathf.CeilToInt((x1 + grow) * ppu) + pad + 1);
        int iy0 = Mathf.Max(0, Mathf.FloorToInt((y0 - grow) * ppu) + pad - 1);
        int iy1 = Mathf.Min(H - 1, Mathf.CeilToInt((y1 + grow) * ppu) + pad + 1);
        for (int iy = iy0; iy <= iy1; iy++)
            for (int ix = ix0; ix <= ix1; ix++)
            {
                float u = (ix + 0.5f - pad) / ppu, v = (iy + 0.5f - pad) / ppu;
                float cov = Mathf.Clamp01(0.5f - (f(u, v) - grow) * ppu);
                if (cov > 0f) Over(ix, iy, c, cov);
            }
    }

    void Fill(Sdf f, float x0, float y0, float x1, float y1, Color c, float stroke)
    {
        if (stroke > 0f) Raw(f, x0, y0, x1, y1, strokeColor, stroke);
        Raw(f, x0, y0, x1, y1, c, 0f);
    }

    // ----- фигуры (последний параметр s — толщина тёмной обводки, 0 = без обводки) -----
    public Painter Box(float x, float y, float w, float h, Color c, float s = 0f)
    {
        float cx = x + w / 2f, cy = y + h / 2f, hx = w / 2f, hy = h / 2f;
        Fill((u, v) => Mathf.Max(Mathf.Abs(u - cx) - hx, Mathf.Abs(v - cy) - hy), x, y, x + w, y + h, c, s);
        return this;
    }

    public Painter RBox(float x, float y, float w, float h, float r, Color c, float s = 0f)
    {
        float cx = x + w / 2f, cy = y + h / 2f, hx = w / 2f, hy = h / 2f;
        r = Mathf.Min(r, Mathf.Min(hx, hy));
        Fill((u, v) =>
        {
            float qx = Mathf.Abs(u - cx) - (hx - r), qy = Mathf.Abs(v - cy) - (hy - r);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }, x, y, x + w, y + h, c, s);
        return this;
    }

    public Painter Oval(float cx, float cy, float rx, float ry, Color c, float s = 0f)
    {
        float m = Mathf.Min(rx, ry);
        Fill((u, v) =>
        {
            float a = (u - cx) / rx, b = (v - cy) / ry;
            return (Mathf.Sqrt(a * a + b * b) - 1f) * m;
        }, cx - rx, cy - ry, cx + rx, cy + ry, c, s);
        return this;
    }

    public Painter Disc(float cx, float cy, float r, Color c, float s = 0f) { return Oval(cx, cy, r, r, c, s); }

    public Painter Seg(float x0, float y0, float x1, float y1, float t, Color c, float s = 0f)
    {
        float dx = x1 - x0, dy = y1 - y0, l2 = Mathf.Max(dx * dx + dy * dy, 1e-6f), hw = t / 2f;
        Fill((u, v) =>
        {
            float k = Mathf.Clamp01(((u - x0) * dx + (v - y0) * dy) / l2);
            float px_ = x0 + dx * k - u, py_ = y0 + dy * k - v;
            return Mathf.Sqrt(px_ * px_ + py_ * py_) - hw;
        }, Mathf.Min(x0, x1) - hw, Mathf.Min(y0, y1) - hw, Mathf.Max(x0, x1) + hw, Mathf.Max(y0, y1) + hw, c, s);
        return this;
    }

    public Painter Ring(float cx, float cy, float r, float t, Color c, float s = 0f)
    {
        Fill((u, v) =>
        {
            float dx = u - cx, dy = v - cy;
            return Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r) - t / 2f;
        }, cx - r - t, cy - r - t, cx + r + t, cy + r + t, c, s);
        return this;
    }

    public Painter Poly(float[] p, Color c, float s = 0f)
    {
        int n = p.Length / 2;
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        for (int i = 0; i < n; i++)
        {
            minX = Mathf.Min(minX, p[2 * i]); maxX = Mathf.Max(maxX, p[2 * i]);
            minY = Mathf.Min(minY, p[2 * i + 1]); maxY = Mathf.Max(maxY, p[2 * i + 1]);
        }
        Fill((u, v) =>
        {
            float best = float.MaxValue; bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = p[2 * i], yi = p[2 * i + 1], xj = p[2 * j], yj = p[2 * j + 1];
                float ex = xj - xi, ey = yj - yi, l2 = Mathf.Max(ex * ex + ey * ey, 1e-6f);
                float k = Mathf.Clamp01(((u - xi) * ex + (v - yi) * ey) / l2);
                float qx = xi + ex * k - u, qy = yi + ey * k - v;
                best = Mathf.Min(best, Mathf.Sqrt(qx * qx + qy * qy));
                if (((yi > v) != (yj > v)) && (u < (xj - xi) * (v - yi) / (yj - yi) + xi)) inside = !inside;
            }
            return inside ? -best : best;
        }, minX, minY, maxX, maxY, c, s);
        return this;
    }

    // Вертикальный градиент в прямоугольнике
    public Painter Grad(float x, float y, float w, float h, Color top, Color bottom)
    {
        int ix0 = Mathf.Max(0, Mathf.FloorToInt(x * ppu) + pad), ix1 = Mathf.Min(W - 1, Mathf.CeilToInt((x + w) * ppu) + pad);
        int iy0 = Mathf.Max(0, Mathf.FloorToInt(y * ppu) + pad), iy1 = Mathf.Min(H - 1, Mathf.CeilToInt((y + h) * ppu) + pad);
        for (int iy = iy0; iy <= iy1; iy++)
            for (int ix = ix0; ix <= ix1; ix++)
            {
                float u = (ix + 0.5f - pad) / ppu, v = (iy + 0.5f - pad) / ppu;
                float sd = Mathf.Max(Mathf.Abs(u - x - w / 2f) - w / 2f, Mathf.Abs(v - y - h / 2f) - h / 2f);
                float cov = Mathf.Clamp01(0.5f - sd * ppu);
                if (cov > 0f) Over(ix, iy, Color.Lerp(bottom, top, Mathf.Clamp01((v - y) / h)), cov);
            }
        return this;
    }

    // Рамка из четырёх полос
    public Painter Loop(float x0, float y0, float x1, float y1, float t, Color c)
    {
        Box(x0, y0, x1 - x0, t, c); Box(x0, y1 - t, x1 - x0, t, c);
        Box(x0, y0, t, y1 - y0, c); Box(x1 - t, y0, t, y1 - y0, c);
        return this;
    }

    // Обрезает рисунок по скруглённому прямоугольнику (для иллюстраций)
    public Painter Clip(float r)
    {
        float cx = cw / 2f, cy = ch / 2f, hx = cw / 2f, hy = ch / 2f;
        for (int iy = 0; iy < H; iy++)
            for (int ix = 0; ix < W; ix++)
            {
                float u = (ix + 0.5f - pad) / ppu, v = (iy + 0.5f - pad) / ppu;
                float qx = Mathf.Abs(u - cx) - (hx - r), qy = Mathf.Abs(v - cy) - (hy - r);
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                float sd = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                float cov = Mathf.Clamp01(0.5f - sd * ppu);
                Color c = px[iy * W + ix]; c.a *= cov; px[iy * W + ix] = c;
            }
        return this;
    }

    // Тёмный контур вокруг всего рисунка
    public Painter Edge(float widthUnits)
    {
        int r = Mathf.Max(1, Mathf.CeilToInt(widthUnits * ppu));
        var src = (Color[])px.Clone();
        for (int iy = 0; iy < H; iy++)
            for (int ix = 0; ix < W; ix++)
            {
                Color s = src[iy * W + ix];
                if (s.a >= 0.999f) continue;
                float m = 0f;
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int nx = ix + dx, ny = iy + dy;
                        if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                        float dd = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dd > r + 0.5f) continue;
                        m = Mathf.Max(m, src[ny * W + nx].a * Mathf.Clamp01(r + 0.5f - dd));
                    }
                if (m <= 0f) continue;
                float oa = s.a + m * (1f - s.a);
                px[iy * W + ix] = new Color((s.r * s.a + strokeColor.r * m * (1f - s.a)) / oa,
                                            (s.g * s.a + strokeColor.g * m * (1f - s.a)) / oa,
                                            (s.b * s.a + strokeColor.b * m * (1f - s.a)) / oa, oa);
            }
        return this;
    }

    public Sprite Done(bool tile = false)
    {
        for (int i = 0; i < px.Length; i++)
            if (px[i].a < 0.003f) px[i] = new Color(strokeColor.r, strokeColor.g, strokeColor.b, 0f);   // без тёмной каймы при сглаживании
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels(px);
        tex.Apply();
        var sp = Sprite.Create(tex, new UnityEngine.Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
        pads[sp] = pad;
        return sp;
    }
}

// ============================================================================
//  Art — каталог всех "моделек". Каждый спрайт рисуется один раз и кэшируется.
//  Размеры рисунков совпадают с размерами старых квадратиков, так что физика не меняется.
// ============================================================================
public static class Art
{
    static Color H(int rgb, float a = 1f)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
    }

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static Sprite Get(string key, System.Func<Sprite> make)
    {
        Sprite s;
        if (!cache.TryGetValue(key, out s) || s == null) { s = make(); cache[key] = s; }
        return s;
    }

    // ---- палитра рисунков ----
    static readonly Color Ink = H(0x1F2547), Skin = H(0xF6C9A0), SkinD = H(0xE2A57A), Cream = H(0xFFF6E0), White = H(0xFFFFFF);
    static readonly Color Wood = H(0xB7834F), WoodD = H(0x8A5A2E), WoodL = H(0xD9A86C);
    static readonly Color Steel = H(0x4A5278), Amber = H(0xFFB84D), AmberD = H(0xE39A2E), Indigo = H(0x4F5FE0), IndigoD = H(0x3743B5);
    static readonly Color Grass = H(0x6DBE78), GrassD = H(0x57A664), Sky1 = H(0x8EC9F5), Sky2 = H(0xE4F4FF);
    static readonly Color Coral = H(0xE5534B), Mint = H(0x5CCB8A);

    public class Pal { public Color jacket, jacketD, hair, bag, bagD, pants, pantsD; }
    public static readonly Pal You = new Pal
    {
        jacket = H(0x4F5FE0), jacketD = H(0x3743B5), hair = H(0x4A3326),
        bag = H(0xFFB84D), bagD = H(0xE39A2E), pants = H(0x33406E), pantsD = H(0x28335A)
    };
    public static readonly Pal Mate = new Pal
    {
        jacket = H(0xFF8A4C), jacketD = H(0xD9672B), hair = H(0x2B2B3A),
        bag = H(0x3FA37A), bagD = H(0x2C7F5C), pants = H(0x6B5B95), pantsD = H(0x544778)
    };

    // ======================= ПЕРСОНАЖИ =======================

    public static readonly Pal Her = new Pal
    {
        jacket = H(0xE5698C), jacketD = H(0xBE466A), hair = H(0x8A4B2A),
        bag = H(0x5CCB8A), bagD = H(0x3FA37A), pants = H(0x4A5278), pantsD = H(0x3A4160)
    };

    public static readonly Pal MateGirl = new Pal
    {
        jacket = H(0x3FB0AC), jacketD = H(0x2B8581), hair = H(0xD9A441),
        bag = H(0x8F6BC1), bagD = H(0x6E4E9E), pants = H(0x4A5278), pantsD = H(0x3A4160)
    };

    // Вид сбоку (платформер). frame: 0 стоит, 1 и 2 — шаги, 3 — прыжок. Смотрит вправо. Размер 0.8 x 1.2
    public static Sprite PlayerSide(int frame) { return StudentSide(Game.S.girl, frame); }
    public static Sprite StudentSide(bool girl, int frame) { return girl ? Person(frame, Her, "her", true) : Person(frame, You, "you"); }
    public static Sprite MateSide(bool girl) { return girl ? Person(0, MateGirl, "mate_her", true) : Person(0, Mate, "mate"); }

    static Sprite Person(int frame, Pal p, string id, bool girl = false)
    {
        return Get("person_" + id + frame, () =>
        {
            var d = new Painter(0.8f, 1.2f, 96);
            float bx = 0.34f, fx = 0.50f, hy = 0.50f;
            float bAx = 0.34f, bAy = 0.12f, fAx = 0.50f, fAy = 0.12f;      // лодыжки: задняя и передняя нога
            float bHx = 0.34f, bHy = 0.60f, fHx = 0.44f, fHy = 0.60f;      // кисти рук: задняя и передняя
            if (frame == 1) { bAx = 0.18f; bAy = 0.14f; fAx = 0.66f; fAy = 0.12f; bHx = 0.58f; bHy = 0.66f; fHx = 0.22f; fHy = 0.64f; }
            else if (frame == 2) { bAx = 0.44f; bAy = 0.20f; fAx = 0.36f; fAy = 0.12f; bHx = 0.24f; bHy = 0.62f; fHx = 0.58f; fHy = 0.66f; }
            else if (frame == 3) { bAx = 0.26f; bAy = 0.28f; fAx = 0.60f; fAy = 0.22f; bHx = 0.14f; bHy = 0.92f; fHx = 0.72f; fHy = 0.84f; }

            // рюкзак
            d.RBox(0.02f, 0.52f, 0.26f, 0.36f, 0.07f, p.bag, 0.025f);
            // задняя рука
            d.Seg(0.36f, 0.78f, bHx, bHy, 0.12f, p.jacketD, 0.025f).Disc(bHx, bHy, 0.05f, Skin, 0.02f);
            // задняя нога + кроссовок
            d.Seg(bx, hy, bAx, bAy, 0.15f, p.pantsD, 0.025f).Oval(bAx + 0.05f, bAy - 0.04f, 0.11f, 0.055f, White, 0.02f);
            // передняя нога + кроссовок
            d.Seg(fx, hy, fAx, fAy, 0.15f, p.pants, 0.025f).Oval(fAx + 0.05f, fAy - 0.04f, 0.11f, 0.055f, White, 0.02f);
            // туловище
            d.RBox(0.2f, 0.46f, 0.42f, 0.44f, 0.1f, p.jacket, 0.025f);
            d.Seg(0.52f, 0.52f, 0.52f, 0.86f, 0.025f, p.jacketD);
            d.Seg(0.3f, 0.86f, 0.34f, 0.58f, 0.05f, p.bagD);
            if (girl)
            {
                // юбка и длинные волосы за спиной
                d.Poly(new float[] { 0.23f, 0.62f, 0.59f, 0.62f, 0.70f, 0.38f, 0.12f, 0.38f }, H(0x6B5B95), 0.025f);
                d.RBox(0.22f, 0.66f, 0.26f, 0.46f, 0.11f, p.hair, 0.025f);
            }
            // передняя рука (в обычных кадрах — под головой)
            if (frame != 3) d.Seg(0.42f, 0.76f, fHx, fHy, 0.12f, p.jacket, 0.025f).Disc(fHx, fHy, 0.05f, Skin, 0.02f);
            // голова
            d.Oval(0.32f, 0.98f, 0.10f, 0.13f, p.hair, 0.025f);
            d.Disc(0.46f, 0.99f, 0.17f, Skin, 0.025f);
            d.Oval(0.43f, 1.05f, 0.19f, 0.13f, p.hair, 0.0f);
            d.Disc(0.40f, 0.97f, 0.035f, SkinD);
            d.Disc(0.55f, 1.0f, 0.027f, Ink);
            d.Seg(0.54f, 0.93f, 0.60f, 0.935f, 0.018f, Ink);
            if (girl)
            {
                d.Seg(0.55f, 1.015f, 0.59f, 1.045f, 0.014f, Ink);                       // ресницы
                d.Disc(0.54f, 0.955f, 0.022f, H(0xF29A9A, 0.7f));                       // румянец
                d.Poly(new float[] { 0.30f, 1.13f, 0.20f, 1.19f, 0.21f, 1.07f }, Amber, 0.015f);   // бантик
                d.Poly(new float[] { 0.30f, 1.13f, 0.40f, 1.19f, 0.39f, 1.07f }, Amber, 0.015f);
            }
            if (frame == 3) d.Seg(0.42f, 0.8f, fHx, fHy, 0.12f, p.jacket, 0.025f).Disc(fHx, fHy, 0.05f, Skin, 0.02f);
            return d.Done();
        });
    }

    // Вид сверху (лабиринт, бег). Рисунок 1x1 — масштабируется под размер тела
    public static Sprite PlayerTop()
    {
        bool girl = Game.S.girl;
        Pal p = girl ? Her : You;
        return Get("player_top" + (girl ? "_her" : ""), () =>
        {
            var d = new Painter(1f, 1f, 96);
            d.RBox(0.28f, 0.04f, 0.44f, 0.30f, 0.09f, p.bag, 0.05f);                 // рюкзак
            d.Oval(0.5f, 0.44f, 0.44f, 0.27f, p.jacket, 0.05f);                      // плечи
            d.Disc(0.10f, 0.46f, 0.09f, Skin, 0.04f).Disc(0.90f, 0.46f, 0.09f, Skin, 0.04f);   // руки
            d.Disc(0.5f, 0.56f, 0.24f, Skin, 0.05f);                                 // голова
            d.Disc(0.5f, 0.53f, 0.23f, p.hair);                                      // волосы
            d.Seg(0.5f, 0.64f, 0.5f, 0.74f, 0.05f, Skin);                            // нос — куда смотрит
            d.Oval(0.5f, 0.6f, 0.1f, 0.05f, p.hair);                                 // чёлка
            if (girl)
            {
                d.Oval(0.5f, 0.24f, 0.11f, 0.17f, p.hair, 0.03f);                    // хвост
                d.Oval(0.5f, 0.37f, 0.09f, 0.04f, Amber, 0.02f);                     // резинка
            }
            return d.Done();
        });
    }

    // ======================= ОБЩАГА =======================

    // kind: 0 кровать, 1 полка, 2 стол, 3 верхняя полка, 4 тумба, 5 шкаф. Высота рисунка = top + 0.5, низ — на уровне пола (y=0)
    public static Sprite Furniture(int kind, float w, float top)
    {
        return Get("furn" + kind + "_" + w + "_" + top, () =>
        {
            float h = top + 0.55f;
            var d = new Painter(w, h, 80);
            switch (kind)
            {
                case 0: // кровать
                    d.RBox(0.0f, 0.0f, 0.2f, h - 0.0f - 0.0f, 0.06f, WoodD, 0.03f);
                    d.RBox(w - 0.16f, 0f, 0.16f, 0.78f, 0.05f, WoodD, 0.03f);
                    d.RBox(0.12f, 0.2f, w - 0.2f, top - 0.2f, 0.1f, H(0x8FA0FF), 0.03f);
                    d.RBox(0.12f, 0.2f, w - 0.2f, 0.2f, 0.08f, WoodL, 0.0f);
                    for (float x = 0.9f; x < w - 0.4f; x += 0.5f) d.Seg(x, 0.52f, x, top - 0.08f, 0.05f, H(0xB4C0FF));
                    d.RBox(0.28f, top - 0.04f, 0.8f, 0.24f, 0.11f, Cream, 0.03f);
                    d.Box(0.2f, 0f, 0.14f, 0.2f, WoodD).Box(w - 0.3f, 0f, 0.14f, 0.2f, WoodD);
                    break;
                case 2: // стол
                    d.RBox(0.14f, 0f, 0.14f, top - 0.1f, 0.03f, WoodD, 0.025f);
                    d.RBox(w - 1.45f, 0.08f, 1.3f, top - 0.2f, 0.06f, Wood, 0.03f);
                    d.Seg(w - 1.45f + 0.12f, top - 0.55f, w - 0.27f, top - 0.55f, 0.03f, WoodD);
                    d.Disc(w - 0.85f, top - 0.38f, 0.04f, Amber).Disc(w - 0.85f, 0.45f, 0.04f, Amber);
                    d.RBox(0f, top - 0.16f, w, 0.16f, 0.05f, WoodL, 0.03f);
                    // ноутбук, кружка, лампа
                    d.RBox(0.7f, top, 0.9f, 0.06f, 0.02f, H(0x8E96B8), 0.02f);
                    d.Poly(new float[] { 0.78f, top + 0.06f, 1.5f, top + 0.06f, 1.42f, top + 0.5f, 0.86f, top + 0.5f }, H(0x6E7AA8), 0.02f);
                    d.Box(0.95f, top + 0.18f, 0.35f, 0.04f, Mint);
                    d.RBox(2.1f, top, 0.2f, 0.22f, 0.05f, Coral, 0.02f).Ring(2.34f, top + 0.11f, 0.06f, 0.025f, Coral);
                    d.Seg(3.2f, top, 3.2f, top + 0.4f, 0.03f, Steel).Seg(3.2f, top + 0.4f, 3.0f, top + 0.46f, 0.03f, Steel).Oval(2.95f, top + 0.46f, 0.12f, 0.06f, Amber, 0.02f);
                    break;
                case 5: // шкаф
                    d.RBox(0.04f, 0f, w - 0.08f, top, 0.06f, Wood, 0.03f);
                    d.RBox(0f, top - 0.1f, w, 0.12f, 0.04f, WoodD, 0.03f);
                    d.Seg(w / 2f, 0.1f, w / 2f, top - 0.14f, 0.03f, WoodD);
                    d.RBox(0.2f, 0.2f, w / 2f - 0.3f, top - 0.5f, 0.04f, WoodL, 0.0f).RBox(w / 2f + 0.1f, 0.2f, w / 2f - 0.3f, top - 0.5f, 0.04f, WoodL, 0.0f);
                    d.Disc(w / 2f - 0.14f, top / 2f, 0.045f, Amber, 0.02f).Disc(w / 2f + 0.14f, top / 2f, 0.045f, Amber, 0.02f);
                    d.RBox(0.4f, top + 0.0f, 1.0f, 0.3f, 0.05f, Coral, 0.03f).Seg(0.9f, top, 0.9f, top + 0.3f, 0.03f, Ink);   // чемодан
                    break;
                case 4: // тумба
                    d.RBox(0.04f, 0f, w - 0.08f, top, 0.07f, WoodL, 0.03f);
                    for (int i = 0; i < 3; i++)
                    {
                        float yy = 0.1f + i * (top - 0.3f) / 3f;
                        d.RBox(0.16f, yy, w - 0.32f, (top - 0.3f) / 3f - 0.05f, 0.04f, Wood, 0.02f);
                        d.Disc(w / 2f, yy + (top - 0.3f) / 6f - 0.02f, 0.04f, Amber, 0.015f);
                    }
                    d.RBox(0.4f, top, 0.3f, 0.2f, 0.04f, Mint, 0.025f);                       // горшок
                    d.Poly(new float[] { 0.45f, top + 0.2f, 0.4f, top + 0.5f, 0.55f, top + 0.28f, 0.6f, top + 0.52f, 0.66f, top + 0.2f }, GrassD, 0.02f);
                    d.Disc(2.3f, top + 0.12f, 0.12f, White, 0.025f).Seg(2.3f, top + 0.12f, 2.3f, top + 0.2f, 0.02f, Ink); // будильник
                    break;
                default: // полки (1 и 3)
                    d.Poly(new float[] { 0.25f, top - 0.14f, 0.25f, top - 0.6f, 0.7f, top - 0.14f }, Steel, 0.025f);
                    d.Poly(new float[] { w - 0.25f, top - 0.14f, w - 0.25f, top - 0.6f, w - 0.7f, top - 0.14f }, Steel, 0.025f);
                    d.RBox(0f, top - 0.16f, w, 0.16f, 0.04f, Wood, 0.03f);
                    d.RBox(0.3f, top, 0.18f, 0.34f, 0.02f, Coral, 0.02f).RBox(0.5f, top, 0.16f, 0.4f, 0.02f, Indigo, 0.02f).RBox(0.68f, top, 0.2f, 0.3f, 0.02f, Amber, 0.02f);
                    d.RBox(w - 1.0f, top, 0.3f, 0.2f, 0.04f, White, 0.02f);
                    d.RBox(w - 0.65f, top, 0.3f, 0.26f, 0.04f, Mint, 0.02f);
                    break;
            }
            return d.Done();
        });
    }

    // Конспект (лист в клеточку жёлтый, чтобы был заметен). 0.5 x 0.6
    public static Sprite Note() { return Get("note", () =>
    {
        var d = new Painter(0.5f, 0.6f, 120);
        d.RBox(0.04f, 0.0f, 0.42f, 0.58f, 0.04f, H(0xFFE27A), 0.03f);
        for (int i = 0; i < 5; i++) d.Seg(0.1f, 0.12f + i * 0.09f, 0.4f - (i == 4 ? 0.14f : 0f), 0.12f + i * 0.09f, 0.025f, AmberD);
        d.Poly(new float[] { 0.34f, 0.58f, 0.46f, 0.58f, 0.46f, 0.46f }, AmberD);
        return d.Done();
    }); }

    // Дверь-выход. 1.4 x 2.4
    public static Sprite Door() { return Get("door", () =>
    {
        var d = new Painter(1.4f, 2.4f, 80);
        d.RBox(0f, 0f, 1.4f, 2.4f, 0.07f, WoodD, 0.03f);
        d.RBox(0.14f, 0.12f, 1.12f, 2.16f, 0.05f, Wood, 0.0f);
        d.RBox(0.3f, 1.5f, 0.8f, 0.6f, 0.05f, Sky1, 0.03f).Seg(0.3f, 1.8f, 1.1f, 1.8f, 0.04f, WoodD);
        d.RBox(0.3f, 0.3f, 0.8f, 0.9f, 0.05f, WoodL, 0.025f);
        d.Disc(1.1f, 1.2f, 0.07f, Amber, 0.03f);
        return d.Done();
    }); }

    public static Sprite DormFloor() { return Get("dorm_floor", () =>
    {
        var d = new Painter(2f, 5f, 48, 0);
        d.Box(0, 0, 2, 5, WoodL);
        d.Box(0, 4.82f, 2, 0.18f, WoodD);                                     // верхняя кромка пола
        for (int i = 0; i < 4; i++) d.Box(0, 4.82f - 0.01f - i * 1.1f - 1.0f, 2f, 0.025f, Wood);
        for (int i = 0; i < 5; i++) d.Seg(i % 2 == 0 ? 0.5f : 1.5f, 4.8f - i * 1.1f, i % 2 == 0 ? 0.5f : 1.5f, 3.7f - i * 1.1f, 0.025f, Wood);
        return d.Done(true);
    }); }

    public static Sprite Wallpaper() { return Get("wallpaper", () =>
    {
        var d = new Painter(1.6f, 3f, 48, 0);
        d.Box(0, 0, 1.6f, 3f, H(0x5FAEEB));
        return d.Done(true);
    }); }

    public static Sprite Window() { return Get("window", () =>
    {
        var d = new Painter(2f, 2.4f, 64);
        d.RBox(0, 0, 2, 2.4f, 0.08f, H(0xF6F1E6), 0.03f);
        d.Grad(0.15f, 0.15f, 1.7f, 2.1f, Sky1, Sky2);
        d.Disc(1.4f, 1.7f, 0.22f, H(0xFFE08A)).Oval(0.6f, 1.2f, 0.4f, 0.14f, White).Oval(0.85f, 1.3f, 0.3f, 0.12f, White);
        d.Box(0.95f, 0.15f, 0.1f, 2.1f, H(0xF6F1E6), 0.015f).Box(0.15f, 1.15f, 1.7f, 0.1f, H(0xF6F1E6), 0.015f);
        d.Poly(new float[] { 0.0f, 2.3f, 0.45f, 2.3f, 0.3f, 0.5f, 0f, 0.3f }, H(0xFF9AA2, 0.95f), 0.02f);
        d.Poly(new float[] { 2.0f, 2.3f, 1.55f, 2.3f, 1.7f, 0.5f, 2f, 0.3f }, H(0xFF9AA2, 0.95f), 0.02f);
        return d.Done();
    }); }

    public static Sprite Poster(int v) { return Get("poster" + v, () =>
    {
        var d = new Painter(1.1f, 1.5f, 64);
        d.RBox(0, 0, 1.1f, 1.5f, 0.04f, v == 0 ? H(0xFFD36E) : H(0xA7E3B9), 0.03f);
        if (v == 0) { d.Disc(0.55f, 0.95f, 0.3f, Coral, 0.025f).Box(0.2f, 0.2f, 0.7f, 0.08f, Ink).Box(0.3f, 0.35f, 0.5f, 0.06f, Ink); }
        else { d.Poly(new float[] { 0.15f, 0.2f, 0.55f, 1.1f, 0.95f, 0.2f }, Indigo, 0.025f).Disc(0.8f, 1.15f, 0.12f, White, 0.02f); }
        return d.Done();
    }); }

    public static Sprite Clock() { return Get("clock", () =>
    {
        var d = new Painter(0.9f, 0.9f, 80);
        d.Disc(0.45f, 0.45f, 0.43f, White, 0.04f).Ring(0.45f, 0.45f, 0.37f, 0.03f, Steel);
        d.Seg(0.45f, 0.45f, 0.45f, 0.72f, 0.04f, Ink).Seg(0.45f, 0.45f, 0.62f, 0.38f, 0.04f, Ink).Disc(0.45f, 0.45f, 0.04f, Coral);
        return d.Done();
    }); }

    // ======================= ДОРОГА =======================

    public static Sprite Puddle() { return Get("puddle", () =>   // 1.8 x 0.35
    {
        var d = new Painter(1.8f, 0.35f, 96);
        d.Oval(0.9f, 0.17f, 0.9f, 0.17f, H(0x7CC4F5));
        d.Oval(0.9f, 0.14f, 0.7f, 0.09f, H(0x9ED8FF));
        d.Oval(0.6f, 0.2f, 0.28f, 0.04f, H(0xFFFFFF, 0.7f));
        d.Seg(1.2f, 0.13f, 1.5f, 0.13f, 0.025f, White);
        d.Edge(0.03f);
        return d.Done();
    }); }

    public static Sprite Stone() { return Get("stone", () =>    // 1.0 x 0.7
    {
        var d = new Painter(1.0f, 0.7f, 96);
        d.Poly(new float[] { 0.03f, 0f, 0f, 0.25f, 0.16f, 0.52f, 0.46f, 0.69f, 0.78f, 0.6f, 0.98f, 0.32f, 0.96f, 0f }, H(0x9AA0B5), 0.03f);
        d.Poly(new float[] { 0.1f, 0.3f, 0.2f, 0.5f, 0.46f, 0.62f, 0.7f, 0.54f, 0.5f, 0.45f, 0.28f, 0.34f }, H(0xC3C8D9));
        d.Poly(new float[] { 0.05f, 0.03f, 0.95f, 0.03f, 0.9f, 0.2f, 0.12f, 0.18f }, H(0x6E7491));
        d.Seg(0.55f, 0.4f, 0.65f, 0.2f, 0.025f, H(0x6E7491)).Seg(0.65f, 0.2f, 0.6f, 0.08f, 0.025f, H(0x6E7491));
        d.Oval(0.25f, 0.1f, 0.14f, 0.05f, GrassD);
        return d.Done();
    }); }

    public static Sprite Stick() { return Get("stick", () =>    // 1.8 x 0.4
    {
        var d = new Painter(1.8f, 0.4f, 96);
        d.Seg(0.9f, 0.3f, 1.05f, 0.38f, 0.05f, H(0x8B5E3C), 0.025f).Seg(0.6f, 0.28f, 0.45f, 0.38f, 0.05f, H(0x8B5E3C), 0.025f);   // сучки
        d.RBox(0.0f, 0.04f, 1.8f, 0.3f, 0.14f, H(0x9B6A43), 0.03f);
        d.Seg(0.1f, 0.26f, 1.4f, 0.27f, 0.035f, H(0xB98458)).Seg(0.2f, 0.12f, 1.0f, 0.13f, 0.03f, H(0x7A4F30));
        d.Oval(1.68f, 0.19f, 0.09f, 0.14f, H(0xE8C591), 0.02f).Ring(1.68f, 0.19f, 0.05f, 0.02f, H(0xB98458));
        return d.Done();
    }); }

    public static Sprite Bench() { return Get("bench", () =>    // 1.6 x 0.9
    {
        var d = new Painter(1.6f, 0.9f, 96);
        d.Seg(0.2f, 0.42f, 0.2f, 0.02f, 0.06f, Steel, 0.025f).Seg(1.4f, 0.42f, 1.4f, 0.02f, 0.06f, Steel, 0.025f);
        d.Seg(0.15f, 0.42f, 0.15f, 0.88f, 0.06f, Steel, 0.025f).Seg(1.45f, 0.42f, 1.45f, 0.88f, 0.06f, Steel, 0.025f);
        d.RBox(0.0f, 0.62f, 1.6f, 0.12f, 0.04f, Wood, 0.03f).RBox(0.0f, 0.78f, 1.6f, 0.12f, 0.04f, Wood, 0.03f);
        d.RBox(0.0f, 0.36f, 1.6f, 0.14f, 0.04f, WoodL, 0.03f);
        return d.Done();
    }); }

    public static Sprite Bin() { return Get("bin", () =>        // 0.9 x 1.1
    {
        var d = new Painter(0.9f, 1.1f, 96);
        d.Poly(new float[] { 0.12f, 0f, 0.02f, 0.9f, 0.88f, 0.9f, 0.78f, 0f }, H(0x4F8A6B), 0.03f);
        for (int i = 0; i < 4; i++) d.Seg(0.2f + i * 0.17f, 0.1f, 0.15f + i * 0.2f, 0.8f, 0.04f, H(0x6FAA8B));
        d.RBox(0.0f, 0.88f, 0.9f, 0.2f, 0.07f, H(0x3A6E54), 0.03f);
        d.Ring(0.45f, 0.45f, 0.11f, 0.035f, White).Poly(new float[] { 0.45f, 0.58f, 0.38f, 0.45f, 0.52f, 0.45f }, White);
        return d.Done();
    }); }

    public static Sprite Bike() { return Get("bike", () =>      // 1.4 x 0.8, едет вправо
    {
        var d = new Painter(1.4f, 0.8f, 96);
        Color fr = Coral;
        d.Seg(0.25f, 0.27f, 0.55f, 0.27f, 0.05f, fr, 0.025f).Seg(0.55f, 0.27f, 0.5f, 0.56f, 0.05f, fr, 0.025f).Seg(0.5f, 0.56f, 0.25f, 0.27f, 0.05f, fr, 0.025f);
        d.Seg(0.5f, 0.56f, 1.0f, 0.58f, 0.05f, fr, 0.025f).Seg(0.55f, 0.27f, 1.0f, 0.58f, 0.05f, fr, 0.025f).Seg(1.0f, 0.58f, 1.15f, 0.27f, 0.05f, Steel, 0.025f);
        d.Seg(1.0f, 0.58f, 0.95f, 0.72f, 0.04f, Steel, 0.02f).Seg(0.95f, 0.72f, 1.1f, 0.74f, 0.045f, Ink);
        d.RBox(0.36f, 0.58f, 0.28f, 0.08f, 0.04f, Ink);
        d.Ring(0.25f, 0.27f, 0.23f, 0.06f, Ink).Ring(1.15f, 0.27f, 0.23f, 0.06f, Ink);
        d.Disc(0.25f, 0.27f, 0.04f, Amber, 0.015f).Disc(1.15f, 0.27f, 0.04f, Amber, 0.015f).Disc(0.55f, 0.27f, 0.05f, Amber, 0.015f);
        return d.Done();
    }); }

    public static Vector2 HouseSize(int v) { float[] w = { 2.2f, 3.0f, 2.6f, 3.4f, 2.4f, 3.1f }, h = { 4.5f, 6.2f, 5.0f, 6.8f, 4.2f, 5.6f }; return new Vector2(w[v % 6], h[v % 6]); }
    public static Sprite House(int v)    // фоновые дома, приглушённые цвета
    {
        return Get("house" + v, () =>
        {
            Vector2 sz = HouseSize(v);
            int[] cols = { 0xC9D3EE, 0xE3D3C4, 0xCFE3D6, 0xE6DAEF, 0xEFE3BF, 0xD6DEE8 };
            var d = new Painter(sz.x, sz.y, 40);
            d.strokeColor = H(0x8E96B8);
            d.Box(0, 0, sz.x, sz.y - 0.3f, H(cols[v % 6]));
            d.Box(-0.0f, sz.y - 0.3f, sz.x, 0.3f, H(0x8E96B8));
            int nc = Mathf.Max(1, Mathf.FloorToInt(sz.x / 0.85f)), nr = Mathf.Max(2, Mathf.FloorToInt((sz.y - 1.2f) / 1.05f));
            for (int r = 0; r < nr; r++)
                for (int c = 0; c < nc; c++)
                {
                    float x = (sz.x / nc) * (c + 0.5f) - 0.2f, y = 1.3f + r * 1.05f;
                    bool lit = ((v * 7 + r * 3 + c * 5) % 3) == 0;
                    d.Box(x, y, 0.4f, 0.55f, lit ? H(0xFFE9A8) : H(0x9CBCE0), 0.0f);
                    d.Box(x - 0.03f, y - 0.04f, 0.46f, 0.04f, H(0x8E96B8));
                }
            d.RBox(sz.x / 2f - 0.25f, 0f, 0.5f, 0.95f, 0.05f, H(0x8E96B8));
            d.Edge(0.04f);
            return d.Done();
        });
    }

    // Гродненский политехнический колледж: вывеска (сам текст накладывается поверх картинки)
    public const string CollegeSign = "<size=15>ГРОДЗЕНСКІ ДЗЯРЖАЎНЫ</size>\nПОЛІТЭХНІЧНЫ КАЛЕДЖ";

    // Здание 7 x 5; (ox, oy) — левый нижний угол, k — масштаб
    static void Polytech(Painter d, float ox, float oy, float k)
    {
        d.Box(ox + 0f * k, oy + 0f * k, 1.45f * k, 4.6f * k, H(0xD8CCB8), 0.03f);
        d.Box(ox + 0f * k, oy + 4.6f * k, 1.45f * k, 0.08f * k, H(0x4A4A52));
        d.Box(ox + 0.03f * k, oy + 0.8f * k, 0.48f * k, 0.8f * k, H(0x9C4A3A));
        d.Box(ox + 0.08f * k, oy + 0.85f * k, 0.38f * k, 0.7f * k, H(0xF3F0EA));
        d.Box(ox + 0.13f * k, oy + 0.9f * k, 0.28f * k, 0.6f * k, H(0x8FA6B8));
        d.Box(ox + 0.25f * k, oy + 0.9f * k, 0.04f * k, 0.6f * k, H(0xF3F0EA));
        d.Box(ox + 0.13f * k, oy + 1.305f * k, 0.28f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 0.53f * k, oy + 0.8f * k, 0.48f * k, 0.8f * k, H(0x9C4A3A));
        d.Box(ox + 0.58f * k, oy + 0.85f * k, 0.38f * k, 0.7f * k, H(0xF3F0EA));
        d.Box(ox + 0.63f * k, oy + 0.9f * k, 0.28f * k, 0.6f * k, H(0x8FA6B8));
        d.Box(ox + 0.75f * k, oy + 0.9f * k, 0.04f * k, 0.6f * k, H(0xF3F0EA));
        d.Box(ox + 0.63f * k, oy + 1.305f * k, 0.28f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 0.03f * k, oy + 2.05f * k, 0.48f * k, 0.8f * k, H(0x9C4A3A));
        d.Box(ox + 0.08f * k, oy + 2.1f * k, 0.38f * k, 0.7f * k, H(0xF3F0EA));
        d.Box(ox + 0.13f * k, oy + 2.15f * k, 0.28f * k, 0.6f * k, H(0x8FA6B8));
        d.Box(ox + 0.25f * k, oy + 2.15f * k, 0.04f * k, 0.6f * k, H(0xF3F0EA));
        d.Box(ox + 0.13f * k, oy + 2.555f * k, 0.28f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 0.53f * k, oy + 2.05f * k, 0.48f * k, 0.8f * k, H(0x9C4A3A));
        d.Box(ox + 0.58f * k, oy + 2.1f * k, 0.38f * k, 0.7f * k, H(0xF3F0EA));
        d.Box(ox + 0.63f * k, oy + 2.15f * k, 0.28f * k, 0.6f * k, H(0x8FA6B8));
        d.Box(ox + 0.75f * k, oy + 2.15f * k, 0.04f * k, 0.6f * k, H(0xF3F0EA));
        d.Box(ox + 0.63f * k, oy + 2.555f * k, 0.28f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 0.03f * k, oy + 3.3f * k, 0.48f * k, 0.8f * k, H(0x9C4A3A));
        d.Box(ox + 0.08f * k, oy + 3.35f * k, 0.38f * k, 0.7f * k, H(0xF3F0EA));
        d.Box(ox + 0.13f * k, oy + 3.4f * k, 0.28f * k, 0.6f * k, H(0x8FA6B8));
        d.Box(ox + 0.25f * k, oy + 3.4f * k, 0.04f * k, 0.6f * k, H(0xF3F0EA));
        d.Box(ox + 0.13f * k, oy + 3.805f * k, 0.28f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 0.53f * k, oy + 3.3f * k, 0.48f * k, 0.8f * k, H(0x9C4A3A));
        d.Box(ox + 0.58f * k, oy + 3.35f * k, 0.38f * k, 0.7f * k, H(0xF3F0EA));
        d.Box(ox + 0.63f * k, oy + 3.4f * k, 0.28f * k, 0.6f * k, H(0x8FA6B8));
        d.Box(ox + 0.75f * k, oy + 3.4f * k, 0.04f * k, 0.6f * k, H(0xF3F0EA));
        d.Box(ox + 0.63f * k, oy + 3.805f * k, 0.28f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 1.08f * k, oy + 0.9f * k, 0.34f * k, 3.85f * k, H(0x9C4A3A), 0.02f);
        d.Box(ox + 0f * k, oy + 0f * k, 1.45f * k, 0.45f * k, H(0x8A3B30));
        d.Box(ox + 5.55f * k, oy + 0f * k, 1.45f * k, 4.35f * k, H(0xEAC6B8), 0.03f);
        d.Box(ox + 5.5f * k, oy + 4.3f * k, 1.5f * k, 0.14f * k, H(0xF3F0EA), 0.02f);
        d.Box(ox + 5.55f * k, oy + 0f * k, 0.24f * k, 4.3f * k, H(0xF3F0EA), 0.02f);
        d.Box(ox + 5.87f * k, oy + 0.75f * k, 0.44f * k, 0.78f * k, H(0xF3F0EA));
        d.Box(ox + 5.92f * k, oy + 0.8f * k, 0.34f * k, 0.68f * k, H(0xF3F0EA));
        d.Box(ox + 5.97f * k, oy + 0.85f * k, 0.24f * k, 0.58f * k, H(0x8FA6B8));
        d.Box(ox + 6.07f * k, oy + 0.85f * k, 0.04f * k, 0.58f * k, H(0xF3F0EA));
        d.Box(ox + 5.97f * k, oy + 1.242f * k, 0.24f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 6.4f * k, oy + 0.75f * k, 0.44f * k, 0.78f * k, H(0xF3F0EA));
        d.Box(ox + 6.45f * k, oy + 0.8f * k, 0.34f * k, 0.68f * k, H(0xF3F0EA));
        d.Box(ox + 6.5f * k, oy + 0.85f * k, 0.24f * k, 0.58f * k, H(0x8FA6B8));
        d.Box(ox + 6.6f * k, oy + 0.85f * k, 0.04f * k, 0.58f * k, H(0xF3F0EA));
        d.Box(ox + 6.5f * k, oy + 1.242f * k, 0.24f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 5.87f * k, oy + 1.9f * k, 0.44f * k, 0.78f * k, H(0xF3F0EA));
        d.Box(ox + 5.92f * k, oy + 1.95f * k, 0.34f * k, 0.68f * k, H(0xF3F0EA));
        d.Box(ox + 5.97f * k, oy + 2.0f * k, 0.24f * k, 0.58f * k, H(0x8FA6B8));
        d.Box(ox + 6.07f * k, oy + 2.0f * k, 0.04f * k, 0.58f * k, H(0xF3F0EA));
        d.Box(ox + 5.97f * k, oy + 2.392f * k, 0.24f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 6.4f * k, oy + 1.9f * k, 0.44f * k, 0.78f * k, H(0xF3F0EA));
        d.Box(ox + 6.45f * k, oy + 1.95f * k, 0.34f * k, 0.68f * k, H(0xF3F0EA));
        d.Box(ox + 6.5f * k, oy + 2.0f * k, 0.24f * k, 0.58f * k, H(0x8FA6B8));
        d.Box(ox + 6.6f * k, oy + 2.0f * k, 0.04f * k, 0.58f * k, H(0xF3F0EA));
        d.Box(ox + 6.5f * k, oy + 2.392f * k, 0.24f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 5.87f * k, oy + 3.05f * k, 0.44f * k, 0.78f * k, H(0xF3F0EA));
        d.Box(ox + 5.92f * k, oy + 3.1f * k, 0.34f * k, 0.68f * k, H(0xF3F0EA));
        d.Box(ox + 5.97f * k, oy + 3.15f * k, 0.24f * k, 0.58f * k, H(0x8FA6B8));
        d.Box(ox + 6.07f * k, oy + 3.15f * k, 0.04f * k, 0.58f * k, H(0xF3F0EA));
        d.Box(ox + 5.97f * k, oy + 3.542f * k, 0.24f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 6.4f * k, oy + 3.05f * k, 0.44f * k, 0.78f * k, H(0xF3F0EA));
        d.Box(ox + 6.45f * k, oy + 3.1f * k, 0.34f * k, 0.68f * k, H(0xF3F0EA));
        d.Box(ox + 6.5f * k, oy + 3.15f * k, 0.24f * k, 0.58f * k, H(0x8FA6B8));
        d.Box(ox + 6.6f * k, oy + 3.15f * k, 0.04f * k, 0.58f * k, H(0xF3F0EA));
        d.Box(ox + 6.5f * k, oy + 3.542f * k, 0.24f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 5.55f * k, oy + 0f * k, 1.45f * k, 0.4f * k, H(0xEBD9B4));
        d.Box(ox + 1.45f * k, oy + 0f * k, 4.1f * k, 3.7f * k, H(0xD8CCB8), 0.03f);
        d.Box(ox + 1.45f * k, oy + 3.7f * k, 4.1f * k, 0.07f * k, H(0x4A4A52));
        d.Box(ox + 1.45f * k, oy + 0f * k, 4.1f * k, 0.55f * k, H(0x8A3B30));
        d.Box(ox + 1.95f * k, oy + 2.95f * k, 0.42f * k, 0.6f * k, H(0xD8CCB8));
        d.Box(ox + 2.0f * k, oy + 3.0f * k, 0.32f * k, 0.5f * k, H(0xF3F0EA));
        d.Box(ox + 2.05f * k, oy + 3.05f * k, 0.22f * k, 0.4f * k, H(0x8FA6B8));
        d.Box(ox + 2.14f * k, oy + 3.05f * k, 0.04f * k, 0.4f * k, H(0xF3F0EA));
        d.Box(ox + 2.05f * k, oy + 3.325f * k, 0.22f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 2.7f * k, oy + 2.95f * k, 0.42f * k, 0.6f * k, H(0xD8CCB8));
        d.Box(ox + 2.75f * k, oy + 3.0f * k, 0.32f * k, 0.5f * k, H(0xF3F0EA));
        d.Box(ox + 2.8f * k, oy + 3.05f * k, 0.22f * k, 0.4f * k, H(0x8FA6B8));
        d.Box(ox + 2.89f * k, oy + 3.05f * k, 0.04f * k, 0.4f * k, H(0xF3F0EA));
        d.Box(ox + 2.8f * k, oy + 3.325f * k, 0.22f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 3.85f * k, oy + 2.95f * k, 0.42f * k, 0.6f * k, H(0xD8CCB8));
        d.Box(ox + 3.9f * k, oy + 3.0f * k, 0.32f * k, 0.5f * k, H(0xF3F0EA));
        d.Box(ox + 3.95f * k, oy + 3.05f * k, 0.22f * k, 0.4f * k, H(0x8FA6B8));
        d.Box(ox + 4.04f * k, oy + 3.05f * k, 0.04f * k, 0.4f * k, H(0xF3F0EA));
        d.Box(ox + 3.95f * k, oy + 3.325f * k, 0.22f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 4.6f * k, oy + 2.95f * k, 0.42f * k, 0.6f * k, H(0xD8CCB8));
        d.Box(ox + 4.65f * k, oy + 3.0f * k, 0.32f * k, 0.5f * k, H(0xF3F0EA));
        d.Box(ox + 4.7f * k, oy + 3.05f * k, 0.22f * k, 0.4f * k, H(0x8FA6B8));
        d.Box(ox + 4.79f * k, oy + 3.05f * k, 0.04f * k, 0.4f * k, H(0xF3F0EA));
        d.Box(ox + 4.7f * k, oy + 3.325f * k, 0.22f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 1.51f * k, oy + 0.85f * k, 0.3f * k, 0.8f * k, H(0xD8CCB8));
        d.Box(ox + 1.56f * k, oy + 0.9f * k, 0.2f * k, 0.7f * k, H(0xF3F0EA));
        d.Box(ox + 1.61f * k, oy + 0.95f * k, 0.1f * k, 0.6f * k, H(0x8FA6B8));
        d.Box(ox + 1.64f * k, oy + 0.95f * k, 0.04f * k, 0.6f * k, H(0xF3F0EA));
        d.Box(ox + 1.61f * k, oy + 1.355f * k, 0.1f * k, 0.04f * k, H(0xF3F0EA));
        d.Box(ox + 5.2f * k, oy + 0.85f * k, 0.3f * k, 0.8f * k, H(0xD8CCB8));
        d.Box(ox + 5.25f * k, oy + 0.9f * k, 0.2f * k, 0.7f * k, H(0xF3F0EA));
        d.Box(ox + 5.3f * k, oy + 0.95f * k, 0.1f * k, 0.6f * k, H(0x8FA6B8));
        d.Box(ox + 5.33f * k, oy + 0.95f * k, 0.04f * k, 0.6f * k, H(0xF3F0EA));
        d.Box(ox + 5.3f * k, oy + 1.355f * k, 0.1f * k, 0.04f * k, H(0xF3F0EA));
        d.Seg(ox + 5.28f * k, oy + 2.0f * k, ox + 5.48f * k, oy + 2.55f * k, 0.03f * k, H(0x55555F));
        d.Poly(new float[] { ox + 5.37f * k, oy + 2.25f * k, ox + 5.48f * k, oy + 2.55f * k, ox + 5.7f * k, oy + 2.38f * k, ox + 5.62f * k, oy + 2.2f * k }, H(0xC8313E));
        d.Poly(new float[] { ox + 5.37f * k, oy + 2.25f * k, ox + 5.43f * k, oy + 2.4f * k, ox + 5.66f * k, oy + 2.27f * k, ox + 5.62f * k, oy + 2.2f * k }, H(0x2E8B4F));
        d.Box(ox + 2.1f * k, oy + 0.45f * k, 2.8f * k, 1.45f * k, H(0x3D2426), 0.02f);
        d.Box(ox + 2.62f * k, oy + 0.5f * k, 0.03f * k, 1.35f * k, H(0x1E1214));
        d.Box(ox + 3.0f * k, oy + 0.5f * k, 0.03f * k, 1.35f * k, H(0x1E1214));
        d.Box(ox + 4.0f * k, oy + 0.5f * k, 0.03f * k, 1.35f * k, H(0x1E1214));
        d.Box(ox + 4.38f * k, oy + 0.5f * k, 0.03f * k, 1.35f * k, H(0x1E1214));
        d.Box(ox + 2.02f * k, oy + 0.45f * k, 0.22f * k, 1.5f * k, H(0xEFE2B8), 0.025f);
        d.Box(ox + 3.39f * k, oy + 0.45f * k, 0.22f * k, 1.5f * k, H(0xEFE2B8), 0.025f);
        d.Box(ox + 4.76f * k, oy + 0.45f * k, 0.22f * k, 1.5f * k, H(0xEFE2B8), 0.025f);
        d.Box(ox + 1.8f * k, oy + 1.85f * k, 3.4f * k, 0.72f * k, H(0xE8DCAE), 0.03f);
        d.Poly(new float[] { ox + 1.8f * k, oy + 2.55f * k, ox + 3.5f * k, oy + 3.15f * k, ox + 5.2f * k, oy + 2.55f * k }, H(0xE8DCAE), 0.03f);
        d.Seg(ox + 1.75f * k, oy + 2.56f * k, ox + 3.5f * k, oy + 3.18f * k, 0.09f * k, H(0x6E2028));
        d.Seg(ox + 3.5f * k, oy + 3.18f * k, ox + 5.25f * k, oy + 2.56f * k, 0.09f * k, H(0x6E2028));
        d.Box(ox + 2.38f * k, oy + 1.9f * k, 2.74f * k, 0.62f * k, H(0x7B1E2C));
        d.Box(ox + 1.86f * k, oy + 1.9f * k, 0.52f * k, 0.62f * k, H(0x7B1E2C));
        d.Disc(ox + 2.12f * k, oy + 2.21f * k, 0.22f * k, H(0xF3F0EA));
        d.Disc(ox + 2.12f * k, oy + 2.21f * k, 0.17f * k, H(0xC9848C));
        d.Box(ox + 2.03f * k, oy + 2.14f * k, 0.18f * k, 0.14f * k, H(0xF3F0EA));
        d.Box(ox + 1.35f * k, oy + 0.0f * k, 4.3f * k, 0.15f * k, H(0xD3CDBD), 0.015f);
        d.Box(ox + 1.35f * k, oy + 0.11f * k, 4.3f * k, 0.04f * k, H(0xE0B12E));
        d.Box(ox + 1.55f * k, oy + 0.15f * k, 3.9f * k, 0.15f * k, H(0xD3CDBD), 0.015f);
        d.Box(ox + 1.55f * k, oy + 0.26f * k, 3.9f * k, 0.04f * k, H(0xE0B12E));
        d.Box(ox + 1.75f * k, oy + 0.3f * k, 3.5f * k, 0.15f * k, H(0xD3CDBD), 0.015f);
        d.Box(ox + 1.75f * k, oy + 0.41f * k, 3.5f * k, 0.04f * k, H(0xE0B12E));
    }

    public static Sprite College() { return Get("college", () =>    // 7 x 5
    {
        var d = new Painter(7f, 5f, 80);
        Polytech(d, 0f, 0f, 1f);
        return d.Done();
    }); }

    public static Sprite Cloud() { return Get("cloud", () =>
    {
        var d = new Painter(3f, 1.1f, 40, 2);
        Color c = H(0xFFFFFF, 0.92f);
        d.Oval(1.5f, 0.35f, 1.4f, 0.3f, c).Disc(1.0f, 0.55f, 0.4f, c).Disc(1.75f, 0.65f, 0.5f, c).Disc(2.3f, 0.45f, 0.3f, c);
        return d.Done();
    }); }

    public static Sprite SkyGrad() { return Get("sky", () =>
    {
        var d = new Painter(1f, 1f, 64, 0);
        d.Grad(0, 0, 1, 1, H(0x7FC0F2), H(0xEAF6FF));
        return d.Done();
    }); }

    public static Sprite RoadGround() { return Get("road_ground", () =>   // плитка 2 x 5, верх — тротуар
    {
        var d = new Painter(2f, 5f, 48, 0);
        d.Box(0, 0, 2, 5, H(0x5A6078));
        d.Box(0, 4.45f, 2, 0.55f, H(0xDADCE8));
        d.Box(0, 4.4f, 2, 0.07f, H(0xA9AEC4));
        d.Box(0, 4.95f, 2, 0.05f, H(0xFFFFFF, 0.6f));
        d.Seg(0.0f, 4.45f, 0.0f, 5f, 0.04f, H(0xB6BAD0)).Seg(1.0f, 4.45f, 1.0f, 5f, 0.04f, H(0xB6BAD0));
        d.Box(0.2f, 2.5f, 1.0f, 0.1f, H(0xF2D675));
        d.Box(0.0f, 0.9f, 2.0f, 0.03f, H(0x6A7190));
        return d.Done(true);
    }); }

    // ======================= ЛАБИРИНТ =======================
    // Плитки 1x1 (масштабируются до размера клетки)
    public static Sprite MazeWall() { return Get("maze_wall", () =>
    {
        var d = new Painter(1f, 1f, 64, 0);
        d.Box(0, 0, 1, 1, H(0x2F3A66));
        d.RBox(0.05f, 0.05f, 0.9f, 0.9f, 0.14f, H(0x44508A));
        d.RBox(0.12f, 0.46f, 0.76f, 0.4f, 0.1f, H(0x5663A3));
        d.Seg(0.2f, 0.82f, 0.8f, 0.82f, 0.04f, H(0x7482C4));
        return d.Done(true);
    }); }

    public static Sprite MazeFloor(int v) { return Get("maze_floor" + v, () =>
    {
        var d = new Painter(1f, 1f, 64, 0);
        d.Box(0, 0, 1, 1, v == 0 ? H(0xF7F1E3) : H(0xEFE6D2));
        d.Box(0, 0, 1, 0.03f, H(0xDCD1B8)).Box(0, 0, 0.03f, 1, H(0xDCD1B8));
        if (v == 1) d.Disc(0.5f, 0.5f, 0.04f, H(0xDCD1B8));
        return d.Done(true);
    }); }

    public static Sprite MazeGoal() { return Get("maze_goal", () =>
    {
        var d = new Painter(1f, 1f, 64, 0);
        d.Box(0, 0, 1, 1, H(0xF7F1E3));
        d.RBox(0.06f, 0.06f, 0.88f, 0.88f, 0.16f, Mint, 0.03f);
        d.Poly(new float[] { 0.3f, 0.35f, 0.5f, 0.62f, 0.7f, 0.35f, 0.62f, 0.3f, 0.5f, 0.46f, 0.38f, 0.3f }, White);
        d.Poly(new float[] { 0.3f, 0.55f, 0.5f, 0.82f, 0.7f, 0.55f, 0.62f, 0.5f, 0.5f, 0.66f, 0.38f, 0.5f }, White);
        return d.Done();
    }); }

    // ======================= СТАДИОН (бег по кругу) =======================
    // 18 x 10: забор по краю, дорожка, газон, линия старта
    static readonly Color HallFloor = H(0xA9713F);   // коричневый пол спортзала

    public static Sprite RunTrack() { return Get("run_track", () =>
    {
        var d = new Painter(18f, 10f, 40);
        d.Box(0, 0, 18, 10, HallFloor);
        d.Loop(1.0f, 1.0f, 17f, 9f, 0.1f, White);          // внешняя граница дорожки
        d.Loop(2.5f, 2f, 15.5f, 8f, 0.08f, White);         // середина дорожки
        d.Loop(4f, 3f, 14f, 7f, 0.1f, White);              // внутренняя граница (сюда не забежать)
        d.Ring(9f, 5f, 1.0f, 0.07f, White).Seg(9, 3f, 9, 7f, 0.07f, White);
        d.Box(8.9f, 1.0f, 0.2f, 2.0f, White);              // старт / финиш
        return d.Done();
    }); }

    // ======================= UI-СЦЕНЫ (рисуются в пикселях: ppu = 100) =======================

    static void CloudAt(Painter d, float x, float y, float s)
    {
        Color c = H(0xFFFFFF, 0.95f);
        d.Oval(x, y, 0.7f * s, 0.15f * s, c).Disc(x - 0.25f * s, y + 0.1f * s, 0.2f * s, c).Disc(x + 0.1f * s, y + 0.15f * s, 0.26f * s, c);
    }

    static void TreeAt(Painter d, float x, float y, float s)
    {
        d.Box(x - 0.06f * s, y, 0.12f * s, 0.5f * s, WoodD, 0.03f);
        d.Disc(x, y + 0.75f * s, 0.38f * s, H(0x56B870), 0.035f).Disc(x - 0.2f * s, y + 0.6f * s, 0.26f * s, H(0x6AC884), 0.0f).Disc(x + 0.14f * s, y + 0.9f * s, 0.2f * s, H(0x7ED596), 0.0f);
    }

    public const int TeacherCount = 4;

    // 0 — седой профессор, 1 — дама с пучком, 2 — молодой преподаватель, 3 — дама с каре
    static void TeacherAt(Painter d, float x, float y, int t)
    {
        bool woman = t == 1 || t == 3;
        Color[] tops = { H(0x8A6248), H(0x8F6BC1), H(0x3F9C7A), H(0x3E86B8) };
        Color[] hairs = { H(0xB9BCCB), H(0x5A3825), H(0x2F2A33), H(0xB5522F) };
        Color top = tops[t], hair = hairs[t], shoes = H(0x2B2B3A);
        float head = y + 1.24f;

        // волосы позади головы
        if (t == 1) d.Disc(x, head + 0.27f, 0.12f, hair, 0.025f);
        if (t == 3) d.RBox(x - 0.29f, head - 0.24f, 0.58f, 0.5f, 0.2f, hair, 0.025f);

        // ноги и обувь
        Color legs = woman ? Skin : Steel;
        d.Seg(x - 0.1f, y + 0.08f, x - 0.1f, y + 0.45f, 0.13f, legs, 0.025f).Seg(x + 0.1f, y + 0.08f, x + 0.1f, y + 0.45f, 0.13f, legs, 0.025f);
        d.Oval(x - 0.13f, y + 0.05f, 0.11f, 0.06f, shoes, 0.02f).Oval(x + 0.13f, y + 0.05f, 0.11f, 0.06f, shoes, 0.02f);
        if (woman) d.Poly(new float[] { x - 0.2f, y + 0.55f, x + 0.2f, y + 0.55f, x + 0.27f, y + 0.27f, x - 0.27f, y + 0.27f }, Steel, 0.025f);

        // туловище, ворот
        d.RBox(x - 0.25f, y + 0.42f, 0.5f, 0.62f, 0.15f, top, 0.03f);
        d.Poly(new float[] { x - 0.11f, y + 1.04f, x + 0.11f, y + 1.04f, x, y + 0.84f }, White);
        if (t == 0) d.Poly(new float[] { x - 0.035f, y + 0.99f, x + 0.035f, y + 0.99f, x + 0.05f, y + 0.72f, x, y + 0.66f, x - 0.05f, y + 0.72f }, Coral, 0.012f);   // галстук

        // руки: левая с указкой к доске, правая вдоль тела
        d.Seg(x - 0.34f, y + 0.82f, x - 0.82f, y + 1.18f, 0.035f, WoodD, 0.015f);
        d.Seg(x - 0.19f, y + 0.92f, x - 0.38f, y + 0.8f, 0.13f, top, 0.025f).Disc(x - 0.39f, y + 0.8f, 0.065f, Skin, 0.02f);
        d.Seg(x + 0.21f, y + 0.92f, x + 0.29f, y + 0.6f, 0.13f, top, 0.025f).Disc(x + 0.3f, y + 0.56f, 0.065f, Skin, 0.02f);

        // голова, уши, причёска
        d.Disc(x - 0.23f, head, 0.055f, Skin, 0.02f).Disc(x + 0.23f, head, 0.055f, Skin, 0.02f);
        d.Disc(x, head, 0.24f, Skin, 0.03f);
        if (t == 0) d.Disc(x - 0.2f, head + 0.1f, 0.09f, hair).Disc(x + 0.2f, head + 0.1f, 0.09f, hair).Oval(x, head + 0.2f, 0.16f, 0.06f, hair);
        else if (t == 2) d.Oval(x, head + 0.19f, 0.24f, 0.11f, hair, 0.015f).Disc(x + 0.12f, head + 0.24f, 0.09f, hair);
        else d.Oval(x - 0.07f, head + 0.18f, 0.19f, 0.09f, hair).Oval(x + 0.11f, head + 0.18f, 0.15f, 0.09f, hair);

        // лицо: глаза, брови, румянец, улыбка
        d.Disc(x - 0.085f, head + 0.01f, 0.03f, Ink).Disc(x + 0.085f, head + 0.01f, 0.03f, Ink);
        d.Seg(x - 0.13f, head + 0.09f, x - 0.05f, head + 0.1f, 0.018f, SkinD).Seg(x + 0.05f, head + 0.1f, x + 0.13f, head + 0.09f, 0.018f, SkinD);
        d.Disc(x - 0.14f, head - 0.06f, 0.035f, H(0xF29A9A, 0.6f)).Disc(x + 0.14f, head - 0.06f, 0.035f, H(0xF29A9A, 0.6f));
        d.Seg(x - 0.065f, head - 0.09f, x, head - 0.12f, 0.022f, Ink).Seg(x, head - 0.12f, x + 0.065f, head - 0.09f, 0.022f, Ink);
        if (t == 0) d.Oval(x - 0.045f, head - 0.062f, 0.06f, 0.024f, hair).Oval(x + 0.045f, head - 0.062f, 0.06f, 0.024f, hair);   // усы
        if (t < 2) d.Ring(x - 0.085f, head + 0.01f, 0.062f, 0.014f, Ink).Ring(x + 0.085f, head + 0.01f, 0.062f, 0.014f, Ink).Seg(x - 0.025f, head + 0.02f, x + 0.025f, head + 0.02f, 0.014f, Ink);   // очки
    }

    // Класс 5.9 x 3.0: доска, учитель, парты
    public static Sprite Classroom(int teacher) { return Get("classroom" + teacher, () =>
    {
        var d = new Painter(5.9f, 3.0f, 100);
        d.Grad(0, 0, 5.9f, 3.0f, H(0xF4EBD6), H(0xE5D9BE));
        d.Box(0, 0, 5.9f, 0.7f, WoodL).Box(0, 0.66f, 5.9f, 0.07f, WoodD);
        for (int i = 0; i < 12; i++) d.Seg(i * 0.5f, 0, i * 0.5f + 0.1f, 0.66f, 0.02f, Wood);
        d.RBox(0.35f, 1.05f, 3.4f, 1.6f, 0.05f, H(0x2F5D4A), 0.05f);
        d.Box(0.35f, 1.05f, 3.4f, 0.08f, WoodD, 0.03f);
        d.Seg(0.7f, 2.3f, 1.8f, 2.3f, 0.04f, H(0xDDEBE4)).Seg(0.7f, 2.05f, 2.4f, 2.05f, 0.04f, H(0xDDEBE4)).Seg(0.7f, 1.8f, 1.5f, 1.8f, 0.04f, H(0xDDEBE4));
        d.Ring(2.9f, 1.95f, 0.32f, 0.04f, H(0xDDEBE4)).Seg(2.9f, 1.95f, 3.2f, 2.2f, 0.04f, H(0xFFD36E));
        d.Poly(new float[] { 3.2f, 1.4f, 3.5f, 1.4f, 3.35f, 1.7f }, H(0xDDEBE4));
        d.Disc(2.05f, 2.7f, 0.2f, White, 0.035f).Seg(2.05f, 2.7f, 2.05f, 2.82f, 0.03f, Ink).Seg(2.05f, 2.7f, 2.14f, 2.67f, 0.03f, Ink);
        d.Box(4.4f, 1.3f, 1.2f, 1.3f, Sky1, 0.04f).Seg(5.0f, 1.3f, 5.0f, 2.6f, 0.04f, White).Seg(4.4f, 1.95f, 5.6f, 1.95f, 0.04f, White);
        TeacherAt(d, 4.07f, 0.45f, teacher);
        for (int i = 0; i < 3; i++)
        {
            float x = 0.5f + i * 1.9f;
            d.Disc(x + 0.45f, 0.62f, 0.2f, i == 1 ? H(0xFF8A4C) : H(0x4A3326), 0.03f);                   // затылки учеников
            d.RBox(x, 0.12f, 1.0f, 0.2f, 0.05f, Wood, 0.03f).Seg(x + 0.1f, 0.12f, x + 0.1f, 0.0f, 0.04f, Steel).Seg(x + 0.9f, 0.12f, x + 0.9f, 0.0f, 0.04f, Steel);
        }
        d.Clip(0.18f).Edge(0.03f);
        return d.Done();
    }); }

    static readonly Color Floor = H(0xB9783F);   // ровный коричневый пол спортзала

    // Спортзал 5.6 x 3.2
    public static Sprite Gym() { return Get("gym", () =>
    {
        var d = new Painter(5.6f, 3.2f, 100);
        d.Grad(0, 0, 5.6f, 3.2f, H(0xCFE4F7), H(0xEAF3FB));
        for (int i = 0; i < 4; i++) d.Box(0.4f + i * 1.3f, 2.25f, 0.9f, 0.65f, Sky1, 0.035f).Seg(0.85f + i * 1.3f, 2.25f, 0.85f + i * 1.3f, 2.9f, 0.03f, White);
        d.Box(0, 0, 5.6f, 1.9f, HallFloor).Box(0, 1.9f, 5.6f, 0.08f, H(0x5C3A1A));
        // разметка площадки в перспективе
        Line(d, 0.25f, 0.15f, 5.35f, 0.15f); Line(d, 0.85f, 1.7f, 4.75f, 1.7f);
        Line(d, 0.25f, 0.15f, 0.85f, 1.7f); Line(d, 5.35f, 0.15f, 4.75f, 1.7f);
        Line(d, 2.8f, 0.15f, 2.8f, 1.7f);
        d.Oval(2.8f, 0.92f, 0.6f, 0.32f, White).Oval(2.8f, 0.92f, 0.56f, 0.28f, HallFloor);
        Line(d, 2.8f, 0.6f, 2.8f, 1.24f);
        // кольцо на стойке
        d.Seg(5.15f, 1.0f, 5.15f, 2.3f, 0.08f, Steel, 0.03f).RBox(5.02f, 2.0f, 0.1f, 0.75f, 0.03f, White, 0.035f).Box(4.5f, 2.2f, 0.52f, 0.06f, H(0xFF7A2F), 0.025f);
        d.Seg(4.55f, 2.2f, 4.68f, 1.85f, 0.022f, White).Seg(4.98f, 2.2f, 4.85f, 1.85f, 0.022f, White).Seg(4.68f, 1.85f, 4.85f, 1.85f, 0.022f, White);
        // мяч
        d.Disc(1.5f, 0.55f, 0.18f, H(0xF28C28), 0.035f).Seg(1.32f, 0.55f, 1.68f, 0.55f, 0.025f, Ink).Seg(1.5f, 0.37f, 1.5f, 0.73f, 0.025f, Ink);
        d.Clip(0.18f).Edge(0.03f);
        return d.Done();
    }); }

    static void Line(Painter d, float x0, float y0, float x1, float y1) { d.Seg(x0, y0, x1, y1, 0.04f, White); }

    // Фон для игр на тайминг 10 x 2.7
    public static Sprite Court(bool volley) { return Get("court" + volley, () =>
    {
        var d = new Painter(10f, 2.7f, 100);
        d.Grad(0, 0, 10f, 2.7f, H(0xCFE4F7), H(0xEAF3FB));
        for (int i = 0; i < 7; i++) d.Box(0.5f + i * 1.4f, 1.8f, 0.9f, 0.65f, Sky1, 0.035f).Seg(0.95f + i * 1.4f, 1.8f, 0.95f + i * 1.4f, 2.45f, 0.03f, White);
        d.Box(0, 0, 10f, 1.5f, HallFloor).Box(0, 1.5f, 10f, 0.07f, H(0x5C3A1A));
        Line(d, 0.4f, 0.12f, 9.6f, 0.12f); Line(d, 1.3f, 1.35f, 8.7f, 1.35f);
        Line(d, 0.4f, 0.12f, 1.3f, 1.35f); Line(d, 9.6f, 0.12f, 8.7f, 1.35f);
        Line(d, 5f, 0.12f, 5f, 1.35f);
        if (volley)
        {
            Line(d, 3.3f, 0.12f, 3.7f, 1.35f); Line(d, 6.7f, 0.12f, 6.3f, 1.35f);       // линии атаки
        }
        else
        {
            d.Oval(5f, 0.73f, 0.8f, 0.3f, White).Oval(5f, 0.73f, 0.76f, 0.26f, HallFloor);  // центральный круг
            Line(d, 5f, 0.43f, 5f, 1.03f);
            Line(d, 7.6f, 0.4f, 9.4f, 0.4f); Line(d, 7.6f, 1.05f, 8.9f, 1.05f); Line(d, 7.6f, 0.4f, 7.6f, 1.05f);   // трапеция под кольцом
        }
        d.Clip(0.18f).Edge(0.03f);
        return d.Done();
    }); }

    // Коридор 12.56 x 2.6 (перемена, одногруппники)
    public static Sprite Hallway() { return Get("hallway", () =>
    {
        var d = new Painter(12.56f, 2.6f, 100);
        d.Grad(0, 0, 12.56f, 2.6f, H(0xFFF7D1), H(0xFAEBB0));
        d.Box(0, 0, 12.56f, 0.5f, H(0xCFC6B0));
        for (int i = 0; i < 30; i++) d.Seg(i * 0.45f + 0.2f, 0, i * 0.45f, 0.5f, 0.02f, H(0xB9AF96));
        d.Box(0, 0.5f, 12.56f, 0.08f, H(0x9AA0C8));
        for (int i = 0; i < 5; i++)
        {
            float x = 0.7f + i * 2.5f;
            d.RBox(x, 0.5f, 1.0f, 1.7f, 0.06f, Wood, 0.04f);
            // окошко с решёткой: 2 столбца x 3 ряда
            d.RBox(x + 0.2f, 1.22f, 0.6f, 0.63f, 0.04f, Sky1, 0.03f);
            d.Seg(x + 0.5f, 1.22f, x + 0.5f, 1.85f, 0.03f, WoodD);
            d.Seg(x + 0.2f, 1.43f, x + 0.8f, 1.43f, 0.03f, WoodD);
            d.Seg(x + 0.2f, 1.64f, x + 0.8f, 1.64f, 0.03f, WoodD);
            d.Disc(x + 0.85f, 1.08f, 0.05f, Amber, 0.02f);
            // тёмно-красная табличка в верхней части двери
            d.RBox(x + 0.3f, 1.94f, 0.4f, 0.18f, 0.03f, H(0x8B1E24), 0.025f);
        }
        d.Clip(0.18f).Edge(0.03f);
        return d.Done();
    }); }

    // Иллюстрация меню 5.8 x 5.2: политехнический колледж
    public static Sprite Campus() { return Get("campus", () =>
    {
        var d = new Painter(5.8f, 5.2f, 100);
        d.Grad(0, 0, 5.8f, 5.2f, H(0x7FC0F2), H(0xEAF6FF));
        d.Disc(0.6f, 4.7f, 0.6f, H(0xFFE08A, 0.35f)).Disc(0.6f, 4.7f, 0.4f, H(0xFFD36E));
        CloudAt(d, 2.5f, 4.6f, 1.0f); CloudAt(d, 3.6f, 4.0f, 0.7f);
        d.Box(0, 0, 5.8f, 1.0f, H(0xA7AAB5));                                     // серый тротуар
        for (int i = 0; i < 14; i++) d.Seg(0.2f + i * 0.42f, 0f, 0.2f + i * 0.42f, 1.0f, 0.02f, H(0x8B8F9C));
        d.Box(0, 0.5f, 5.8f, 0.02f, H(0x8B8F9C));
        d.Poly(new float[] { 2.5f, 1.0f, 3.3f, 1.0f, 3.9f, 0.0f, 1.9f, 0.0f }, H(0xC9CBD3));
        Polytech(d, 0f, 0.9f, 5.8f / 7f);
        // студент на дорожке
        d.RBox(3.5f, 0.15f, 0.26f, 0.4f, 0.08f, Indigo, 0.03f).Disc(3.63f, 0.68f, 0.14f, Skin, 0.03f).Oval(3.63f, 0.74f, 0.15f, 0.09f, H(0x4A3326)).RBox(3.36f, 0.25f, 0.14f, 0.26f, 0.05f, Amber, 0.025f);
        d.Clip(0.2f).Edge(0.035f);
        return d.Done();
    }); }

    // Еда в буфете, 1.2 x 1.2: 0 пирожок, 1 салат, 2 суп, 3 чай
    public static Sprite Food(int i) { return Get("food" + i, () =>
    {
        var d = new Painter(1.2f, 1.2f, 100);
        if (i == 0)
        {
            d.Oval(0.6f, 0.5f, 0.5f, 0.3f, H(0xE3A04F), 0.04f);
            d.Oval(0.55f, 0.6f, 0.34f, 0.12f, H(0xF2C27A));
            for (int k = 0; k < 7; k++) d.Seg(0.2f + k * 0.13f, 0.28f, 0.24f + k * 0.13f, 0.38f, 0.03f, H(0xB7752F));
            d.Disc(0.45f, 0.62f, 0.03f, H(0xB7752F)).Disc(0.62f, 0.66f, 0.03f, H(0xB7752F)).Disc(0.78f, 0.58f, 0.03f, H(0xB7752F));
        }
        else if (i == 1)
        {
            d.Disc(0.38f, 0.62f, 0.2f, H(0x6AC884), 0.03f).Disc(0.62f, 0.7f, 0.22f, H(0x56B870), 0.03f).Disc(0.82f, 0.58f, 0.16f, H(0x7ED596), 0.03f);
            d.Disc(0.5f, 0.6f, 0.09f, Coral, 0.025f).Disc(0.72f, 0.52f, 0.07f, Amber, 0.025f);
            d.Poly(new float[] { 0.1f, 0.5f, 1.1f, 0.5f, 0.95f, 0.15f, 0.25f, 0.15f }, H(0xDDE6FF), 0.04f);
            d.Seg(0.2f, 0.4f, 1.0f, 0.4f, 0.03f, Indigo);
        }
        else if (i == 2)
        {
            d.Poly(new float[] { 0.1f, 0.55f, 1.1f, 0.55f, 0.95f, 0.15f, 0.25f, 0.15f }, H(0xFFFCF5), 0.04f);
            d.Oval(0.6f, 0.55f, 0.5f, 0.1f, H(0xFF8A4C), 0.04f);
            d.Disc(0.45f, 0.57f, 0.05f, H(0xFFD36E)).Disc(0.7f, 0.55f, 0.04f, Mint);
            d.Seg(0.4f, 0.7f, 0.46f, 0.85f, 0.035f, H(0xB4C0D8)).Seg(0.46f, 0.85f, 0.4f, 1.0f, 0.035f, H(0xB4C0D8));
            d.Seg(0.75f, 0.7f, 0.81f, 0.85f, 0.035f, H(0xB4C0D8)).Seg(0.81f, 0.85f, 0.75f, 1.0f, 0.035f, H(0xB4C0D8));
        }
        else
        {
            d.Oval(0.6f, 0.2f, 0.5f, 0.1f, H(0xDDE6FF), 0.035f);
            d.Ring(0.88f, 0.5f, 0.13f, 0.06f, White, 0.0f).Ring(0.88f, 0.5f, 0.13f, 0.1f, Ink, 0.0f);
            d.RBox(0.2f, 0.2f, 0.6f, 0.55f, 0.12f, White, 0.04f).Oval(0.5f, 0.72f, 0.3f, 0.06f, H(0xA0532B), 0.0f);
            d.Seg(0.4f, 0.85f, 0.46f, 1.0f, 0.035f, H(0xB4C0D8)).Seg(0.58f, 0.85f, 0.52f, 1.0f, 0.035f, H(0xB4C0D8));
            d.Disc(0.5f, 0.42f, 0.1f, Indigo);
        }
        return d.Done();
    }); }

    // Диплом 2.0 x 2.5
    public static Sprite Diploma() { return Get("diploma", () =>
    {
        var d = new Painter(2f, 2.5f, 100);
        d.RBox(0f, 0f, 2f, 2.5f, 0.1f, H(0xB3261E), 0.045f);
        d.Loop(0.12f, 0.12f, 1.88f, 2.38f, 0.04f, Amber);
        float[] star = new float[20];
        for (int k = 0; k < 10; k++) { float a = Mathf.PI / 2f + k * Mathf.PI / 5f, r = k % 2 == 0 ? 0.3f : 0.13f; star[2 * k] = 1f + Mathf.Cos(a) * r; star[2 * k + 1] = 2.0f + Mathf.Sin(a) * r; }
        d.Poly(star, Amber, 0.0f);
        d.Poly(new float[] { 0.8f, 0.5f, 0.65f, 0.1f, 0.85f, 0.2f, 1.0f, 0.1f, 1.15f, 0.5f }, Amber);
        d.Disc(1f, 0.55f, 0.18f, Amber, 0.025f).Disc(1f, 0.55f, 0.1f, H(0xB3261E));
        return d.Done();
    }); }

    // Кольцо с щитом (баскетбол) 1.3 x 1.7 — совпадает по положению со старой стойкой и кольцом
    public static Sprite Hoop() { return Get("hoop", () =>
    {
        var d = new Painter(1.3f, 1.7f, 100);
        d.Box(0.95f, 0f, 0.1f, 0.3f, Steel, 0.03f);
        d.RBox(0.9f, 0.3f, 0.2f, 1.2f, 0.04f, White, 0.04f);
        d.Box(0.4f, 1.38f, 0.58f, 0.08f, H(0xFF7A2F), 0.03f);
        for (int k = 0; k < 4; k++) d.Seg(0.45f + k * 0.14f, 1.38f, 0.52f + k * 0.08f, 0.95f, 0.025f, White);
        d.Seg(0.52f, 0.95f, 0.8f, 0.95f, 0.025f, White);
        return d.Done();
    }); }

    // Волейбольная сетка на двух стойках 3.4 x 1.9
    public static Sprite Net() { return Get("net", () =>
    {
        var d = new Painter(3.4f, 1.9f, 100);
        d.Box(0.18f, 0.95f, 3.04f, 0.8f, H(0xFFFFFF, 0.45f));
        for (int k = 0; k <= 16; k++) d.Seg(0.18f + k * 0.19f, 0.95f, 0.18f + k * 0.19f, 1.75f, 0.018f, Ink);
        for (int k = 0; k <= 4; k++) d.Seg(0.18f, 0.95f + k * 0.2f, 3.22f, 0.95f + k * 0.2f, 0.018f, Ink);
        d.Box(0.18f, 1.72f, 3.04f, 0.09f, White, 0.025f);
        d.RBox(0.08f, 0f, 0.1f, 1.88f, 0.04f, Steel, 0.03f).RBox(3.22f, 0f, 0.1f, 1.88f, 0.04f, Steel, 0.03f);
        return d.Done();
    }); }

    public static Sprite Ball(bool volley) { return Get("ball" + volley, () =>
    {
        var d = new Painter(1f, 1f, 64);
        if (!volley)
        {
            d.Disc(0.5f, 0.5f, 0.5f, H(0xF28C28));
            d.Seg(0.02f, 0.5f, 0.98f, 0.5f, 0.06f, Ink).Seg(0.5f, 0.02f, 0.5f, 0.98f, 0.06f, Ink);
            d.Ring(0.0f, 0.5f, 0.45f, 0.05f, Ink).Ring(1.0f, 0.5f, 0.45f, 0.05f, Ink);
            d.Clip(0.5f).Edge(0.06f);   // линии не выходят за край мяча
        }
        else
        {
            d.Disc(0.5f, 0.5f, 0.5f, White, 0.06f);
            d.Poly(new float[] { 0.1f, 0.78f, 0.5f, 0.55f, 0.9f, 0.78f, 0.78f, 0.9f, 0.5f, 0.75f, 0.22f, 0.9f }, Indigo);
            d.Poly(new float[] { 0.1f, 0.3f, 0.3f, 0.12f, 0.45f, 0.45f }, Amber);
            d.Poly(new float[] { 0.9f, 0.3f, 0.7f, 0.12f, 0.55f, 0.45f }, Amber);
        }
        return d.Done();
    }); }
}
