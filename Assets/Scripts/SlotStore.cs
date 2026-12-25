using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public sealed class SlotStore
{
    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

    public SlotStore(string directory, float initialVolume)
    {
        DirectoryPath = directory;
        InitialVolume = initialVolume;
    }

    public string DirectoryPath { get; }
    public float InitialVolume { get; }

    public string PathFor(int index)
    {
        if (index < 0 || index >= SaveRules.SlotCount)
            throw new ArgumentOutOfRangeException(nameof(index), "Допустимы слоты от 1 до 3.");
        return Path.Combine(DirectoryPath, $"slot-{index + 1}.json");
    }

    public bool Exists(int index)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return PlayerPrefs.HasKey(PathFor(index));
#else
        return File.Exists(PathFor(index));
#endif
    }

    public SaveData Load(int index)
    {
        string path = PathFor(index);
#if UNITY_WEBGL && !UNITY_EDITOR
        return PlayerPrefs.HasKey(path) ? SaveCodec.Decode(PlayerPrefs.GetString(path), InitialVolume) : null;
#else
        try
        {
            return SaveCodec.Decode(File.ReadAllText(path, Utf8), InitialVolume);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
#endif
    }

    public SaveData Save(int index, SaveData data)
    {
        string path = PathFor(index);
        SaveData snapshot = SaveRules.Copy(data);
        snapshot.savedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        string text = SaveCodec.Encode(snapshot);
#if UNITY_WEBGL && !UNITY_EDITOR
        PlayerPrefs.SetString(path, text);
        PlayerPrefs.Save();
#else
        Directory.CreateDirectory(DirectoryPath);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = Utf8.GetBytes(text);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }

            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
        }
        finally
        {
            try
            {
                File.Delete(temp);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning("Не удалось удалить временный файл: " + error.Message);
            }
        }

#endif
        return snapshot;
    }

    public void Delete(int index)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        PlayerPrefs.DeleteKey(PathFor(index));
        PlayerPrefs.Save();
#else
        File.Delete(PathFor(index));
#endif
    }
}
