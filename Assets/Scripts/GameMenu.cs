using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameMenu : MonoBehaviour
{
    [SerializeField] private SceneRouter router;
    private GameSession session;
    private RectTransform main;
    private SettingsPanel options;
    private ConfirmPanel confirm;
    private Text selected;
    private Text records;
    private Text status;
    private Button load;
    private Button save;
    private Button delete;
    private Button start1;
    private Button start2;
    private Button settings;
    private string message;
    private string copyDescription;

    private void Awake()
    {
        session = GameSession.Instance;
        RectTransform canvas = CanvasFactory.Create(transform);
        main = CanvasFactory.Card(canvas, "Main", 570, 500);
        CanvasFactory.Label(main, "Учебная трасса", 46, 31);
        selected = CanvasFactory.Label(main, "", 62);
        RectTransform slots = CanvasFactory.Row(main);
        for (int i = 0; i < SaveRules.SlotCount; i++)
        {
            int slot = i;
            CanvasFactory.Button(slots, $"Слот {slot + 1}", () =>
            {
                if (!router.Busy)
                {
                    message = null;
                    copyDescription = null;
                    session.SelectSlot(slot);
                }
            });
        }

        RectTransform slotActions = CanvasFactory.Row(main);
        CanvasFactory.Button(slotActions, "Новая игра", NewGame);
        load = CanvasFactory.Button(slotActions, "Загрузить", LoadGame);
        delete = CanvasFactory.Button(slotActions, "Удалить", DeleteGame);
        save = CanvasFactory.Button(main, "Сохранить активный слот", () => Safe(session.SaveCurrent, "Сохранено."));
        records = CanvasFactory.Label(main, "", 54);
        RectTransform tracks = CanvasFactory.Row(main);
        start1 = CanvasFactory.Button(tracks, "Трасса 1", () => router.Load("Track01"));
        start2 = CanvasFactory.Button(tracks, "Трасса 2", () => router.Load("Track02"));
        RectTransform shortcuts = CanvasFactory.Row(main);
        settings = CanvasFactory.Button(shortcuts, "Настройки", OpenOptions);
#if !UNITY_WEBGL || UNITY_EDITOR
        CanvasFactory.Button(shortcuts, "Выход", Exit);
#endif
        status = CanvasFactory.Label(main, "", 52);

        options = new SettingsPanel(canvas, session, () => { options.Show(false); main.gameObject.SetActive(true); });
        confirm = new ConfirmPanel(canvas, () => main.gameObject.SetActive(true));
        Refresh();
    }

    private void OnEnable() => session.Changed += Refresh;
    private void OnDisable()
    {
        if (session != null) session.Changed -= Refresh;
    }

    private void Update()
    {
        if (router.Busy || router.Error != null)
            status.text = router.Busy ? $"Загрузка: {router.Progress:P0}" : router.Error;
    }

    private void Refresh()
    {
        bool hasSave = session.Store.Exists(session.SelectedSlot);
        if (copyDescription == null)
            copyDescription = InspectCopy(hasSave);
        SaveData data = session.Data;
        string active = data == null ? "нет" : (session.ActiveSlot + 1).ToString();
        string dirty = session.Dirty ? " (есть изменения)" : "";
        selected.text = $"Выбранный слот: {session.SelectedSlot + 1}   Активный слот: {active}{dirty}\n" +
                        $"Копия на диске: {copyDescription}";
        records.text = data == null ? "Выберите слот и создайте или загрузите игру."
            : $"Трасса 1: {FormatRecord(data.bestTimes[0])}   Трасса 2: {FormatRecord(data.bestTimes[1])}\n" +
              $"Завершено заездов: {data.totalFinishes}";
        load.interactable = delete.interactable = hasSave && !router.Busy;
        save.interactable = settings.interactable = start1.interactable = data != null && !router.Busy;
        start2.interactable = data != null && data.unlocked >= 2 && !router.Busy;
        status.text = message ?? "";
        options?.Refresh();
    }

    private static string FormatRecord(float time) => time > 0f ? $"{time:F2} с" : "нет рекорда";

    private string InspectCopy(bool exists)
    {
        if (!exists) return "пусто";
        try
        {
            SaveData copy = session.Store.Load(session.SelectedSlot);
            if (copy == null) return "пусто";
            if (DateTime.TryParse(copy.savedUtc, out DateTime stamp))
                return $"уровень {copy.unlocked}, {stamp:dd.MM.yyyy HH:mm}";
            return $"уровень {copy.unlocked}, дата отсутствует";
        }
        catch (Exception error) when (error is IOException || error is ArgumentException ||
                                      error is UnauthorizedAccessException)
        {
            return "не удалось прочитать";
        }
    }

    private void NewGame()
    {
        if (router.Busy) return;
        if (session.Dirty || session.Store.Exists(session.SelectedSlot))
            Ask("Начать новую игру в выбранном слоте? Копия на диске заменится после сохранения.",
                () => Safe(session.NewGame, "Новая игра создана."));
        else
            Safe(session.NewGame, "Новая игра создана.");
    }

    private void LoadGame()
    {
        if (router.Busy) return;
        if (session.Dirty)
            Ask("Загрузить выбранный слот? Несохранённые изменения пропадут.",
                () => Safe(session.LoadSlot, "Игра загружена."));
        else
            Safe(session.LoadSlot, "Игра загружена.");
    }

    private void DeleteGame()
    {
        if (router.Busy) return;
        Ask($"Удалить слот {session.SelectedSlot + 1}?", () => Safe(session.DeleteSelected, "Слот удалён."));
    }

    private void Ask(string question, Action action)
    {
        main.gameObject.SetActive(false);
        confirm.Show(question, action);
    }

    private void OpenOptions()
    {
        if (router.Busy) return;
        main.gameObject.SetActive(false);
        options.Show(true);
    }

    private void Exit()
    {
        if (router.Busy) return;
        if (session.Dirty)
            Ask("Выйти без сохранения изменений?", Application.Quit);
        else
            Application.Quit();
    }

    private void Safe(Action action, string success)
    {
        if (router.Busy) return;
        try
        {
            action();
            copyDescription = null;
            message = success;
        }
        catch (Exception error) when (error is IOException || error is ArgumentException ||
                                      error is UnauthorizedAccessException || error is InvalidOperationException)
        {
            message = error.Message;
        }
        Refresh();
    }
}
