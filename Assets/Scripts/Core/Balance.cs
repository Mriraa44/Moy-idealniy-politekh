// ============================================================================
//  Balance.cs — ВСЕ числа из постановки задачи собраны здесь.
//  Хочешь сделать игру легче/сложнее — меняй значения в этом файле.
// ============================================================================
public static class Balance
{
    // --- Прогресс ---
    public const int TotalDays = 10;            // всего дней (10-й день — экзамены)
    public const int PerfectScore = 100;        // очков за день для "идеального дня"
    public const int RequiredPerfectDays = 9;   // идеальных дней для допуска к экзаменам

    // Если день НЕ идеальный: true  = день придётся повторить (без этого пройти игру почти невозможно)
    //                        false = день засчитывается, но к экзаменам не допустят (строго по тексту ПЗ)
    public static readonly bool RepeatImperfectDays = true;

    // Тестовая клавиша F9: засчитать день как идеальный. Перед сдачей игры поставь false.
    public static readonly bool DebugSkipDay = true;

    // --- Очки ---
    public const int NotePoints = 5;       // конспект
    public const int OnTimePoints = 5;     // приход на пару вовремя
    public const int LateFine = -10;       // опоздание
    public const int SkipFine = -20;       // прогул
    public const int RudeFine = -10;       // грубость
    public const int SleepFine = -5;       // провал мини-игры "борьба со сном"
    public const int HwFine = -15;         // не сделано ДЗ (если поймали)
    public const int MiniGamePoints = 7;   // мини-игра на паре / физкультуре
    public const int PeFail = -10;         // провал мини-игры на физкультуре
    public const int BuffetGood = 10;      // хорошо поел
    public const int HelpPoints = 10;      // помог одногруппнику

    // --- Время на этапах (секунды) ---
    public const float DormTime = 20f;     // сборы в общаге
    public const float RoadTime = 20f;     // дорога в колледж
    public const float MazeTime = 22f;     // перемена (лабиринт)
    public const float RoadHitPenalty = 3f;// сколько секунд теряешь, врезавшись в препятствие

    // --- Борьба со сном ---
    public const int SleepPresses = 5;     // нажать E 5 раз
    public const float SleepWindow = 1.5f; // за 1.5 секунды

    // --- Физкультура ---
    public const int RunLaps = 7;
    public const float RunTimeLimit = 35f;
    public const int BallHitsNeeded = 10;

    // --- Экзамены ---
    public const int ExamCount = 3;
    public const int ExamQuestions = 10;
    public const int ExamPass = 75;
}
