using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Application.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_EmptyCollection_BuildsServiceProvider()
    {
        var services = new ServiceCollection().AddApplication();

        using var provider = services.BuildServiceProvider();

        provider.Should().NotBeNull();
    }
}
