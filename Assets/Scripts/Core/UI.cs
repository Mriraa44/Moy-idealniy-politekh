using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Полоска (шкала): Set(0..1)
public class BarRef
{
    public Image fill; public float w, h;
    public void Set(float pct) { fill.rectTransform.sizeDelta = new Vector2(w * Mathf.Clamp01(pct), h); }
}

// Помощник для сборки интерфейса кодом. Координаты — в пикселях холста 1280x720,
// (0,0) — левый верхний угол, как в твоём макете Figma.
//
// ВСЯ ЦВЕТОВАЯ ПАЛИТРА ИГРЫ ЖИВЁТ ЗДЕСЬ (блок "ПАЛИТРА" ниже).
// Хочешь сменить настроение интерфейса — поменяй несколько hex-значений.
public static class UI
{
    static Color Hex(int rgb)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
    public static Color A(Color c, float a) { c.a = a; return c; }

    // ========================== ПАЛИТРА ==========================
    // Основа: тёплая кремовая бумага + глубокий тёмно-синий + индиго и янтарь как акценты.
    public static readonly Color Ink     = Hex(0x1F2547); // тёмно-синий: текст, обводки, шапка
    public static readonly Color Paper   = Hex(0xFFFCF5); // карточки, кнопки
    public static readonly Color Bg      = Hex(0xF5EFE0); // фон экранов
    public static readonly Color Light   = Hex(0xE8EAF7); // вторичные плашки
    public static readonly Color Line    = Hex(0xD5D9EE); // тонкие разделители
    public static readonly Color Mid     = Hex(0x63698F); // второстепенный текст
    public static readonly Color Sub     = Hex(0x404A78); // пояснения
    public static readonly Color Primary = Hex(0x4F5FE0); // главные кнопки, прогресс
    public static readonly Color Accent  = Hex(0xFFB84D); // янтарный акцент: время, награды, линии
    public static readonly Color Good    = Hex(0xA7E3B9); // верный ответ
    public static readonly Color Bad     = Hex(0xF7AFA6); // неверный ответ
    public static readonly Color Danger  = Hex(0xD2493F); // красный текст (штрафы, опоздание)
    public static readonly Color Success = Hex(0x1E8F5A); // зелёный текст (верно)
    public static readonly Color Zone    = Hex(0x5CCB8A); // зелёная зона в тайминг-играх
    public static readonly Color HungerCol = Hex(0xFF8A4C); // шкала голода
    public static readonly Color SleepCol  = Hex(0x8F7BF2); // шкала сонливости
    public static readonly Color Night   = Hex(0x2B3263); // фон сцены "засыпаешь"
    public static readonly Color HudTrack = Hex(0x343E73); // дорожка шкал на тёмной шапке
    public static readonly Color HintText = Hex(0xD3D9F5); // светлый текст в шапке
    // ==============================================================

    static Font fnt;
    public static Font Fnt
    {
        get
        {
            if (fnt == null)
            {
#if UNITY_2022_2_OR_NEWER
                fnt = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                fnt = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
                if (fnt == null) fnt = Font.CreateDynamicFontFromOSFont("Arial", 16);
            }
            return fnt;
        }
    }

    // ---------- Скруглённые спрайты (создаются кодом, файлы не нужны) ----------
    const int RS = 64, RR = 24;   // размер текстуры и радиус угла в ней
    static Sprite roundSp, circleSp;

    static Sprite RoundSprite
    {
        get
        {
            if (roundSp == null)
            {
                var tex = new Texture2D(RS, RS, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear;
                var px = new Color32[RS * RS];
                for (int y = 0; y < RS; y++)
                    for (int x = 0; x < RS; x++)
                    {
                        float cx = x + 0.5f, cy = y + 0.5f;
                        float qx = Mathf.Max(Mathf.Max(RR - cx, cx - (RS - RR)), 0f);
                        float qy = Mathf.Max(Mathf.Max(RR - cy, cy - (RS - RR)), 0f);
                        float d = Mathf.Sqrt(qx * qx + qy * qy) - RR;
                        px[y * RS + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                    }
                tex.SetPixels32(px); tex.Apply();
                roundSp = Sprite.Create(tex, new UnityEngine.Rect(0, 0, RS, RS), new Vector2(0.5f, 0.5f), 100f, 0,
                                        SpriteMeshType.FullRect, new Vector4(RR, RR, RR, RR));
            }
            return roundSp;
        }
    }

    static Sprite CircleSprite
    {
        get
        {
            if (circleSp == null)
            {
                const int S = 256;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = x + 0.5f - S / 2f, dy = y + 0.5f - S / 2f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) - (S / 2f - 1f);
                        px[y * S + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                    }
                tex.SetPixels32(px); tex.Apply();
                circleSp = Sprite.Create(tex, new UnityEngine.Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            }
            return circleSp;
        }
    }

    // Делает картинку скруглённой с заданным радиусом (в пикселях холста)
    public static void Round(Image img, float radius)
    {
        img.sprite = RoundSprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = RR / Mathf.Max(1f, radius);
    }

    public static RectTransform Rect(Transform parent, float x, float y, float w, float h, string name = "UI")
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    public static RectTransform Stretch(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    // Прямоугольник без скругления и обводки (фоны, полосы на всю ширину)
    public static Image Flat(Transform parent, float x, float y, float w, float h, Color fill)
    {
        var rt = Rect(parent, x, y, w, h, "Flat");
        var img = rt.gameObject.AddComponent<Image>();
        img.color = fill;
        return img;
    }

    // shadow: 0 — нет, 1 — мягкая тень карточки, 2 — плотная тень кнопки
    static Image Make(Transform parent, float x, float y, float w, float h, Color fill, bool border, int shadow, float radius)
    {
        var rt = Rect(parent, x, y, w, h, "Panel");
        var img = rt.gameObject.AddComponent<Image>();
        img.color = fill;

        bool fullScreen = w >= 1270f || h >= 710f;      // фоны и полосы на весь экран не скругляем
        float r = Mathf.Min(radius, Mathf.Min(w, h) / 2f);
        if (!fullScreen && r >= 3f) Round(img, r);

        if (border)
        {
            var ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = Ink; ol.effectDistance = new Vector2(2, 2);
        }
        if (shadow == 1)
        {
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = A(Ink, 0.18f); sh.effectDistance = new Vector2(0, -6);
        }
        else if (shadow == 2)
        {
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = Ink; sh.effectDistance = new Vector2(0, -4);
        }
        return img;
    }

    // Карточка/плашка. Большие карточки с обводкой получают мягкую тень.
    public static Image Panel(Transform parent, float x, float y, float w, float h, Color fill, bool border = false)
    {
        return Make(parent, x, y, w, h, fill, border, (border && w >= 140f && h >= 70f) ? 1 : 0, 14f);
    }

    public static Image Circle(Transform parent, float x, float y, float d, Color c)
    {
        var rt = Rect(parent, x, y, d, d, "Decor");
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = CircleSprite; img.color = c; img.raycastTarget = false;
        return img;
    }

    // Лёгкий декор для фонов экранов: большие полупрозрачные круги
    public static void Decor(Transform parent)
    {
        Circle(parent, 930, -170, 460, A(Primary, 0.08f));
        Circle(parent, -140, 520, 380, A(Accent, 0.20f));
        Circle(parent, 1130, 540, 130, A(Accent, 0.18f));
    }

    public static Text Label(Transform parent, float x, float y, float w, float h, string s, int size = 22,
                             bool bold = false, TextAnchor anchor = TextAnchor.UpperLeft, Color? color = null)
    {
        var rt = Rect(parent, x, y, w, h, "Label");
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Fnt; t.fontSize = size;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = anchor;
        t.color = color ?? Ink;
        t.text = s;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static bool IsDark(Color c) { return c.r * 0.299f + c.g * 0.587f + c.b * 0.114f < 0.55f; }

    public static Button Btn(Transform parent, float x, float y, float w, float h, string label,
                             UnityAction onClick, bool primary = false, int size = 22)
    {
        var img = Make(parent, x, y, w, h, primary ? Primary : Paper, true, 2, 14f);
        img.gameObject.name = "Btn: " + label;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.86f, 0.88f, 1f);
        cb.pressedColor = new Color(0.70f, 0.72f, 0.90f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.80f, 0.80f, 0.85f, 0.9f);
        cb.fadeDuration = 0.06f;
        b.colors = cb;
        Label(img.transform, 0, 0, w, h, label, size, primary, TextAnchor.MiddleCenter, primary ? Paper : Ink);
        if (onClick != null)
            b.onClick.AddListener(() => { Sfx.Play(Sfx.Click); onClick(); });
        return b;
    }

    public static void SetEnabled(Button b, bool on)
    {
        b.interactable = on;
        var t = b.GetComponentInChildren<Text>();
        if (t != null) t.color = on ? (IsDark(((Image)b.targetGraphic).color) ? Paper : Ink) : Mid;
    }

    public static void SetPrimary(Button b, bool primary)
    {
        ((Image)b.targetGraphic).color = primary ? Primary : Paper;
        var t = b.GetComponentInChildren<Text>();
        if (t != null) { t.color = primary ? Paper : Ink; t.fontStyle = primary ? FontStyle.Bold : FontStyle.Normal; }
    }

    public static void SetText(Button b, string s)
    {
        var t = b.GetComponentInChildren<Text>();
        if (t != null) t.text = s;
    }

    // Шкала-"пилюля". fill — цвет заполнения, track — цвет дорожки.
    public static BarRef Bar(Transform parent, float x, float y, float w, float h, float pct,
                             Color? fill = null, Color? track = null)
    {
        Make(parent, x, y, w, h, track ?? Paper, true, 0, h / 2f);
        var f = Make(parent, x + 2, y + 2, w - 4, h - 4, fill ?? Primary, false, 0, (h - 4) / 2f);
        f.raycastTarget = false;
        var bar = new BarRef { fill = f, w = w - 4, h = h - 4 };
        bar.Set(pct);
        return bar;
    }

    // Картинка из Art.cs в прямоугольник (x, y, w, h) — размер считается по самому рисунку без полей.
    public static Image Pic(Transform parent, float x, float y, float w, float h, Sprite s, bool flip = false)
    {
        int pad = Painter.PadOf(s);
        float cw = s.rect.width - 2 * pad, ch = s.rect.height - 2 * pad;
        float kx = w / cw, ky = h / ch;
        float tw = s.rect.width * kx, th = s.rect.height * ky;
        var rt = Rect(parent, x - pad * kx, y - pad * ky, tw, th, "Pic");
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s; img.raycastTarget = false;
        if (flip) { rt.anchoredPosition += new Vector2(tw, 0f); rt.localScale = new Vector3(-1f, 1f, 1f); }
        return img;
    }

    // Заглушка под будущую иллюстрацию
    public static void Placeholder(Transform parent, float x, float y, float w, float h, string label)
    {
        Panel(parent, x, y, w, h, Light, true);
        if (!string.IsNullOrEmpty(label))
            Label(parent, x, y, w, h, label, 20, false, TextAnchor.MiddleCenter, Mid);
    }

    public static void Clear(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            var c = t.GetChild(i).gameObject;
            c.SetActive(false);
            Object.Destroy(c);
        }
    }

    // Окно-сообщение поверх экрана с одной кнопкой
    public static GameObject Modal(Transform parent, string title, string body, string btn, UnityAction onClick)
    {
        var root = Stretch(parent, "Modal");
        var block = root.gameObject.AddComponent<Image>();
        block.color = A(Ink, 0.6f);
        Panel(root, 300, 190, 680, 340, Paper, true);
        Label(root, 330, 210, 620, 50, title, 32, true, TextAnchor.MiddleCenter);
        Panel(root, 600, 264, 80, 6, Accent);
        Label(root, 330, 285, 620, 140, body, 24, false, TextAnchor.UpperCenter, Sub);
        Btn(root, 480, 440, 320, 62, btn, onClick, true, 24);
        return root.gameObject;
    }

    public static Slider MakeSlider(Transform parent, float x, float y, float w, float value, UnityAction<float> onChange)
    {
        var root = Rect(parent, x, y, w, 36, "Slider");
        var slider = root.gameObject.AddComponent<Slider>();

        var bg = new GameObject("Background", typeof(RectTransform));
        var bgRt = bg.GetComponent<RectTransform>(); bgRt.SetParent(root, false);
        bgRt.anchorMin = new Vector2(0, 0.5f); bgRt.anchorMax = new Vector2(1, 0.5f);
        bgRt.sizeDelta = new Vector2(0, 10);
        var bgImg = bg.AddComponent<Image>(); bgImg.color = Line; Round(bgImg, 5);
        var bgOl = bg.AddComponent<Outline>(); bgOl.effectColor = Ink; bgOl.effectDistance = new Vector2(2, 2);

        var fa = new GameObject("Fill Area", typeof(RectTransform));
        var faRt = fa.GetComponent<RectTransform>(); faRt.SetParent(root, false);
        faRt.anchorMin = new Vector2(0, 0.5f); faRt.anchorMax = new Vector2(1, 0.5f);
        faRt.sizeDelta = new Vector2(-20, 10);
        var fill = new GameObject("Fill", typeof(RectTransform));
        var fillRt = fill.GetComponent<RectTransform>(); fillRt.SetParent(faRt, false);
        fillRt.sizeDelta = new Vector2(10, 0);
        var fillImg = fill.AddComponent<Image>(); fillImg.color = Primary; Round(fillImg, 5);

        var ha = new GameObject("Handle Slide Area", typeof(RectTransform));
        var haRt = ha.GetComponent<RectTransform>(); haRt.SetParent(root, false);
        haRt.anchorMin = new Vector2(0, 0.5f); haRt.anchorMax = new Vector2(1, 0.5f);
        haRt.sizeDelta = new Vector2(-24, 26);
        var handle = new GameObject("Handle", typeof(RectTransform));
        var hRt = handle.GetComponent<RectTransform>(); hRt.SetParent(haRt, false);
        hRt.sizeDelta = new Vector2(26, 0);
        var hImg = handle.AddComponent<Image>(); hImg.color = Paper; Round(hImg, 13);
        var ol = handle.AddComponent<Outline>(); ol.effectColor = Ink; ol.effectDistance = new Vector2(2, 2);

        slider.fillRect = fillRt; slider.handleRect = hRt; slider.targetGraphic = hImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0; slider.maxValue = 1;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(onChange);
        return slider;
    }
}
