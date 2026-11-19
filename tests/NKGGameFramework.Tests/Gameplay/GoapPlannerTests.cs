using NKGGameFramework.Gameplay.Goap;
using NKGGameFramework.Ecs;

namespace NKGGameFramework.Tests.Gameplay;

public sealed class GoapPlannerTests
{
    private static Dictionary<string, bool> Fact(string key, bool value = true) => new() { [key] = value };

    [Fact]
    public void Returns_first_executable_step_then_replans_from_changed_facts()
    {
        var planner = new GoapPlanner<string, string>();
        var world = Fact("wood");
        var goal = Fact("open");
        GoapChoice<string, string>[] choices =
        [
            new("unlock", Fact("key"), goal, 1),
            new("craft", Fact("wood"), Fact("key"), 1),
            new("break", Fact("wood"), goal, 9)
        ];

        Assert.True(planner.TryPlanFirst(world, goal, choices, out var first));
        Assert.Equal("craft", first);
        world["key"] = true;
        Assert.True(planner.TryPlanFirst(world, goal, choices, out first));
        Assert.Equal("unlock", first);
        world["open"] = true;
        Assert.False(planner.TryPlanFirst(world, goal, choices, out first));
        Assert.Null(first);
    }

    [Fact]
    public void Explicit_false_requires_evidence_and_can_be_an_effect()
    {
        var planner = new GoapPlanner<string, string>();
        var goal = Fact("locked", false);
        var world = new Dictionary<string, bool>();
        GoapChoice<string, string>[] actions = [new("unlock", Fact("jammed", false), goal, 1)];
        Assert.False(planner.TryPlanFirst(world, goal, actions, out _));
        world["jammed"] = false;
        Assert.True(planner.TryPlanFirst(world, goal, actions, out var step));
        Assert.Equal("unlock", step);
        Assert.False(planner.TryPlanFirst(world, new Dictionary<string, bool>(), actions, out _));
        Assert.False(planner.TryPlanFirst(world, goal, [], out _));
    }

    [Fact]
    public void Wide_fanout_exhausts_small_budget_without_overrunning_heap()
    {
        var goal = Fact("done");
        var world = Fact("ready");
        var choices = Enumerable.Range(1, 200).Select(i => new GoapChoice<string, int>(i, world, goal, i)).ToArray();
        var small = new GoapPlanner<string, int>(3);
        Assert.False(small.TryPlanFirst(world, goal, choices, out var step));
        Assert.Equal(0, step);
        Assert.True(new GoapPlanner<string, int>(300).TryPlanFirst(world, goal, choices, out step));
        Assert.Equal(1, step);
        Assert.True(small.TryPlanFirst(world, goal, [choices[^1]], out step));
        Assert.Equal(200, step);
    }

    [Fact]
    public void Rejects_invalid_cost_even_when_goal_already_met()
    {
        var state = Fact("ready");
        var planner = new GoapPlanner<string, string>();
        foreach (var cost in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
            Assert.Throws<ArgumentOutOfRangeException>(() => planner.TryPlanFirst(state, state,
                [new("invalid", state, state, cost)], out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GoapPlanner<string, string>(0));
        Assert.Throws<ArgumentNullException>(() => planner.TryPlanFirst(null!, state, [], out _));
    }

    [Fact]
    public void Entity_cache_rebinds_a_changed_decision_without_sharing_it_with_other_agents()
    {
        using var world = new World("goap");
        var scene = world.CreateScene("room");
        var left = scene.CreateEntity().Add(new GoapAgentComponent<bool, int>());
        var right = scene.CreateEntity().Add(new GoapAgentComponent<bool, int>());
        var planner = new GoapPlanner<string, int>();
        var goal = Fact("done");
        GoapChoice<string, int>[] actions = [new(1, Fact("ready", false), goal, 1), new(2, Fact("ready"), goal, 1)];
        int Search(bool ready) => planner.TryPlanFirst(Fact("ready", ready), goal, actions, out var step) ? step : -1;

        ref var a = ref left.Get<GoapAgentComponent<bool, int>>();
        ref var b = ref right.Get<GoapAgentComponent<bool, int>>();
        Assert.Equal(1, a.Decide(false, Search));
        Assert.Equal(2, b.Decide(true, Search));
        Assert.Equal(1, a.Decide(false, Search));
        Assert.Equal((2, 1), (a.Decisions, a.Searches));
        Assert.Equal(2, a.Decide(true, Search));
        Assert.Equal((3, 2), (a.Decisions, a.Searches));
        Assert.Equal((1, 1), (b.Decisions, b.Searches));
    }

    [Fact]
    public void Concurrent_calls_do_not_mix_steps_or_search_budgets()
    {
        var planner = new GoapPlanner<string, int>();
        Parallel.For(0, 64, i =>
        {
            var goal = Fact("done");
            var world = Fact("ready");
            GoapChoice<string, int>[] choices = [new(-1, world, goal, 2), new(i, world, goal, 1)];
            var current = i % 2 == 0 ? planner : new GoapPlanner<string, int>(4);
            Assert.True(current.TryPlanFirst(world, goal, choices, out var step));
            Assert.Equal(i, step);
        });
    }
}
