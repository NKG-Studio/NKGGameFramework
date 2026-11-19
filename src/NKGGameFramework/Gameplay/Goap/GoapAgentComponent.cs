using NKGGameFramework.Ecs;

namespace NKGGameFramework.Gameplay.Goap;

/// <summary>Per-entity memory of a symbolic decision. Contains no solver, delegate, target or world reference.</summary>
public struct GoapAgentComponent<TKey, TStep> : IComponent
    where TKey : unmanaged
    where TStep : unmanaged
{
    public TKey Context { get; private set; }
    public TStep Step { get; private set; }
    public int Decisions { get; private set; }
    public int Searches { get; private set; }

    /// <summary>
    /// Call on a decision opportunity, not a tick. The key must identify the goal, choice set,
    /// costs and all sensed facts that affect the symbolic step. Bind concrete targets at execution.
    /// </summary>
    public TStep Decide(TKey context, Func<TKey, TStep> search)
    {
        if (Searches == 0 || !EqualityComparer<TKey>.Default.Equals(Context, context))
        {
            Step = search(context);
            Context = context;
            Searches++;
        }
        Decisions++;
        return Step;
    }
}
