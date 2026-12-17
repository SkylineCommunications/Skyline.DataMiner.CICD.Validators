---
name: validator-feature-checks
description: Implementing and unit-testing IFeatureCheck classes in Protocol.Features and Protocol.FeaturesTests to detect DataMiner release version requirements from protocol XML or QAction C# code. Load when adding or modifying feature version checks.
---

# Implementing Feature Version Checks (`Protocol.Features`)

`Protocol.Features` (`VersionChecker.GetUsedFeatures`) identifies which DataMiner features a connector uses and reports their minimum (and optional maximum) Main and Feature release versions plus Release Note IDs.

## 1. File Location & Class Anatomy

Create `Protocol.Features/Features/<DMVersion>/<FeatureName>.cs` (e.g., `10.4/ExportRule_whereAttribute.cs`) in namespace `Skyline.DataMiner.CICD.Validators.Protocol.Features.Features`:

### XML Feature Check Pattern
```csharp
namespace Skyline.DataMiner.CICD.Validators.Protocol.Features.Features
{
    using System.Collections.Generic;
    using System.Linq;

    using Skyline.DataMiner.CICD.Models.Protocol.Read;

    using Skyline.DataMiner.CICD.Validators.Protocol.Features.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Features.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Features.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Features.Common.Results;

    [MinDataMinerVersions("10.4.0.0-14000", "10.3.8.0-13183")]
    internal class ExportRuleWhereAttribute : IFeatureCheck
    {
        public string Title => "Export Rules - whereAttribute";

        public string Description => "This allows to validate the value of an attribute when applying an export rule.";

        public IReadOnlyCollection<uint> ReleaseNotes => new uint[] { 36622 };

        public IFeatureCheckResult CheckIfUsed(FeatureCheckContext context)
        {
            var items = context?.Model?.Protocol?.ExportRules
                               ?.Where(rule => rule.WhereAttribute != null)
                               .Select(rule => (IReadable)rule)
                               .ToList();

            return new FeatureCheckResult(items);
        }
    }
}
```

### C# / QAction Feature Check Pattern
- Use `context.EachQActionProjectsAndSyntaxTreesAndModelsAndProjectDatas()` (from `FeatureCheckContextExtensions`).
- Use `CSharpAnalyzerBase` + `RoslynVisitor` and collect `CSharpFeatureCheckResultItem(qAction, callingMethod)` (or `FeatureCheckResultItem(qAction)` for `.csproj` checks like `DotNetFramework.cs`).
- Remember to null-guard: `if (context?.Model?.Protocol?.QActions == null || context.CompiledQActions == null) return new FeatureCheckResult();`.
- If a check inspects `.csproj` files via `Project.Load(...)`, also require `context.IsSolution` and guard `FileNotFoundException`.
- Call `Cancel()` inside `QActionAnalyzer` once a QAction matches if you only need one match per visitor pass (see `HistorySets_FillArray_Bulk.cs`).

## 2. Metadata Invariants (`GenericFeatureTests.cs`)

`Protocol.FeaturesTests/Generic/GenericFeatureTests.cs` enforces four rules across all `IFeatureCheck` classes:
1. **`CheckValidVersion`**: `[MinDataMinerVersions(mainRelease, featureRelease)]` must parse via `DataMinerVersion.Parse` for **both** `MainRelease` and `FeatureRelease` (and `[MaxDataMinerVersions(...)]` too if present).
2. **`CheckValidBuildNumber`**: Every specified `MainRelease` and `FeatureRelease` should include a non-zero build/iteration number (`"10.3.0.0-12752"`, `"10.2.9.0-12190"`). Leaving iteration `0` causes `CheckValidBuildNumber` to report inconclusive (`Assert.Inconclusive`).
3. **`CheckDescription`**: `Description` must not throw `NullReferenceException`/`NotImplementedException` and must not be empty.
4. **`CheckReleaseNotes`**: `ReleaseNotes` must return at least 1 Release Note ID (`ReleaseNotes.Count > 0`).

## 3. Unit Testing (`Protocol.FeaturesTests`)

Create `Protocol.FeaturesTests/Features/<DMVersion>/<FeatureName>Tests.cs` (see `10.4/ExportRule_whereAttribute.cs` and `10.2/DotNetFrameworkTests.cs`):
- Test both `IsUsed == true` (verifying `result.FeatureItems` with `BeEquivalentTo`) and `IsUsed == false` (when absent or not matching).
- For `.csproj`/solution feature tests, reuse the existing solutions under `Protocol.FeaturesTests/Test Files/Solutions/` when applicable.
- Run:
  ```powershell
  dotnet test Protocol.FeaturesTests/Protocol.FeaturesTests.csproj --framework net10.0 --configuration Release
  dotnet test Protocol.FeaturesTests/Protocol.FeaturesTests.csproj --framework net48 --configuration Release
  ```
