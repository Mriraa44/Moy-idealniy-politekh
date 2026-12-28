using UnityEngine;
using UnityEngine.UI;

// Экран 1 — Заставка
public class SplashScreen : GameScreen
{
    public override bool ShowHud { get { return false; } }
    float t;
    BarRef bar;
    Text pct, press;

    protected override void Build()
    {
        Game.ExamMode = false;
        Backdrop(UI.Bg);
        // иконка игры лежит в Resources/icon.png
        var icon = UI.Rect(R, 570, 70, 140, 140, "Icon").gameObject.AddComponent<RawImage>();
        icon.texture = Resources.Load<Texture2D>("icon");
        icon.raycastTarget = false;
        UI.Label(R, 140, 230, 1000, 60, "Мой идеальный политех!", 46, true, TextAnchor.MiddleCenter);
        UI.Panel(R, 600, 292, 80, 6, UI.Accent);
        bar = UI.Bar(R, 400, 400, 480, 20, 0);
        pct = UI.Label(R, 400, 430, 480, 30, "Загрузка… 0%", 20, false, TextAnchor.MiddleCenter, UI.Mid);
        press = UI.Label(R, 140, 590, 1000, 40, "Нажмите любую клавишу", 26, false, TextAnchor.MiddleCenter);
        press.gameObject.SetActive(false);
        UI.Label(R, 20, 670, 200, 30, "v1.0", 18, false, TextAnchor.LowerLeft, UI.Mid);
        UI.Label(R, 1060, 670, 200, 30, "Unity · C#", 18, false, TextAnchor.LowerRight, UI.Mid);
    }

    public override void Tick(float dt)
    {
        t += dt;
        float p = Mathf.Clamp01(t / 1.6f);
        bar.Set(p);
        pct.text = "Загрузка… " + Mathf.RoundToInt(p * 100) + "%";
        if (p >= 1f)
        {
            press.gameObject.SetActive(true);
            press.color = UI.A(UI.Ink, 0.55f + 0.45f * Mathf.Sin(Time.time * 4f));
            if (Inp.AnyKeyDown) Nav.Menu();
        }
    }
}

// Экран 2 — Главное меню
public class MenuScreen : GameScreen
{
    public override bool ShowHud { get { return false; } }

    protected override void Build()
    {
        Backdrop(UI.Bg);
        UI.Label(R, 96, 120, 600, 120, "Мой идеальный\nполитех!", 46, true);
        UI.Panel(R, 96, 238, 110, 6, UI.Accent);
        UI.Label(R, 96, 258, 400, 30, "Главное меню", 22, false, TextAnchor.UpperLeft, UI.Mid);

        UI.Btn(R, 96, 310, 440, 64, "Новая игра", () => Nav.NewGame(), true, 26);
        var cont = UI.Btn(R, 96, 392, 440, 64, "Продолжить", () =>
        {
            Game.Load();
            if (Game.S.day < Balance.TotalDays) Game.BeginDay();
            Nav.StartDay();
        }, false, 26);
        UI.SetEnabled(cont, Game.HasSave);
        UI.Btn(R, 96, 474, 440, 64, "Настройки", () => GameFlow.I.Go(new SettingsScreen()), false, 26);
        UI.Btn(R, 96, 556, 440, 64, "Выход", () =>
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }, false, 26);

        UI.Pic(R, 640, 60, 580, 520, Art.Campus());
        UI.Label(R, 751, 277, 400, 60, "<size=12>ГРОДЗЕНСКІ ДЗЯРЖАЎНЫ</size>\nПОЛІТЭХНІЧНЫ КАЛЕДЖ", 15, true, TextAnchor.MiddleCenter, Color.white);
        UI.Label(R, 20, 670, 200, 30, "v1.0", 18, false, TextAnchor.LowerLeft, UI.Mid);
    }
}

// Выбор персонажа перед новой игрой
public class CharacterScreen : GameScreen
{
    public override bool ShowHud { get { return false; } }

    protected override void Build()
    {
        Backdrop(UI.Bg);
        UI.Label(R, 140, 70, 1000, 60, "За кого будешь играть?", 40, true, TextAnchor.MiddleCenter);
        Card(280, false, "Парень");
        Card(700, true, "Девушка");
        UI.Btn(R, 540, 630, 200, 56, "Назад", () => Nav.Menu(), false, 24);
    }

    void Card(float x, bool girl, string name)
    {
        UI.Panel(R, x, 160, 300, 440, UI.Paper, true);
        UI.Pic(R, x + 70, 200, 160, 240, Art.StudentSide(girl, 0));
        UI.Btn(R, x + 30, 500, 240, 70, name, () =>
        {
            Game.NewGame();          // старое сохранение стирается только после выбора
            Game.S.girl = girl;
            Game.BeginDay();
            Nav.StartDay();
        }, true, 26);
    }
}

// Экран 3 — Настройки
public class SettingsScreen : GameScreen
{
    public override bool ShowHud { get { return false; } }
    float sfx;
    bool autosave, fullscreen;
    Text sfxT;

    protected override void Build()
    {
        sfx = Prefs.Sfx; autosave = Prefs.Autosave; fullscreen = Prefs.Fullscreen;
        Backdrop(UI.Bg);
        UI.Label(R, 64, 40, 600, 50, "Настройки", 36, true);
        UI.Panel(R, 64, 98, 1152, 4, UI.Accent);

        UI.Label(R, 64, 140, 300, 36, "Звуковые эффекты", 24);
        sfxT = UI.Label(R, 880, 140, 100, 36, "", 24);
        UI.MakeSlider(R, 380, 140, 480, sfx, v => { sfx = v; Refresh(); });

        UI.Label(R, 64, 210, 300, 36, "Автосохранение", 24);
        var a = UI.Btn(R, 380, 202, 200, 46, "", null, false, 22);
        a.onClick.AddListener(() => { autosave = !autosave; UI.SetText(a, autosave ? "Включено" : "Выключено"); });
        UI.SetText(a, autosave ? "Включено" : "Выключено");

        UI.Label(R, 64, 274, 300, 36, "Полный экран", 24);
        var f = UI.Btn(R, 380, 266, 200, 46, "", null, false, 22);
        f.onClick.AddListener(() => { fullscreen = !fullscreen; UI.SetText(f, fullscreen ? "Включено" : "Выключено"); });
        UI.SetText(f, fullscreen ? "Включено" : "Выключено");

        UI.Label(R, 64, 410, 400, 36, "Управление", 26, true);
        UI.Label(R, 64, 450, 900, 150,
            "A / D (или стрелки) — движение\nSpace — прыжок\nE — действие / взять\nW / S — движение по лабиринту\nМышь — выбор ответов и меню\nEsc — пауза", 22);

        UI.Btn(R, 790, 600, 200, 60, "Назад", () => Nav.Menu(), false, 24);
        UI.Btn(R, 1010, 600, 200, 60, "Применить", () =>
        {
            Prefs.Sfx = sfx; Prefs.Autosave = autosave; Prefs.Fullscreen = fullscreen;
            PlayerPrefs.Save();
            Screen.fullScreen = fullscreen;
            Nav.Menu();
        }, true, 24);
        Refresh();
    }

    void Refresh()
    {
        sfxT.text = Mathf.RoundToInt(sfx * 100) + "%";
    }
}
