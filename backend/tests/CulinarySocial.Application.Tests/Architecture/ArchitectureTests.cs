using System.Reflection;
using CulinarySocial.Domain.Users;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace CulinarySocial.Application.Tests.Architecture;

/// <summary>Правила Clean Architecture, які перевіряє машина, а не домовленість: порушення зламає збірку тестів.</summary>
public sealed class ArchitectureTests
{
    private static readonly Assembly Domain = typeof(User).Assembly;
    private static readonly Assembly Application = typeof(DependencyInjection).Assembly;

    private static string References(Assembly assembly, params string[] forbidden) => string.Join(", ", assembly.GetReferencedAssemblies()
        .Select(a => a.Name!)
        .Where(name => forbidden.Any(f => name.StartsWith(f, StringComparison.Ordinal))));

    private static IEnumerable<(Type Handler, Type Request)> Handlers() => Application.GetTypes()
        .Where(t => t is { IsClass: true, IsAbstract: false })
        .SelectMany(t => t.GetInterfaces()
            .Where(i => i.IsGenericType && (i.GetGenericTypeDefinition() == typeof(IRequestHandler<,>) || i.GetGenericTypeDefinition() == typeof(IRequestHandler<>)))
            .Select(i => (t, i.GetGenericArguments()[0])));

    [Fact]
    public void Domain_DependsOnNothingExceptDotNet()
        => References(Domain, "CulinarySocial", "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Microsoft.Extensions", "MediatR", "FluentValidation", "Npgsql")
            .ShouldBe(string.Empty);

    [Fact]
    public void Application_DoesNotKnowDatabaseOrWeb()
        => References(Application, "CulinarySocial.Infrastructure", "CulinarySocial.Api", "Npgsql", "Microsoft.AspNetCore").ShouldBe(string.Empty);

    /// <summary>Запит без обробника або з двома MediatR помітить лише під час виклику — тест помічає одразу.</summary>
    [Fact]
    public void EveryRequest_HasExactlyOneHandler()
    {
        var handled = Handlers().ToLookup(h => h.Request);
        var broken = Application.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IBaseRequest).IsAssignableFrom(t))
            .Where(t => handled[t].Count() != 1)
            .Select(t => $"{t.Name}: {handled[t].Count()}");

        string.Join(", ", broken).ShouldBe(string.Empty);
    }

    /// <summary>Забута реєстрація сервісу дала б 500 на першому ж запиті, хоча проєкт збирається.</summary>
    [Fact]
    public void EveryServiceUsedByHandlers_IsRegistered()
    {
        var services = new ServiceCollection();
        services.AddApplication(null);
        var registered = services.Select(s => s.ServiceType).ToHashSet();

        var consumers = Handlers().Select(h => h.Handler)
            .Concat(services.Select(s => s.ImplementationType).OfType<Type>().Where(t => t.Assembly == Application));
        var missing = consumers.Distinct()
            .SelectMany(t => t.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => (Consumer: t, Service: p.ParameterType)))
            // інтерфейси реалізує Infrastructure, тож тут — лише власні класи
            .Where(x => x.Service is { IsClass: true } && x.Service.Assembly == Application && !registered.Contains(x.Service))
            .Select(x => $"{x.Consumer.Name} → {x.Service.Name}");

        string.Join(", ", missing).ShouldBe(string.Empty);
    }
}
