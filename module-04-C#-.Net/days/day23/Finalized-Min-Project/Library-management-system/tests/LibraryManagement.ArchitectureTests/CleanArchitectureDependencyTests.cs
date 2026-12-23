using System.Reflection;
using LibraryManagement.Api.Controllers;
using LibraryManagement.Application.Features.Loans.Interfaces;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Loans.Entities;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.ArchitectureTests;

public sealed class CleanArchitectureDependencyTests
{
    private static readonly Assembly BuildingBlocksAssembly = typeof(Result).Assembly;
    private static readonly Assembly DomainAssembly = typeof(Loan).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(ILoanService).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(ApplicationDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(LoansController).Assembly;

    [Fact]
    public void BuildingBlocks_ShouldNotReferenceAnyProjectOrFrameworkAdapter()
    {
        var referencedNames = BuildingBlocksAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToList();

        Assert.DoesNotContain(referencedNames, n => n.StartsWith("LibraryManagement.", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Npgsql", StringComparison.Ordinal));
    }

    [Fact]
    public void Domain_ShouldOnlyDependOnBuildingBlocks_AndNeverOnEfCoreOrAspNetCore()
    {
        var referencedNames = DomainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToList();

        Assert.DoesNotContain(referencedNames, n => n == ApplicationAssembly.GetName().Name);
        Assert.DoesNotContain(referencedNames, n => n == InfrastructureAssembly.GetName().Name);
        Assert.DoesNotContain(referencedNames, n => n == ApiAssembly.GetName().Name);
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Npgsql", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_ShouldNotReferenceInfrastructureOrApiOrEfCore()
    {
        var referencedNames = ApplicationAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToList();

        Assert.DoesNotContain(referencedNames, n => n == InfrastructureAssembly.GetName().Name);
        Assert.DoesNotContain(referencedNames, n => n == ApiAssembly.GetName().Name);
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Npgsql", StringComparison.Ordinal));
    }

    [Fact]
    public void Infrastructure_ShouldNotReferenceApi()
    {
        var referencedNames = InfrastructureAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToList();

        Assert.DoesNotContain(referencedNames, n => n == ApiAssembly.GetName().Name);
    }

    [Fact]
    public void Controllers_ShouldNotDirectlyDependOnApplicationDbContextOrDomainEntities()
    {
        var controllers = ApiAssembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .ToList();

        Assert.NotEmpty(controllers);

        foreach (var controller in controllers)
        {
            var ctorParamTypes = controller.GetConstructors()
                .SelectMany(c => c.GetParameters())
                .Select(p => p.ParameterType)
                .ToList();

            Assert.DoesNotContain(ctorParamTypes, t => t == typeof(ApplicationDbContext));

            var publicReturnTypes = controller.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Select(m => m.ReturnType)
                .ToList();

            Assert.DoesNotContain(publicReturnTypes, t => t.Namespace?.StartsWith("LibraryManagement.Domain", StringComparison.Ordinal) == true);
        }
    }
}
