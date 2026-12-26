using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class GreeterTests
{
    [Fact]
    public void Greeting_includes_name() =>
        Assert.Equal("Hello, Guild!", Greeter.Greeting("Guild"));
}
