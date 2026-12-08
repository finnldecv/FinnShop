namespace Shop.Api.Tests;

/// <summary>One API and one database container are shared by every test class.</summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api";
}
