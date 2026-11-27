using System.Reflection;

namespace ClassroomSeating.Tests;

public class ProjectSetupTests
{
    // Placeholder so "dotnet test" has something to run until Batch 2 adds real tests.
    [Fact]
    public void CoreAssembly_CanBeLoaded()
    {
        var core = Assembly.Load("ClassroomSeating.Core");

        Assert.Equal("ClassroomSeating.Core", core.GetName().Name);
    }
}
