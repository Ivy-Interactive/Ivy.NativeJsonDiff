# Ivy.NativeJsonDiff

High-performance RFC 6902 JSON Patch diff powered by Rust FFI.

## Overview

`Ivy.NativeJsonDiff` provides a .NET wrapper around a Rust native library that computes JSON Patch (RFC 6902) diffs between two JSON documents. The Rust implementation delivers high performance for large JSON trees.

## Installation

```bash
dotnet add package Ivy.NativeJsonDiff
```

## Usage

```csharp
using System.Text;
using System.Text.Json.Nodes;
using Ivy.NativeJsonDiff;

var oldJson = Encoding.UTF8.GetBytes("""{"name":"Alice","age":30}""");
var newJson = Encoding.UTF8.GetBytes("""{"name":"Alice","age":31}""");

JsonNode? patch = NativeJsonDiff.ComputePatch(oldJson, newJson);
// Returns: [{"op":"replace","path":"/age","value":31}]
```

## Building from Source

### Prerequisites

- .NET 10.0 SDK
- Rust toolchain (stable)

### Build

```bash
cd src/RustServer
cargo build --release

cd ../Ivy.NativeJsonDiff
dotnet build
```

## License

Apache-2.0
