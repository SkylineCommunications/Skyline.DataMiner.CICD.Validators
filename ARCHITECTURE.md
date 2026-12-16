# Architecture

`Skyline.DataMiner.CICD.Validators` provides static validation, breaking-change detection, automated code fixes, and DataMiner minimum/maximum version feature detection for DataMiner protocol (connector) XML files and QAction C# solutions.

---

## 1. Published NuGet Packages & Solution Topology

The repository produces three core NuGet packages (`net48` and `net10.0`) plus CLI, documentation, and code-generation tools:

```mermaid
graph TD
    Common["Common<br/>(Skyline.DataMiner.CICD.Validators.Common)"]
    Features["Protocol.Features<br/>(Skyline.DataMiner.CICD.Validators.Protocol.Features)"]
    Protocol["Protocol<br/>(Skyline.DataMiner.CICD.Validators.Protocol)"]
    Tool["Skyline.DataMiner.CICD.Tools.Validator<br/>(dotnet CLI Tool)"]

    CommonTesting["Common.Testing"]
    CommonTests["CommonTests"]
    ProtocolTests["ProtocolTests<br/>(Check Tests + Meta-Tests)"]
    FeaturesTests["Protocol.FeaturesTests<br/>(Feature Tests + GenericFeatureTests)"]

    Xml["Protocol/ErrorMessages.xml<br/>(Single Source of Truth)"]
    VMT["Validator Management Tool<br/>(net48 WPF Generator)"]
    VEM["ValidatorErrorsToMarkdown<br/>(DocFX Generator)"]
    Docs["Documentation/checks/<br/>(Markdown + DocFX)"]
    SchemaGen["ProtocolTests.SchemaGenerator<br/>(ValidatorUnitTestProtocols.g.xsd)"]
    ExportXlsx["ExportErrorMessages<br/>(Release Excel Exporter)"]

    Protocol --> Common
    Protocol --> Features
    Features --> Common
    Tool --> Protocol

    CommonTesting --> Common
    ProtocolTests --> Protocol
    ProtocolTests --> CommonTesting
    FeaturesTests --> Features
    FeaturesTests --> CommonTesting

    VMT -->|Reads & Writes| Xml
    VMT -->|Deletes & Regenerates| Protocol
    VMT -->|Scaffolds once| ProtocolTests
    VMT -->|Scaffolds once| Docs
    VEM -->|Reads| Xml
    VEM -->|Injects tables & TOC into| Docs
    ExportXlsx -->|Reads| Xml
    SchemaGen -->|Generates XSD| ProtocolTests
```

| Project | Role | Target Frameworks |
|---|---|---|
| `Common` | Shared enums (`Category`, `Severity`, `Certainty`, `FixImpact`, `Source`), `IValidator`, `IValidationResult`, `ProtocolInputData`, settings, and suppression managers. | `net48;net10.0` |
| `Protocol` | Check engines (`Validator.RunValidate`, `Validator.RunCompare`, `Validator.ExecuteCodeFix`), `Protocol/ErrorMessages.xml`, generated `Error Messages/`, check implementations (`Tests/`), and shared `Helpers/`. | `net48;net10.0` |
| `Protocol.Features` | `VersionChecker.GetUsedFeatures` and `IFeatureCheck` implementations mapping XML/C# constructs to DataMiner release versions and release notes. | `net48;net10.0` |
| `Skyline.DataMiner.CICD.Tools.Validator` | `dotnet` CLI tool (`validate` / `compare`) used in CI pipelines and local runs. | `net10.0` |
| `ProtocolTests` | Per-check unit tests (`Validate`, `CodeFix`, `Compare`, `ErrorMessages`, `Attribute`) and solution-wide Roslyn/reflection/XSD meta-tests (`CheckUnitTests.cs`). | `net48;net10.0` |
| `Protocol.FeaturesTests` | Per-feature tests and `GenericFeatureTests` metadata validation. | `net48;net10.0` |
| `Validator Management Tool` | Windows WPF GUI (`net48`) that edits `Protocol/ErrorMessages.xml` and executes T4 templates (`ErrorMessagesClass.tt`, `TestsClass.tt`, `UnitTestClass.tt`). | `net48` |
| `ValidatorErrorsToMarkdown` | Console tool that expands `<!-- DON'T TOUCH ME ... -->` markers in `Documentation/checks/` with Markdown descriptions, property tables, autofix warnings, and `toc.yml` for DocFX. | `net10.0` |
| `ProtocolTests.SchemaGenerator` | Post-build generator producing `ProtocolTests/ValidatorUnitTestProtocols.g.xsd` from `Skyline.DataMiner.XmlSchemas.Protocol`. | `net48` |
| `ExportErrorMessages` | Exports `Protocol/ErrorMessages.xml` into an Excel release artifact on tagged releases. | `net10.0` |

**Multi-Targeting Constraint:** Core libraries and test projects compile with `ImplicitUsings=disable` and `Nullable=disable` against both `net48` and `net10.0`. Production code in `Common`, `Protocol`, and `Protocol.Features` must stay compatible with `.NET Framework 4.8` APIs and C# conventions defined in `.editorconfig`.

---

## 2. External DataMiner CICD Dependencies

The validator builds on Skyline's CICD parsing and analysis libraries rather than raw `System.Xml` traversal alone:

- **`Skyline.DataMiner.CICD.Models.Protocol`**:
  - **Read model (`IProtocolModel`)**: Strongly typed read access to `Protocol`, `Params`, `QActions`, `Triggers`, `Actions`, `Groups`, `Timers`, `HTTP`, `ExportRules`, `TreeControls`, etc., plus `RelationManager` and `Mappings` (`TryGetObjectByKey`) for O(1) lookups and Read/Write or Table/Column resolution.
  - **Edit model (`Skyline.DataMiner.CICD.Models.Protocol.Edit.Protocol`)**: Typed XML mutation layer used by `ICodeFix` (e.g., `context.Protocol.Params.Get(readParam)`).
  - **Exported DVE discovery (`model.GetAllExportedProtocols()`)**: Synthesizes virtual protocol models for every DVE table export.
  - **QAction compilation (`QActionCompilationModel` / `CompiledQActionProject`)**: Lazily builds Roslyn `SyntaxTree`, `SemanticModel`, and `Solution` models for both XML-embedded `<QAction>` elements and full `.sln`/`.slnx`-backed QAction solutions.
- **`Skyline.DataMiner.CICD.Parsers.Common`**: Provides `Xml.XmlDocument` (with `FirstCharOffset` token positions) and `XmlEdit.XmlDocument` (`EditNode` for low-level attribute/element mutations when the typed Edit model does not expose a shortcut).
- **`Skyline.DataMiner.CICD.CSharpAnalysis` & `CSharpAnalysis.Protocol`**: Provides `CSharpAnalyzerBase`, `RoslynVisitor`, `CallingMethodClass`, `Value`, and DataMiner-specific semantic helpers (`IsSLProtocol`, `IsNotifyProtocol`, `IsParameterClass`, etc.).

---

## 3. Execution Pipelines

```mermaid
flowchart LR
    subgraph Input["ProtocolInputData"]
        M["IProtocolModel + RelationManager"]
        D["XmlDocument"]
        Q["QActionCompilationModel (Lazy Roslyn)"]
    end

    subgraph E1["1. Validator (Validator.RunValidate)"]
        TC1["TestCollector.GetAllValidateTests()<br/>Ordered by TestOrder: Pre1 -> Mid -> Post1"]
        Main["Validate Main Protocol<br/>(ValidatorContext + CrossData + Helpers)"]
        DVE["Validate Exported DVE Protocols<br/>(.WithDveExport(tablePid, name))"]
        Grp["Validator.GroupResults<br/>(>=10 results with same GroupDescription)"]
        Bub1["DoSeverityBubbleUp()"]
        TC1 --> Main --> Grp
        TC1 --> DVE --> Grp
        Grp --> Bub1
    end

    subgraph E2["2. Major Change Checker (Validator.RunCompare)"]
        TC2["TestCollector.GetAllCompareTests()"]
        Cmp["Compare(MajorChangeCheckContext)<br/>PreviousProtocolModel vs NewProtocolModel"]
        Bub2["DoSeverityBubbleUp()"]
        TC2 --> Cmp --> Bub2
    end

    subgraph E3["3. CodeFix (Validator.ExecuteCodeFix)"]
        CF["((ICodeFix)result.Test).Fix(CodeFixContext)<br/>Mutates Edit.Protocol / XmlEdit.XmlDocument"]
    end

    subgraph E4["4. Feature Version Checker (VersionChecker.GetUsedFeatures)"]
        FC["Min/MaxDataMinerVersionsAttribute Discovery<br/>CheckIfUsed(FeatureCheckContext)"]
    end

    Input --> E1
    Input --> E2
    E1 -.->|ValidationResult| E3
    Input --> E4
```

### 3.1 Protocol Validator (`Validator.RunValidate`)

1. **Test Discovery & Ordering**: `TestCollector.GetAllValidateTests()` uses reflection to instantiate every class in `Protocol` implementing `IValidate` with an active `[Test(CheckId.<Name>, Category.<Cat>, TestOrder)]` attribute. Tests are cached and sorted by `TestOrder`:
   - `TestOrder.Pre1` (`100`)
   - `TestOrder.Mid` (`200`, default)
   - `TestOrder.Post1` (`300`)
2. **Main Protocol Pass (`ValidateProtocol`)**:
   - Creates a single `ValidatorContext` per validation pass (holding lazy `CompiledQActions`, `CrossData`, and `HelperCollection`).
   - If `ProtocolModel` is null, emits synthetic result `0.0.0`. If `<QActions>` exist in XML but `CompiledQActions` is empty (no compilation provider), emits warning `0.0.1` (`"C# checks could not be executed."`).
   - Executes each check's `Validate(ValidatorContext)` wrapped in `Validator.GroupResults(...)`. When a check yields **10 or more** top-level results sharing the same non-empty `GroupDescription`, `GroupResults` wraps them into a parent `ValidationResult` whose `Description` is `GroupDescription` and `HasCodeFix` is `false`.
3. **Cross-Check Communication (`CrossData` & `CheckRTDisplayTag`)**:
   - Checks running in `Pre1` or `Mid` (for example `CheckMonitoredTag`, `CheckTrendingAttribute`, `CheckPositionsTag`, `CheckOptionsAttribute`, `CheckNameTag`) call `context.CrossData.RtDisplay.AddParam(param, rtDisplayError)` to register parameters where `<Display><RTDisplay>true</RTDisplay></Display>` is allowed (`result: null`) or required (`result: Error.*`).
   - `CheckRTDisplayTag` is decorated with `TestOrder.Post1` so it runs **after** all `Pre1`/`Mid` checks and reads `context.CrossData.RtDisplay.GetParamsAllowingRtDisplay()` to emit `RTDisplayExpected` (with the registered sub-results) and `RTDisplayUnexpected`.
   - Because `Generic.Validate` runs a single check in isolation, tests that verify `CrossData.RtDisplay` behavior must call `Generic.FullValidate`.
4. **Exported DVE Protocols**:
   - After validating the main protocol, `Validator.RunValidate` iterates `input.Model.GetAllExportedProtocols()`, constructs a `ProtocolInputData(ep.Model, ep.Document)` (without QAction compilation since exported protocols have no QActions), runs all `IValidate` checks on each exported protocol, and tags every resulting `IValidationResult` via `.WithDveExport(ep.TablePid, ep.Name)`.
5. **Severity Bubble-Up**:
   - Results implementing `ISeverityBubbleUpResult` run `DoSeverityBubbleUp()`, recursively promoting `Severity` to the highest severity among `SubResults`. Checks that emit parent wrapper results with `Severity = Severity.BubbleUp` rely on this step (which also runs inside `Generic.Validate` / `Generic.FullValidate` / `Generic.Compare`).

### 3.2 CodeFix (`Validator.ExecuteCodeFix`)

- Each `IValidationResult` carries two node pointers:
  - **`ReferenceNode`**: The `IReadable` node (for example `IParamsParam`) used by `ICodeFix.Fix(CodeFixContext)` to look up the corresponding mutable node in `context.Protocol` (`context.Protocol.Params.Get(readParam)`).
  - **`PositionNode`**: The `IReadable` node (for example `param.Description` or `param.Display.RTDisplay`) whose XML token offset (`FirstCharOffset`) positions editor squiggles in DIS. In `CSharp*` checks that call `.WithCSharp(...)`, `PositionNode` **must** be `IQActionsQAction` (enforced by `Generic.Validate` and `Generic.FullValidate`).
- When `Validate` computes data needed during `Fix` (such as expected title-cased descriptions or parent table descriptions), it attaches key/value pairs using an `internal enum ExtraData` and `.WithExtraData(ExtraData.Key, value)`.
- Fixes mutate either the typed `Models.Protocol.Edit` properties (e.g., `editParam.Description.Value = ...`, `editNode.Display.Cleanup(cleanupSelf: true)`) or the underlying `EditNode` (`XmlEdit.XmlDocument` attributes/elements).

### 3.3 Major Change Checker (`Validator.RunCompare`)

- `TestCollector.GetAllCompareTests()` discovers every active `[Test]` class implementing `ICompare`.
- `Validator.RunCompare` builds a `MajorChangeCheckContext(newData, oldData, validatorSettings)` exposing `PreviousProtocolModel`/`PreviousDocument` and `NewProtocolModel`/`NewDocument`, along with matching extensions such as `context.EachMatchingParam()` and `context.EachMatchingParameterGroup()`.
- Compare methods emit errors from `ErrorCompare.*` (`Test = null`, `Source = Source.MajorChangeChecker`), typically filtering out parameters that are neither in `SLElement`, exported (`WillBeExported()`), trended, nor alarmed, followed by `DoSeverityBubbleUp()`.

### 3.4 Feature Version Checker (`Protocol.Features` / `VersionChecker.GetUsedFeatures`)

- `Protocol.Features` scans all `IFeatureCheck` implementations decorated with `[MinDataMinerVersions(mainRelease, featureRelease)]` (and optional `[MaxDataMinerVersions(mainRelease, featureRelease)]`).
- Each `IFeatureCheck` inspects `FeatureCheckContext` (`Model`, `CompiledQActions`, `IsSolution`) and returns a `FeatureCheckResult` containing `FeatureCheckResultItem` (for XML nodes) or `CSharpFeatureCheckResultItem` (for QAction Roslyn matches).

### 3.5 Suppressions

Validation results can be suppressed by consumers without changing check implementations using either:
- **Comment suppressions** (`CommentSuppressionManager`): XML comments targeting specific validator codes and lines.
- **Version history suppressions** (`VersionHistorySuppressionManager`): `<VersionHistory>` suppression entries scoped to minor protocol versions.

---

## 4. Code Generation & Documentation Pipeline

`Protocol/ErrorMessages.xml` is the single source of truth for validator and major-change-checker error definitions:

1. **Templates (`Validator Management Tool/Templates/`)**:
   - `ErrorMessagesClass.tt` generates `Protocol/Error Messages/<NamespacePath>/<CheckName>.cs` (`Error`, `ErrorCompare`, `ErrorIds`, `CheckId`).
   - `TestsClass.tt` scaffolds `Protocol/Tests/<NamespacePath>/<CheckName>.cs` when a check file does not already exist.
   - `UnitTestClass.tt` scaffolds `ProtocolTests/<NamespacePath>/<CheckName>/<CheckName>.cs` and empty sample XML stubs when they do not already exist.
   - **Important**: Running *Generate Code* in `Validator Management Tool` **deletes the entire `Protocol/Error Messages/` directory** and regenerates every `.cs` file from `Protocol/ErrorMessages.xml`. Any hand-edited divergence between `Protocol/ErrorMessages.xml` and `Protocol/Error Messages/**/*.cs` is wiped on the next generation run.
2. **Check Documentation (`ValidatorErrorsToMarkdown` + DocFX)**:
   - Every `<ErrorMessage>` in `Protocol/ErrorMessages.xml` requires a corresponding Markdown file at `Documentation/checks/{Source}/{NamespacePath}/{CheckName}/{Source}_{CategoryId}_{CheckId}_{ErrorId}.md` containing `uid` YAML frontmatter and the marker comment:
     `<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->`
   - The `.github/workflows/docs.yml` GitHub Actions workflow runs `ValidatorErrorsToMarkdown` to replace that marker with the generated `### Description`, `### Properties` table, and `> [!WARNING]` autofix alerts, builds `Documentation/checks/toc.yml`, and runs `docfx build --warningsAsErrors` (which validates `xref:` links against `Documentation/xref/dataminerdocsxef.yml`).

---

## 5. Automated Architectural Guardrails (Meta-Tests)

Repository invariants are enforced directly in the test suite (`ProtocolTests/CheckUnitTests.cs` and `Protocol.FeaturesTests/Generic/GenericFeatureTests.cs`):

| Suite / Test | What It Enforces |
|---|---|
| `BasicChecks.ValidatorChecksShouldNotStoreData` | `IValidate` classes cannot declare instance or static fields (except `const` literals and `Regex`) or properties. Stateful work belongs in `ValidateHelperBase` / `QActionAnalyzerBase`. |
| `BasicChecks.CheckBasics` | Every `IValidate` check (except `1.1` `CheckProtocolTag`) must handle `NoProtocol.xml` and `NoSubChildren.xml` with zero errors and no exceptions. |
| `CheckTests.CheckNamespacesOfTests` & `CheckNamespacesOfUnitTests` | Check file paths and C# namespaces must align 1:1 (including no standalone helper `.cs` files inside `Protocol/Tests/`). |
| `CheckTests.CheckTestsForUnitTest_Validate` & `_Compare` | Every active `IValidate` / `ICompare` check must have a matching namespace in `ProtocolTests`. |
| `RoslynUnitTests.CheckChecks` | Check class name must match the trailing namespace segment, and any check calling `Error.*` / `ErrorCompare.*` must have an uncommented `[Test(...)]` attribute. |
| `RoslynUnitTests.CheckUnitTests` | `Validate` / `Compare` / `CodeFix` methods with `ExpectedResults` cannot have an unreasoned `[Ignore]`; `TestType.Invalid` tests must define `ExpectedResults` unless `[Ignore("reason")]`. |
| `RoslynUnitTests.CheckFiles` & `CheckFiles_Xsd` | Every sample path in `ProtocolTests/Protocol/` must exist, zero orphan `.xml` files may remain, and sample XMLs must use `xmlns="http://www.skyline.be/validatorProtocolUnitTest"` and validate against `ValidatorUnitTestProtocols.g.xsd`. |
| `CheckTests.CheckQActionCompilation` | Every `Validate` XML sample with `<QAction>` tags must compile under `CSharpQActionCompilation`. |
| `Generic.Validate` / `Generic.FullValidate` | `CSharp*` checks attaching `.WithCSharp(...)` must use `IQActionsQAction` as `PositionNode`; `Severity.BubbleUp` results must contain sub-results. |
| `GenericFeatureTests` | Every `IFeatureCheck` must define valid `MainRelease` + `FeatureRelease` versions (with non-zero build numbers for active releases), non-empty `Description`, and non-empty `ReleaseNotes`. |
