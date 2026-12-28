using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class PEState
{
    public List<int> games = new List<int>();   // 0 бег, 1 мяч в кольцо, 2 подача
    public int index;
    public PEState()
    {
        var all = new List<int> { 0, 1, 2 };
        Util.Shuffle(all);
        games.Add(all[0]); games.Add(all[1]);   // за пару — 2 случайные мини-игры
    }
}

// Физкультура: центр управления мини-играми
public class PEScreen : GameScreen
{
    readonly PEState st;
    static readonly string[] Names = { "Бег по кругу", "Бросок мяча в кольцо", "Подача волейбольного мяча" };

    public PEScreen(PEState s) { st = s; }

    protected override void Build()
    {
        Backdrop(UI.Bg);
        UI.Label(R, 24, 70, 900, 40, "Физическая культура · спортзал", 28, true);
        UI.Pic(R, 24, 120, 560, 320, Art.Gym());
        UI.Label(R, 24, 460, 560, 150,
            "Мини-игр за пару: 2\nУспех: +" + Balance.MiniGamePoints + " очков, провал: " + Balance.PeFail, 20, false, TextAnchor.UpperLeft, UI.Sub);

        UI.Panel(R, 640, 120, 620, 500, UI.Paper, true);
        for (int i = 0; i < st.games.Count; i++)
        {
            string mark = i < st.index ? "[готово] " : (i == st.index ? "> " : "");
            UI.Label(R, 670, 150 + i * 50, 560, 40, mark + (i + 1) + ". " + Names[st.games[i]], 24, i == st.index);
        }

        if (st.index < st.games.Count)
            UI.Btn(R, 670, 400, 560, 70, "Начать мини-игру " + (st.index + 1) + "  >>", StartGame, true, 26);
        else
        {
            UI.Label(R, 670, 300, 560, 50, "Занятие окончено", 30, true, TextAnchor.MiddleCenter);
            UI.Btn(R, 670, 400, 560, 70, "Продолжить  >>", () => { Game.Stat(15, -5); Nav.AfterItem(); }, true, 26);
        }
    }

    void StartGame()
    {
        System.Action<bool> done = ok =>
        {
            Game.Add("Физическая культура", ok ? Balance.MiniGamePoints : Balance.PeFail);
            st.index++;
            GameFlow.I.Go(new PEScreen(st));
        };
        int g = st.games[st.index];
        if (g == 0) GameFlow.I.Go(new RunScreen(done));
        else if (g == 1) GameFlow.I.Go(new TimingScreen(done, false));
        else GameFlow.I.Go(new TimingScreen(done, true));
    }
}

// Базовый класс мини-игры: в конце показывает окно с результатом
public abstract class MiniGameScreen : GameScreen
{
    protected System.Action<bool> onDone;
    protected bool finished;

    protected void Finish(bool ok, string title, string body)
    {
        finished = true;
        UI.Modal(R, title, body, "Дальше", () => onDone(ok));
    }
}

// Бег по кругу: 7 кругов, не срезать и не останавливаться
public class RunScreen : MiniGameScreen
{
    readonly List<Rect> solids = new List<Rect>();
    readonly Rect[] cps = new Rect[4];
    Vector2 pos, vel;
    readonly Vector2 size = new Vector2(0.7f, 0.7f);
    SpriteRenderer playerSr;
    int laps, expected;
    float countdown = 3f, timeLeft, idle;
    Text info, big;
    float speed;

    public RunScreen(System.Action<bool> done) { onDone = done; }

    protected override void Build()
    {
        timeLeft = Balance.RunTimeLimit;
        speed = 9f * (1f - 0.3f * Game.Fatigue);
        var Wt = world.transform;
        Gfx.Spr(Wt, Vector2.zero, Art.RunTrack(), -5);   // стадион: дорожка, газон, забор, линия старта
        Rect inner = new Rect(-5, -2, 10, 4);
        solids.Add(inner);
        var walls = new Rect[] { new Rect(-9, 4, 18, 1), new Rect(-9, -5, 18, 1), new Rect(-9, -5, 1, 10), new Rect(8, -5, 1, 10) };
        foreach (var w in walls) solids.Add(w);
        // контрольные точки (против 'срезания'): по кругу против часовой
        cps[0] = new Rect(5, -0.5f, 3, 1);
        cps[1] = new Rect(-0.5f, 2, 1, 2);
        cps[2] = new Rect(-8, -0.5f, 3, 1);
        cps[3] = new Rect(-0.5f, -4, 1, 2);
        pos = new Vector2(1.5f, -3f);
        playerSr = Gfx.Spr(Wt, pos, Art.PlayerTop(), 5, size.x);

        info = UI.Label(R, 12, 66, 900, 34, "", 22, true);
        big = UI.Label(R, 340, 280, 600, 100, "", 80, true, TextAnchor.MiddleCenter, Color.white);
    }

    public override void Tick(float dt)
    {
        if (finished) return;
        if (countdown > 0f)
        {
            countdown -= dt;
            big.text = countdown > 0f ? Mathf.CeilToInt(countdown).ToString() : "СТАРТ!";
            info.text = "Бег по кругу · круги: 0/" + Balance.RunLaps;
            if (countdown <= 0f) big.text = "";
            return;
        }
        timeLeft -= dt;
        Vector2 dir = new Vector2((Inp.Right ? 1 : 0) - (Inp.Left ? 1 : 0), (Inp.Up ? 1 : 0) - (Inp.Down ? 1 : 0));
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        vel = dir * speed;
        if (dir.sqrMagnitude > 0.01f) playerSr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        Vector2 before = pos;
        Phys.Move(ref pos, ref vel, size, solids, Mathf.Min(dt, 0.033f));
        playerSr.transform.localPosition = pos;

        // остановка
        if ((pos - before).magnitude < speed * dt * 0.3f) idle += dt; else idle = 0f;

        // контрольные точки
        if (Phys.Overlap(pos, size, cps[expected]))
        {
            if (expected == 3) laps++;
            expected = (expected + 1) % 4;
        }
        info.text = "Бег по кругу · круги: " + laps + "/" + Balance.RunLaps + " · время: " + Util.Mmss(timeLeft);

        if (laps >= Balance.RunLaps) Finish(true, "Дистанция пройдена!", "Все " + Balance.RunLaps + " кругов позади.\n+" + Balance.MiniGamePoints + " очков");
        else if (idle > 1.2f) Finish(false, Game.G("Ты остановился!", "Ты остановилась!"), "Бежать надо без остановок.\n" + Balance.PeFail + " очков");
        else if (timeLeft <= 0f) Finish(false, "Время вышло", Game.G("Не успел", "Не успела") + " пробежать все круги.\n" + Balance.PeFail + " очков");
    }
}

// Бросок мяча в кольцо / подача волейбольного мяча — тайминг-игра: нажми, когда маркер в зелёной зоне
public class TimingScreen : MiniGameScreen
{
    readonly bool volley;
    int hits, attempts, maxAttempts;
    float zoneC, zoneW, markerSpeed, t;
    bool busy; float anim;
    bool hitNow;
    Image zone, marker, ball;
    Text info, result;
    const float MeterX = 240f, MeterW = 800f;
    Vector2 ballStart = new Vector2(200, 380), ballEnd = new Vector2(1000, 210);

    public TimingScreen(System.Action<bool> done, bool volley) { onDone = done; this.volley = volley; }

    protected override void Build()
    {
        maxAttempts = volley ? 18 : 16;
        markerSpeed = volley ? 1.5f : 1.2f;
        Backdrop(UI.Bg);
        UI.Label(R, 24, 70, 1000, 40, volley ? "Подача волейбольного мяча" : "Бросок мяча в кольцо", 28, true);
        info = UI.Label(R, 24, 110, 1200, 34, "", 22);
        UI.Pic(R, 140, 150, 1000, 270, Art.Court(volley));
        if (volley) UI.Pic(R, 470, 200, 340, 190, Art.Net());        // сетка посередине площадки
        else UI.Pic(R, 910, 150, 130, 170, Art.Hoop());              // кольцо с щитом
        ball = UI.Pic(R, ballStart.x, ballStart.y, 34, 34, Art.Ball(volley));

        UI.Panel(R, MeterX, 470, MeterW, 40, UI.Paper, true);
        zone = UI.Panel(R, MeterX, 470, 100, 40, UI.Zone);
        marker = UI.Panel(R, MeterX, 462, 10, 56, UI.Ink);
        result = UI.Label(R, 240, 525, 800, 36, "", 24, true, TextAnchor.MiddleCenter);
        UI.Btn(R, 520, 570, 240, 64, "БРОСОК (Space)", Throw, true, 24);
        NewZone();
        Refresh();
    }

    void NewZone()
    {
        float baseW = volley ? 0.14f : 0.2f;
        zoneW = baseW * (1f - 0.35f * Game.Fatigue);
        zoneC = Random.Range(zoneW, 1f - zoneW);
    }

    void Refresh()
    {
        info.text = "Попадания: " + hits + "/" + Balance.BallHitsNeeded + "   ·   попытки: " + attempts + "/" + maxAttempts;
    }

    void Throw()
    {
        if (busy || finished) return;
        busy = true; anim = 0f; attempts++;
        hitNow = Mathf.Abs(Mathf.PingPong(t * markerSpeed, 1f) - zoneC) <= zoneW / 2f;
        if (hitNow) hits++;
    }

    public override void Tick(float dt)
    {
        if (finished) return;
        if (!busy)
        {
            t += dt;
            if (volley) zoneC = Mathf.Clamp(zoneC + Mathf.Sin(t * 1.7f) * dt * 0.25f, zoneW, 1f - zoneW);
            if (Inp.JumpDown) Throw();
        }
        float m = Mathf.PingPong(t * markerSpeed, 1f);
        marker.rectTransform.anchoredPosition = new Vector2(MeterX + m * MeterW - 5f, -462f);
        zone.rectTransform.anchoredPosition = new Vector2(MeterX + (zoneC - zoneW / 2f) * MeterW, -470f);
        zone.rectTransform.sizeDelta = new Vector2(zoneW * MeterW, 40f);

        if (busy)
        {
            anim += dt / 0.5f;
            float k = Mathf.Clamp01(anim);
            // подача: удачная летит через сетку на пол, неудачная — в сетку
            Vector2 end = !volley ? (hitNow ? ballEnd : ballEnd + new Vector2(70, 120))
                                  : (hitNow ? new Vector2(1000, 350) : new Vector2(455, 260));
            float arc = !volley ? 140f : (hitNow ? 220f : 90f);
            Vector2 p = Vector2.Lerp(ballStart, end, k);
            p.y -= Mathf.Sin(k * Mathf.PI) * arc;
            ball.rectTransform.anchoredPosition = new Vector2(p.x, -p.y);
            if (anim >= 1f)
            {
                busy = false;
                Refresh();
                result.text = hitNow ? Game.G("Попал!", "Попала!") : "Мимо!";
                ball.rectTransform.anchoredPosition = new Vector2(ballStart.x, -ballStart.y);
                Sfx.Play(hitNow ? Sfx.Good : Sfx.Bad);
                NewZone();
                if (hits >= Balance.BallHitsNeeded) Finish(true, "Отлично!", "Нужное число попаданий набрано.\n+" + Balance.MiniGamePoints + " очков");
                else if (attempts >= maxAttempts) Finish(false, "Не получилось", "Попытки закончились.\n" + Balance.PeFail + " очков");
            }
        }
    }
}
