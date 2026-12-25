using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SaveChecks
{
    [MenuItem("Практикум/ЛР 8/Проверить сохранения")]
    public static void Check()
    {
        string directory = Path.Combine(Path.GetTempPath(), "TrainingTrack8-" + Guid.NewGuid().ToString("N"));
        var store = new SlotStore(directory, .7f);
        int checks = 0;
        try
        {
            SaveData fresh = SaveRules.NewGame(.7f);
            Test(fresh.version == 2, "Версия новой игры", ref checks);
            Test(fresh.unlocked == 1, "Стартовый доступ", ref checks);
            Test(fresh.bestTimes.Length == 2, "Два рекорда", ref checks);
            Test(fresh.bestTimes[0] == 0 && fresh.bestTimes[1] == 0, "Рекорды отсутствуют", ref checks);
            Test(fresh.volume == .7f, "Стартовая громкость", ref checks);
            Test(fresh.effects, "Эффекты по умолчанию", ref checks);
            Test(fresh.totalFinishes == 0, "Нет завершений", ref checks);
            Test(Throws<ArgumentException>(() => SaveRules.Validate(null)), "Отказ null", ref checks);
            Test(Rejects(data => data.version = 99), "Отказ версии 99", ref checks);
            Test(Rejects(data => data.unlocked = 0), "Слишком низкий доступ", ref checks);
            Test(Rejects(data => data.unlocked = 3), "Слишком высокий доступ", ref checks);
            Test(Rejects(data => data.bestTimes = null), "Рекорды отсутствуют", ref checks);
            Test(Rejects(data => data.bestTimes = new float[1]), "Неверная длина массива", ref checks);
            Test(Rejects(data => data.bestTimes[1] = -1), "Отрицательный рекорд", ref checks);
            Test(Rejects(data => data.bestTimes[0] = float.NaN), "Неконечный рекорд", ref checks);
            Test(Rejects(data => data.volume = -1), "Громкость ниже нуля", ref checks);
            Test(Rejects(data => data.volume = 1.01f), "Громкость выше единицы", ref checks);
            Test(Rejects(data => data.volume = float.PositiveInfinity), "Неконечная громкость", ref checks);
            Test(Rejects(data => data.totalFinishes = -1), "Отрицательный счётчик", ref checks);
            SaveData copy = SaveRules.Copy(fresh);
            copy.bestTimes[0] = 3.5f;
            Test(fresh.bestTimes[0] == 0, "Независимый массив снимка", ref checks);
            SaveRules.Record(fresh, 1, 18.5f);
            Test(fresh.unlocked == 2 && fresh.bestTimes[0] == 18.5f, "Рекорд и доступ", ref checks);
            SaveRules.Record(fresh, 1, 20f);
            Test(fresh.bestTimes[0] == 18.5f && fresh.totalFinishes == 2, "Медленнее рекорда", ref checks);
            SaveRules.Record(fresh, 2, 24.25f);
            Test(fresh.bestTimes[1] == 24.25f && fresh.totalFinishes == 3, "Второй уровень", ref checks);
            Test(Throws<ArgumentException>(() => SaveRules.Record(fresh, 1, 0f)), "Нулевое время финиша", ref checks);
            Test(Throws<ArgumentException>(() => SaveRules.Record(fresh, 3, 10f)), "Неизвестный уровень", ref checks);
            Test(store.Load(0) == null, "Пустой слот", ref checks);
            Test(Throws<ArgumentOutOfRangeException>(() => store.Load(-1)), "Отрицательный индекс", ref checks);
            Test(Throws<ArgumentOutOfRangeException>(() => store.Load(3)), "Индекс за границей", ref checks);
            fresh.volume = .2f;
            SaveData first = store.Save(0, fresh);
            Test(File.Exists(store.PathFor(0)) && store.Load(0).volume == .2f, "Первая запись и чтение", ref checks);
            Test(string.IsNullOrEmpty(fresh.savedUtc) && !string.IsNullOrEmpty(first.savedUtc), "Дата в снимке", ref checks);
            SaveData other = SaveRules.NewGame(.8f);
            store.Save(1, other);
            Test(store.Load(0).volume == .2f && store.Load(1).volume == .8f, "Независимые слоты", ref checks);
            first.effects = false;
            store.Save(0, first);
            Test(!store.Load(0).effects && store.Load(0).bestTimes[1] == 24.25f, "Атомарная замена", ref checks);

            var old = new SaveV1 { version = 1, unlocked = 2, bestLevel1 = 18.5f, bestLevel2 = 0 };
            string oldJson = JsonUtility.ToJson(old);
            File.WriteAllText(store.PathFor(2), oldJson);
            SaveData migrated = store.Load(2);
            Test(migrated.version == 2 && migrated.unlocked == 2 && migrated.bestTimes[0] == 18.5f &&
                 migrated.bestTimes[1] == 0 && migrated.volume == .7f && migrated.effects &&
                 migrated.totalFinishes == 0, "Преобразование версии 1", ref checks);
            Test(File.ReadAllText(store.PathFor(2)) == oldJson, "Чтение не изменило старый файл", ref checks);
            store.Save(2, migrated);
            Test(store.Load(2).version == 2 && store.Load(2).bestTimes[0] == 18.5f, "Запись преобразованной версии", ref checks);
            Test(Throws<ArgumentException>(() => SaveCodec.Decode("{\"version\":99}", .7f)), "Неизвестная версия JSON", ref checks);
            Test(Throws<ArgumentException>(() => SaveCodec.Decode("{\"version\":2", .7f)), "Оборванный JSON", ref checks);
            Test(Throws<ArgumentException>(() => SaveCodec.Decode("{\"version\":2,\"unlocked\":1}", .7f)),
                 "Нет массива в JSON", ref checks);
            Test(Throws<ArgumentException>(() => store.Save(0, new SaveData())) && !store.Load(0).effects,
                 "Неверный снимок сохранил прежний файл", ref checks);
            using (var locked = new FileStream(store.PathFor(0), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Test(WriteFails(() => store.Save(0, other)), "Ошибка замены закрытого файла", ref checks);
            }
            store.Delete(2);
            Test(store.Load(2) == null && !store.Load(0).effects && store.Load(1).volume == .8f &&
                 Directory.GetFiles(directory, "*.tmp").Length == 0, "Удаление одного слота и очистка временного файла", ref checks);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
        Debug.Log($"ЛР 8. Проверки сохранений: {checks} из 41.");
    }

    [MenuItem("Практикум/ЛР 8/Поместить учебную копию в слот 3")]
    private static void CopyFixture()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Остановите Play перед заменой учебной копии.");
            return;
        }

        string folder = Path.GetFullPath("Assets/Editor/Данные");
        string selected = EditorUtility.OpenFilePanel("Учебное сохранение", folder, "json");
        if (string.IsNullOrEmpty(selected)) return;
        if (!EditorUtility.DisplayDialog("Замена слота 3", "Заменить копию только в слоте 3?", "Заменить", "Отмена"))
            return;

        string slots = Path.Combine(Application.persistentDataPath, "Slots");
        Directory.CreateDirectory(slots);
        File.Copy(selected, new SlotStore(slots, .7f).PathFor(2), true);
        Debug.Log("Учебная копия помещена в слот 3. Загрузите её через меню.");
    }

    [MenuItem("Практикум/ЛР 8/Открыть папку сохранений")]
    private static void OpenSaveFolder()
    {
        string slots = Path.Combine(Application.persistentDataPath, "Slots");
        Directory.CreateDirectory(slots);
        EditorUtility.RevealInFinder(slots);
    }

    private static bool Rejects(Action<SaveData> alter)
    {
        SaveData data = SaveRules.NewGame(.7f);
        alter(data);
        return Throws<ArgumentException>(() => SaveRules.Validate(data));
    }

    private static bool Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
            return false;
        }
        catch (T)
        {
            return true;
        }
    }

    private static bool WriteFails(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            return true;
        }
    }

    private static void Test(bool success, string name, ref int checks)
    {
        if (!success) throw new InvalidOperationException(name);
        checks++;
    }
}
