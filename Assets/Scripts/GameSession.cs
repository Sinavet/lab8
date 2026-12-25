using System;
using System.IO;
using UnityEngine;

public sealed class GameSession : MonoBehaviour
{
    private static GameSession instance;
    public static GameSession Instance
    {
        get
        {
            if (instance == null)
                new GameObject("Game Session").AddComponent<GameSession>();
            return instance;
        }
    }

    public event Action Changed;
    public TrackSettings Settings { get; private set; }
    public SlotStore Store { get; private set; }
    public SaveData Data { get; private set; }
    public int ActiveSlot { get; private set; } = -1;
    public int SelectedSlot { get; private set; }
    public bool Dirty { get; private set; }
    public bool Paused { get; private set; }
    public float Volume => Data?.volume ?? Settings.initialVolume;
    public bool Effects => Data?.effects ?? true;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        Settings = Resources.Load<TrackSettings>("TrackSettings");
        if (Settings == null)
            throw new InvalidOperationException("Ресурс TrackSettings отсутствует.");

        Store = new SlotStore(Path.Combine(Application.persistentDataPath, "Slots"), Settings.initialVolume);
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;
        Time.timeScale = 1f;
        instance = null;
    }

    public void SelectSlot(int slot)
    {
        Store.PathFor(slot);
        SelectedSlot = slot;
        Changed?.Invoke();
    }

    public void NewGame()
    {
        Data = SaveRules.NewGame(Settings.initialVolume);
        ActiveSlot = SelectedSlot;
        Dirty = true;
        Changed?.Invoke();
    }

    public void LoadSlot()
    {
        SaveData candidate = Store.Load(SelectedSlot);
        if (candidate == null)
            throw new InvalidOperationException("Выбранный слот пуст.");

        Data = candidate;
        ActiveSlot = SelectedSlot;
        Dirty = false;
        Changed?.Invoke();
    }

    public void SaveCurrent()
    {
        RequireGame();
        Data = Store.Save(ActiveSlot, Data);
        Dirty = false;
        Changed?.Invoke();
    }

    public void DeleteSelected()
    {
        Store.Delete(SelectedSlot);
        if (SelectedSlot == ActiveSlot)
        {
            Data = null;
            ActiveSlot = -1;
            Dirty = false;
        }
        Changed?.Invoke();
    }

    public void RecordCompletion(int level, float seconds)
    {
        RequireGame();
        SaveRules.Record(Data, level, seconds);
        Dirty = true;
        Changed?.Invoke();
    }

    public void SetVolume(float volume)
    {
        RequireGame();
        if (Data.volume == volume)
            return;
        Data.volume = Mathf.Clamp01(volume);
        Dirty = true;
        Changed?.Invoke();
    }

    public void SetEffects(bool effects)
    {
        RequireGame();
        if (Data.effects == effects)
            return;
        Data.effects = effects;
        Dirty = true;
        Changed?.Invoke();
    }

    public void SetPaused(bool value)
    {
        Paused = value;
        Time.timeScale = value ? 0f : 1f;
        Changed?.Invoke();
    }

    private void RequireGame()
    {
        if (Data == null)
            throw new InvalidOperationException("Сначала создайте или загрузите игру.");
    }
}
