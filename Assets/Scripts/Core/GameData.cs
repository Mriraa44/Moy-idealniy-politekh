using System.Collections.Generic;
using UnityEngine;

// Настройки игрока (хранятся в PlayerPrefs)
public static class Prefs
{
    public static float Sfx   { get { return PlayerPrefs.GetFloat("sfx", 0.5f); }   set { PlayerPrefs.SetFloat("sfx", value); } }
    public static bool Autosave   { get { return PlayerPrefs.GetInt("autosave", 1) == 1; }   set { PlayerPrefs.SetInt("autosave", value ? 1 : 0); } }
    public static bool Fullscreen { get { return PlayerPrefs.GetInt("fullscreen", 0) == 1; } set { PlayerPrefs.SetInt("fullscreen", value ? 1 : 0); } }
}

public enum ItemKind { Lesson, PE, Lunch }

public class ScheduleItem
{
    public ItemKind kind;
    public string title;   // предмет
    public string room;    // кабинет
    public int minutes;    // время начала в минутах от полуночи
    public string label;   // "1 пара" / "Обед"
    public string hours;   // часы занятия для расписания
    public string Time { get { return Game.Fmt(minutes); } }
}

// Что сохраняется между днями
[System.Serializable]
public class SaveData
{
    public bool girl = false;        // за кого играем
    public int day = 1;
    public int perfectDays = 0;
    public bool hwSkipped = false;   // вчера не сделано ДЗ
    public int sleepBonus = 0;       // +сонливость на утро (поздний отбой, ужин)
}

// Всё состояние игры
public static class Game
{
    public static SaveData S = new SaveData();

    // Состояние текущего дня
    public static int Points;
    public static float Hunger, Sleepiness;   // 0..100 (чем больше — тем хуже)
    public static List<ScheduleItem> Schedule = new List<ScheduleItem>();
    public static int ItemIndex;
    public static string Clock = "07:30";
    public static bool HwCaught, HwPenaltyDone;
    public static int NotesTotal, NotesCollected;
    public static bool ExamMode;
    public static List<string> LogNames = new List<string>();
    public static List<int> LogVals = new List<int>();

    // Итоги последнего завершённого дня
    public static int LastDay;
    public static bool LastPerfect;

    // Фраза в нужном роде
    public static string G(string male, string female) { return S.girl ? female : male; }

    public static string Fmt(int min) { return (min / 60).ToString("00") + ":" + (min % 60).ToString("00"); }

    public static bool HasSave { get { return PlayerPrefs.HasKey("save_v1"); } }

    public static void Save() { PlayerPrefs.SetString("save_v1", JsonUtility.ToJson(S)); PlayerPrefs.Save(); }
    public static void ClearSave() { PlayerPrefs.DeleteKey("save_v1"); }

    public static void Load()
    {
        S = new SaveData();
        if (HasSave) JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString("save_v1"), S);
    }

    public static void NewGame()
    {
        S = new SaveData();
        ClearSave();
    }

    // Подготовка нового дня: расписание, шкалы, очки
    public static void BeginDay()
    {
        ExamMode = false;
        Points = 0;
        LogNames.Clear(); LogVals.Clear();
        Hunger = 30f;
        Sleepiness = Mathf.Clamp(20f + S.sleepBonus, 0f, 100f);
        HwCaught = S.hwSkipped && Random.value < 0.6f;
        HwPenaltyDone = false;
        NotesCollected = 0;
        ItemIndex = 0;
        Clock = "07:30";
        BuildSchedule();
    }

    // Кабинеты колледжа: 101-109, 201-207, 301-307
    static int RandomRoom()
    {
        int[] roomsOnFloor = { 9, 7, 7 };
        int n = Random.Range(0, 23);
        int floor = 0;
        while (n >= roomsOnFloor[floor]) n -= roomsOnFloor[floor++];
        return (floor + 1) * 100 + n + 1;
    }

    static void BuildSchedule()
    {
        Schedule.Clear();
        var subs = new List<string>(Content.Subjects);
        Util.Shuffle(subs);
        int slots = Random.value < 0.35f ? 4 : 3;   // иногда бывает 4 пары
        int peSlot = Random.value < 0.4f ? Random.Range(0, slots) : -1;
        int[] times = { 9 * 60, 10 * 60 + 50, 13 * 60 + 10, 15 * 60 };
        string[] hours = { "9:00–9:45, 9:55–10:40", "10:50–11:35, 11:45–12:30", "13:10–13:55, 14:05–14:50", "15:00–15:45, 15:55–16:40" };
        int si = 0, lessons = 0;

        for (int slot = 0; slot < slots; slot++)
        {
            if (slot == 2)
                Schedule.Add(new ScheduleItem { kind = ItemKind.Lunch, title = "Обед", room = "буфет", minutes = 12 * 60 + 30, label = "Обед", hours = "12:30–13:10" });

            var it = new ScheduleItem { minutes = times[slot], hours = hours[slot], label = (slot + 1) + " пара" };
            if (slot == peSlot) { it.kind = ItemKind.PE; it.title = "Физическая культура"; it.room = "спортзал"; }
            else { it.kind = ItemKind.Lesson; it.title = subs[si++]; it.room = "каб. " + RandomRoom(); lessons++; }
            Schedule.Add(it);
        }
        NotesTotal = lessons >= 3 ? 4 : 3;   // конспектов 3-4, зависит от расписания
    }

    // Добавить очки (или штраф) в категорию — попадает в итоги дня
    public static void Add(string category, int delta)
    {
        int before = Points;
        Points = Mathf.Max(0, Points + delta);   // очки не уходят в минус
        int applied = Points - before;
        int i = LogNames.IndexOf(category);
        if (i < 0) { LogNames.Add(category); LogVals.Add(applied); }
        else LogVals[i] += applied;
        Sfx.Play(delta >= 0 ? Sfx.Good : Sfx.Bad);
        if (GameFlow.I != null) GameFlow.I.Toast((delta >= 0 ? "+" : "") + delta + "  " + category);
    }

    public static void Stat(float dHunger, float dSleep)
    {
        Hunger = Mathf.Clamp(Hunger + dHunger, 0f, 100f);
        Sleepiness = Mathf.Clamp(Sleepiness + dSleep, 0f, 100f);
    }

    // 0..~0.4: шанс ошибиться из-за голода и сонливости
    public static float MistakeChance
    {
        get { return Mathf.Min(0.4f, Mathf.Clamp01((Hunger - 50f) / 150f) + Mathf.Clamp01((Sleepiness - 60f) / 200f)); }
    }

    // 0..1: усталость (влияет на успех на физкультуре)
    public static float Fatigue { get { return (Hunger + Sleepiness) / 200f; } }

    // Приход на пару/в кабинет: вовремя +5, опоздал -10
    public static void Arrive(bool late)
    {
        if (late) Add("Штраф: опоздание", Balance.LateFine);
        else Add("Приход на пары вовремя", Balance.OnTimePoints);
    }

    // Конец дня: считаем идеальный ли день, двигаем счётчики, сохраняем
    public static void EndDay()
    {
        LastDay = S.day;
        LastPerfect = Points >= Balance.PerfectScore;
        if (LastPerfect) S.perfectDays++;
        if (LastPerfect || !Balance.RepeatImperfectDays) S.day++;
        if (Prefs.Autosave) Save();
    }
}
