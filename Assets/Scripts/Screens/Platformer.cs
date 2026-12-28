using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// Общая часть платформера: игрок-квадрат, прыжки, камера. Наследники: Общага и Дорога.
public abstract class PlatformerScreen : GameScreen
{
    protected List<Rect> solids = new List<Rect>();
    protected Vector2 pos = new Vector2(1.5f, 1f);
    protected Vector2 vel;
    protected Vector2 size = new Vector2(0.8f, 1.2f);
    protected bool grounded;
    protected float levelW = 30f;
    protected Transform W { get { return world.transform; } }
    SpriteRenderer playerSr;
    float animT;

    const float Speed = 7.5f, JumpV = 13.5f, Gravity = 34f;

    protected void Setup(Color sky)
    {
        Gfx.Box(W, new Vector2(levelW / 2f, 4f), new Vector2(levelW + 60f, 16f), sky, -20);
        playerSr = Gfx.Spr(W, pos, Art.PlayerSide(0), 10);
        // невидимые стены по краям уровня
        solids.Add(new Rect(-3f, -6f, 3f, 40f));
        solids.Add(new Rect(levelW, -6f, 3f, 40f));
    }

    protected void AddBlock(float cx, float bottom, float w, float h, Color c, int order = 0)
    {
        var r = new Rect(cx - w / 2f, bottom, w, h);
        solids.Add(r);
        Gfx.Box(W, r, c, order);
    }

    // платформа: верхняя поверхность на высоте top
    protected void AddPlatform(float cx, float top, float w, Color c)
    {
        AddBlock(cx, top - 0.4f, w, 0.4f, c, 1);
    }

    // Невидимая коллизия пола (рисунок пола делает сам экран)
    protected void AddGroundSolid()
    {
        solids.Add(new Rect(levelW / 2f - (levelW + 20f) / 2f, -5f, levelW + 20f, 5f));
    }

    protected void AddGround(Color c)
    {
        AddBlock(levelW / 2f, -5f, levelW + 20f, 5f, c, 0);
    }

    public override void Tick(float dt)
    {
        dt = Mathf.Min(dt, 0.033f);
        float dir = (Inp.Right ? 1f : 0f) - (Inp.Left ? 1f : 0f);
        vel.x = dir * Speed;
        vel.y = Mathf.Max(vel.y - Gravity * dt, -25f);
        if (grounded && Inp.JumpDown) vel.y = JumpV;
        grounded = Phys.Move(ref pos, ref vel, size, solids, dt);
        playerSr.transform.localPosition = pos;

        // анимация персонажа: стоит / шаги / прыжок, смотрит туда, куда идёт
        if (dir > 0.1f) playerSr.flipX = false; else if (dir < -0.1f) playerSr.flipX = true;
        animT += dt;
        int frame = !grounded ? 3 : (Mathf.Abs(dir) > 0.1f ? 1 + ((int)(animT * 9f) % 2) : 0);
        playerSr.sprite = Art.PlayerSide(frame);

        var cam = flow.Cam;
        float halfW = cam.orthographicSize * cam.aspect;
        float cx = Mathf.Clamp(pos.x, halfW, Mathf.Max(halfW, levelW - halfW));
        cam.transform.position = new Vector3(cx, 3.6f, -10f);

        OnTick(dt);
    }

    protected abstract void OnTick(float dt);

    protected void MovePlayerTo(Vector2 p) { pos = p; playerSr.transform.localPosition = pos; }
    protected bool TouchesPlayer(Rect r) { return Phys.Overlap(pos, size, r); }
}

// Экран 5 — Общага (утро): собрать конспекты
public class DormScreen : PlatformerScreen
{
    class Note { public Vector2 p; public SpriteRenderer sr; public bool taken; }
    readonly List<Note> notes = new List<Note>();
    float timeLeft;
    Text title, timer;
    Rect door;

    protected override void Build()
    {
        Game.Clock = "08:40";
        Game.NotesCollected = 0;
        timeLeft = Balance.DormTime;
        levelW = 30f;
        Setup(new Color(0.96f, 0.95f, 0.9f));
        Color floor = new Color(0.55f, 0.5f, 0.45f), furn = new Color(0.42f, 0.32f, 0.25f);
        AddGroundSolid();
        Gfx.Tile(W, new Vector2(levelW / 2f, -2.5f), new Vector2(levelW + 20f, 5f), Art.DormFloor(), 0);
        Gfx.Tile(W, new Vector2(levelW / 2f, 4.5f), new Vector2(levelW + 60f, 9f), Art.Wallpaper(), -19);
        Gfx.Box(W, new Vector2(levelW / 2f, 0.18f), new Vector2(levelW + 60f, 0.36f), new Color(0.93f, 0.86f, 0.72f), -18);   // плинтус
        foreach (var wx in new float[] { 3.5f, 12f, 21f, 26.5f }) Gfx.Spr(W, new Vector2(wx, 5.9f), Art.Window(), -17);
        Gfx.Spr(W, new Vector2(7.5f, 5.6f), Art.Poster(0), -17);
        Gfx.Spr(W, new Vector2(16.5f, 5.7f), Art.Poster(1), -17);
        Gfx.Spr(W, new Vector2(23.5f, 6.4f), Art.Clock(), -17);

        // мебель-платформы
        var spots = new List<Vector2>();
        float[] floorX = { 2.5f, 7f, 12f, 16.5f, 20.5f };
        foreach (var x in floorX) spots.Add(new Vector2(x, 0.5f));
        Plat(0, 5f, 1.0f, 3.5f, spots);           // кровать
        Plat(1, 9.5f, 2.6f, 3f, spots);           // полка
        Plat(2, 14f, 1.2f, 4f, spots);            // стол
        Plat(3, 18.5f, 3.0f, 3f, spots);          // верхняя полка
        Plat(4, 22.5f, 1.6f, 3f, spots);          // тумба
        Plat(5, 26f, 2.4f, 3f, spots);            // шкаф

        // конспекты в случайных местах
        Util.Shuffle(spots);
        for (int i = 0; i < Game.NotesTotal; i++)
        {
            var n = new Note { p = spots[i] };
            n.sr = Gfx.Spr(W, n.p, Art.Note(), 5);
            notes.Add(n);
        }

        // дверь-выход
        door = new Rect(28.2f, 0f, 1.4f, 2.4f);
        Gfx.Spr(W, door.center, Art.Door(), 2);
        Gfx.Label(W, new Vector2(28.9f, 2.9f), "Выход", 34);

        // интерфейс
        title = UI.Label(R, 12, 66, 800, 34, "", 22, true);
        UI.Panel(R, 960, 70, 300, 76, UI.Paper, true);
        UI.Label(R, 960, 74, 300, 34, "Опаздываешь!", 24, true, TextAnchor.MiddleCenter);
        timer = UI.Label(R, 960, 108, 300, 30, "", 22, false, TextAnchor.MiddleCenter);
    }

    // kind: 0 кровать, 1 полка, 2 стол, 3 верхняя полка, 4 тумба, 5 шкаф (см. Art.Furniture)
    void Plat(int kind, float cx, float top, float w, List<Vector2> spots)
    {
        solids.Add(new Rect(cx - w / 2f, top - 0.4f, w, 0.4f));
        Gfx.Spr(W, new Vector2(cx, (top + 0.55f) / 2f), Art.Furniture(kind, w, top), 1);
        spots.Add(new Vector2(cx, top + 0.4f));
    }

    protected override void OnTick(float dt)
    {
        timeLeft -= dt;
        timer.text = "до выхода: " + Util.Mmss(timeLeft);
        title.text = "Общежитие · Собери конспекты: " + Game.NotesCollected + "/" + Game.NotesTotal + "   (+" + Balance.NotePoints + " за каждый)";

        foreach (var n in notes)
        {
            if (n.taken) continue;
            n.sr.transform.localPosition = n.p + new Vector2(0, Mathf.Sin(Time.time * 4f + n.p.x) * 0.08f);
            if (Inp.EDown && Vector2.Distance(pos, n.p) < 1.3f)
            {
                n.taken = true; n.sr.gameObject.SetActive(false);
                Game.NotesCollected++;
                Game.Add("Конспекты", Balance.NotePoints);
            }
        }

        if (Inp.EDown && TouchesPlayer(door)) { Leave(); return; }
        if (timeLeft <= 0f) { GameFlow.I.Toast("Время вышло — пора бежать в колледж!"); Leave(); }
    }

    void Leave() { Game.Stat(0, 0); GameFlow.I.Go(new RoadScreen()); }
}

// Экран 6 — Дорога в колледж: препятствия
public class RoadScreen : PlatformerScreen
{
    class Hazard { public Rect r; public Transform t; public bool moves; public float x0, range, spd, ph, w, h; }
    readonly List<Hazard> hazards = new List<Hazard>();
    float timeLeft, invuln, time;
    Text title, notice;
    BarRef progress;

    protected override void Build()
    {
        Game.Clock = "08:55";
        timeLeft = Balance.RoadTime;
        levelW = 72f;
        Setup(new Color(0.85f, 0.92f, 0.98f));
        AddGroundSolid();
        Gfx.Tile(W, new Vector2(levelW / 2f, -2.5f), new Vector2(levelW + 20f, 5f), Art.RoadGround(), 0);
        Gfx.Stretch(W, new Vector2(levelW / 2f, 4f), new Vector2(levelW + 60f, 16f), Art.SkyGrad(), -19);
        for (float cxp = 4f; cxp < levelW; cxp += Random.Range(9f, 15f))
            Gfx.Spr(W, new Vector2(cxp, Random.Range(6.2f, 8f)), Art.Cloud(), -15, Random.Range(0.9f, 1.5f));

        // фон: дома
        for (float x = 0; x < levelW; x += Random.Range(3f, 6f))
        {
            int hv = Random.Range(0, 6);
            Gfx.Spr(W, new Vector2(x, Art.HouseSize(hv).y / 2f), Art.House(hv), -10);
        }

        // колледж в конце
        Gfx.Spr(W, new Vector2(levelW - 3.7f, 2.5f), Art.College(), -5);
        Gfx.Label(W, new Vector2(levelW - 3.45f, 2.21f), Art.CollegeSign, 18, Color.white, -4);

        // препятствия
        float x2 = 10f;
        while (x2 < levelW - 8f)
        {
            var h = new Hazard();
            int type = Random.Range(0, 6);
            Sprite sp;
            if (type == 0) { h.w = 1.8f; h.h = 0.15f; sp = Art.Puddle(); }                      // лужа
            else if (type == 1) { h.w = 1.6f; h.h = 0.9f; sp = Art.Bench(); }                   // скамейка
            else if (type == 2) { h.w = 0.9f; h.h = 1.1f; sp = Art.Bin(); }                     // урна
            else if (type == 3) { h.w = 1.4f; h.h = 0.8f; sp = Art.Bike(); h.moves = true; }    // велосипед
            else if (type == 4) { h.w = 1.0f; h.h = 0.7f; sp = Art.Stone(); }                   // камень
            else { h.w = 1.8f; h.h = 0.4f; sp = Art.Stick(); }                                  // бревно / палка
            h.x0 = x2; h.range = 3f; h.spd = 2.2f; h.ph = Random.value * 6f;
            h.r = new Rect(x2 - h.w / 2f, 0f, h.w, h.h);
            h.t = Gfx.Spr(W, h.r.center, sp, 4).transform;
            if (type == 0) h.t.localPosition = new Vector3(x2, -0.1f, 0f);   // лужа лежит на тротуаре
            hazards.Add(h);
            x2 += Random.Range(6f, 9f);
        }

        title = UI.Label(R, 12, 66, 800, 34, "", 22, true);
        UI.Panel(R, 960, 70, 300, 44, UI.Paper, true);
        UI.Label(R, 960, 77, 300, 30, "Опоздание: " + Balance.LateFine + " очков", 20, false, TextAnchor.MiddleCenter);
        notice = UI.Label(R, 340, 120, 600, 40, "", 26, true, TextAnchor.MiddleCenter, UI.Danger);
        UI.Label(R, 20, 620, 100, 26, "Путь", 18);
        progress = UI.Bar(R, 20, 646, 1240, 14, 0, UI.Accent);
    }

    protected override void OnTick(float dt)
    {
        time += dt;
        timeLeft -= dt;
        invuln -= dt;
        title.text = timeLeft >= 0f ? "Дорога в колледж · до начала пары: " + Util.Mmss(timeLeft) : "Дорога в колледж · ТЫ ОПАЗДЫВАЕШЬ!";
        progress.Set(pos.x / levelW);
        if (invuln <= 0f) notice.text = "";

        foreach (var h in hazards)
        {
            if (h.moves)
            {
                float x = h.x0 + Mathf.Sin(time * h.spd + h.ph) * h.range;
                h.r = new Rect(x - h.w / 2f, 0f, h.w, h.h);
                h.t.localPosition = h.r.center;
                h.t.localScale = new Vector3(Mathf.Cos(time * h.spd + h.ph) >= 0f ? 1f : -1f, 1f, 1f);   // велосипед едет лицом по ходу
            }
            if (invuln <= 0f && TouchesPlayer(h.r))
            {
                timeLeft -= Balance.RoadHitPenalty;
                invuln = 1f;
                notice.text = "Врезался! -" + Balance.RoadHitPenalty + " сек";
                Sfx.Play(Sfx.Bad);
                MovePlayerTo(new Vector2(Mathf.Max(1f, pos.x - 2f), 1f));
                vel = Vector2.zero;
                break;
            }
        }

        if (pos.x >= levelW - 3f)
        {
            Game.Stat(2, 1);
            Game.Arrive(timeLeft < 0f);
            Nav.ToItem();
        }
    }
}
