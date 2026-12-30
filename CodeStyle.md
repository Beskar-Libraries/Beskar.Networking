# Beskar.Networking Code Style & Engineering Guide

This document defines the coding standards, architectural rules, and conventions for `Beskar.Networking`. All contributors should follow this guide alongside [.editorconfig](.editorconfig).

## Guiding Philosophy (B.E.S.K.A.R.)

Performance, memory discipline, and craftsmanship are treated as one discipline:

* **B - Byte-Exact:** Treat memory as a first-class resource; prefer stack buffers, pooled owners, and zero wasted allocations.
* **E - Elegant:** Deliver high performance without pointer soup; keep public APIs clean, idiomatic, readable, and minimal.
* **S - Span-First:** Build parsing, framing, hashing, and formatting around `Span<T>`, `ReadOnlySpan<T>`, `System.IO.Pipelines`, and compile-time source generation.
* **K - Known-Cost:** Guarantee deterministic execution with no hidden allocations, reflection overhead, or surprise GC pauses on hot paths.
* **A - AOT-Native:** Stay reflection-free, trim-safe, and engineered for modern .NET NativeAOT performance.
* **R - Refined:** Keep implementations disciplined, focused, and free of non-essential dependencies.

---

## File & Type Organization

* **One Top-Level Type Per File:** Declare only one top-level type (`class`, `struct`, `record`, `record struct`, `interface`, `enum`, or `delegate`) per `.cs` file. Small option classes, event contexts, enums, attributes, and specs each belong in their own dedicated file.
* **File Naming:** Name every `.cs` file after its declared type, or `<TypeName>.<Responsibility>.cs` for `partial` splits.
* **File-Scoped Namespaces:** Always use file-scoped namespaces (e.g., `namespace Beskar.Networking.Transports.Tcp;`).
* **Clean `using` Directives:** Place `using` directives outside the namespace with `System.*` directives sorted first. Avoid inline fully qualified namespace prefixes in code except where required to resolve ambiguity or in generated code (`global::`).
* **Solution & Folder Placement:**
  * Use Central Package Management via `Directory.Packages.props` and shared properties in `Directory.Build.props`.
  * Place all test projects under `Tests/` and register them under `/Tests/` in `Beskar.Networking.slnx`.

---

## Formatting & Whitespace

* **3-Space Indentation:** Use exactly **3 spaces** for indentation across C#, MSBuild project files, and source-generated C# output. Never use tabs or 4-space indentation in C# files.
* **Line Endings & Encoding:** Use LF (`\n`), UTF-8 without BOM, trimmed trailing whitespace, and a single trailing newline at end of file.
* **Braces & Layout:** Use Allman-style braces (new line before `{`, `else`, `catch`, and `finally`).
* **Logical Vertical Spacing:** Separate distinct conceptual sections inside methods (guards/validation, setup, processing blocks, control-flow blocks, cleanup, `return`) with a single blank line. Avoid double blank lines and avoid blank lines immediately after `{` or before `}`.
* **Prose Punctuation:** Avoid em-dashes and en-dashes in documentation, release notes, and comments; use a plain hyphen (`-`) or semicolon (`;`) instead.

---

## C# Language & Style Conventions

* **Implicit Typing (`var`):** Prefer `var` for local variables whenever the type is clear.
* **Explicit Accessibility Modifiers:** Always specify explicit access modifiers on all types and members, including an explicit `public` modifier on every interface member (methods, properties, indexers, events, and `static abstract` members).
* **Naming Conventions:**
  * Types, methods, properties, constants, and `public`/`internal`/`protected` fields: `PascalCase`.
  * Interfaces: `IPascalCase`; generic type parameters: `TPascalCase`.
  * Private instance fields: `_camelCase`.
* **Extension Blocks:** Prefer C# 14 `extension(...)` blocks for new extension methods and properties rather than legacy `this T` parameter syntax.
* **Collection Expressions & UTF-8 Literals:** Prefer C# collection expressions (`[]`, `[a, b]`) over `Array.Empty<T>()` or `new[] { ... }`, and `"..."u8` UTF-8 string literals for wire protocol constants.
* **Explicit `IFormatProvider`:** Always pass `CultureInfo.InvariantCulture` (or an explicit `IFormatProvider`) to `Parse`, `TryParse`, `ToString`, and `TryFormat` whenever an overload accepts one.
* **Result Handling & Null Safety:**
  * Never use `.Success!` on `Result<TSuccess, TError>` in library code, hosts, or examples, and avoid the null-forgiving operator (`!`) in normal code.
  * Check `result.HasValue` or `result.Failed` (which carry `[MemberNotNullWhen]` annotations) or use explicit null checks (`is not null`, pattern matching, `ArgumentNullException.ThrowIfNull`).
* **XML Documentation Comments:**
  * Document all public types and members in English.
  * Keep member `<summary>` tags concise and single-line (`/// <summary>Gets the active session count.</summary>`) unless the description genuinely spans multiple lines; use multi-line `<summary>` blocks for top-level types.
* **Empty `catch` Blocks:** Never leave an intentionally empty `catch` block blank in non-test code; include `// ignored` inside the block.

---

## Performance, Memory & NativeAOT

* **Span-First Hot Paths:** Prefer `Span<T>`, `ReadOnlySpan<T>`, `Memory<T>`, `ReadOnlyMemory<T>`, `ReadOnlySequence<byte>`, and `IBufferWriter<T>` over intermediate `string` or `byte[]` allocations.
* **Stack & Pooled Buffers:** Use `stackalloc` for small bounded buffers and `Beskar.Memory` pooled owners/writers (`SpanOwner<T>`, `MemoryOwner<T>`, `BufferWriter<T>`, `ByteReader`, `ByteWriter`, `Result<TSuccess, TError>`, `VoidResult<TError>`) for larger buffers; dispose owners deterministically in `finally` or `using`.
* **Zero Reflection & Low Allocation:** Avoid reflection, LINQ, boxing, and closure allocations on network/protocol hot paths.
* **Logging & Telemetry:** Instrument metrics through `System.Diagnostics.Metrics` (`Meter`) rather than ad-hoc counters. Whenever `ILogger` is used, use compile-time `[LoggerMessage]` partial methods in `<TypeName>.Logs.cs` instead of boxing `LogInformation`/`LogWarning`/`LogError` calls.

---

## Security & Concurrency Hardening

* **Constant-Time Crypto & Key Zeroization:** Use `CryptographicOperations.FixedTimeEquals` for secret/MAC/hash checks and zero sensitive key buffers in `finally` blocks (`CryptographicOperations.ZeroMemory`).
* **Fail Closed & Strict Wire Validation:** Reject malformed frames, invalid UTF-8/header characters, expired credentials/leases, and out-of-range sizes before processing or allocating.
* **Shield User Callbacks:** Guard user-supplied event handlers and observer callbacks so callback exceptions do not corrupt transport/broker state or leak connections.
* **Concurrency & Buffer Ownership:** Avoid TOCTOU races between expiry checks and dictionary removals, avoid mutating shared non-thread-safe state across concurrent tasks, and handle pipe/stream disposal cleanly when peer connections abort mid-write.

---

## Roslyn Source Generators

* **Target & Dependencies:** Target `netstandard2.0` with `<EnforceExtendedAnalyzerRules>true</EnforceExtendedAnalyzerRules>`, `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>`, `PolySharp` (`PrivateAssets="all"`), and shared helpers from `Generators/Beskar.Generators.Common`.
* **Incremental Cacheability:** Never store Roslyn `ISymbol`, `SyntaxNode`, `SemanticModel`, `Location`, `Compilation`, or reference-compared collections (`T[]`, `List<T>`, `Dictionary<,>`) inside pipeline models. Project everything into immutable, value-equatable `readonly record struct` specs backed by `SequenceArray<T>`.
* **Fast-Path Transforms:** Prefer `SyntaxValueProvider.ForAttributeWithMetadataName`, check `CancellationToken` early, and reject non-matching candidates cheaply before allocating formatted names.
* **Generated File Hygiene:** Emit `// <auto-generated/>`, `#nullable enable`, and `#pragma warning disable CS1591, CS0618, CS0612` at the top of every generated file so strict consumer builds (`GenerateDocumentationFile`, `TreatWarningsAsErrors`, `Nullable=disable`, `ImplicitUsings=disable`) compile cleanly.
* **Packaging Hygiene:** Keep internal-only analyzer packages excluded from consumer dependency graphs (`PrivateAssets="analyzers;build;buildTransitive"`), and verify transitive analyzer flow (`PrivateAssets="none"`) when bundling a generator for downstream NuGet consumers.

---

## Testing Conventions

* **Framework:** Write tests using **TUnit** on `Microsoft.Testing.Platform`.
* **Determinism:** Keep tests 100% deterministic; avoid flaky timing assumptions, unbounded sleeps, or shared mutable global state (such as unfiltered static `MeterListener` captures or fixed colliding ports).
* **Test Naming:** Use descriptive PascalCase method names without underscores for new tests (e.g., `ConnectAsyncReturnsErrorWhenEndpointUnreachable`).
* **Zero Comments in Test Files:** Keep test `.cs` files strictly comment-free (no inline, block, or XML comments).
* **Generator Cacheability Tests:** Verify custom Roslyn source generators with `CSharpGeneratorDriver` (`trackIncrementalGeneratorSteps: true`) asserting `IncrementalStepRunReason.Cached` / `Unchanged` on unrelated edits.
