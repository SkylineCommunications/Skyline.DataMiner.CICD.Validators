# Contributing to Skyline.DataMiner.CICD.Validators

Before adding or modifying a check, read [ARCHITECTURE.md](ARCHITECTURE.md) to understand the three check engines (`Protocol` Validator, Major Change Checker, and `Protocol.Features`), cross-check ordering (`CrossData` / `TestOrder`), and the automated meta-test invariants.

---

## Before You Start: Extend an Existing Check vs. Add a New One

1. **Search `Protocol/ErrorMessages.xml` and `Protocol/Tests/` first** for the target XML tag, attribute, or QAction API.
2. **Extend an existing check** (by adding a new `<ErrorMessage>` ID under the existing `<Check>`) whenever a check already exists for that exact tag/attribute (for example, adding a new column validation rule to `CheckDescriptionTag` or a new option rule to `CheckOptionsAttribute`).
3. **Create a new check** (next sequential `Check/@id` in the matching `<Category>`) only when validating a tag, attribute, scenario, or QAction API that has no existing check class:
   - Tag checks: `Check<Tag>Tag` (e.g., `CheckNameTag`)
   - Attribute checks: `Check<Attr>Attribute` (e.g., `CheckIdAttribute`)
   - Cross-tag / scenario checks: `Check<Scenario>` (e.g., `CheckConnections`, `CheckColumnNames`)
   - C# QAction checks: `CSharp<Scenario>` (e.g., `CSharpSLProtocolSetParameter`)

---

## Authoring Workflow

### Option A: Using `Validator Management Tool` (Windows WPF GUI)

Set `Validator Management Tool` as the startup project in Visual Studio and start debugging (Debug > Start Debugging).

Click **Add Check...** to define new error messages (if unsure about metadata choices, contact [Data-Acquisition](mailto:support.data-acquisition@skyline.be)):

- **Category**: Top-level tags fall under `Protocol`; child tags fall under their owning category (`Param`, `QAction`, `Group`, `Trigger`, `Action`, `Timer`, `HTTP`, `Pair`, `Command`, `Response`, `Ports`, `Relation`, `Topology`, `Chain`, `ParameterGroup`, `ExportRule`, `TreeControl`, `PortSettings`).
- **Namespace**: XML hierarchy path to the tag/attribute (e.g., `Protocol.Params.Param.Description`). Create a namespace via **Add new Namespace...** only if none exists yet.
- **Check Name**: `Check<X>Tag`, `Check<X>Attribute`, `Check<Scenario>`, or `CSharp<Scenario>`.
- **Error Message Name**: PascalCase method name generated on `Error` / `ErrorCompare` (append `_Sub` for sub-result-only errors).
- **Description & Description Parameters**: Use `{0}`, `{1}`, ... placeholders or select a reusable **DescriptionTemplate**. Left column = C# method parameter name (`camelCase`); right column = fixed value baked into the description (omitted from the C# signature).
- **Source**: `Validator` (`IValidate`) or `MajorChangeChecker` (`ICompare`).
- **Severity**:
  - `Critical`: Critical system impact, completely prevents the connector from working, or required for administrative reasons.
  - `Major`: Prevents part of the connector from working as expected (e.g., a specific feature will fail).
  - `Minor`: Does not break functionality, but violates best-practice guidelines (e.g., performance, UX).
  - `Warning`: Unused XML elements/attributes or informational cleanup with no runtime impact.
  - `BubbleUp`: Container result whose effective severity equals the maximum severity of its `SubResults`.
- **Certainty**: `Certain` (confirmed issue) or `Uncertain` (possible issue needing verification).
- **Fix Impact**: Whether resolving the finding introduces a breaking change (`Breaking` or `NonBreaking`).
- **Has Code Fix**: Whether `ICodeFix` implements an automatic fix.
- **Documentation (`How To Fix`, `Example Code`, `Details`)**: Added directly in the generated Markdown file under `Documentation/checks/` (see below).

When finished, click **Save** (updates `Protocol/ErrorMessages.xml`) and **Generate Code** (regenerates `Protocol/Error Messages/` and scaffolds any missing files in `Protocol/Tests/`, `ProtocolTests/`, and `Documentation/checks/`).

### Option B: Using GitHub Copilot Agents & Skills

This repository ships Copilot instructions, modular skills (`.github/skills/`), and custom agents (`.github/agents/`):

- **`@validator-check-developer`**: Orchestrates end-to-end check authoring across `Protocol/ErrorMessages.xml`, T4-parity `Protocol/Error Messages/**/*.cs` updates, `Documentation/checks/**/*.md`, check/codefix/compare/feature implementation, unit tests, and meta-test gates without requiring the Windows WPF GUI.
- **`@validator-check-reviewer`**: Reviews working-tree changes or PRs against placement rules, T4 codegen parity, DataMiner domain edge cases (`RTDisplay`, `duplicateAs`, Read/Write pairs, DVE exports, internal PIDs), `ICodeFix` safety, and meta-test compliance.

---

## Check Implementation Checklist

### 1. Prepare Unit Tests (`ProtocolTests`)

Locate the check folder matching its namespace (`ProtocolTests/Protocol/.../<CheckName>/`):

- Remove `[Ignore]` attributes from generated test methods once implemented.
- Author `Samples/Validate/Valid/Valid.xml` covering edge cases that must **not** trigger false positives, plus `Samples/Validate/Invalid/<ErrorName>.xml` for each error message.
- If `HasCodeFix` is true, add expected post-fix XML files under `Samples/Codefix/<ErrorName>.xml` and test methods in `CodeFix`.
- If `ICompare` is implemented, add `<Case>_Old.xml` and `<Case>_New.xml` pairs under `Samples/Compare/Valid/` and `Samples/Compare/Invalid/`.
- Delete any unused scaffolded `.xml` sample files (`RoslynUnitTests.CheckFiles` fails if orphan `.xml` files exist).
- Ensure every sample `<Protocol>` root declares `xmlns="http://www.skyline.be/validatorProtocolUnitTest"`.
- Use `Generic.FullValidate` (instead of `Generic.Validate`) when testing checks that emit or depend on `CrossData` (such as `CheckRTDisplayTag` / `RTDisplayExpected`).

### 2. Implement the Check (`Protocol/Tests`)

Locate the check class (`Protocol/Tests/<NamespacePath>/<CheckName>.cs`):

- Uncomment `[Test(CheckId.<CheckName>, Category.<Cat>)]` (add `TestOrder.Post1` only when intentionally consuming `CrossData` written in earlier passes).
- Remove unused interfaces and commented stubs (`IValidate`, `ICodeFix`, `ICompare`).
- Keep the check class **stateless**: never add instance/static fields (other than `const` and `Regex`) or properties. Put state and helper methods inside `internal class ValidateHelper : ValidateHelperBase` or `internal class QActionAnalyzer : QActionAnalyzerBase` in the **same** `.cs` file.
- Guard against missing XML sections (`NoProtocol.xml`, `NoSubChildren.xml`) using `context.Each*WithValidId()` or null-conditional checks.
- Verify DataMiner domain edge cases where applicable:
  - `SLElement` / `RTDisplay` relevance (`param.IsInSLElement(...)`)
  - Table `duplicateAs` handling (`returnBaseColumnsIfDuplicateAs: false`) and Write column resolution (`TryGetWrite`)
  - Read/Write parameter pairs (`ParamHelper.IsValidParamAssociation`)
  - Buttons, PageButtons, TitleBegin/TitleEnd, and internal PIDs (`ParamHelper.IsInternalPid`)
  - Exported DVE protocol execution (`Validator.RunValidate` re-runs checks on `GetAllExportedProtocols()`)
  - Cross-TFM compatibility (`net48` and `net10.0`, `ImplicitUsings=disable`, `Nullable=disable`)

### 3. Update Check Documentation (`Documentation/checks`)

Edit the check's Markdown file at `Documentation/checks/{Source}/{NamespacePath}/{CheckName}/{Source}_{CategoryId}_{CheckId}_{ErrorId}.md`:

- **Never delete or modify** the `<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->` comment marker.
- Uncomment `### Details` and/or `### Example code` to add clear guidance and valid XML/C# examples.
- Link to DataMiner protocol schema documentation using `xref:` links resolved via `Documentation/xref/dataminerdocsxef.yml`, for example:
  `[Params tag](xref:Protocol.Params)`

---

## Contributing a Feature Check (`Protocol.Features`)

1. Create a class implementing `IFeatureCheck` under `Protocol.Features/Features/<DMVersion>/<FeatureName>.cs` decorated with `[MinDataMinerVersions("<main>", "<feature>")]` (and optional `[MaxDataMinerVersions(...)]`).
2. Populate non-empty `Title`, `Description`, and `ReleaseNotes` IDs, and implement null-safe `CheckIfUsed(FeatureCheckContext)`.
3. Add unit tests under `Protocol.FeaturesTests/Features/<DMVersion>/`.

---

## Local Verification Commands

Run these commands from the repository root before opening a pull request:

```powershell
# 1. Build the full solution (required for ProtocolTests.SchemaGenerator & RoslynUnitTests)
dotnet build Skyline.DataMiner.CICD.Validators.sln --configuration Release

# 2. Run targeted unit tests for your check (fast iteration)
dotnet test ProtocolTests/ProtocolTests.csproj --framework net10.0 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.<NamespacePath>.<CheckName>"

# 3. Run ProtocolTests meta-tests (structure, basics, statelessness, Roslyn, files, XSD)
dotnet test ProtocolTests/ProtocolTests.csproj --framework net10.0 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.CheckTests|FullyQualifiedName~ProtocolTests.BasicChecks|FullyQualifiedName~ProtocolTests.RoslynUnitTests"

# 4. Run Protocol.FeaturesTests and ValidatorErrorsToMarkdownTests
dotnet test Protocol.FeaturesTests/Protocol.FeaturesTests.csproj --framework net10.0 --configuration Release --no-build
dotnet test ValidatorErrorsToMarkdownTests/ValidatorErrorsToMarkdownTests.csproj --framework net10.0 --configuration Release --no-build

# 5. Cross-TFM verification (required on Windows for net48 + QAction/Roslyn checks)
dotnet test ProtocolTests/ProtocolTests.csproj --framework net48 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.<NamespacePath>.<CheckName>"

# 6. Full test suite (matches CI pull_request.yml)
dotnet test Skyline.DataMiner.CICD.Validators.sln --configuration Release --no-build
```

> **Note:** Building the solution in `Release` updates `schemaLocation` in `ProtocolTests/ValidatorUnitTestProtocols.g.xsd` to `bin\Release\...`. Revert that single-line diff before committing unless you intentionally updated `Skyline.DataMiner.XmlSchemas.Protocol`.

### Verifying DocFX Generation Locally (Optional)

```powershell
dotnet build ./ValidatorErrorsToMarkdown/ValidatorErrorsToMarkdown.csproj --configuration Release -nodeReuse:false
./ValidatorErrorsToMarkdown/bin/Release/net10.0/Skyline.DataMiner.CICD.Tools.ValidatorErrorsToMarkdown --inputFilePath ./Protocol/ErrorMessages.xml --outputDirectoryPath ./Documentation/checks
docfx build ./Documentation/docfx.json --warningsAsErrors
```

*(Restore any generated changes in `Documentation/checks/` afterward if you only wanted to test DocFX locally — the `Docs` workflow generates and deploys those tables on `main`.)*

