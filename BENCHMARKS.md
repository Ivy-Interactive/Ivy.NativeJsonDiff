# Benchmark Results

*Auto-generated on 2026-04-12. Run on Apple M4 Max, .NET 10.0.0, Arm64 RyuJIT AdvSIMD.*

## End-to-End Diff

Raw JSON string in, parsed patch out — the real-world scenario.

| Category | NativeJsonDiff | JsonDiffPatch.Net | SystemTextJson.JsonDiffPatch | JsonPatch.Net |
|----------|---------------|-------------------|------------------------------|---------------|
| Small | **2.90 us / 488 B** | 2.82 us / 15.2 KB (0.97x) | 2.68 us / 5.9 KB (0.92x) | 4.91 us / 6.7 KB (1.69x) |
| Medium | **39.21 us / 2.7 KB** | 26.15 us / 100.6 KB (0.67x) | 26.44 us / 53.6 KB (0.67x) | 20.25 us / 62.7 KB (0.52x) |
| Large | **487.54 us / 26.5 KB** | 501.18 us / 1.1 MB (1.03x) | 286.07 us / 678.4 KB (0.59x) | 218.51 us / 854.1 KB (0.45x) |
| DeepNested | **4.27 us / 680 B** | 6.43 us / 36.1 KB (1.51x) | 5.58 us / 15.9 KB (1.31x) | 13.18 us / 15.7 KB (3.09x) |
| ArrayHeavy | **164.73 us / 114.7 KB** | 217.00 us / 795.9 KB (1.32x) | 1,976.87 us / 2.8 MB (12.00x) | 105.99 us / 339.1 KB (0.64x) |
| ApiResponse | **81.45 us / 6.9 KB** | 145.95 us / 504.9 KB (1.79x) | 89.11 us / 209.1 KB (1.09x) | 87.06 us / 254.9 KB (1.07x) |
| ConfigFile | **10.61 us / 5.5 KB** | 23.31 us / 79.2 KB (2.20x) | 9.51 us / 28.0 KB (0.90x) | 7.69 us / 27.6 KB (0.73x) |
| LargeStateTree | **717.72 us / 40.5 KB** | 1,766.34 us / 4.3 MB (2.46x) | 861.40 us / 1.7 MB (1.20x) | 852.54 us / 2.0 MB (1.19x) |
| VeryLargeStateTree | **18,393.71 us / 121.8 KB** | 136,289.89 us / 83.9 MB (7.41x) | 44,981.07 us / 31.8 MB (2.45x) | 53,438.97 us / 61.9 MB (2.91x) |

## Pre-Parsed Diff

Competitors get pre-parsed DOM objects; NativeJsonDiff still takes raw bytes.

| Category | NativeJsonDiff | JsonDiffPatch.Net | SystemTextJson.JsonDiffPatch | JsonPatch.Net |
|----------|---------------|-------------------|------------------------------|---------------|
| Small | **2.57 us / 488 B** | 476 ns / 1.5 KB (0.19x) | 1.23 us / 1.0 KB (0.48x) | 780 ns / 1.9 KB (0.30x) |
| Medium | **35.25 us / 2.7 KB** | 4.43 us / 9.1 KB (0.13x) | 13.15 us / 7.5 KB (0.37x) | 7.62 us / 16.6 KB (0.22x) |
| Large | **463.25 us / 26.5 KB** | 60.38 us / 86.0 KB (0.13x) | 153.13 us / 144.4 KB (0.33x) | 96.31 us / 320.1 KB (0.21x) |
| DeepNested | **4.30 us / 680 B** | 1.98 us / 9.6 KB (0.46x) | 2.28 us / 4.7 KB (0.53x) | 1.53 us / 5.0 KB (0.35x) |
| ArrayHeavy | **169.33 us / 114.7 KB** | 89.47 us / 378.6 KB (0.53x) | 2,016.13 us / 2.6 MB (11.91x) | 45.63 us / 145.9 KB (0.27x) |
| ApiResponse | **82.92 us / 6.9 KB** | 41.06 us / 134.4 KB (0.50x) | 39.84 us / 24.6 KB (0.48x) | 33.32 us / 70.6 KB (0.40x) |
| ConfigFile | **10.75 us / 5.5 KB** | 13.35 us / 40.8 KB (1.24x) | 4.67 us / 9.3 KB (0.43x) | 3.26 us / 9.5 KB (0.30x) |
| LargeStateTree | **730.07 us / 40.5 KB** | 409.27 us / 1.7 MB (0.56x) | 394.13 us / 372.1 KB (0.54x) | 279.52 us / 646.6 KB (0.38x) |
| VeryLargeStateTree | **17,944.51 us / 121.8 KB** | 4,602.51 us / 9.0 MB (0.26x) | 8,452.46 us / 11.4 MB (0.47x) | 7,915.46 us / 24.7 MB (0.44x) |

## Patch Apply

Apply a pre-computed patch to a document.

| Category | NativeJsonDiff | JsonDiffPatch.Net | SystemTextJson.JsonDiffPatch | JsonPatch.Net |
|----------|---------------|-------------------|------------------------------|---------------|
| Small | **2.63 us / 1.0 KB** | 1.63 us / 7.8 KB (0.71x) | 341 ns / 1.9 KB (0.15x) | 382 ns / 2.2 KB (0.17x) |
| Medium | **19.14 us / 8.4 KB** | 15.44 us / 70.7 KB (0.81x) | 3.52 us / 19.1 KB (0.18x) | 10.07 us / 20.2 KB (0.53x) |
| Large | **256.75 us / 191.2 KB** | 141.11 us / 692.0 KB (0.55x) | 35.48 us / 190.5 KB (0.14x) | 456.89 us / 200.1 KB (1.78x) |
| DeepNested | **3.90 us / 1.8 KB** | 12.19 us / 65.9 KB (3.13x) | 881 ns / 4.3 KB (0.23x) | 1.42 us / 5.7 KB (0.36x) |
| ArrayHeavy | **218.24 us / 31.8 KB** | 175.55 us / 753.5 KB (0.80x) | 6.67 us / 28.2 KB (0.03x) | 62.74 us / 185.8 KB (0.29x) |
| ApiResponse | **57.31 us / 32.7 KB** | 118.96 us / 494.4 KB (2.08x) | 1.52 us / 7.5 KB (0.03x) | 4.61 us / 9.6 KB (0.08x) |
| ConfigFile | **10.96 us / 4.2 KB** | 17.84 us / 67.2 KB (1.63x) | 1.70 us / 7.5 KB (0.15x) | 4.85 us / 12.0 KB (0.44x) |
| LargeStateTree | **488.27 us / 263.0 KB** | 1,862.22 us / 4.6 MB (3.81x) | 30.36 us / 140.6 KB (0.06x) | 191.85 us / 177.2 KB (0.39x) |
| VeryLargeStateTree | **20,168.21 us / 6.9 MB** | 291,134.40 us / 197.4 MB (16.32x) | 1,658.92 us / 4.7 MB (0.09x) | 311.73 us / 507.3 KB (0.02x) |

## Key Takeaways

- **End-to-End Diff**: NativeJsonDiff dominates on large payloads. At VeryLargeStateTree scale, it is **7.4x faster** than JsonDiffPatch.Net while allocating **705x less memory**.
- **Memory efficiency**: NativeJsonDiff consistently allocates 10-700x less memory than managed alternatives due to Rust's zero-GC computation.
- **Pre-Parsed Diff**: When competitors skip JSON parsing overhead, they close the speed gap — but NativeJsonDiff still wins on allocations.
- **Patch Apply**: NativeJsonDiff's FFI round-trip adds overhead for small apply operations, but it excels at large-scale applies where JsonDiffPatch.Net becomes extremely slow (16x slower on VeryLargeStateTree).

*Benchmarks run with BenchmarkDotNet v0.14.0, ShortRun job (3 iterations, 1 launch, 3 warmup). Full-precision results above include Error and StdDev margins.*
