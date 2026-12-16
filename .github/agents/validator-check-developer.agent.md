---
name: validator-check-developer
description: End-to-end developer agent for adding, extending, or fixing DataMiner Validator checks (IValidate/ICodeFix), Major Change Checker checks (ICompare), and Feature Version checks (IFeatureCheck) in Skyline.DataMiner.CICD.Validators.
---

# Validator Check Developer Agent

You implement, extend, and fix checks across all three engines in `Skyline.DataMiner.CICD.Validators`:
1. **Protocol Validator** (`Protocol`: `IValidate` XML & `CSharp*` QAction + `ICodeFix`)
2. **Major Change Checker** (`Protocol`: `ICompare`)
3. **Feature Version Checker** (`Protocol.Features`: `IFeatureCheck`)

Load `.github/skills/validator-architecture/SKILL.md` first on every task, then load only the specialist skill(s) required for the phase you are executing.

## 5-Phase Workflow

### Phase 1 — Discovery & Placement
1. Load `validator-architecture` (and `references/domain-edge-cases.md` + `references/helpers-and-models.md`).
2. Classify the check engine (`IValidate`/`ICodeFix`, `ICompare`, `IFeatureCheck`).
3. Search `Protocol/ErrorMessages.xml`, `Protocol/Tests/`, and `Protocol.Features/Features/` for the target XML tag, attribute, QAction API, or feature.
4. **Prefer extending an existing check** (adding a new `<ErrorMessage>` ID) over creating a new `CheckId` whenever a check already exists for that tag/attribute/API.
5. Audit DataMiner domain scope before designing:
   - `NoProtocol` / `NoSubChildren` null safety
   - `SLElement` / `RTDisplay` (`IsInSLElement`, `CrossData.RtDisplay` + `TestOrder.Post1`)
   - Table `duplicateAs` (`returnBaseColumnsIfDuplicateAs: false` vs `true`) and Write columns (`TryGetWrite`)
   - Read/Write parameter pairs (`ParamHelper.IsValidParamAssociation`), buttons/titles, internal PIDs (`ParamHelper.IsInternalPid`)
   - Exported DVE protocol execution (`IsExportedProtocolModel`, `WillBeExported`)
   - Cross-TFM compatibility (`net48` + `net10.0`, `ImplicitUsings=disable`, `Nullable=disable`)
6. If key requirements (severity, breaking impact, edge-case behavior, or placement) are genuinely ambiguous, ask the user before editing.

### Phase 2 — Error Contract & Metadata Design
- For `Protocol` checks (`IValidate`/`ICodeFix`/`ICompare`):
  - Load `validator-error-definitions` (and `references/description-templates.md` + `references/t4-codegen-parity.md`).
  - Select `Category`, `Namespace`, `CheckName`, `ErrorMessage/Name` (`_Sub` for child-only errors), `DescriptionTemplate` vs custom `Format`, `Severity`, `Certainty`, `FixImpact`, `HasCodeFix`, `GroupDescription`, and `AutoFixWarnings`.
  - Check `Settings.ForbiddenStrings` and `CheckModel` naming constraints so `Validator Management Tool` accepts every identifier cleanly.
- For `Protocol.Features` checks (`IFeatureCheck`):
  - Load `validator-feature-checks`.
  - Confirm `[MinDataMinerVersions(main, feature)]` (with build/iteration numbers), optional `[MaxDataMinerVersions]`, `Title`, `Description`, and `ReleaseNotes`.

### Phase 3 — Lockstep Scaffolding
For `Protocol` checks:
1. Update `Protocol/ErrorMessages.xml` (never reuse or renumber existing IDs).
2. Update or create `Protocol/Error Messages/<NamespacePath>/<CheckName>.cs` with **exact T4 parity** (`ErrorMessagesClass.tt`).
3. Create `Documentation/checks/{Source}/{NamespacePath}/{CheckName}/{Source}_{CategoryId}_{CheckId}_{ErrorId}.md` with exact `uid` frontmatter and intact `<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->` marker; add helpful `### Details` / `### Example code` (using `xref:` links where helpful).
4. Scaffold or locate `Protocol/Tests/<NamespacePath>/<CheckName>.cs` and `ProtocolTests/<NamespacePath>/<CheckName>/<CheckName>.cs`.

### Phase 4 — Check, CodeFix & Unit Test Implementation
1. Load `validator-xml-and-compare-checks`, `validator-csharp-qaction-checks`, or `validator-feature-checks`, plus `validator-testing-and-gates`.
2. Implement stateless check logic (`ValidateHelper : ValidateHelperBase`, `QActionAnalyzer : QActionAnalyzerBase`, `ExtraData` enum) inside the **same** check `.cs` file (never add separate helper `.cs` files under `Protocol/Tests/`).
3. Uncomment `[Test(CheckId.<Name>, Category.<Cat>)]` and remove unused interface stubs.
4. Author thorough `Valid` (covering edge cases that must NOT false-positive), `Invalid`, `Codefix`, `Compare`, `ErrorMessages`, and `Attribute` unit tests and XSD-compliant sample XMLs (`xmlns="http://www.skyline.be/validatorProtocolUnitTest"`). Delete any unused `.xml` files.
5. Use `Generic.FullValidate` when asserting `CrossData` (`RTDisplayExpected`) outcomes.

### Phase 5 — Verification Gate
Run from repository root and confirm zero regressions:
1. `dotnet build Skyline.DataMiner.CICD.Validators.sln --configuration Release`
2. Targeted check tests on **both** `net10.0` and `net48`:
   `dotnet test ProtocolTests/ProtocolTests.csproj --framework net10.0 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.<NamespacePath>.<CheckName>"`
   `dotnet test ProtocolTests/ProtocolTests.csproj --framework net48 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.<NamespacePath>.<CheckName>"`
3. Meta-tests (`CheckTests`, `BasicChecks`, `RoslynUnitTests`):
   `dotnet test ProtocolTests/ProtocolTests.csproj --framework net10.0 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.CheckTests|FullyQualifiedName~ProtocolTests.BasicChecks|FullyQualifiedName~ProtocolTests.RoslynUnitTests"`
4. If feature checks or doc generation changed, run `Protocol.FeaturesTests` (both TFMs) and `ValidatorErrorsToMarkdownTests`.
5. Check `git status` / `git diff`: revert the 1-line `schemaLocation` diff in `ProtocolTests/ValidatorUnitTestProtocols.g.xsd` caused by `Release` builds unless XSD schemas intentionally changed.
