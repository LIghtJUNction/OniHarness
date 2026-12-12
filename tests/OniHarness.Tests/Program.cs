using System.Diagnostics;
using System.Text.Json;
using OniHarness;

string root = Directory.GetCurrentDirectory();
string cli = Path.Combine(root, "src/OniHarness.Cli/bin/Release/net10.0/OniHarness.Cli.dll");
string fixture = Path.Combine(root, "tests/RunnerFixtures/bin/Release/net10.0/RunnerFixtures.dll");
string scratch = Directory.CreateTempSubdirectory("oniharness-tests-").FullName;
int passed = 0;
try
{
    await Test("control notifications detect atomic leases and ignore telemetry writes", async () =>
    {
        string directory = Directory.CreateDirectory(Path.Combine(scratch, "control")).FullName;
        using var signals = new OniHarness.Runtime.ControlFileSignals(directory);
        Check.That(signals.Consume() && !signals.Consume(), "Initial control read was not requested once.");
        File.WriteAllText(Path.Combine(directory, "status.json"), "{}");
        await Task.Delay(100);
        Check.That(!signals.Consume(), "Own status writes trigger control feedback.");
        string temporary = Path.Combine(directory, "lease.tmp");
        File.WriteAllText(temporary, "{}");
        File.Move(temporary, Path.Combine(directory, "run-lease.json"));
        await AwaitSignal(signals);
        // A fresh observer cannot mistake a delayed create event for deletion.
        using var deletionSignals = new OniHarness.Runtime.ControlFileSignals(directory);
        Check.That(deletionSignals.Consume(), "Missing initial read.");
        File.Delete(Path.Combine(directory, "run-lease.json"));
        await AwaitSignal(deletionSignals);
    });
    await Test("runtime hooks select the exact nongeneric overload", () =>
    {
        var method = OniHarness.Runtime.RuntimeMethods.RequireNonGeneric(typeof(UiFactoryFixture), "Create", typeof(object), typeof(bool));
        Check.That((string)method.Invoke(null, [new object(), true])! == "native-ui", "Selected a generic or unrelated overload.");
        try
        {
            OniHarness.Runtime.RuntimeMethods.RequireNonGeneric(typeof(UiFactoryFixture), "Create", typeof(int));
            throw new InvalidOperationException("Missing signature was accepted.");
        }
        catch (MissingMethodException) { }
        return Task.CompletedTask;
    });
    await Test("invalid scenarios are rejected before native execution", () =>
    {
        Reject(() => new Scenario { Width = -1 }.Validate());
        Reject(() => new Scenario { SecondsPerStep = float.NaN }.Validate());
        Reject(() => new Scenario { Fill = new() { Mass = -1 } }.Validate());
        Reject(() => new Scenario { Regions = [new() { X = 15, Width = 100 }] }.Validate());
        Reject(() => new Scenario { Assertions = [new() { Kind = "typo" }] }.Validate());
        Reject(() => JsonSerializer.Deserialize<Scenario>("{\"stpes\":5}", HarnessJson.Options));
        new Scenario().Validate();
        return Task.CompletedTask;
    });
    await Test("scenario JSON errors identify the failing file during discovery", async () =>
    {
        string directory = Directory.CreateDirectory(Path.Combine(scratch, "scenarios")).FullName;
        File.WriteAllText(Path.Combine(directory, "01-valid.json"), "{}");
        string file = Path.Combine(directory, "02-invalid.json");
        foreach (var (json, detail) in new[]
        {
            ("", "Empty JSON document"),
            (" \t\r\n", "Empty JSON document"),
            ("{\n\"steps\": }", "LineNumber: 1"),
            ("{\"width\":\"abc\"}", "$.width")
        })
        {
            File.WriteAllText(file, json);
            var result = await Cli("test", directory, "--filter", "never-match");
            Check.That(result.ExitCode == 2 && result.StandardOutput.Length == 0 &&
                result.StandardError.Contains(file) && result.StandardError.Contains(detail), result.StandardError);
        }
    });
    await Test("assertions detect changed physical outcomes", () =>
    {
        var initial = new Snapshot(1, 1, [0], [1], [300]);
        var final = new Snapshot(1, 1, [0], [2], [400]);
        Reject(() => new Expectation { Kind = "massConserved" }.Verify(initial, final));
        Reject(() => new Expectation { Kind = "cellTemperature", Max = 350 }.Verify(initial, final));
        Reject(() => new Snapshot(1, 1, [0], [float.NaN], [300]).ValidateFinite());
        Check.That(initial.Fingerprint() != final.Fingerprint(), "Changed states have the same fingerprint.");

        // Test Communicating Vessels Equilibrium Assertion
        var vesselsInit = new Snapshot(3, 3, [0, 0, 0, 0, 0, 0, 0, 0, 0], [10, 0, 10, 10, 0, 10, 0, 0, 0], [300, 300, 300, 300, 300, 300, 300, 300, 300]);
        var vesselsBalanced = new Snapshot(3, 3, [0, 0, 0, 0, 0, 0, 0, 0, 0], [5, 0, 5, 5, 0, 5, 0, 0, 0], [300, 300, 300, 300, 300, 300, 300, 300, 300]);
        new Expectation { Kind = "communicatingVesselsEquilibrium", X = 0, X2 = 2, AbsoluteTolerance = 1.0 }.Verify(vesselsInit, vesselsBalanced);
        return Task.CompletedTask;
    });
    await Test("custom geometry, buildings and telemetry data collection", () =>
    {
        var scenario = new Scenario
        {
            Name = "Geometry and telemetry test",
            Width = 16,
            Height = 16,
            Buildings = [new() { BuildingDef = "Tile", X = 5, Y = 5, Element = "Granite", Mass = 500 }],
            PointsRegions = [new() { Points = [new(3, 3), new(4, 4)], Cell = new() { Element = "Granite" } }],
            PolygonRegions = [new() { Vertices = [new(1, 1), new(3, 1), new(2, 3)], Cell = new() { Element = "Granite" } }]
        };
        scenario.Validate();

        var collector = new SimulationDataCollector(scenario);
        collector.AddProbe("Center", 8, 8);
        collector.MonitorColumn("Col8", 8);
        collector.MonitorRegion("Box", 2, 2, 4, 4);

        var snap = new Snapshot(16, 16, new ushort[256], Enumerable.Repeat(100f, 256).ToArray(), Enumerable.Repeat(300f, 256).ToArray());
        var sample = collector.Record(0, snap);
        Check.That(sample.TotalMass == 25600, "Collector miscalculated total mass.");
        string csv = collector.ToCsv();
        Check.That(csv.Contains("Step,TimeSeconds,TotalMass"), "CSV missing standard headers.");
        Check.That(csv.Contains("Mass_Center"), "CSV missing probe headers.");
        return Task.CompletedTask;
    });
    await Test("metadata discovery never executes module initializers", () =>
    {
        string sentinel = Path.Combine(scratch, "sentinel");
        Environment.SetEnvironmentVariable("ONIHARNESS_TEST_SENTINEL", sentinel);
        var tests = ManagedTests.Discover(fixture);
        Check.That(tests.Length == 6 && !File.Exists(sentinel), "Discovery executed the test assembly or missed tests.");
        Check.That(AssemblyMetadata.HasMethod(fixture, new("Fixtures", "Success", 0)), "Existing method was missed.");
        Check.That(!AssemblyMetadata.HasMethod(fixture, new("Fixtures", "Missing", 0)), "Missing method was reported present.");
        return Task.CompletedTask;
    });
    await Test("successful managed test executes in the worker", async () =>
    {
        var result = await Cli("test", "--assembly", fixture, "--filter", "Success", "--report", Path.Combine(scratch, "success.json"));
        Check.That(result.ExitCode == 0 && result.StandardOutput.Contains("[PASSED]"), result.StandardOutput + result.StandardError);
        Check.That(File.Exists(Path.Combine(scratch, "sentinel")), "Worker did not execute the module initializer.");
    });
    await Test("assertion and async failures fail the CLI", async () =>
    {
        var result = await Cli("test", "--assembly", fixture, "--filter", "Failure");
        Check.That(result.ExitCode == 1 && result.StandardOutput.Split("[FAILED]").Length == 3, result.StandardOutput);
    });
    await Test("timeout kills and reaps the worker", async () =>
    {
        string pidPath = Path.Combine(scratch, "worker.pid");
        Environment.SetEnvironmentVariable("ONIHARNESS_TEST_WORKER_PID", pidPath);
        var watch = Stopwatch.StartNew();
        var result = await Cli("test", "--assembly", fixture, "--filter", "Hang", "--timeout", "1");
        Check.That(result.ExitCode == 1 && result.StandardOutput.Contains("[TIMEOUT]") && watch.Elapsed.TotalSeconds < 8, result.StandardOutput);
        Check.That(File.Exists(pidPath), "Worker did not start before timeout.");
        int pid = int.Parse(File.ReadAllText(pidPath));
        try
        {
            using var worker = Process.GetProcessById(pid);
            Check.That(worker.HasExited, "Timed-out worker is still alive.");
        }
        catch (ArgumentException) { }
        Environment.SetEnvironmentVariable("ONIHARNESS_TEST_WORKER_PID", null);
    });
    await Test("abrupt worker exit is a crash, not a pass", async () =>
    {
        var result = await Cli("test", "--assembly", fixture, "--filter", "Crash");
        Check.That(result.ExitCode == 1 && result.StandardOutput.Contains("[CRASHED]"), result.StandardOutput);
    });
    await Test("large stdout and stderr are drained with bounded reports", async () =>
    {
        string report = Path.Combine(scratch, "flood.json");
        var result = await Cli("test", "--assembly", fixture, "--filter", "FloodOutput", "--report", report);
        Check.That(result.ExitCode == 0 && new FileInfo(report).Length < 40000 && File.ReadAllText(report).Contains("output truncated"), result.StandardOutput);
    });
    await Test("empty test selections and unknown options fail", async () =>
    {
        Check.That((await Cli("test", "--assembly", fixture, "--filter", "does-not-exist")).ExitCode == 2, "Empty selection passed.");
        Check.That((await Cli("test", "--assembly", fixture, "--timout", "1")).ExitCode == 2, "Unknown option passed.");
    });
    await Test("unknown game binaries are reported unsupported without loading", async () =>
    {
        string game = Path.Combine(scratch, "game");
        Directory.CreateDirectory(Path.Combine(game, "OxygenNotIncluded_Data", "Plugins"));
        Directory.CreateDirectory(Path.Combine(game, "OxygenNotIncluded_Data", "Managed"));
        File.WriteAllText(Path.Combine(game, "OxygenNotIncluded_Data", "Plugins", "libSimDLL.so"), "not a native library");
        File.WriteAllText(Path.Combine(game, "OxygenNotIncluded_Data", "Managed", "Assembly-CSharp.dll"), "not a managed assembly");
        var result = await Cli("doctor", "--game-path", game);
        Check.That(result.ExitCode == 2 && result.StandardOutput.Contains("unsupported"), result.StandardOutput);
        Reject(() => new NativeWorld(GameInstallation.Inspect(game), new Scenario()));
    });
    Console.WriteLine($"PASS: {passed} game-free behavioral checks.");
    return 0;
}
catch (Exception e) { Console.Error.WriteLine(e); return 1; }
finally
{
    Environment.SetEnvironmentVariable("ONIHARNESS_TEST_SENTINEL", null);
    Environment.SetEnvironmentVariable("ONIHARNESS_TEST_WORKER_PID", null);
    Directory.Delete(scratch, true);
}

async Task Test(string name, Func<Task> body) { await body(); passed++; Console.WriteLine("PASS: " + name); }
async Task AwaitSignal(OniHarness.Runtime.ControlFileSignals signals)
{
    var deadline = Stopwatch.StartNew();
    while (deadline.Elapsed.TotalSeconds < 3)
    {
        if (signals.Consume()) return;
        await Task.Delay(5);
    }
    throw new InvalidOperationException("Control notification was not delivered.");
}
void Reject(Action action)
{
    try { action(); } catch (Exception e) when (e is InvalidDataException or JsonException or NotSupportedException) { return; }
    throw new InvalidOperationException("Expected rejection.");
}
Task<ProcessOutcome> Cli(params string[] arguments)
{
    var start = new ProcessStartInfo("dotnet");
    start.ArgumentList.Add(cli);
    foreach (string argument in arguments) start.ArgumentList.Add(argument);
    return ProcessRunner.RunAsync(start, TimeSpan.FromSeconds(10));
}

static class UiFactoryFixture
{
    public static string Create(object original, bool active) => "native-ui";
    public static T Create<T>(object original, bool active) => default!;
    public static string Create(string original, bool active) => "other-overload";
}
