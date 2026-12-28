namespace TickTockTactics;

public static partial class Simulation
{
    private sealed partial class Timeline
    {
        private Unit? observer;
        private bool horizon, observerSkipped;
        private Action? sample;

        private void Observe() => sample?.Invoke();

        private Choice?[] Project(Unit actor, Turn[] turns, int position)
        {
            if (observer != null) throw new InvalidOperationException("Nested forecast.");
            forecasts++;
            var fork = new Timeline(this) { observer = actor };
            var answers = new Choice?[actor.Orders.Length];
            var pending = Enumerable.Range(0, answers.Length).Where(i => actor.Orders[i].Predictive).ToList();
            // One passive future, sampled between events. Keep only the earliest
            // witness per order. Order priority is applied back in the live timeline.
            fork.sample = () =>
            {
                for (int j = pending.Count - 1; j >= 0; j--)
                {
                    int i = pending[j];
                    var order = actor.Orders[i];
                    var choice = fork.Evaluate(this, actor, i + 1, order, out _);
                    if (choice == null) continue;
                    int id = order.Ability.Target == Target.Behind ? actor.Id : choice.Target.Id;
                    var status = fork.state[id];
                    var cause = fork.events.LastOrDefault(e => e.Target == id && e.Kind == EventKind.Damage);
                    var evidence = order.When switch
                    {
                        Condition.LethalWithinSecond => null,
                        Condition.BelowPercent => $"{status.Hp}/{status.MaxHp} HP",
                        Condition.GaugeAtLeast => $"{status.Readiness:0.#} Readiness",
                        _ => choice.Reason
                    };
                    answers[i] = choice with { Forecast = new(fork.tick, cause?.Actor ?? actor.Id, id,
                        cause?.Action ?? choice.Reason, evidence) };
                    pending.RemoveAt(j);
                }
                if (pending.Count == 0) fork.horizon = true;
            };
            fork.Observe();
            fork.ResolveTurns(turns, position);
            while (!fork.horizon && fork.Alive(actor) && fork.Finished() == null)
            {
                fork.Advance();
                fork.TakeTurns();
            }
            return answers;
        }
    }
}
