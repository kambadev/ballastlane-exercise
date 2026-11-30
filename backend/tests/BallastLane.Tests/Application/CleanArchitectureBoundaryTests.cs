using BallastLane.Application.Services;
using BallastLane.Domain.Entities;

namespace BallastLane.Tests.Application;

public sealed class CleanArchitectureBoundaryTests
{
    [Fact]
    public void DomainAndApplicationAssemblies_StrictlyRespectCleanArchitectureAndZeroOrmRule()
    {
        var domainReferenced = typeof(TaskItem).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(domainReferenced, name => name.StartsWith("BallastLane.", StringComparison.Ordinal));
        Assert.DoesNotContain(domainReferenced, name => name.Contains("Npgsql", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(domainReferenced, name => name.Contains("EntityFramework", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(domainReferenced, name => name.Contains("Dapper", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(domainReferenced, name => name.Contains("MediatR", StringComparison.OrdinalIgnoreCase));

        var appReferenced = typeof(TaskService).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        Assert.Contains("BallastLane.Domain", appReferenced);
        Assert.DoesNotContain("BallastLane.Infrastructure", appReferenced);
        Assert.DoesNotContain("BallastLane.Api", appReferenced);
        Assert.DoesNotContain(appReferenced, name => name.Contains("Npgsql", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(appReferenced, name => name.Contains("EntityFramework", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(appReferenced, name => name.Contains("Dapper", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(appReferenced, name => name.Contains("MediatR", StringComparison.OrdinalIgnoreCase));
    }
}
