using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    internal static class AllocationTestProcess
    {
        private const string workerArgument = "--rendering-allocation-worker";
        internal const string SuccessMessage = "Rendering allocation measurement passed.";

        // Run before the xUnit entry point, so discovery/reporting cannot affect the measurement process.
        [ModuleInitializer]
        internal static void RunWorkerIfRequested()
        {
            var args = Environment.GetCommandLineArgs();
            if (args.Length < 2 || args[1] != workerArgument) return;

            try
            {
#if DEBUG
                throw new InvalidOperationException("Allocation measurements require a Release build.");
#else
                if (args.Length != 4 || !Enum.TryParse<RenderingProfileMode>(args[2], out var mode) ||
                    !Enum.IsDefined(mode) || !bool.TryParse(args[3], out var allocate))
                    throw new ArgumentException("Invalid rendering allocation worker arguments.");

                RenderingProfilingTests.MeasureAllocations(mode, allocate);
                Console.WriteLine(SuccessMessage);
                Environment.Exit(0);
#endif
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                Environment.Exit(1);
            }
        }

        internal static async Task<(int ExitCode, string Output)> RunAsync(RenderingProfileMode mode,
            CancellationToken cancellationToken, bool allocateDuringMeasurement = false)
        {
            var directory = AppContext.BaseDirectory;
#if DEBUG
            directory = Path.Combine(directory, "allocation-worker");
#endif
            var assemblyName = typeof(AllocationTestProcess).Assembly.GetName().Name!;
            var executable = Path.Combine(directory, assemblyName + (OperatingSystem.IsWindows() ? ".exe" : ""));
            var start = new ProcessStartInfo(executable)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = directory
            };
            start.ArgumentList.Add(workerArgument);
            start.ArgumentList.Add(mode.ToString());
            start.ArgumentList.Add(allocateDuringMeasurement.ToString());

            using var process = Process.Start(start)
                ?? throw new InvalidOperationException("Could not start the rendering allocation worker.");
            // Killing the worker closes both streams; keep draining output during cancellation as well.
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"Rendering allocation worker exceeded 10 seconds ({mode}).");
            }
            finally
            {
                if (!process.HasExited)
                {
                    try { process.Kill(entireProcessTree: true); }
                    catch (InvalidOperationException) when (process.HasExited) { }
                    // Reap the worker even when the test itself has been canceled.
                    await process.WaitForExitAsync(CancellationToken.None);
                }
            }

            return (process.ExitCode, (await stdout) + (await stderr));
        }
    }
}
