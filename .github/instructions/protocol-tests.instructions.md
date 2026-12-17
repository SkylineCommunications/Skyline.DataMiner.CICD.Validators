---
applyTo: "ProtocolTests/**/*"
---

# Guardrails for Protocol Unit Tests & Samples

Load `.github/skills/validator-testing-and-gates/SKILL.md` when adding or updating tests under `ProtocolTests/`.

## Namespace & Class Rules (`CheckUnitTests.cs`)
- Folder structure under `ProtocolTests/` must match the check's namespace and class name: `ProtocolTests/<NamespacePath>/<CheckName>/<CheckName>.cs` with namespace `ProtocolTests.<Namespace>.<CheckName>`.
- Nested test classes recognized by `RoslynUnitTests`: `Validate`, `Compare`, `CodeFix`, `ErrorMessages`, and `Attribute`.
- Never leave `[Ignore]` (without a reason string) on a `[TestMethod]` with `ExpectedResults`, and never leave empty `ExpectedResults` on a `Generic.TestType.Invalid` test unless marked `[Ignore("reason")]`.
- In `Validate`, `Compare`, and `CodeFix` classes, every method must have `[TestMethod]` or `[DataTestMethod]`.

## Sample XML & Solution Rules
- Every `<Protocol>` sample XML must declare `xmlns="http://www.skyline.be/validatorProtocolUnitTest"` and validate against `ProtocolTests/ValidatorUnitTestProtocols.g.xsd` (`RoslynUnitTests.CheckFiles_Xsd`).
- **Zero orphan XML files**: Every `.xml` file under `ProtocolTests/Protocol/` must be referenced by a test method (`RoslynUnitTests.CheckFiles`). Delete any unused stub XMLs (e.g., empty `Compare` or `Codefix` XMLs).
- `Samples/Codefix/<FileNameBase>.xml` holds the **expected post-fix protocol XML** paired with `Samples/Validate/Invalid/<FileNameBase>.xml` as input.
- Sample XMLs with `<QAction>` blocks must compile cleanly under `CSharpQActionCompilation` (`CheckTests.CheckQActionCompilation`). Do not add `<Compliancies><MinimumRequiredVersion>` to XML-only QAction samples unless using `IsSolution = true`.
- Use `Generic.FullValidate` (instead of `Generic.Validate`) when asserting `CrossData` outcomes (such as `CheckRTDisplayTag` / `RTDisplayExpected`).
- For solution-based QAction tests (`IsSolution = true`), guard `net48` limitations with `#if NETFRAMEWORK [Ignore("...")] #endif` only when Roslyn/MSBuild cannot build the sample solution on .NET Framework.
- Note on `FluentAssertions` in `Generic.Fix`: classes implementing `IEnumerable` with extra XML properties (e.g., `ArrayOptions`, `HTTP`) do not have those properties deeply asserted by `Should().BeEquivalentTo`. Verify the generated `Codefix` XML carefully.
