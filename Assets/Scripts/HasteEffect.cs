using System;
using System.Collections.Generic;

// Only the player can concentrate on Haste. Lethargy from earlier casts is independent.
public sealed class HasteEffect
{
    int? target;
    bool action;
    readonly HashSet<int> waiting = new HashSet<int>();
    readonly HashSet<int> recovering = new HashSet<int>();
    public bool Disengaged { get; private set; }
    public int? Target => target;
    public bool Active(int actor) => target == actor;
    public bool Exhausted(int actor) => waiting.Contains(actor) || recovering.Contains(actor);
    public bool Available(int actor) => Active(actor) && action && !Exhausted(actor);
    public int Speed(int actor, int speed) => Exhausted(actor) ? 0 :
        Active(actor) ? (int)Math.Min(int.MaxValue, 2L * speed) : speed;

    public void GrantDisengage() => Disengaged=true;
    public bool Spend(int actor, bool disengage = false)
    {
        if (!Available(actor)) return false;
        action = false;
        if (actor == 0 && disengage) GrantDisengage();
        return true;
    }
    public void Begin(int actor)
    {
        End();
        target = actor;
        action = true;
    }
    public void End()
    {
        if (target.HasValue) waiting.Add(target.Value);
        target = null;
        action = false;
    }
    public void StartTurn(int actor)
    {
        if (waiting.Remove(actor)) recovering.Add(actor);
        if (Active(actor)) action = true;
        if (actor == 0) Disengaged = false;
    }
    public bool FinishTurn(int actor)
    {
        if (actor == 0) Disengaged = false;
        if (Active(actor)) action = false;
        return recovering.Remove(actor);
    }
    public void Clear()
    {
        target = null;
        action = Disengaged = false;
        waiting.Clear();
        recovering.Clear();
    }
}
