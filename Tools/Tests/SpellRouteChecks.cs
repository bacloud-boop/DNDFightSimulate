using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.Serialization;

public sealed partial class TrainingGame
{
    static void RequireRoute(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    static IEnumerator ProbeSpell(List<int> record, int target)
    {
        yield return 42;
        record.Add(target);
    }

    static void TestDispatch()
    {
        var table = new SpellRouteTable();
        var choices = new List<int> { 7 };
        var calls = new List<int>();
        int snapshots = 0, draws = 0;
        table.Instant("Heal", () => draws++, q => q.Slot < 6 ? "slot" : "",
            () => { snapshots++; return new List<int>(choices); },
            (q, targets) => { calls.Add(targets[0]); calls.Add(q.Caster); calls.Add(q.Self ? 1 : 0); });
        table.Coroutine("Fire Storm", () => {}, q => "", () => choices[0],
            (q, target) => ProbeSpell(calls, target));

        var route = table.Find("Heal");
        var input = new SpellInput(false, 3, 6);
        route.Draw();
        RequireRoute(draws == 1 && route.Error(input) == "" && snapshots == 0, "preview is pure");
        RequireRoute(route.Prepare(new SpellInput(false, 3, 5)) == null && snapshots == 0, "invalid cast");
        var cast = route.Prepare(input);
        choices[0] = 11;
        RequireRoute(snapshots == 1 && calls.Count == 0, "only selected choices captured before payment");
        RequireRoute(cast(new SpellInput(true, 3, 6)) == null, "instant does not add a frame");
        RequireRoute(string.Join(",", calls) == "7,3,1", "snapshot, caster and final sanctuary target");
        var delayed = table.Find("Fire Storm").Prepare(input);
        choices.Clear();
        var flow = delayed(input);
        RequireRoute(flow.MoveNext() && (int)flow.Current == 42 && calls.Count == 3, "coroutine suspends");
        RequireRoute(!flow.MoveNext() && calls[3] == 11, "coroutine completes once");
        foreach (string invalid in new[] { "Heal", "No Such Spell" })
        {
            bool rejected = false;
            try { table.Instant(invalid, () => {}, q => "", q => {}); }
            catch (ArgumentException) { rejected = true; }
            RequireRoute(rejected, "bad registration " + invalid);
        }
    }

    public static void Main()
    {
        TestDispatch();
        foreach (var spell in DirectSpell.Available)
            RequireRoute(ReferenceEquals(DirectSpell.Find(spell.Name), spell), "exact index " + spell.Name);
        RequireRoute(DirectSpell.Find(null) == null && DirectSpell.Find("heal") == null, "ordinal keys");
        var meta = new SpellMetadata { name = "Heal" };
        var set = new SpellMetadataSet { spells = new[] { meta }, count = 1 };
        RequireRoute(ReferenceEquals(meta, set.Find("Heal")) && set.Find("heal") == null, "metadata lookup");

        // Bind the real partial class without starting Unity, running Awake or invoking engine APIs.
        var game = (TrainingGame)FormatterServices.GetUninitializedObject(typeof(TrainingGame));
        var table = game.SpellRoutes;
        int count = 0;
        foreach (var spell in DirectSpell.Available)
        {
            var route = table.Find(spell.Name);
            if (route == null) continue;
            count++;
            RequireRoute(route.Aftermath == game.AftermathLightSpell(spell.Name), "aftermath " + spell.Name);
        }
        var shell = table.Find("Antilife Shell");
        RequireRoute(shell.Aftermath && shell.StartFocus && shell.Prepare(new SpellInput(false, 1, 5)) == null, "self-only shell");
        RequireRoute(shell.Prepare(new SpellInput(true, 1, 5)) != null, "valid shell");
        RequireRoute(!table.Find("Glibness").StartFocus && table.Find("Glibness").Aftermath, "non-concentration buff");
        RequireRoute(table.Find("Moonbeam").StartFocus && !table.Find("Moonbeam").Aftermath, "combat area");
        RequireRoute(table.Find("Prayer of Healing").StartFocus, "channel begins before interruption");
        RequireRoute(table.Find("Fire Bolt") == null && table.Find(null) == null, "default path");
        Console.WriteLine("PASS: {0} production routes, {1} direct spells, validation, snapshots and dispatch", count, DirectSpell.Available.Length);
    }
}
