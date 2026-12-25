using System;
using System.Collections.Generic;

public sealed class RunState
{
    private readonly HashSet<int> collected = new HashSet<int>();

    public RunState(int required)
    {
        if (required < 1)
            throw new ArgumentOutOfRangeException(nameof(required));
        Required = required;
    }

    public int Required { get; }
    public int Collected => collected.Count;
    public int Hits { get; private set; }
    public double Seconds { get; private set; }
    public bool Finished { get; private set; }

    public void Tick(float seconds)
    {
        if (!Finished && seconds > 0f && !float.IsInfinity(seconds))
            Seconds += seconds;
    }

    public bool Collect(int id) => !Finished && Collected < Required && id >= 1 && id <= Required && collected.Add(id);

    public void AddHit()
    {
        if (!Finished)
            Hits++;
    }

    public bool Finish()
    {
        if (Finished || Collected != Required || Seconds <= 0)
            return false;
        Finished = true;
        return true;
    }
}
