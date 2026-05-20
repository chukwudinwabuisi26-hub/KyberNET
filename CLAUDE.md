# CLAUDE.md

Guidance for Claude Code when working in this directory.

## Relevant documentation

| Resource                                   | What it covers                                 |
| :----------------------------------------- | :--------------------------------------------- |
| `../docs/nist.fips.203.pdf`               | NIST FIPS 203 specification (ML-KEM)           |
| `../docs/kyber-specification-round3-*.pdf` | Kyber Round 3 specification                    |

The library multi-targets `net10.0` and `netstandard2.1`, avoid APIs not available on netstandard2.1.

## Build and test

```bash
dotnet build                                          # build the solution
dotnet test                                           # all tests
dotnet test --filter "TestCategory!=Comprehensive"    # skip slow BC cross-validation
dotnet test --filter "FullyQualifiedName~ModMathTest" # tests by class name
dotnet test --filter "TestCategory=SHA3_256"          # tests by category
dotnet run --project test/KyberNET.Testing.Benchmark  # benchmarks
```

## Directory layout

```
kybernet.slnx
Directory.Build.props
Directory.Packages.props
global.json
src/KyberNET/
├── Api/                  # public surface: MlKem512, MlKem768, MlKem1024
├── Constants/            # KyberParameter, KyberConstants, PrecomputedTables
├── Exceptions/
├── Hashing/              # custom Keccak/SHA-3 stack (SHA3_256, SHAKE128, etc.)
├── Infrastructure/       # ModMath, PolyMath, Sampling, BitOps, Encoding, Subtle
├── Internal/             # KyberAgreement (K-PKE / ML-KEM operations)
├── Keys/                 # key and ciphertext container types
├── KyberKeyGenerator.cs
├── PkeKeyGenerator.cs
├── IRandomProvider.cs
└── DefaultRandomProvider.cs
test/
├── KyberNET.Testing.Unit/         # fast unit tests, organized by namespace
├── KyberNET.Testing.Integration/  # end-to-end API tests
├── KyberNET.Testing.Kat/          # NIST KAT vectors + Bouncy Castle cross-validation
└── KyberNET.Testing.Benchmark/    # performance harness (run with `dotnet run`)
```

The `Comprehensive` test category (10,000 Bouncy Castle iterations, ~46s) should be skipped during routine development. Use `BouncyCastleQuick` or `KAT` for faster feedback.

## Coding conventions

- Declare locals with `var` when the type is clear from the right-hand side
- Always use braces for single-statement blocks (`if`, `for`, `using`, etc.)
- Tests follow `// Arrange`, `// Act`, `// Assert` section comments
- Test classes use MSTest with nested `[TestClass]` grouped by method under test
