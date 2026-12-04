using System.Reflection;
using EduQuest.Application.Abstractions;
using EduQuest.Domain.Common;

namespace EduQuest.ArchitectureTests;

/// <summary>Coding conventions that keep the model rich and the use cases explicit.</summary>
public sealed class DesignConventionTests
{
    private static readonly Assembly Domain = typeof(DomainException).Assembly;
    private static readonly Assembly Application = typeof(IUnitOfWork).Assembly;

    [Fact]
    public void Domain_state_is_only_changed_through_behaviour()
    {
        // Entities expose no public setters: invariants are enforced by methods (Purchase, CompleteChallenge...).
        var offenders = Domain.GetTypes()
            .Where(t => t is { IsClass: true, Namespace: not null } && t.Namespace.EndsWith(".Entities", StringComparison.Ordinal))
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => p.SetMethod is { IsPublic: true } && !IsInitOnly(p))
                .Select(p => $"{t.Name}.{p.Name}"))
            .ToList();
        Assert.True(offenders.Count == 0, $"Public setters found: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Domain_collections_are_read_only_from_outside()
    {
        var offenders = Domain.GetTypes()
            .Where(t => t is { IsClass: true, Namespace: not null } && t.Namespace.EndsWith(".Entities", StringComparison.Ordinal))
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() is var g &&
                            (g == typeof(List<>) || g == typeof(HashSet<>) || g == typeof(Dictionary<,>)))
                .Select(p => $"{t.Name}.{p.Name}"))
            .ToList();
        Assert.True(offenders.Count == 0, $"Mutable collections exposed: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Use_cases_are_sealed_and_hidden_behind_an_interface()
    {
        var services = Application.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsPublic: true } && t.Name.EndsWith("Service", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(services);
        foreach (var service in services)
        {
            Assert.True(service.IsSealed, $"{service.Name} should be sealed");
            Assert.True(service.GetInterfaces().Any(i => i.Name == "I" + service.Name), $"{service.Name} should implement I{service.Name}");
        }
    }

    [Fact]
    public void Ports_are_interfaces_owned_by_the_application()
    {
        var ports = typeof(IUnitOfWork).Assembly.GetTypes()
            .Where(t => t.Namespace == typeof(IUnitOfWork).Namespace && t.IsInterface)
            .ToList();
        Assert.Contains(ports, t => t.Name == "IPlayerRepository");
        Assert.Contains(ports, t => t.Name == "IHintProvider");
        Assert.Contains(ports, t => t.Name == "IAccountNotifier");
    }

    [Fact]
    public void Domain_exceptions_carry_a_stable_error_code()
    {
        var codes = typeof(DomainErrors).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!).ToList();
        Assert.Equal(codes.Count, codes.Distinct().Count());
        Assert.All(codes, c => Assert.Matches("^[a-z]+\\.[a-z_]+$", c));
    }

    private static bool IsInitOnly(PropertyInfo p) =>
        p.SetMethod!.ReturnParameter.GetRequiredCustomModifiers().Any(m => m.FullName == "System.Runtime.CompilerServices.IsExternalInit");
}
