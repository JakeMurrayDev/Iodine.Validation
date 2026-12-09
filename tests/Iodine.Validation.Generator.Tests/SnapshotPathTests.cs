namespace Iodine.Validation.Generator.Tests;

public class SnapshotPathTests
{
    [Theory]
    [InlineData("/_/tests/Iodine.Validation.Generator.Tests/Snapshot.cs")]
    [InlineData(@"\_\tests\Iodine.Validation.Generator.Tests\Snapshot.cs")]
    public void ResolveCallerPath_maps_deterministic_ci_prefix_to_repository_file(string mappedPath)
    {
        string resolved = Snapshot.ResolveCallerPath(mappedPath);

        File.Exists(resolved).Should().BeTrue();
        Path.GetFileName(resolved).Should().Be("Snapshot.cs");
    }
}
