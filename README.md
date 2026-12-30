# ExternalMergeSortDotNet

[![CI](https://github.com/maXA1m/ExternalMergeSortDotNet/actions/workflows/ci.yml/badge.svg)](https://github.com/maXA1m/ExternalMergeSortDotNet/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

An educational C# / .NET implementation of **External Merge Sort** for sorting text files that exceed available RAM (e.g., 10 GB–100 GB+).

Includes both **k-way min-heap merge** (`HeapMerger`) and **two-way recursive merge** (`TwoWayRecursiveMerger`), a test file generator utility, and an NUnit test suite.

## Problem Statement

Given a large text file where each line follows the format `<Number>. <String>`:

```text
415. Apple
30432. Something something something
1. Apple
32. Cherry is the best
2. Banana is yellow
```

Both the `Number` and `String` parts may repeat across lines. Produce a sorted output file ordered by:
1. The `String` part (lexicographical / ordinal ascending).
2. The `Number` part (numeric ascending) when the `String` parts are equal.

Expected output for the example above:

```text
1. Apple
415. Apple
2. Banana is yellow
32. Cherry is the best
30432. Something something something
```

## How It Works

External merge sort splits the work into two phases so memory usage stays bounded regardless of file size:

1. **Split & Sort (`FixedSizeChunkPreparator`)**
   - Streams the input file sequentially into fixed-size chunks bounded by a configurable byte limit (and available memory).
   - Sorts each chunk in memory (`List<T>.Sort()`, which uses IntroSort) and writes it to a temporary sorted run file.

2. **Merge (`IMerger<T>`)**
   - **`HeapMerger<T>` (default, recommended):** Performs a $k$-way merge using a min-heap (`PriorityQueue`). Reads all sorted runs in $O(N \log K)$ time with minimal disk I/O passes (using bounded fan-in multi-pass merging when chunk counts exceed the open-file limit).
   - **`TwoWayRecursiveMerger<T>`:** Recursively merges pairs of sorted runs in a binary merge tree. Simpler conceptually, but performs $O(\log K)$ full disk read/write passes.

## Project Structure

| Project | Description |
| --- | --- |
| `LargeFileSort` | External merge sort implementation and CLI runner |
| `TestFileGeneratorTool` | Utility for generating large random test files with duplicate string keys |
| `Tests` | NUnit unit and integration test suite |

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Build & Test

```bash
dotnet build
dotnet test
```

> Large multi-GB stress tests are marked `[Explicit]` so `dotnet test` completes in seconds. Run them manually from your IDE or with `--filter "Category=Stress"` if you want to benchmark multi-GB files.

### Run

Generate a sample unsorted file (e.g., 100 MB with an optional seed):

```bash
dotnet run --project TestFileGeneratorTool -- unsorted.txt 100 --seed 42
```

Sort the file (defaults to `--merger heap` and `--chunk-mb 500`):

```bash
dotnet run --project LargeFileSort -- unsorted.txt --merger heap --chunk-mb 250
```

Both tools also support `--help` and fall back to interactive prompts when run without arguments.

## License

This project is licensed under the [MIT License](LICENSE).
