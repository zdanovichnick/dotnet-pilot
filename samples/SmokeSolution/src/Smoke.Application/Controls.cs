namespace Smoke.Application;

public sealed class OrderControls
{
    private static readonly Func<string, int> Parser = Parse;

    public static Type HelperType => typeof(ControlsHelper);

    public async Task<int> RunAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(1, ct);
            return Parser("1");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return -1;
        }
    }

    private static int Parse(string s) => int.Parse(s);
}

internal sealed class ControlsHelper;
