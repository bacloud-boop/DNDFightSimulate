using System;
using System.Collections;
using System.Collections.Generic;

// Self is the primary target, not the caster. Sanctuary can change it after payment.
internal readonly struct SpellInput
{
    public readonly bool Self;
    public readonly int Caster, Slot;

    public SpellInput(bool self, int caster, int slot)
    {
        Self = self;
        Caster = caster;
        Slot = slot;
    }
}

// One table per TrainingGame. No static delegates retaining a scene or a previous battle.
internal sealed class SpellRouteTable
{
    internal delegate IEnumerator PreparedSpell(SpellInput input);

    internal sealed class Route
    {
        public readonly Action Draw;
        public readonly Func<SpellInput, string> Error;
        public readonly bool Aftermath, StartFocus;
        readonly Func<PreparedSpell> capture;

        public Route(Action draw, Func<SpellInput, string> error, Func<PreparedSpell> capture,
                     bool aftermath, bool startFocus)
        {
            Draw = draw ?? throw new ArgumentNullException(nameof(draw));
            Error = error ?? throw new ArgumentNullException(nameof(error));
            this.capture = capture;
            Aftermath = aftermath;
            StartFocus = startFocus;
        }

        // Freeze only this spell's choices, once, before paying and opening reactions.
        public PreparedSpell Prepare(SpellInput input)
        {
            return Error(input) == "" ? capture() : null;
        }
    }

    readonly Dictionary<string, Route> routes = new Dictionary<string, Route>(StringComparer.Ordinal);
    public Route Find(string name) => name != null && routes.TryGetValue(name, out var route) ? route : null;

    void Add(string name, Action draw, Func<SpellInput, string> error, Func<PreparedSpell> capture,
             bool aftermath, bool startFocus)
    {
        if (DirectSpell.Find(name) == null) throw new ArgumentException("Unknown direct spell: " + name);
        routes.Add(name, new Route(draw, error, capture, aftermath, startFocus));
    }

    public void Coroutine(string name, Action draw, Func<SpellInput, string> error, PreparedSpell resolve,
                          bool aftermath = false, bool startFocus = false)
    {
        Add(name, draw, error, () => resolve, aftermath, startFocus);
    }

    public void Coroutine<T>(string name, Action draw, Func<SpellInput, string> error, Func<T> snapshot,
                             Func<SpellInput, T, IEnumerator> resolve, bool aftermath = false, bool startFocus = false)
    {
        Add(name, draw, error, () =>
        {
            T selected = snapshot();
            return input => resolve(input, selected);
        }, aftermath, startFocus);
    }

    // A synchronous effect returns no iterator. Do not add an extra Unity frame by yielding null.
    public void Instant(string name, Action draw, Func<SpellInput, string> error, Action<SpellInput> apply,
                        bool aftermath = false, bool startFocus = false)
    {
        Coroutine(name, draw, error, input => { apply(input); return null; }, aftermath, startFocus);
    }

    public void Instant<T>(string name, Action draw, Func<SpellInput, string> error, Func<T> snapshot,
                           Action<SpellInput, T> apply, bool aftermath = false, bool startFocus = false)
    {
        Coroutine(name, draw, error, snapshot, (input, selected) => { apply(input, selected); return null; }, aftermath, startFocus);
    }
}
