using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace SwiftCollections.Tests.Support;

internal static class NativeAotConsumer
{
    internal static async Task AssertSuccessAsync(string operation)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            ArgumentList = { Path.Combine(AppContext.BaseDirectory, "NativeAot.dll"), operation },
            RedirectStandardError = true,
            UseShellExecute = false
        };
        using var process = Process.Start(start);
        string error = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.True(process.ExitCode == 0, $"{operation} exited with {process.ExitCode}. {error}");
    }
}
