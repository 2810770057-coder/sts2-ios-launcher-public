using System.Reflection;
using HarmonyLib;

namespace HarmonyEdit.Tests;

// Under the app's Mono, MonoMod makes Harmony's replacement methods with its Cecil generator: a real assembly whose calls
// name their targets by signature. Here it is chosen by switch. The host's detour is left out: each test keeps the
// replacement Harmony made and calls it as the detour would.
public class ReplacementTests
{
    static ReplacementTests()
    {
        AppContext.SetData("MonoMod.DMDType", "cecil");
        HostDetour.Body = method => method.GetMethodBody()!;
        HostDetour.Identity = method => method;
    }

    [Fact]
    public void ReplacementSetsAnInitOnlyProperty()
    {
        var replacement = Replacement(nameof(Targets.Named));
        Assert.Equal("Bash", ((Card)replacement.Invoke(null, ["Bash"])!).Name);
    }

    [Fact]
    public void ReplacementPassesAnInArgumentThroughAnInterface()
    {
        var replacement = Replacement(nameof(Targets.Scored));
        Assert.Equal(7, replacement.Invoke(null, [3, 4]));
    }

    // Mono's reflection aborts the process on a parameter flagged as having a default value with none stored, as when an
    // exception's stack trace names the replacement.
    [Fact]
    public void ReplacementClaimsADefaultValueOnlyWithTheValue()
    {
        var replacement = Replacement(nameof(Targets.Counted));
        var parameter = Assert.Single(replacement.GetParameters());
        Assert.Equal(parameter.HasDefaultValue, parameter.Attributes.HasFlag(ParameterAttributes.HasDefault));
        Assert.Equal(2, replacement.Invoke(null, [new[] { 1, 2 }]));
    }

    private static MethodInfo Replacement(string target)
    {
        MethodBase? replacement = null;
        HostDetour.Apply = (_, made) => replacement = made;
        new Harmony("harmony-edit-tests").Patch(typeof(Targets).GetMethod(target), postfix: new HarmonyMethod(typeof(ReplacementTests), nameof(Postfix)));
        return (MethodInfo)replacement!;
    }

    private static void Postfix()
    {
    }
}

public sealed class Card
{
    public string Name { get; init; } = "";
}

public readonly record struct Pair(int A, int B);

// Only a virtual method's `in` parameter carries modreq(InAttribute).
public interface IScore
{
    int Total(in Pair pair);
}

public sealed class Sum : IScore
{
    public int Total(in Pair pair) => pair.A + pair.B;
}

public static class Targets
{
    public static Card Named(string name) => new() { Name = name };

    public static int Scored(int a, int b) => ((IScore)new Sum()).Total(new Pair(a, b));

    public static int Counted(int[]? values = null) => values?.Length ?? 0;
}
