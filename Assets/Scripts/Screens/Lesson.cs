using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class LessonState
{
    public ScheduleItem item;
    public List<Question> qs;
    public int done;
    public bool read;
    public int gained;

    public LessonState(ScheduleItem it)
    {
        item = it;
        qs = Content.Pick(it.title, Random.Range(2, 4));   // 2-3 задания за пару
    }
}

// Экран 7 — Учёба (пара)
public class LessonScreen : GameScreen
{
    readonly LessonState st;
    Transform right;
    Text info;
    GameObject nextBtn;

    public LessonScreen(LessonState s) { st = s; }

    protected override void Build()
    {
        Backdrop(UI.Bg);
        UI.Label(R, 24, 70, 1000, 36, st.item.label + " · " + st.item.title + " · " + st.item.room, 26, true);
        UI.Pic(R, 24, 120, 590, 300, Art.Classroom(Content.TeacherOf(st.item.title)));

        string hwNote = "";
        if (Game.HwCaught && !Game.HwPenaltyDone)
        {
            Game.HwPenaltyDone = true;
            Game.Add("Штраф: нет ДЗ", Balance.HwFine);
            hwNote = "Преподаватель проверил ДЗ — а его нет!\n";
        }
        info = UI.Label(R, 24, 440, 590, 200, hwNote, 22, false, TextAnchor.UpperLeft, UI.Danger);

        right = UI.Rect(R, 640, 120, 620, 520, "Right");
        ShowIdle();
    }

    void ShowIdle()
    {
        UI.Clear(right);
        UI.Panel(right, 0, 0, 620, 520, UI.Paper, true);
        UI.Label(right, 20, 16, 580, 40, "Задание " + Mathf.Min(st.done + 1, st.qs.Count) + " из " + st.qs.Count, 26, true);
        UI.Label(right, 20, 60, 580, 100,
            "Сонливость: " + Mathf.RoundToInt(Game.Sleepiness) + "   Голод: " + Mathf.RoundToInt(Game.Hunger), 20, false, TextAnchor.UpperLeft, UI.Sub);

        var read = UI.Btn(right, 20, 190, 580, 64, st.read ? "Материал прочитан" : "Читать материал", ShowReading, false, 24);
        UI.SetEnabled(read, !st.read);
        UI.Btn(right, 20, 270, 580, 64, "Приступить к заданию", ShowQuestion, true, 24);
        if (st.done == 0 && !st.read)
            UI.Btn(right, 20, 440, 580, 56, "Прогулять пару (" + Balance.SkipFine + ")", Skip, false, 22);
    }

    void ShowReading()
    {
        UI.Clear(right);
        UI.Panel(right, 0, 0, 620, 520, UI.Paper, true);
        UI.Label(right, 20, 16, 580, 40, "Материал занятия", 26, true);
        string txt = "Преподаватель выделяет главное:\n";
        for (int i = 0; i < st.qs.Count && i < 2; i++)
            txt += "\n• " + st.qs[i].text + "\n   — " + st.qs[i].Answer + "\n";
        UI.Label(right, 20, 70, 580, 340, txt, 21);
        UI.Btn(right, 20, 440, 580, 60, "Понятно", () =>
        {
            st.read = true;
            Game.Stat(0, 5);
            ShowIdle();
        }, true, 24);
    }

    void ShowQuestion()
    {
        UI.Clear(right);
        var q = st.qs[st.done];
        // половина заданий — "вопрос по теории" (верно/неверно)
        if (Random.value < 0.4f) q = q.AsTrueFalse();
        QuizPanel.Build(right, 0, 0, 620, 520, q, true, (ok, note) =>
        {
            st.done++;
            string msg = ok ? "Верно!" : "Неверно.";
            if (ok) { Game.Add("Мини-игры на парах", Balance.MiniGamePoints); st.gained += Balance.MiniGamePoints; }
            if (note != null) msg = note;
            info.color = ok ? UI.Success : UI.Danger;
            info.text = msg;
            nextBtn = UI.Btn(R, 24, 590, 590, 60, st.done >= st.qs.Count ? "Закончить пару  >>" : "Дальше  >>", Next, true, 24).gameObject;
        });
    }

    void Next()
    {
        if (nextBtn != null) Object.Destroy(nextBtn);
        if (st.done >= st.qs.Count) { ShowSummary(); return; }
        float chance = Mathf.Clamp(Game.Sleepiness / 160f, 0.05f, 0.6f);
        if (Random.value < chance)
            GameFlow.I.Go(new SleepScreen(ok => GameFlow.I.Go(new LessonScreen(st))));
        else { info.text = ""; ShowIdle(); }
    }

    void ShowSummary()
    {
        UI.Clear(right);
        UI.Panel(right, 0, 0, 620, 520, UI.Paper, true);
        UI.Label(right, 20, 60, 580, 50, "Пара окончена", 32, true, TextAnchor.MiddleCenter);
        UI.Label(right, 20, 140, 580, 80, "Заработано за пару: +" + st.gained + " очков", 24, false, TextAnchor.MiddleCenter);
        UI.Btn(right, 100, 400, 420, 64, "Продолжить  >>", () => { Game.Stat(10, 8); Nav.AfterItem(); }, true, 26);
    }

    void Skip()
    {
        Game.Add("Штраф: прогул", Balance.SkipFine);
        Nav.AfterItem();
    }
}

// Экран 8 — Борьба со сном: нажми E 5 раз за 1,5 секунды
public class SleepScreen : GameScreen
{
    readonly System.Action<bool> onDone;
    float ready = 0.7f, timer;
    int presses;
    bool finished;
    Image[] dots;
    BarRef bar;
    Text state;

    public SleepScreen(System.Action<bool> done) { onDone = done; }

    protected override void Build()
    {
        Backdrop(UI.Night);
        UI.Panel(R, 270, 100, 740, 520, UI.Paper, true);
        UI.Label(R, 270, 120, 740, 50, "Ты засыпаешь!", 38, true, TextAnchor.MiddleCenter);
        UI.Label(R, 270, 180, 740, 36, "Нажми E " + Balance.SleepPresses + " раз за 1,5 секунды", 24, false, TextAnchor.MiddleCenter);
        UI.Panel(R, 580, 240, 120, 120, UI.Paper, true);
        UI.Label(R, 580, 240, 120, 120, "E", 70, true, TextAnchor.MiddleCenter);
        dots = new Image[Balance.SleepPresses];
        for (int i = 0; i < dots.Length; i++)
            dots[i] = UI.Panel(R, 470 + i * 70, 400, 34, 34, UI.Paper, true);
        UI.Label(R, 270, 460, 740, 30, "Время:", 20, false, TextAnchor.MiddleCenter);
        bar = UI.Bar(R, 440, 495, 400, 18, 1f);
        state = UI.Label(R, 270, 540, 740, 36, "Приготовься…", 24, true, TextAnchor.MiddleCenter);
    }

    public override void Tick(float dt)
    {
        if (finished) return;
        if (ready > 0f) { ready -= dt; if (ready <= 0f) state.text = "ЖМИ E!"; return; }

        timer += dt;
        bar.Set(1f - timer / Balance.SleepWindow);
        if (Inp.EDown)
        {
            if (presses < dots.Length) dots[presses].color = UI.Accent;
            presses++;
            Sfx.Play(Sfx.Click);
            if (presses >= Balance.SleepPresses) { Finish(true); return; }
        }
        if (timer >= Balance.SleepWindow) Finish(false);
    }

    void Finish(bool ok)
    {
        finished = true;
        if (ok) { Game.Stat(0, -15); }
        else { Game.Add("Штраф: сон на парах", Balance.SleepFine); Game.Stat(0, 5); }
        UI.Modal(R, ok ? Game.G("Проснулся!", "Проснулась!") : Game.G("Уснул на паре…", "Уснула на паре…"),
                 ok ? Game.G("Ты вовремя взял себя в руки.", "Ты вовремя взяла себя в руки.") + "\nСонливость немного снизилась." : "Очки: " + Balance.SleepFine,
                 "Вернуться на пару", () => onDone(ok));
    }
}
