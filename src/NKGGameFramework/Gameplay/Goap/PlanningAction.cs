using ActionContract = ReGoap.Core.IReGoapAction<int, NKGGameFramework.Gameplay.Goap.FactValue>;
using Context = ReGoap.Core.GoapActionStackData<int, NKGGameFramework.Gameplay.Goap.FactValue>;
using State = ReGoap.Core.ReGoapState<int, NKGGameFramework.Gameplay.Goap.FactValue>;

namespace NKGGameFramework.Gameplay.Goap;

internal sealed class PlanningAction(int index, float cost) : ActionContract
{
    // One static action variant. A null settings entry tells ReGoap not to clone a settings state.
    private static readonly List<State> NoSettings = [null!];
    internal int Index => index;
    internal State Requires { get; } = State.Instantiate();
    internal State Effects { get; } = State.Instantiate();

    public List<State> GetSettings(Context context) => NoSettings;
    public State GetPreconditions(Context context) => Requires;
    public State GetEffects(Context context) => Effects;
    public float GetCost(Context context) => cost;
    public bool CheckProceduralCondition(Context context) => ((PlanningRequest)context.agent).AdmitChild();
    public void Precalculations(Context context) { }
    public string GetName() => $"Choice {Index}";
    public string ToString(Context context) => GetName();

    public bool IsActive() => false;
    public bool IsInterruptable() => false;
    public void AskForInterruption() => throw new NotSupportedException();
    public void Run(ActionContract previous, ActionContract next, State settings, State goal,
        Action<ActionContract> done, Action<ActionContract> fail) => throw new NotSupportedException();
    public void PlanEnter(ActionContract previous, ActionContract next, State settings, State goal) => throw new NotSupportedException();
    public void PlanExit(ActionContract previous, ActionContract next, State settings, State goal) => throw new NotSupportedException();
    public void Exit(ActionContract next) => throw new NotSupportedException();
}
