using BenchmarkDotNet.Running;
using Ivy.NativeJsonDiff.Benchmarks;

if (args.Contains("--report"))
{
    var artifactsDir = args.SkipWhile(a => a != "--artifacts").Skip(1).FirstOrDefault()
                       ?? "BenchmarkDotNet.Artifacts";
    ReportGenerator.Generate(artifactsDir);
    return;
}

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
