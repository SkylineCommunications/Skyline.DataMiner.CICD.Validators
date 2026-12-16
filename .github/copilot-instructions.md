# Skyline.DataMiner.CICD.Validators — Copilot Instructions

Repository for validating DataMiner protocol (connector) XML files and QAction C# solutions across three check engines:
1. **Protocol Validator (`IValidate` + `ICodeFix`)**: XML checks (`Check*`) and C# Roslyn QAction checks (`CSharp*`) in `Protocol/`.
2. **Major Change Checker (`ICompare`)**: Breaking-change comparisons between old and new protocol versions in `Protocol/`.
3. **Feature Version Checker (`IFeatureCheck`)**: Minimum/maximum DataMiner release version feature detection in `Protocol.Features/`.

## Build & Verification Commands

Run from repository root:

- **Build full solution** (required before `CheckFiles_Xsd` or `RoslynUnitTests`):
  `dotnet build Skyline.DataMiner.CICD.Validators.sln --configuration Release`
- **Targeted check unit test (fast loop)**:
  `dotnet test ProtocolTests/ProtocolTests.csproj --framework net10.0 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.<NamespacePath>.<CheckName>"`
- **Mandatory `ProtocolTests` meta-tests**:
  `dotnet test ProtocolTests/ProtocolTests.csproj --framework net10.0 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.CheckTests|FullyQualifiedName~ProtocolTests.BasicChecks|FullyQualifiedName~ProtocolTests.RoslynUnitTests"`
- **Cross-TFM check verification (`net48` + `net10.0`)**:
  `dotnet test ProtocolTests/ProtocolTests.csproj --framework net48 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.<NamespacePath>.<CheckName>"`
- **Feature & doc generator tests**:
  `dotnet test Protocol.FeaturesTests/Protocol.FeaturesTests.csproj --framework net10.0 --configuration Release --no-build`
  `dotnet test ValidatorErrorsToMarkdownTests/ValidatorErrorsToMarkdownTests.csproj --configuration Release --no-build`

> Note: Building the solution in `Release` updates `schemaLocation` in `ProtocolTests/ValidatorUnitTestProtocols.g.xsd` to `bin\Release\...`; revert that single-line diff before committing unless the XSD schema itself changed.

## Golden Rules

- **Multi-targeting**: `Common`, `Protocol`, `Protocol.Features`, `ProtocolTests`, and `Protocol.FeaturesTests` target `net48;net10.0` with `ImplicitUsings=disable` and `Nullable=disable`. Follow `.editorconfig` (`System.*` usings first; `String.*`, `Int32.*`, `Char.*` for BCL member access).
- **Extend before creating**: Search `Protocol/ErrorMessages.xml` and `Protocol/Tests/` first. Add a new `<ErrorMessage>` to an existing tag/attribute check rather than inventing a new `CheckId` whenever the tag/attribute already has a check.
- **T4 lockstep parity**: `Validator Management Tool` **deletes and regenerates** `Protocol/Error Messages/` from `Protocol/ErrorMessages.xml`. Keep both in exact `ErrorMessagesClass.tt` parity and never add custom logic inside `Protocol/Error Messages/**/*.cs`.
- **Stateless checks & single-file tests**: `IValidate` classes cannot declare fields (except `const` and `Regex`) or properties (`ValidatorChecksShouldNotStoreData`). Keep helper classes (`ValidateHelperBase`, `QActionAnalyzerBase`, `ExtraData`) inside the check's own `.cs` file—never create standalone helper `.cs` files under `Protocol/Tests/`.
- **Check docs**: Every `<ErrorMessage>` needs `Documentation/checks/{Source}/{NamespacePath}/{CheckName}/{Source}_{CategoryId}_{CheckId}_{ErrorId}.md` with `<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->` intact.
- **Domain edge cases**: Always audit `NoProtocol`/`NoSubChildren` null safety, `RTDisplay`/`CrossData`, `duplicateAs` tables, Read/Write pairs, DVE exports, and internal PIDs.

## Skills & Agents Routing

Load skills on demand before editing:

| Task | Load Skill(s) |
|---|---|
| Understand 3 engines, placement, helpers, domain rules | `validator-architecture` |
| Edit `ErrorMessages.xml`, `Error Messages/**/*.cs`, `Documentation/checks/**` | `validator-error-definitions` |
| Implement/modify XML `IValidate`, `ICodeFix`, or `ICompare` | `validator-xml-and-compare-checks` |
| Implement/modify QAction `CSharp*` Roslyn/solution checks | `validator-csharp-qaction-checks` |
| Implement/modify `Protocol.Features` (`IFeatureCheck`) | `validator-feature-checks` |
| Write `ProtocolTests`, Samples, XSD updates, run meta-tests | `validator-testing-and-gates` |

Custom agents available: `validator-check-developer` (end-to-end authoring) and `validator-check-reviewer` (read-only audit).
