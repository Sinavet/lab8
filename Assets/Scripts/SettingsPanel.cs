using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class SettingsPanel
{
    private readonly RectTransform panel;
    private readonly Text volumeLabel;
    private readonly Slider volume;
    private readonly Toggle effects;
    private readonly GameSession session;

    public SettingsPanel(RectTransform canvas, GameSession game, Action close)
    {
        session = game;
        panel = CanvasFactory.Card(canvas, "Options", 465, 250);
        CanvasFactory.Label(panel, "Настройки", 36, 25);
        volumeLabel = CanvasFactory.Label(panel, "");
        volume = CanvasFactory.Slider(panel, session.SetVolume);
        effects = CanvasFactory.Toggle(panel, "Эффекты сбора", session.SetEffects);
        CanvasFactory.Button(panel, "Назад", () => close());
        panel.gameObject.SetActive(false);
    }

    public bool Visible => panel.gameObject.activeSelf;

    public void Show(bool active)
    {
        panel.gameObject.SetActive(active);
        if (active) Refresh();
    }

    public void Refresh()
    {
        if (!Visible)
            return;
        volumeLabel.text = $"Громкость: {session.Volume:P0}";
        volume.SetValueWithoutNotify(session.Volume);
        effects.SetIsOnWithoutNotify(session.Effects);
    }
}

public sealed class ConfirmPanel
{
    private readonly RectTransform panel;
    private readonly Text question;
    private readonly Action close;
    private Action confirmed;

    public ConfirmPanel(RectTransform canvas, Action closed)
    {
        close = closed;
        panel = CanvasFactory.Card(canvas, "Confirm", 470, 160);
        CanvasFactory.Label(panel, "Подтверждение", 32, 23);
        question = CanvasFactory.Label(panel, "", 42);
        RectTransform buttons = CanvasFactory.Row(panel);
        CanvasFactory.Button(buttons, "Подтвердить", Accept);
        CanvasFactory.Button(buttons, "Отмена", Cancel);
        panel.gameObject.SetActive(false);
    }

    public bool Visible => panel.gameObject.activeSelf;

    public void Show(string message, Action action)
    {
        question.text = message;
        confirmed = action;
        panel.gameObject.SetActive(true);
    }

    public void Cancel()
    {
        confirmed = null;
        panel.gameObject.SetActive(false);
        close();
    }

    private void Accept()
    {
        Action action = confirmed;
        Cancel();
        action?.Invoke();
    }
}
