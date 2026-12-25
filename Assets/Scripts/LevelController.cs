using System;
using UnityEngine;

public sealed class LevelController : MonoBehaviour
{
    [SerializeField] private int levelNumber = 1;
    [SerializeField] private int required = 3;
    [SerializeField] private PilotMotor pilot;
    [SerializeField] private SceneRouter router;
    [SerializeField] private TrackSettings settings;
    private GameSession session;

    public event Action Changed;
    public RunState State { get; private set; }
    public BurstPool Effects { get; private set; }
    public int LevelNumber => levelNumber;
    public bool Accessible => session.Data != null && levelNumber <= session.Data.unlocked;
    public bool CanMove => Accessible && !State.Finished && !session.Paused && !router.Busy;
    public float Speed => pilot.Speed;
    public string Message { get; private set; }
    public Vector3 PilotPosition => pilot.transform.position;

    private void Awake()
    {
        session = GameSession.Instance;
        State = new RunState(required);
        Message = Accessible ? "Соберите все предметы и пересеките финиш." : "Создайте игру или откройте уровень в меню.";
        var effectsObject = new GameObject("Burst Pool");
        effectsObject.transform.SetParent(transform, false);
        Effects = effectsObject.AddComponent<BurstPool>();
        Effects.Configure(settings != null ? settings : session.Settings);
    }

    private void OnEnable() => pilot.BarrierHit += OnBarrierHit;
    private void OnDisable() => pilot.BarrierHit -= OnBarrierHit;

    private void Update()
    {
        if (CanMove)
            State.Tick(Time.deltaTime);
    }

    public bool IsPilot(PilotMotor candidate) => candidate == pilot;

    public bool TryCollect(PilotMotor candidate, int id, Vector3 position)
    {
        if (!IsPilot(candidate) || !CanMove || !State.Collect(id))
            return false;
        Effects.PlayAt(position);
        Effects.PlayCollectTone();
        Message = $"Собрано {State.Collected} из {State.Required}.";
        Changed?.Invoke();
        return true;
    }

    public bool TryFinish()
    {
        if (!CanMove)
            return false;
        if (State.Collected != State.Required)
        {
            Message = $"Соберите все предметы ({State.Collected}/{State.Required}) и снова войдите в финиш.";
            Changed?.Invoke();
            return false;
        }

        if (!State.Finish())
            return false;
        pilot.StopMotion();
        try
        {
            session.RecordCompletion(levelNumber, (float)State.Seconds);
            Message = "Финиш! Чтобы записать прогресс, сохраните активный слот.";
        }
        catch (Exception error)
        {
            Message = "Финиш состоялся. Рекорд не добавлен: " + error.Message;
        }
        Changed?.Invoke();
        return true;
    }

    private void OnBarrierHit()
    {
        State.AddHit();
        Message = "Контакт с барьером.";
        Changed?.Invoke();
    }
}
