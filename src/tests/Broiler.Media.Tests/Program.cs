using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Broiler.Media.Tests;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        if (args.Length != 0)
            return await DemuxReleaseChecks.RunAsync(args).ConfigureAwait(false);

        var tests = new List<(string Name, Func<ValueTask> Body)>()
        {
            // Keep explicit tests registered below.
        };
        CatalogTests.Register(tests);
        ArchitectureTests.Register(tests);
        ContainerTests.Register(tests);
        DemuxFixtureTests.Register(tests);
        DemuxReaderTests.Register(tests);
        Mp4FragmentTests.Register(tests);
        MatroskaDemuxTests.Register(tests);
        AudioContainerTests.Register(tests);
        CapabilityAndDemuxerTests.Register(tests);
        MatroskaMuxTests.Register(tests);
        DemuxReleaseChecks.Register(tests);
        XmpMetadataTests.Register(tests);

        int passed = 0;
        var failures = new List<string>();
        Console.WriteLine($"Running {tests.Count} media foundation test(s)...\n");

        foreach ((string name, Func<ValueTask> body) in tests)
        {
            try
            {
                await body().ConfigureAwait(false);
                passed++;
                Console.WriteLine($"  [PASS] {name}");
            }
            catch (Exception ex)
            {
                failures.Add(name);
                Console.WriteLine($"  [FAIL] {name}");
                Console.WriteLine($"         {ex.GetType().Name}: {ex.Message}");
            }
        }

        Console.WriteLine();
        Console.WriteLine($"{passed}/{tests.Count} passed, {failures.Count} failed.");
        return failures.Count;
    }
}

