using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// Экран 4 — Расписание дня
public class ScheduleScreen : GameScreen
{
    protected override void Build()
    {
        Game.Clock = "07:30";
        Backdrop(UI.Bg);
        UI.Label(R, 50, 76, 700, 44, "Расписание на день " + Game.S.day, 32, true);
        UI.Label(R, 750, 84, 480, 36, "Идеальных дней: " + Game.S.perfectDays + " из " + Balance.RequiredPerfectDays, 22, false, TextAnchor.UpperRight);

        UI.Panel(R, 50, 135, 1180, 44, UI.Ink, true);
        UI.Label(R, 66, 135, 200, 44, "Время", 22, true, TextAnchor.MiddleLeft, UI.Accent);
        UI.Label(R, 340, 135, 400, 44, "Занятие", 22, true, TextAnchor.MiddleLeft, UI.Paper);
        UI.Label(R, 990, 135, 220, 44, "Место", 22, true, TextAnchor.MiddleLeft, UI.Paper);

        for (int i = 0; i < Game.Schedule.Count; i++)
        {
            var it = Game.Schedule[i];
            float y = 179 + i * 48;
            UI.Panel(R, 50, y + 4, 1180, 42, i % 2 == 0 ? UI.Paper : UI.Light, true);
            UI.Label(R, 66, y, 270, 48, it.hours, 20, false, TextAnchor.MiddleLeft);
            string name = it.kind == ItemKind.Lunch ? "Обед" : it.label + " · " + it.title;
            UI.Label(R, 340, y, 640, 48, name, 22, false, TextAnchor.MiddleLeft);
            UI.Label(R, 990, y, 220, 48, it.room, 22, false, TextAnchor.MiddleLeft);
        }

        UI.Panel(R, 50, 440, 560, 170, UI.Light, true);
        UI.Label(R, 70, 452, 520, 34, "Цель дня: набрать " + Balance.PerfectScore + "+ очков", 24, true);
        string extra = "Штраф за прогул: " + Balance.SkipFine;
        if (Game.S.hwSkipped) extra += "\nВчера не сделано ДЗ — на паре могут проверить (" + Balance.HwFine + ")";
        UI.Label(R, 70, 492, 520, 110, extra, 20, false, TextAnchor.UpperLeft, UI.Sub);

        UI.Btn(R, 760, 480, 470, 80, "Начать день  >>", () => GameFlow.I.Go(new DormScreen()), true, 30);
    }

    public override void Tick(float dt)
    {
        if (Inp.EnterDown) GameFlow.I.Go(new DormScreen());
    }
}

// Экран 12 — Вечер в общаге
public class EveningScreen : GameScreen
{
    bool hw = true, early = true, eat = false;
    readonly List<System.Action> refreshers = new List<System.Action>();
    Text forecast;

    protected override void Build()
    {
        Backdrop(UI.Bg);
        UI.Label(R, 30, 76, 900, 40, "Вечер в общежитии · подготовка ко сну", 28, true);

        Column(30, "Домашнее задание", "Выполнить", "Пропустить", "Без ДЗ: " + Balance.HwFine + " очков завтра (если поймают)",
               () => hw, v => hw = v);
        Column(445, "Отбой", "Лечь рано", "Лечь поздно", "Поздно: сонливость +50 завтра",
               () => early, v => early = v);
        Column(860, "Ужин", "Поесть", "Не есть", "Поесть: сон хуже, сонливость +25",
               () => eat, v => eat = v);

        UI.Label(R, 30, 480, 400, 36, "Прогноз на завтра:", 24, true);
        forecast = UI.Label(R, 30, 520, 700, 80, "", 22);
        UI.Btn(R, 800, 500, 430, 80, "Завершить день  >>", Finish, true, 28);
        Refresh();
    }

    void Column(float x, string head, string a, string b, string note, System.Func<bool> get, System.Action<bool> set)
    {
        UI.Panel(R, x, 135, 390, 320, UI.Paper, true);
        UI.Label(R, x, 145, 390, 40, head, 26, true, TextAnchor.MiddleCenter);
        UI.Panel(R, x + 20, 190, 350, 3, UI.Accent);
        var ba = UI.Btn(R, x + 30, 215, 330, 60, a, null, false, 24);
        var bb = UI.Btn(R, x + 30, 290, 330, 60, b, null, false, 24);
        UI.Panel(R, x + 20, 375, 350, 64, UI.Light);
        UI.Label(R, x + 28, 375, 334, 64, note, 19, false, TextAnchor.MiddleCenter, UI.Sub);
        System.Action paint = () => { UI.SetPrimary(ba, get()); UI.SetPrimary(bb, !get()); };
        ba.onClick.AddListener(() => { set(true); Refresh(); });
        bb.onClick.AddListener(() => { set(false); Refresh(); });
        refreshers.Add(paint);
    }

    void Refresh()
    {
        foreach (var r in refreshers) r();
        int sleep = 20 + (early ? 0 : 50) + (eat ? 25 : 0);
        string lvl = sleep < 40 ? "низкая" : (sleep < 70 ? "средняя" : "высокая");
        forecast.text = "сонливость утром: " + lvl + " (" + sleep + ")\n" + (hw ? "штрафов за ДЗ нет" : "возможен штраф за ДЗ: " + Balance.HwFine);
    }

    void Finish()
    {
        Game.S.hwSkipped = !hw;
        Game.S.sleepBonus = (early ? 0 : 50) + (eat ? 25 : 0);
        Game.EndDay();
        GameFlow.I.Go(new DayResultScreen());
    }
}

// Экран 13 — Итоги дня
public class DayResultScreen : GameScreen
{
    protected override void Build()
    {
        Backdrop(UI.Bg);
        UI.Label(R, 24, 72, 700, 44, "Итоги дня " + Game.LastDay, 32, true);
        UI.Panel(R, 24, 120, 700, 4, UI.Accent);

        for (int i = 0; i < Game.LogNames.Count && i < 10; i++)
        {
            float y = 135 + i * 40;
            int v = Game.LogVals[i];
            UI.Label(R, 24, y, 520, 36, Game.LogNames[i], 22, false, TextAnchor.MiddleLeft);
            UI.Label(R, 560, y, 160, 36, (v > 0 ? "+" : "") + v, 22, true, TextAnchor.MiddleRight);
            UI.Panel(R, 24, y + 37, 700, 1, UI.Line);
        }
        UI.Panel(R, 24, 560, 700, 70, UI.Ink);
        UI.Label(R, 44, 560, 400, 70, "Итого за день", 24, false, TextAnchor.MiddleLeft, UI.Paper);
        UI.Label(R, 400, 560, 304, 70, Game.Points + " / " + Balance.PerfectScore, 30, true, TextAnchor.MiddleRight, UI.Accent);

        UI.Panel(R, 780, 90, 460, 190, Game.LastPerfect ? UI.Good : UI.Bad, true);
        if (Game.LastPerfect) UI.Label(R, 780, 90, 460, 150, "ИДЕАЛЬНЫЙ\nДЕНЬ", 40, true, TextAnchor.MiddleCenter);
        else UI.Label(R, 780, 90, 460, 150, "День не идеальный\n(нужно " + Balance.PerfectScore + "+)", 30, true, TextAnchor.MiddleCenter);
        UI.Label(R, 780, 230, 460, 40, "Идеальных дней: " + Game.S.perfectDays + " из " + Balance.RequiredPerfectDays, 22, false, TextAnchor.MiddleCenter);

        for (int i = 0; i < Balance.TotalDays; i++)
            UI.Panel(R, 790 + i * 44, 300, 30, 30, i < Game.S.perfectDays ? UI.Accent : UI.Paper, true);
        UI.Label(R, 780, 340, 460, 30, "Прогресс: " + Balance.TotalDays + " дней (10-й — экзамены)", 18, false, TextAnchor.MiddleCenter, UI.Mid);

        if (Game.S.day < Balance.TotalDays)
        {
            string txt = (!Game.LastPerfect && Balance.RepeatImperfectDays) ? "Повторить день  >>" : "Следующий день  >>";
            UI.Btn(R, 780, 400, 460, 64, txt, () => { Game.BeginDay(); Nav.StartDay(); }, true, 26);
        }
        else if (Game.S.perfectDays >= Balance.RequiredPerfectDays)
            UI.Btn(R, 780, 400, 460, 64, "К экзаменам (день 10)  >>", () => Nav.StartExam(), true, 24);
        else
            UI.Btn(R, 780, 400, 460, 64, "Далее  >>", () => GameFlow.I.Go(new FinalScreen(FinalKind.NotAdmitted, 0)), true, 26);
        UI.Btn(R, 780, 480, 460, 64, "В главное меню", () => Nav.Menu(), false, 24);
    }
}
