using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// ============================================================================
//  GameFlow — "мотор" игры. Создаётся САМ при нажатии Play (см. Boot),
//  поэтому на сцену ничего перетаскивать не нужно.
//  Он строит камеру, холст интерфейса, шапку (HUD) и переключает экраны.
// ============================================================================
public class GameFlow : MonoBehaviour
{
    public static GameFlow I;
    public Camera Cam;
    public RectTransform ScreenLayer;
    public bool Paused;
    public AudioSource Audio;

    GameScreen cur;
    Hud hud;
    GameObject pauseUi;
    Text toast;
    float toastT;
    const float HudH = 60f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I == null) new GameObject("GameFlow").AddComponent<GameFlow>();
    }

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        Audio = gameObject.AddComponent<AudioSource>();
        SetupCamera();
        SetupEventSystem();
        SetupCanvas();
        Screen.fullScreen = Prefs.Fullscreen;
    }

    void Start() { Go(new SplashScreen()); }

    void SetupCamera()
    {
        Cam = Camera.main;
        if (Cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            Cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        Cam.orthographic = true;
        Cam.orthographicSize = 5f;
        Cam.clearFlags = CameraClearFlags.SolidColor;
        Cam.backgroundColor = UI.Bg;
        Cam.transform.position = new Vector3(0, 0, -10);
    }

    void SetupEventSystem()
    {
        if (EventSystem.current != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var m = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        m.AssignDefaultActions();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    void SetupCanvas()
    {
        var cgo = new GameObject("UI Canvas");
        cgo.transform.SetParent(transform, false);
        var cv = cgo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 10;
        var sc = cgo.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1280, 720);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        sc.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();

        ScreenLayer = UI.Stretch(cgo.transform, "Screens");
        hud = new Hud(cgo.transform);

        var tr = UI.Rect(cgo.transform, 340, 70, 600, 40, "Toast");
        var bg = tr.gameObject.AddComponent<Image>();
        bg.color = UI.A(UI.Ink, 0.94f);
        UI.Round(bg, 14);
        bg.raycastTarget = false;
        toast = UI.Label(tr, 0, 0, 600, 40, "", 22, true, TextAnchor.MiddleCenter, UI.Paper);
        tr.gameObject.SetActive(false);
    }

    public void Toast(string s)
    {
        toast.text = s;
        toast.transform.parent.gameObject.SetActive(true);
        toastT = 1.8f;
    }

    public void Go(GameScreen s)
    {
        if (cur != null) cur.Dispose();
        cur = s;
        Paused = false;
        if (pauseUi != null) pauseUi.SetActive(false);
        Cam.transform.position = new Vector3(0, 0, -10);
        Cam.rect = s.ShowHud ? new Rect(0, 0, 1, (720f - HudH) / 720f) : new Rect(0, 0, 1, 1);
        hud.SetVisible(s.ShowHud);
        s.Enter(this);
    }

    public void TogglePause()
    {
        if (pauseUi == null)
        {
            var root = UI.Stretch(ScreenLayer.parent, "Pause");
            root.gameObject.AddComponent<Image>().color = UI.A(UI.Ink, 0.6f);
            UI.Panel(root, 400, 190, 480, 340, UI.Paper, true);
            UI.Label(root, 400, 210, 480, 50, "Пауза", 34, true, TextAnchor.MiddleCenter);
            UI.Panel(root, 600, 264, 80, 6, UI.Accent);
            UI.Btn(root, 460, 290, 360, 70, "Продолжить", () => TogglePause(), true, 26);
            UI.Btn(root, 460, 390, 360, 70, "В главное меню", () => { Nav.Menu(); }, false, 26);
            pauseUi = root.gameObject;
            pauseUi.SetActive(false);
        }
        Paused = !Paused;
        pauseUi.SetActive(Paused);
    }

    // Тестовый пропуск дня (F9): после 9-го дня сразу начинаются экзамены
    void SkipDay()
    {
        Game.Points = Balance.PerfectScore;
        Game.EndDay();
        Game.BeginDay();
        Nav.StartDay();
        Toast("День пропущен");
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (cur != null && cur.ShowHud && Inp.EscDown) TogglePause();
        if (Balance.DebugSkipDay && Inp.SkipDayDown && cur != null && cur.ShowHud && !Game.ExamMode) SkipDay();
        if (!Paused && cur != null) cur.Tick(dt);
        hud.Refresh();
        if (toastT > 0f)
        {
            toastT -= dt;
            if (toastT <= 0f) toast.transform.parent.gameObject.SetActive(false);
        }
    }
}

// ----------------------------------------------------------------------------
//  Шапка с очками, шкалами и временем (как в макете)
// ----------------------------------------------------------------------------
public class Hud
{
    GameObject root;
    Text day, pts, clock;
    BarRef hun, slp;

    public Hud(Transform parent)
    {
        var rt = UI.Rect(parent, 0, 0, 1280, 60, "HUD");
        root = rt.gameObject;
        root.AddComponent<Image>().color = UI.Ink;
        UI.Flat(rt, 0, 57, 1280, 3, UI.Accent);
        day = UI.Label(rt, 20, 0, 170, 57, "", 24, true, TextAnchor.MiddleLeft, UI.Paper);
        pts = UI.Label(rt, 200, 0, 190, 57, "", 24, false, TextAnchor.MiddleLeft, UI.HintText);
        UI.Label(rt, 400, 0, 90, 57, "Голод", 22, false, TextAnchor.MiddleLeft, UI.Paper);
        hun = UI.Bar(rt, 485, 19, 150, 20, 0, UI.HungerCol, UI.HudTrack);
        UI.Label(rt, 670, 0, 140, 57, "Сонливость", 22, false, TextAnchor.MiddleLeft, UI.Paper);
        slp = UI.Bar(rt, 815, 19, 150, 20, 0, UI.SleepCol, UI.HudTrack);
        clock = UI.Label(rt, 1000, 0, 170, 57, "", 26, true, TextAnchor.MiddleRight, UI.Accent);
        UI.Btn(rt, 1190, 8, 70, 40, "II", () => GameFlow.I.TogglePause(), false, 22);
    }

    public void SetVisible(bool v) { root.SetActive(v); }

    public void Refresh()
    {
        if (!root.activeSelf) return;
        day.text = Game.ExamMode ? "Экзамены" : "День " + Game.S.day + "/" + Balance.TotalDays;
        pts.text = Game.ExamMode ? "" : "Очки: " + Game.Points + "/" + Balance.PerfectScore;
        hun.Set(Game.Hunger / 100f);
        slp.Set(Game.Sleepiness / 100f);
        clock.text = Game.Clock;
    }
}

// ----------------------------------------------------------------------------
//  Базовый класс экрана. Каждый экран макета = один класс-наследник.
//  Build() — собрать интерфейс/объекты, Tick() — каждый кадр.
//  Всё созданное внутри ui и world удаляется автоматически при смене экрана.
// ----------------------------------------------------------------------------
public abstract class GameScreen
{
    protected GameFlow flow;
    protected GameObject ui;       // корень интерфейса экрана
    protected GameObject world;    // корень игрового мира экрана

    public virtual bool ShowHud { get { return true; } }

    public void Enter(GameFlow f)
    {
        flow = f;
        ui = UI.Stretch(f.ScreenLayer, GetType().Name).gameObject;
        world = new GameObject("World: " + GetType().Name);
        Build();
    }

    public void Dispose()
    {
        if (ui != null) Object.Destroy(ui);
        if (world != null) Object.Destroy(world);
        OnDispose();
    }

    protected abstract void Build();
    public virtual void Tick(float dt) { }
    protected virtual void OnDispose() { }

    protected Transform R { get { return ui.transform; } }

    protected void Backdrop(Color c)
    {
        UI.Flat(ui.transform, 0, 0, 1280, 720, c);
        UI.Decor(ui.transform);
    }
}

// ----------------------------------------------------------------------------
//  Навигация: куда идти дальше (стрелки из макета)
// ----------------------------------------------------------------------------
public static class Nav
{
    static void Go(GameScreen s) { GameFlow.I.Go(s); }

    public static void Menu() { Game.ExamMode = false; Go(new MenuScreen()); }

    // Новая игра начинается с выбора персонажа
    public static void NewGame() { Game.ExamMode = false; Go(new CharacterScreen()); }

    public static void StartDay()
    {
        if (Game.S.day >= Balance.TotalDays) StartExam();
        else Go(new ScheduleScreen());
    }

    public static void StartExam()
    {
        Game.ExamMode = true;
        Game.Clock = "10:00";
        Go(new ExamScreen(ExamRun.New()));
    }

    // Показать текущий пункт расписания (пара / физкультура / буфет)
    public static void ToItem()
    {
        var it = Game.Schedule[Game.ItemIndex];
        Game.Clock = it.Time;
        if (it.kind == ItemKind.Lesson) Go(new LessonScreen(new LessonState(it)));
        else if (it.kind == ItemKind.PE) Go(new PEScreen(new PEState()));
        else Go(new BuffetScreen());
    }

    // Пункт закончился: идём по лабиринту к следующему или домой
    public static void AfterItem()
    {
        Game.ItemIndex++;
        if (Game.ItemIndex >= Game.Schedule.Count) { Game.Clock = "19:00"; Go(new EveningScreen()); }
        else Go(new MazeScreen(Game.Schedule[Game.ItemIndex]));
    }

    // Лабиринт пройден: 0-2 случайных события с одногруппниками, затем пара
    public static void AfterMaze()
    {
        int n = Random.Range(0, 3);
        if (n == 0) ToItem();
        else Go(new ClassmateScreen(n, 1));
    }
}

// ----------------------------------------------------------------------------
//  Окно вопроса с вариантами ответа (пары и экзамен)
// ----------------------------------------------------------------------------
public static class QuizPanel
{
    // onAnswer(верно?, пояснение или null)
    public static void Build(Transform parent, float x, float y, float w, float h, Question q,
                             bool useFatigue, System.Action<bool, string> onAnswer)
    {
        UI.Panel(parent, x, y, w, h, UI.Paper, true);
        UI.Label(parent, x + 20, y + 14, w - 40, 170, q.text, 24, false);

        int n = q.options.Length;
        var imgs = new Image[n];
        bool answered = false;
        float bh = 54f, gap = 10f;
        float by = y + h - 20 - n * (bh + gap);
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            string letter = n == 2 ? "" : ((char)('A' + i)) + ") ";
            var b = UI.Btn(parent, x + 20, by + i * (bh + gap), w - 40, bh, letter + q.options[i], null, false, 22);
            imgs[i] = (Image)b.targetGraphic;
            b.onClick.AddListener(() =>
            {
                if (answered) return;
                answered = true;
                bool ok = idx == q.correct;
                string note = null;
                if (ok && useFatigue && Random.value < Game.MistakeChance)
                {
                    ok = false;
                    note = "Голод и сонливость сбили тебя с мысли — ответ засчитан как неверный.";
                }
                imgs[q.correct].color = UI.Good;
                if (!ok && idx != q.correct) imgs[idx].color = UI.Bad;
                if (!ok && idx == q.correct) imgs[idx].color = UI.Bad;
                onAnswer(ok, note);
            });
        }
    }
}
