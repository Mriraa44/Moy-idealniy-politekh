using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// Состояние экзаменов (3 экзамена по 10 вопросов)
public class ExamRun
{
    public List<string> subjects;
    public List<int> scores = new List<int>();
    public int exam, qi, correct;
    public List<Question> qs;

    // баллы по 100-балльной шкале, даже если в предмете меньше 10 вопросов
    public int Score { get { return Mathf.RoundToInt(correct * 100f / qs.Count); } }

    public static ExamRun New()
    {
        var r = new ExamRun();
        var subs = new List<string>(Content.Subjects);
        Util.Shuffle(subs);
        r.subjects = subs.GetRange(0, Balance.ExamCount);
        r.StartExam();
        return r;
    }

    public void StartExam()
    {
        qs = Content.Pick(subjects[exam], Balance.ExamQuestions);
        qi = 0; correct = 0;
    }
}

// Экран 14 — Экзамен
public class ExamScreen : GameScreen
{
    readonly ExamRun run;
    public ExamScreen(ExamRun r) { run = r; }

    protected override void Build()
    {
        Backdrop(UI.Bg);
        UI.Label(R, 12, 70, 1040, 34, "Экзамен · " + run.subjects[run.exam] + " · экзамен " + (run.exam + 1) + " из " + Balance.ExamCount, 24, true);
        UI.Label(R, 860, 70, 400, 34, "Вопрос " + (run.qi + 1) + " из " + run.qs.Count, 24, false, TextAnchor.UpperRight);
        UI.Panel(R, 12, 110, 1256, 14, UI.Paper, true);
        UI.Panel(R, 12, 110, 1256f * run.qi / run.qs.Count, 14, UI.Primary);

        var q = run.qs[run.qi];
        QuizPanel.Build(R, 12, 140, 820, 500, q, false, (ok, note) =>
        {
            if (ok) run.correct++;
            UI.Label(R, 860, 560, 380, 40, ok ? "Верно!" : "Неверно", 26, true, TextAnchor.MiddleCenter);
            UI.Btn(R, 860, 600, 380, 56, run.qi + 1 >= run.qs.Count ? "Завершить экзамен  >>" : "Дальше  >>", Next, true, 22);
        });

        UI.Panel(R, 860, 140, 400, 220, UI.Light, true);
        UI.Label(R, 880, 150, 360, 200,
            "Набрано баллов: " + run.Score + "\n\nНужно для сдачи: " + Balance.ExamPass + "\n(среднее за все экзамены)\n\nВсего экзаменов: " + Balance.ExamCount, 22);
    }

    void Next()
    {
        run.qi++;
        if (run.qi < run.qs.Count) { GameFlow.I.Go(new ExamScreen(run)); return; }

        run.scores.Add(run.Score);
        if (run.exam + 1 < Balance.ExamCount)
        {
            int score = run.Score;
            run.exam++; run.StartExam();
            GameFlow.I.Go(new ExamBreakScreen(run, score));
        }
        else
        {
            int sum = 0; foreach (var s in run.scores) sum += s;
            int avg = Mathf.RoundToInt(sum / (float)run.scores.Count);
            GameFlow.I.Go(new FinalScreen(avg >= Balance.ExamPass ? FinalKind.Passed : FinalKind.Retake, avg));
        }
    }
}

// Короткая пауза между экзаменами
public class ExamBreakScreen : GameScreen
{
    readonly ExamRun run; readonly int last;
    public ExamBreakScreen(ExamRun r, int lastScore) { run = r; last = lastScore; }

    protected override void Build()
    {
        Backdrop(UI.Bg);
        UI.Label(R, 140, 200, 1000, 60, (last >= 80 ? "Экзамен сдан: " : "Экзамен не сдан: ") + last + " / 100", 40, true, TextAnchor.MiddleCenter);
        UI.Label(R, 140, 280, 1000, 40, "Следующий: " + run.subjects[run.exam], 28, false, TextAnchor.MiddleCenter);
        UI.Btn(R, 440, 400, 400, 70, "К следующему экзамену  >>", () => GameFlow.I.Go(new ExamScreen(run)), true, 24);
    }
}

public enum FinalKind { Passed, Retake, NotAdmitted }

// Экран 15 — Финал
public class FinalScreen : GameScreen
{
    readonly FinalKind kind; readonly int score;
    public FinalScreen(FinalKind k, int s) { kind = k; score = s; }

    protected override void Build()
    {
        Game.ExamMode = true;
        Backdrop(UI.Bg);
        if (kind == FinalKind.Passed)
        {
            Game.ClearSave();
            UI.Label(R, 140, 76, 1000, 50, "Игра пройдена!", 42, true, TextAnchor.MiddleCenter);
            UI.Pic(R, 540, 140, 200, 250, Art.Diploma());
            UI.Label(R, 540, 140, 200, 250, "КРАСНЫЙ\nДИПЛОМ", 28, true, TextAnchor.MiddleCenter, Color.white);
            UI.Label(R, 140, 420, 1000, 40, "Результат экзаменов: " + score + " / 100  (нужно " + Balance.ExamPass + "+)", 26, false, TextAnchor.MiddleCenter);
            UI.Btn(R, 340, 520, 280, 64, "В главное меню", () => Nav.Menu(), true, 24);
            UI.Btn(R, 660, 520, 280, 64, "Играть снова", () => Nav.NewGame(), false, 24);
        }
        else if (kind == FinalKind.Retake)
        {
            UI.Label(R, 140, 130, 1000, 50, "Пересдача экзамена", 42, true, TextAnchor.MiddleCenter);
            UI.Label(R, 140, 230, 1000, 80, "Результат: " + score + " / 100\nНужно набрать " + Balance.ExamPass + "+", 28, false, TextAnchor.MiddleCenter);
            UI.Btn(R, 340, 400, 280, 64, "Пересдать", () => Nav.StartExam(), true, 26);
            UI.Btn(R, 660, 400, 280, 64, "В главное меню", () => Nav.Menu(), false, 24);
        }
        else
        {
            UI.Label(R, 140, 130, 1000, 50, "Не допущен к экзаменам", 40, true, TextAnchor.MiddleCenter);
            UI.Label(R, 140, 230, 1000, 80, "Идеальных дней: " + Game.S.perfectDays + " из " + Balance.RequiredPerfectDays + ".\nДля допуска нужно провести идеально все " + Balance.RequiredPerfectDays + " дней.", 26, false, TextAnchor.MiddleCenter);
            UI.Btn(R, 340, 400, 280, 64, "Начать заново", () => Nav.NewGame(), true, 24);
            UI.Btn(R, 660, 400, 280, 64, "В главное меню", () => Nav.Menu(), false, 24);
        }
    }
}
