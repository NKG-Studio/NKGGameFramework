namespace NKGGameFramework.Gameplay.Goap;

/// <summary>A planning-only action with equality preconditions, assigned effects and a finite, positive cost.</summary>
public sealed record GoapChoice<TFact, TStep>(TStep Step, IReadOnlyDictionary<TFact, bool> Requires,
    IReadOnlyDictionary<TFact, bool> Effects, float Cost) where TFact : notnull;

/// <summary>Finds the first step of a bounded, synchronous ReGoap plan. Does not execute actions.</summary>
public sealed class GoapPlanner<TFact, TStep> where TFact : notnull
{
    private readonly int _maxIterations;

    public GoapPlanner(int maxIterations = 128)
    {
        // Leave space for the root, upstream's frontier guard, and its one-based heap array.
        if (maxIterations < 1 || maxIterations > Array.MaxLength - 3)
            throw new ArgumentOutOfRangeException(nameof(maxIterations));
        _maxIterations = maxIterations;
    }

    /// <summary>
    /// Inputs must be stable for the call. Facts use default key equality; missing is distinct from false.
    /// Choices are considered in authored order. Returns false with a default step for an already met
    /// goal, an unreachable goal, or an exhausted search budget. No input or step is cached.
    /// </summary>
    public bool TryPlanFirst(IReadOnlyDictionary<TFact, bool> world, IReadOnlyDictionary<TFact, bool> goal,
        IReadOnlyList<GoapChoice<TFact, TStep>> choices, out TStep first)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(goal);
        ArgumentNullException.ThrowIfNull(choices);
        first = default!;

        // Upstream pools nodes/states statically (including lazy initialization) and uses a static logger.
        // The gate is shared even between different public generic planner types.
        lock (PlanningSearch.Gate)
        {
            using var request = new PlanningRequest(_maxIterations);
            var factIds = new Dictionary<TFact, int>();
            void Copy(IReadOnlyDictionary<TFact, bool> source, ReGoap.Core.ReGoapState<int, FactValue> target)
            {
                foreach (var (key, value) in source)
                {
                    if (!factIds.TryGetValue(key, out var id))
                        factIds.Add(key, id = factIds.Count);
                    target.Set(id, value ? FactValue.True : FactValue.False);
                }
            }

            Copy(world, request.World);
            Copy(goal, request.Desired);
            // Expand walks the list backwards. Preserve the caller's candidate order at enqueue time.
            for (int i = choices.Count - 1; i >= 0; i--)
            {
                var choice = choices[i] ?? throw new ArgumentException($"Null choice at index {i}.", nameof(choices));
                if (choice.Step is null || choice.Requires is null || choice.Effects is null)
                    throw new ArgumentException($"Missing step, preconditions or effects at index {i}.", nameof(choices));
                if (!float.IsFinite(choice.Cost) || choice.Cost <= 0)
                    throw new ArgumentOutOfRangeException(nameof(choices), $"Invalid cost at index {i}.");
                var action = request.AddAction(i, choice.Cost);
                Copy(choice.Requires, action.Requires);
                Copy(choice.Effects, action.Effects);
            }

            if (choices.Count == 0 || request.Desired.MissingDifference(request.World, 1) == 0)
                return false;
            var index = PlanningSearch.First(request, _maxIterations);
            if (index < 0) return false;
            first = choices[index].Step;
            return true;
        }
    }
}
