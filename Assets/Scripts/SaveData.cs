using System;

[Serializable]
public sealed class SaveData
{
    public int version;
    public int unlocked;
    public float[] bestTimes;
    public float volume;
    public bool effects;
    public int totalFinishes;
    public string savedUtc;
}

[Serializable]
public sealed class SaveV1
{
    public int version;
    public int unlocked;
    public float bestLevel1;
    public float bestLevel2;
}

public static class SaveRules
{
    public const int Version = 2;
    public const int LevelCount = 2;
    public const int SlotCount = 3;

    public static SaveData NewGame(float volume)
    {
        var data = new SaveData
        {
            version = Version,
            unlocked = 1,
            bestTimes = new float[LevelCount],
            volume = volume,
            effects = true,
            savedUtc = ""
        };
        Validate(data);
        return data;
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    public static void Validate(SaveData data)
    {
        if (data == null) throw new ArgumentException("Сохранение не содержит данных.");
        if (data.version != Version) throw new ArgumentException($"Неподдерживаемая версия {data.version}.");
        if (data.unlocked < 1 || data.unlocked > LevelCount)
            throw new ArgumentException("Доступный уровень должен быть равен 1 или 2.");
        if (data.bestTimes == null || data.bestTimes.Length != LevelCount)
            throw new ArgumentException("В сохранении должно быть два рекорда.");
        foreach (float time in data.bestTimes)
            if (!Finite(time) || time < 0f)
                throw new ArgumentException("Рекорды должны быть конечными неотрицательными числами.");
        if (!Finite(data.volume) || data.volume < 0f || data.volume > 1f)
            throw new ArgumentException("Громкость должна находиться между 0 и 1.");
        if (data.totalFinishes < 0)
            throw new ArgumentException("Число завершений не может быть отрицательным.");
    }

    public static SaveData Copy(SaveData data)
    {
        Validate(data);
        return new SaveData
        {
            version = data.version,
            unlocked = data.unlocked,
            bestTimes = (float[])data.bestTimes.Clone(),
            volume = data.volume,
            effects = data.effects,
            totalFinishes = data.totalFinishes,
            savedUtc = data.savedUtc
        };
    }

    public static void Record(SaveData data, int level, float seconds)
    {
        Validate(data);
        if (level < 1 || level > data.unlocked)
            throw new ArgumentOutOfRangeException(nameof(level), "Уровень ещё закрыт.");
        if (!Finite(seconds) || seconds <= 0f)
            throw new ArgumentOutOfRangeException(nameof(seconds), "Время должно быть положительным.");

        int finishes = checked(data.totalFinishes + 1);
        float current = data.bestTimes[level - 1];
        data.bestTimes[level - 1] = current > 0f ? Math.Min(current, seconds) : seconds;
        data.unlocked = Math.Max(data.unlocked, Math.Min(level + 1, LevelCount));
        data.totalFinishes = finishes;
    }
}
