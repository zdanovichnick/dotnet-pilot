using Smoke.Application;
using Xunit;

namespace Smoke.Tests;

public class OrderControlsTests
{
    [Fact]
    public async Task RunAsync_ValidInput_ReturnsParsedValue()
    {
        var result = await new OrderControls().RunAsync(CancellationToken.None);

        Assert.Equal(1, result);
        Assert.Equal("ControlsHelper", OrderControls.HelperType.Name);
    }
}
