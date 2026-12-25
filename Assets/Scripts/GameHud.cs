using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class GameHud : MonoBehaviour
{
    [SerializeField] private LevelController level;
    [SerializeField] private SceneRouter router;
    private GameSession session;
    private SettingsPanel options;
    private ConfirmPanel confirm;
    private RectTransform pause;
    private RectTransform finish;
    private Text numbers;
    private Text effectStatus;
    private Text message;
    private Text benchmark;
    private Button pauseButton;
    private Button menuButton;
    private Button next;
    private Button saveResults;
    private Button retryResults;
    private Button direct;
    private Button pooled;
    private float nextUpdate;
    private string status;
    private bool ready;

    private void Start()
    {
        session = GameSession.Instance;
        RectTransform canvas = CanvasFactory.Create(transform);
        RectTransform hud = CanvasFactory.Card(canvas, "HUD", 500, 255, true);
        CanvasFactory.Label(hud, $"Трасса {level.LevelNumber} | WASD или стрелки", 32, 24);
        numbers = CanvasFactory.Label(hud, "", 44);
        effectStatus = CanvasFactory.Label(hud, "");
        message = CanvasFactory.Label(hud, "", 48);
        RectTransform commands = CanvasFactory.Row(hud);
        pauseButton = CanvasFactory.Button(commands, "Пауза (Esc)", () => SetPause(true));
        menuButton = CanvasFactory.Button(commands, "В меню", ToMenu);

        pause = CanvasFactory.Card(canvas, "Pause", 470, 302);
        CanvasFactory.Label(pause, "Пауза", 38, 27);
        CanvasFactory.Button(pause, "Продолжить", () => SetPause(false));
        CanvasFactory.Button(pause, "Сохранить активный слот", Save);
        CanvasFactory.Button(pause, "Настройки", () =>
        {
            pause.gameObject.SetActive(false);
            options.Show(true);
        });
        CanvasFactory.Button(pause, "Начать заново", Restart);
        CanvasFactory.Button(pause, "В меню", ToMenu);

        finish = CanvasFactory.Card(canvas, "Finish", 505, 212);
        finish.anchorMin = finish.anchorMax = new Vector2(1f, 0f);
        finish.pivot = new Vector2(1f, 0f);
        finish.anchoredPosition = new Vector2(-18f, 18f);
        CanvasFactory.Label(finish, "Заезд завершён", 34, 24);
        RectTransform modeButtons = CanvasFactory.Row(finish);
        direct = CanvasFactory.Button(modeButtons, "Создание и удаление", () => Compare(false));
        pooled = CanvasFactory.Button(modeButtons, "Пул", () => Compare(true));
        benchmark = CanvasFactory.Label(finish, "", 47);
        RectTransform after = CanvasFactory.Row(finish);
        saveResults = CanvasFactory.Button(after, "Сохранить", Save);
        retryResults = CanvasFactory.Button(after, "Заново", Restart);
        next = CanvasFactory.Button(after, "Трасса 2", () => router.Load("Track02"));

        options = new SettingsPanel(canvas, session, () => { options.Show(false); Refresh(); });
        confirm = new ConfirmPanel(canvas, Refresh);
        ready = true;
        Subscribe();
        Refresh();
    }

    private void OnEnable()
    {
        if (ready) Subscribe();
    }

    private void OnDisable()
    {
        if (!ready) return;
        if (session != null) session.Changed -= Refresh;
        if (level != null)
        {
            level.Changed -= OnRunChanged;
            if (level.Effects != null) level.Effects.Changed -= Refresh;
        }
    }

    private void Subscribe()
    {
        session.Changed += Refresh;
        level.Changed += OnRunChanged;
        level.Effects.Changed += Refresh;
    }

    private void Update()
    {
        if (!ready) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame &&
            level.Accessible && !router.Busy && !level.Effects.Comparing)
        {
            if (confirm.Visible) confirm.Cancel();
            else if (options.Visible)
            {
                options.Show(false);
                Refresh();
            }
            else SetPause(!session.Paused);
        }

        if (Time.unscaledTime >= nextUpdate)
        {
            nextUpdate = Time.unscaledTime + .1f;
            if (router.Busy || router.Error != null) Refresh();
            else UpdateNumbers();
        }
    }

    private void UpdateNumbers()
    {
        RunState state = level.State;
        numbers.text = $"Предметы: {state.Collected}/{state.Required}   Контакты: {state.Hits}\n" +
                       $"Время: {state.Seconds:F2} с   Скорость: {level.Speed * 3.6f:F1} км/ч";
    }

    private void OnRunChanged()
    {
        status = null;
        Refresh();
    }

    private void Refresh()
    {
        bool hidden = options.Visible || confirm.Visible;
        bool canAct = !router.Busy && !hidden && !level.Effects.Comparing;
        pause.gameObject.SetActive(session.Paused && !hidden && !router.Busy);
        finish.gameObject.SetActive(level.State.Finished && !session.Paused && !hidden && !router.Busy);
        pauseButton.interactable = canAct && level.Accessible && !session.Paused;
        menuButton.interactable = canAct && !session.Paused;
        next.interactable = canAct && level.LevelNumber == 1 && session.Data?.unlocked >= 2;
        saveResults.interactable = retryResults.interactable = canAct;
        direct.interactable = pooled.interactable = canAct && session.Effects;

        string active = session.ActiveSlot < 0 ? "" : $" | Слот {session.ActiveSlot + 1}";
        string effects = session.Effects ? "вкл." : "выкл.";
        effectStatus.text = $"Эффекты: {effects}   Активно: {level.Effects.ActiveCount}{active}";
        benchmark.text = level.Effects.ComparisonResult ??
                         (session.Effects ? "Двадцать групп по четыре эффекта." : "Включите эффекты в настройках.");
        message.text = router.Busy ? $"Загрузка: {router.Progress:P0}" : router.Error ?? status ?? level.Message;
        options.Refresh();
        UpdateNumbers();
    }

    private void SetPause(bool paused)
    {
        if (!router.Busy && !level.Effects.Comparing)
            session.SetPaused(paused);
    }

    private void Restart()
    {
        if (router.Busy || level.Effects.Comparing) return;
        if (level.State.Finished || level.State.Seconds <= 0)
            router.Load($"Track{level.LevelNumber:00}");
        else
        {
            confirm.Show("Начать трассу заново? Текущая попытка завершится.", () => router.Load($"Track{level.LevelNumber:00}"));
            Refresh();
        }
    }

    private void ToMenu()
    {
        if (!level.Effects.Comparing)
            router.Load("Menu");
    }

    private void Compare(bool usePool)
    {
        if (level.State.Finished && !session.Paused && !router.Busy)
            level.Effects.Compare(usePool, level.PilotPosition);
    }

    private void Save()
    {
        if (router.Busy || level.Effects.Comparing) return;
        try
        {
            session.SaveCurrent();
            status = $"Сохранено в слот {session.ActiveSlot + 1}.";
        }
        catch (Exception error) when (error is IOException || error is ArgumentException ||
                                      error is UnauthorizedAccessException || error is InvalidOperationException)
        {
            status = error.Message;
        }
        Refresh();
    }
}
