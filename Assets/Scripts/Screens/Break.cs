using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// Экран 9 — Перемена: лабиринт, надо найти нужный кабинет
public class MazeScreen : GameScreen
{
    readonly ScheduleItem target;
    const int CW = 12, CH = 6;           // размер лабиринта в клетках
    const float T = 0.66f;               // размер плитки в мире
    bool[,] wall;
    int W, H;
    readonly List<Rect> solids = new List<Rect>();
    Vector2 pos, vel;
    readonly Vector2 size = new Vector2(0.42f, 0.42f);
    Rect goal;
    SpriteRenderer playerSr;
    float timeLeft;
    Text timer;
    bool late, done;
    Vector2 origin;

    public MazeScreen(ScheduleItem t) { target = t; }

    Vector2 TilePos(int x, int y) { return origin + new Vector2(x * T, y * T); }

    protected override void Build()
    {
        // перед обедом пара кончается в 12:30, перед парой перемена 10 минут
        Game.Clock = Game.Fmt(target.kind == ItemKind.Lunch ? target.minutes : target.minutes - 10);
        timeLeft = Balance.MazeTime;
        W = 2 * CW + 1; H = 2 * CH + 1;
        origin = new Vector2(1.6f - W * T / 2f + T / 2f, -H * T / 2f + T / 2f - 0.2f);
        Generate();

        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
                if (wall[x, y])
                {
                    var r = new Rect(TilePos(x, y).x - T / 2f, TilePos(x, y).y - T / 2f, T, T);
                    solids.Add(r);
                    Gfx.Spr(world.transform, TilePos(x, y), Art.MazeWall(), 0, T);
                }
                else Gfx.Spr(world.transform, TilePos(x, y), Art.MazeFloor((x + y) % 2), -5, T);

        // старт — левый нижний угол, цель — самая дальняя клетка
        var goalTile = Farthest();
        Vector2 gp = TilePos(goalTile.x, goalTile.y);
        goal = new Rect(gp.x - T / 2f, gp.y - T / 2f, T, T);
        Gfx.Spr(world.transform, gp, Art.MazeGoal(), 1, T);
        pos = TilePos(1, 1);
        playerSr = Gfx.Spr(world.transform, pos, Art.PlayerTop(), 5, size.x);

        // информационная панель
        UI.Panel(R, 10, 72, 190, 190, UI.Paper, true);
        UI.Label(R, 18, 78, 176, 180,
            "Перемена\nНайди\n" + target.room + "\n\nВовремя: +" + Balance.OnTimePoints + "\nОпоздание: " + Balance.LateFine, 20, false);
        timer = UI.Label(R, 18, 232, 176, 26, "", 20, true);
    }

    void Generate()
    {
        wall = new bool[W, H];
        for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) wall[x, y] = true;
        var stack = new Stack<Vector2Int>();
        var start = new Vector2Int(1, 1);
        wall[1, 1] = false; stack.Push(start);
        Vector2Int[] dirs = { new Vector2Int(2, 0), new Vector2Int(-2, 0), new Vector2Int(0, 2), new Vector2Int(0, -2) };
        while (stack.Count > 0)
        {
            var c = stack.Peek();
            var opts = new List<Vector2Int>();
            foreach (var d in dirs)
            {
                int nx = c.x + d.x, ny = c.y + d.y;
                if (nx > 0 && ny > 0 && nx < W - 1 && ny < H - 1 && wall[nx, ny]) opts.Add(d);
            }
            if (opts.Count == 0) { stack.Pop(); continue; }
            var pick = Util.Pick(opts);
            wall[c.x + pick.x / 2, c.y + pick.y / 2] = false;
            wall[c.x + pick.x, c.y + pick.y] = false;
            stack.Push(new Vector2Int(c.x + pick.x, c.y + pick.y));
        }
        // немного лишних проходов, чтобы были петли
        for (int i = 0; i < 14; i++)
        {
            int x = Random.Range(1, W - 1), y = Random.Range(1, H - 1);
            bool between = (x % 2 == 1 && y % 2 == 0) || (x % 2 == 0 && y % 2 == 1);
            if (between) wall[x, y] = false;
        }
    }

    Vector2Int Farthest()
    {
        var dist = new int[W, H];
        for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) dist[x, y] = -1;
        var q = new Queue<Vector2Int>();
        q.Enqueue(new Vector2Int(1, 1)); dist[1, 1] = 0;
        var best = new Vector2Int(1, 1);
        Vector2Int[] dirs = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            if (dist[c.x, c.y] > dist[best.x, best.y]) best = c;
            foreach (var d in dirs)
            {
                int nx = c.x + d.x, ny = c.y + d.y;
                if (nx < 0 || ny < 0 || nx >= W || ny >= H || wall[nx, ny] || dist[nx, ny] >= 0) continue;
                dist[nx, ny] = dist[c.x, c.y] + 1;
                q.Enqueue(new Vector2Int(nx, ny));
            }
        }
        return best;
    }

    public override void Tick(float dt)
    {
        if (done) return;
        timeLeft -= dt;
        if (timeLeft < 0f) { late = true; timer.text = "ОПОЗДАНИЕ!"; timer.color = UI.Danger; }
        else timer.text = "Осталось: " + Util.Mmss(timeLeft);

        float sp = 5.5f;
        vel = new Vector2(((Inp.Right ? 1 : 0) - (Inp.Left ? 1 : 0)) * sp, ((Inp.Up ? 1 : 0) - (Inp.Down ? 1 : 0)) * sp);
        if (vel.sqrMagnitude > 0.01f) playerSr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90f);
        Phys.Move(ref pos, ref vel, size, solids, dt);
        playerSr.transform.localPosition = pos;

        if (goal.Contains(pos))
        {
            done = true;
            Game.Stat(3, 1);
            if (target.kind != ItemKind.Lunch) Game.Arrive(late);
            Nav.AfterMaze();
        }
    }
}

// Экран 11 — Одногруппники (случайное событие на перемене)
public class ClassmateScreen : GameScreen
{
    readonly int total, index;
    static readonly string[] Lines = {
        "«Слушай, помоги с конспектом — я не успел переписать!»",
        "«Ты не знаешь, что задали на завтра?»",
        "«Можешь объяснить мне эту тему? Я совсем не понял.»",
        "«Одолжи ручку, у меня закончилась!»",
        "«Помоги донести проектор в кабинет, пожалуйста.»",
        "«Подскажи, как пройти в отделение?»",
    };

    readonly bool girl = Random.value < 0.5f;   // одногруппник или одногруппница
    string Mate(string he, string she) { return girl ? she : he; }

    public ClassmateScreen(int total, int index) { this.total = total; this.index = index; }

    protected override void Build()
    {
        Backdrop(UI.Bg);
        UI.Label(R, 12, 70, 900, 34, "Перемена · событие " + index + " из " + total, 24, true);
        UI.Pic(R, 12, 110, 1256, 260, Art.Hallway());
        UI.Pic(R, 373, 160, 107, 160, Art.MateSide(girl));            // одногруппник / одногруппница
        UI.Pic(R, 800, 160, 107, 160, Art.PlayerSide(0), true);       // ты
        UI.Panel(R, 12, 390, 1256, 120, UI.Paper, true);
        UI.Label(R, 32, 398, 1200, 30, Mate("Одногруппник:", "Одногруппница:"), 22, true);
        string line = Util.Pick(Lines);
        if (girl) line = line.Replace("не успел ", "не успела ").Replace("не понял.", "не поняла.");
        UI.Label(R, 32, 430, 1200, 40, line, 26);
        UI.Label(R, 32, 475, 1200, 30, Mate("Помощь одногруппнику: +", "Помощь одногруппнице: +") + Balance.HelpPoints + " очков", 18, false, TextAnchor.UpperLeft, UI.Mid);

        UI.Btn(R, 12, 540, 410, 70, "Помочь  (+" + Balance.HelpPoints + ")", Help, true, 24);
        UI.Btn(R, 435, 540, 410, 70, "Попросить помощь", Ask, false, 24);
        UI.Btn(R, 858, 540, 410, 70, "Отказать грубо (" + Balance.RudeFine + ")", Rude, false, 24);
    }

    void Help()
    {
        // чем сонливее, тем меньше шанс, что получится помочь
        if (Random.value < 1f - Game.Sleepiness / 200f)
        {
            Game.Add("Помощь одногруппникам", Balance.HelpPoints);
            Done(Game.G("Ты помог!", "Ты помогла!"), Mate("Одногруппник благодарит тебя.", "Одногруппница благодарит тебя."));
        }
        else Done("Не получилось", Game.G("Ты слишком сонный и не смог помочь.", "Ты слишком сонная и не смогла помочь."));
    }

    void Ask()
    {
        if (Random.value < 0.5f)
        {
            Game.Add("Помощь одногруппникам", 5);
            Done("Тебе помогли", Mate("Одногруппник поделился конспектом.", "Одногруппница поделилась конспектом."));
        }
        else Done("Не вышло", "Сейчас никто не может помочь.");
    }

    void Rude()
    {
        Game.Add("Штраф: грубость", Balance.RudeFine);
        Done("Грубо!", Mate("Одногруппник обиделся.", "Одногруппница обиделась."));
    }

    void Done(string title, string body)
    {
        UI.Modal(R, title, body, "Дальше", () =>
        {
            if (index < total) GameFlow.I.Go(new ClassmateScreen(total, index + 1));
            else Nav.ToItem();
        });
    }
}

// Экран 10 — Буфет
public class BuffetScreen : GameScreen
{
    static readonly string[] Names = { "Пирожок", "Салат", "Суп", "Чай" };
    static readonly int[] Hun = { 20, 15, 25, 5 };      // насколько снижает голод
    static readonly int[] Slp = { 5, -5, 10, -10 };     // изменение сонливости
    readonly bool[] sel = new bool[4];
    readonly Button[] cardBtns = new Button[4];
    Text verdict, hunTxt, slpTxt;
    Button eatBtn;
    BarRef hb, sb;

    protected override void Build()
    {
        Backdrop(UI.Bg);
        UI.Label(R, 24, 70, 600, 40, "Буфет · выбери еду", 28, true);
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            float x = 24 + (i % 2) * 400, y = 118 + (i / 2) * 270;
            UI.Panel(R, x, y, 380, 250, UI.Paper, true);
            UI.Placeholder(R, x + 16, y + 16, 120, 120, "");
            UI.Pic(R, x + 16, y + 16, 120, 120, Art.Food(i));
            UI.Label(R, x + 150, y + 20, 220, 40, Names[i], 28, true);
            UI.Label(R, x + 150, y + 66, 220, 30, "Голод -" + Hun[i], 22);
            UI.Label(R, x + 150, y + 96, 220, 30, "Сонл. " + (Slp[i] > 0 ? "+" : "") + Slp[i], 22);
            cardBtns[i] = UI.Btn(R, x + 16, y + 170, 348, 56, "Выбрать", () => { sel[idx] = !sel[idx]; Refresh(); }, false, 24);
        }

        UI.Panel(R, 840, 118, 416, 520, UI.Paper, true);
        UI.Label(R, 860, 128, 380, 40, "Ваш выбор", 26, true);
        UI.Label(R, 860, 180, 100, 30, "Голод", 22);
        hb = UI.Bar(R, 960, 186, 260, 20, Game.Hunger / 100f, UI.HungerCol);
        hunTxt = UI.Label(R, 860, 212, 380, 30, "", 20);
        UI.Label(R, 860, 260, 120, 30, "Сонл.", 22);
        sb = UI.Bar(R, 960, 266, 260, 20, Game.Sleepiness / 100f, UI.SleepCol);
        slpTxt = UI.Label(R, 860, 292, 380, 30, "", 20);
        UI.Label(R, 860, 345, 380, 30, "Предпросмотр после еды:", 20, false, TextAnchor.UpperLeft, UI.Mid);
        verdict = UI.Label(R, 860, 380, 380, 90, "", 24, true);
        eatBtn = UI.Btn(R, 860, 490, 376, 58, "Поесть", Eat, true, 24);
        UI.Btn(R, 860, 560, 376, 58, "Пропустить обед", Skip, false, 22);
        Refresh();
    }

    int Total() { int t = 0; for (int i = 0; i < 4; i++) if (sel[i]) t += Hun[i]; return t; }
    int SlpSum() { int t = 0; for (int i = 0; i < 4; i++) if (sel[i]) t += Slp[i]; return t; }

    void Refresh()
    {
        for (int i = 0; i < 4; i++) { UI.SetPrimary(cardBtns[i], sel[i]); UI.SetText(cardBtns[i], sel[i] ? "Выбрано" : "Выбрать"); }
        int tot = Total();
        float h = Game.Hunger, s = Game.Sleepiness;
        if (tot == 0) { verdict.text = "Ничего не выбрано"; UI.SetEnabled(eatBtn, false); }
        else if (tot < 15) { h -= 5; verdict.text = "Слишком мало: голод упадёт всего на 5"; UI.SetEnabled(eatBtn, true); }
        else if (tot > 45) { h -= tot; s += SlpSum() + 20; verdict.text = "Слишком много: сонливость +20"; UI.SetEnabled(eatBtn, true); }
        else { h -= tot; s += SlpSum() - 10; verdict.text = Game.G("Хорошо поел: +", "Хорошо поела: +") + Balance.BuffetGood + " очков"; UI.SetEnabled(eatBtn, true); }
        h = Mathf.Clamp(h, 0, 100); s = Mathf.Clamp(s, 0, 100);
        hunTxt.text = Mathf.RoundToInt(Game.Hunger) + " > " + Mathf.RoundToInt(h);
        slpTxt.text = Mathf.RoundToInt(Game.Sleepiness) + " > " + Mathf.RoundToInt(s);
        hb.Set(h / 100f); sb.Set(s / 100f);
    }

    void Eat()
    {
        int tot = Total();
        if (tot == 0) return;
        if (tot < 15) Game.Stat(-5, 0);
        else if (tot > 45) Game.Stat(-tot, SlpSum() + 20);
        else { Game.Stat(-tot, SlpSum() - 10); Game.Add("Буфет", Balance.BuffetGood); }
        Nav.AfterItem();
    }

    void Skip()
    {
        Game.Stat(10, 0);
        GameFlow.I.Toast("Обед пропущен: голод растёт, ошибаться станешь чаще");
        Nav.AfterItem();
    }
}
