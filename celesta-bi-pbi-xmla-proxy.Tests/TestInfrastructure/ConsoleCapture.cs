using System;
using System.IO;
using System.Threading.Tasks;

namespace Celesta.Bi.Pbi.XmlaProxy.Tests.TestInfrastructure;

internal static class ConsoleCapture
{
    /// <summary>Runs an action and returns what it logged. Safe because xunit.runner.json disables parallelism.</summary>
    public static async Task<string> RunAsync(Func<Task> action)
    {
        var original = Console.Out;
        using var captured = new StringWriter();
        Console.SetOut(captured);
        try
        {
            await action();
        }
        finally
        {
            Console.SetOut(original);
        }

        return captured.ToString();
    }
}
