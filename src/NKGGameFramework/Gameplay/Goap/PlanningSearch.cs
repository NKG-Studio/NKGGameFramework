using ReGoap.Core;
using ReGoap.Planner;
using ReGoap.Utilities;
using State = ReGoap.Core.ReGoapState<int, NKGGameFramework.Gameplay.Goap.FactValue>;
using Step = ReGoap.Core.ReGoapActionState<int, NKGGameFramework.Gameplay.Goap.FactValue>;

namespace NKGGameFramework.Gameplay.Goap;

// ReGoap compares missing entries with default(W). Neither authored value may be default.
internal enum FactValue : byte { Missing, False, True }

internal static class PlanningSearch
{
    internal static readonly object Gate = new();
    private static ReGoapPlanner<int, FactValue>? _engine;

    internal static int First(PlanningRequest request, int budget)
    {
        // The upstream heap cannot resize. Only grow: pooled nodes carry their old queue index,
        // which the upstream debug heap validates on re-enqueue. No game types enter its caches.
        if (_engine is null || _engine.GetSettings().MaxNodesToExpand < budget + 2)
            _engine = new(new ReGoapPlannerSettings { UsingDynamicActions = true, MaxNodesToExpand = budget + 2 });
        _engine.GetSettings().MaxIterations = budget;
        ReGoapLogger.Level = ReGoapLogger.DebugLevel.None;
        var goal = _engine.Plan(request);
        return goal is null ? -1 : ((PlanningAction)goal.GetPlan().Peek().Action).Index;
    }
}

// One memory, one goal and one authored action set. Execution methods are deliberately unsupported.
internal sealed class PlanningRequest(int budget) : IReGoapAgent<int, FactValue>,
    IReGoapMemory<int, FactValue>, IReGoapGoal<int, FactValue>, IDisposable
{
    internal State World { get; } = State.Instantiate();
    internal State Desired { get; } = State.Instantiate();
    private readonly List<IReGoapAction<int, FactValue>> _actions = [];
    private Queue<Step>? _plan;
    private int _remaining = budget;

    internal PlanningAction AddAction(int index, float cost)
    {
        var action = new PlanningAction(index, cost);
        _actions.Add(action);
        return action;
    }

    // AStar checks its limits only BETWEEN batches. Expand calls the procedural check only for
    // relevant actions; each true result creates exactly one child. Never overfill its fixed heap.
    internal bool AdmitChild()
    {
        if (_remaining == 0) return false;
        _remaining--;
        return true;
    }

    public void Dispose()
    {
        foreach (PlanningAction action in _actions)
        {
            action.Requires.Recycle();
            action.Effects.Recycle();
        }
        _actions.Clear();
        _plan = null;
        World.Recycle();
        Desired.Recycle();
    }

    public IReGoapMemory<int, FactValue> GetMemory() => this;
    public State GetWorldState() => World;
    public List<IReGoapGoal<int, FactValue>> GetGoalsSet() => [this];
    public List<IReGoapAction<int, FactValue>> GetActionsSet() => _actions;
    public State GetGoalState() => Desired;
    public bool IsGoalPossible() => true;
    public float GetPriority() => 1;
    public string GetName() => "Goal";
    public void Precalculations(IGoapPlanner<int, FactValue> planner) { }
    public Queue<Step> GetPlan() => _plan!;
    public void SetPlan(Queue<Step> path) => _plan = path;

    public bool IsActive() => true;
    public float GetErrorDelay() => 0;
    public IReGoapGoal<int, FactValue>? GetCurrentGoal() => null;
    public State InstantiateNewState() => State.Instantiate();
    public void Run(Action<IReGoapGoal<int, FactValue>> callback) => throw new NotSupportedException();
    public void WarnPossibleGoal(IReGoapGoal<int, FactValue> goal) => throw new NotSupportedException();
    public List<Step> GetStartingPlan() => throw new NotSupportedException();
    public FactValue GetPlanValue(int key) => throw new NotSupportedException();
    public void SetPlanValue(int key, FactValue value) => throw new NotSupportedException();
    public bool HasPlanValue(int key) => throw new NotSupportedException();
}
