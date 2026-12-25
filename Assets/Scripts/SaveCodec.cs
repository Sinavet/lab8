using System;
using UnityEngine;

public static class SaveCodec
{
    [Serializable]
    private sealed class VersionHeader
    {
        public int version = 0;
    }

    public static string Encode(SaveData data)
    {
        SaveRules.Validate(data);
        return JsonUtility.ToJson(data, true);
    }

    public static SaveData Decode(string text, float initialVolume)
    {
        string json = text?.Trim();
        if (string.IsNullOrEmpty(json) || json[0] != '{' || json[json.Length - 1] != '}')
            throw new ArgumentException("Повреждённый или пустой JSON сохранения.");

        VersionHeader header;
        try
        {
            header = JsonUtility.FromJson<VersionHeader>(json);
        }
        catch (ArgumentException error)
        {
            throw new ArgumentException("Повреждённый JSON сохранения.", error);
        }

        if (header == null) throw new ArgumentException("Отсутствует версия сохранения.");
        if (header.version == 1) return MigrateV1(JsonUtility.FromJson<SaveV1>(json), initialVolume);
        if (header.version != SaveRules.Version)
            throw new ArgumentException($"Неподдерживаемая версия {header.version}.");

        SaveData data = JsonUtility.FromJson<SaveData>(json);
        SaveRules.Validate(data);
        return data;
    }

    public static SaveData MigrateV1(SaveV1 old, float initialVolume)
    {
        if (old == null || old.version != 1)
            throw new ArgumentException("Для преобразования необходима копия версии 1.");
        SaveData data = SaveRules.NewGame(initialVolume);
        data.unlocked = old.unlocked;
        data.bestTimes[0] = old.bestLevel1;
        data.bestTimes[1] = old.bestLevel2;
        SaveRules.Validate(data);
        return data;
    }
}
