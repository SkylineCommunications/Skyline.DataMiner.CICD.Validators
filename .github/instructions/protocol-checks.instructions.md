---
applyTo: "Protocol/Tests/**/*.cs,Protocol/Error Messages/**/*.cs,Protocol/ErrorMessages.xml"
---

# Guardrails for Protocol Checks & Error Definitions

Load `.github/skills/validator-architecture/SKILL.md` and the matching implementation skill before making changes here.

## C# & Multi-Targeting Style
- `Protocol` targets `net48;net10.0` with `ImplicitUsings=disable` and `Nullable=disable`. Avoid `net10.0`-only BCL APIs or C# features unsupported on `net48`.
- Follow `.editorconfig`: sort `System.*` `using` directives first, 4-space indent, `string`/`int`/`bool` for locals/parameters/members, and `String.*` / `Int32.*` / `Char.*` / `Boolean.*` for static BCL member access.

## Check Class & Namespace Invariants (`CheckUnitTests.cs`)
- File path under `Protocol/Tests/` must match the C# namespace and class name 1:1 (`Skyline.DataMiner.CICD.Validators.Protocol.Tests.<Namespace>.<CheckName>`).
- Never create standalone helper `.cs` files under `Protocol/Tests/` (`CheckNamespacesOfTests` rejects files whose filename does not match the trailing namespace class). Put `ValidateHelper`, `CompareHelper`, `QActionAnalyzer`, and `internal enum ExtraData` inside the check `.cs` file, or place shared cross-check helpers in `Protocol/Helpers/`.
- **Statelessness**: `IValidate` classes must NOT have any fields (except `const` literals and `Regex`) or properties (`BasicChecks.ValidatorChecksShouldNotStoreData`). Move all state/helper methods into `internal class ValidateHelper : ValidateHelperBase` or `internal class QActionAnalyzer : QActionAnalyzerBase`.
- **Null safety**: Every `IValidate` check (except `1.1` `CheckProtocolTag`) must return 0 errors without throwing on `NoProtocol.xml` and `NoSubChildren.xml` (`BasicChecks.CheckBasics`). Prefer `context.Each*WithValidId()` and null-conditional guards.
- **Active `[Test]` attribute**: If a check invokes `Error.*` or `ErrorCompare.*`, `[Test(CheckId.<Name>, Category.<Cat>)]` must be uncommented; remove unused `ICodeFix` / `ICompare` interfaces (`RoslynUnitTests.CheckChecks`).
- **Execution order (`TestOrder`)**: Default is `TestOrder.Mid`. `CheckRTDisplayTag` runs in `TestOrder.Post1` and consumes `context.CrossData.RtDisplay` populated by `Pre1`/`Mid` checks.

## `ErrorMessages.xml` & `Protocol/Error Messages/**` Lockstep Rules
- `Validator Management Tool` deletes and regenerates the entire `Protocol/Error Messages/` folder from `Protocol/ErrorMessages.xml`. Never place hand-written logic inside `Protocol/Error Messages/**/*.cs`.
- Never renumber or reuse existing `<Check id="...">` or `<ErrorMessage id="...">` IDs.
- Keep `Error`, `ErrorCompare`, `ErrorIds`, and `CheckId` in exact `ErrorMessagesClass.tt` parity (see `.github/skills/validator-error-definitions/references/t4-codegen-parity.md`).
- Note: `RoslynUnitTests.CheckErrorMessages` currently filters a legacy folder name, so manually verify every `Error.*`/`ErrorCompare.*` method is called by the check and covered by non-ignored unit tests.
- Every `<ErrorMessage>` requires a matching `Documentation/checks/{Source}/{NamespacePath}/{CheckName}/{Source}_{CategoryId}_{CheckId}_{ErrorId}.md` file.
