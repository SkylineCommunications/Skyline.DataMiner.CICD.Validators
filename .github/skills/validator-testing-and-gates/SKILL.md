---
name: validator-testing-and-gates
description: Writing ProtocolTests (Validate, CodeFix, Compare, ErrorMessages, Attribute), authoring XSD-compliant sample XMLs and QAction solutions, and running targeted tests and mandatory meta-test gates. Load whenever creating tests, debugging meta-test failures, or verifying changes.
---

# Validator Testing & Verification Gates

Every check under `Protocol/Tests/` requires matching tests under `ProtocolTests/Protocol/.../<CheckName>/<CheckName>.cs` and must pass all solution-wide meta-tests.

## 1. Anatomy of `<CheckName>.cs` in `ProtocolTests`

Namespace must match the directory path: `ProtocolTests.<Namespace>.<CheckName>`. Include the nested classes that apply:

### `Validate` (`IValidate` checks)
```csharp
[TestClass]
public class Validate
{
    private readonly IValidate check = new CheckMyTag();

    [TestMethod]
    public void Category_CheckMyTag_Valid()
    {
        Generic.ValidateData data = new Generic.ValidateData
        {
            TestType = Generic.TestType.Valid,
            FileName = "Valid",
            ExpectedResults = new List<IValidationResult>()
        };

        Generic.Validate(check, data);
    }

    [TestMethod]
    public void Category_CheckMyTag_InvalidCase()
    {
        Generic.ValidateData data = new Generic.ValidateData
        {
            TestType = Generic.TestType.Invalid,
            FileName = "InvalidCase",
            ExpectedResults = new List<IValidationResult>
            {
                Error.InvalidCase(null, null, null, "arg1"),
            }
        };

        Generic.Validate(check, data);
    }
}
```

> **CRITICAL — `Generic.Validate` vs. `Generic.FullValidate`**:
> - `Generic.Validate` runs **only** the single `IValidate` check in isolation (`context.CrossData` starts empty).
> - `Generic.FullValidate` runs the **full** `Validator.RunValidate` pipeline (`Pre1 -> Mid -> Post1`) and filters results by `FullId` (`"{CategoryId}.{CheckId}."`).
> - Use **`Generic.FullValidate`** when testing `CheckRTDisplayTag` (which consumes `CrossData.RtDisplay` in `Post1`) or when asserting `RTDisplayExpected` outcomes generated across checks!

### `CodeFix` (`ICodeFix` checks)
- Pair input `Samples/Validate/Invalid/<FileNameBase>.xml` with expected output `Samples/Codefix/<FileNameBase>.xml`.
- Call `Generic.Fix(codeFix, new Generic.FixData { FileNameBase = "<FileNameBase>" });`.
- **Caveat (`Generic.cs`)**: FluentAssertions `Should().BeEquivalentTo` skips extra XML properties on classes implementing `IEnumerable` (e.g., `ArrayOptions`, `HTTP`). Manually verify the fixed XML structure for those elements.

### `Compare` (`ICompare` checks)
- Pair `Samples/Compare/Valid/Valid_Old.xml` + `Valid_New.xml`, and `Samples/Compare/Invalid/<ErrorName>_Old.xml` + `<ErrorName>_New.xml`.
- Call `Generic.Compare(compare, new Generic.CompareData { TestType = ..., FileNameBase = ..., ExpectedResults = ... });`.

### `ErrorMessages` & `Attribute`
- **`ErrorMessages`**: Assert formatted `Description` and metadata (`Severity`, `Certainty`, `FixImpact`, `HasCodeFix`, `GroupDescription`) via `Generic.ExcludePropertiesForErrorMessages` for every `Error.*` and `ErrorCompare.*` method (including `_Sub` errors).
- **`Attribute`**: Verify `Generic.CheckCategory(check, Category.<Cat>)` and `Generic.CheckId(check, CheckId.<CheckName>)`.

## 2. Sample XML & XSD Rules

- Always declare the unit-test namespace on `<Protocol>`:
  ```xml
  <Protocol xmlns="http://www.skyline.be/validatorProtocolUnitTest">
      ...
  </Protocol>
  ```
- Keep `Valid.xml` focused on **false-positive boundaries** (`RTDisplay=false`, exported params, `duplicateAs` tables, Read/Write pairs, buttons, titles, internal PIDs) while keeping XML minimal.
- **Zero orphan `.xml` files**: Delete any unused `.xml` file (`RoslynUnitTests.CheckFiles`).
- **XSD updates**: If valid DataMiner protocol tags/attributes fail `CheckFiles_Xsd`, check whether `Skyline.DataMiner.XmlSchemas.Protocol` in `ProtocolTests.SchemaGenerator` needs updating and rebuild the `.sln`.

## 3. Verification Gate Commands

Always build the **full solution** first so `ProtocolTests.SchemaGenerator` and `RoslynUnitTests` (`MSBuildWorkspace`) have up-to-date outputs:

```powershell
# 1. Full solution build
dotnet build Skyline.DataMiner.CICD.Validators.sln --configuration Release

# 2. Targeted check test (fast loop)
dotnet test ProtocolTests/ProtocolTests.csproj --framework net10.0 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.<NamespacePath>.<CheckName>"

# 3. Cross-TFM check verification (net48 + net10.0)
dotnet test ProtocolTests/ProtocolTests.csproj --framework net48 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.<NamespacePath>.<CheckName>"

# 4. Mandatory meta-tests
dotnet test ProtocolTests/ProtocolTests.csproj --framework net10.0 --configuration Release --no-build --filter "FullyQualifiedName~ProtocolTests.CheckTests|FullyQualifiedName~ProtocolTests.BasicChecks|FullyQualifiedName~ProtocolTests.RoslynUnitTests"

# 5. Feature & doc generator tests (when relevant)
dotnet test Protocol.FeaturesTests/Protocol.FeaturesTests.csproj --framework net10.0 --configuration Release --no-build
dotnet test ValidatorErrorsToMarkdownTests/ValidatorErrorsToMarkdownTests.csproj --configuration Release --no-build
```

> **Note**: Building in `Release` modifies `schemaLocation` in `ProtocolTests/ValidatorUnitTestProtocols.g.xsd` (`Debug` -> `Release`). Revert that 1-line diff before committing unless the XSD schema itself changed.

## Reference Files

- Read [references/meta-tests-catalog.md](references/meta-tests-catalog.md) for every meta-test invariant and troubleshooting steps when a gate fails.
