---
applyTo: "Protocol.Features/**/*.cs,Protocol.FeaturesTests/**/*.cs"
---

# Guardrails for Protocol Feature Version Checks

Load `.github/skills/validator-feature-checks/SKILL.md` before creating or updating feature checks.

## Implementation Rules (`Protocol.Features`)
- Place feature checks under `Protocol.Features/Features/<DMVersion>/<FeatureName>.cs` in namespace `Skyline.DataMiner.CICD.Validators.Protocol.Features.Features`, marked `internal class <FeatureName> : IFeatureCheck`.
- Decorate with `[MinDataMinerVersions("<mainRelease>", "<featureRelease>")]` (and optional `[MaxDataMinerVersions(...)]`). Always supply non-zero build/iteration numbers for released versions (for example `"10.3.0.0-12752"`, `"10.2.9.0-12190"`); `0` causes `GenericFeatureTests.CheckValidBuildNumber` to report inconclusive.
- `Title`, `Description`, and `ReleaseNotes` must all be non-empty and non-null (`GenericFeatureTests.CheckDescription` and `CheckReleaseNotes`).
- `CheckIfUsed(FeatureCheckContext context)` must safely handle null `Model`, `Protocol`, and `CompiledQActions` (never throw `NullReferenceException`).
- Return `FeatureCheckResult(items)` using `FeatureCheckResultItem` (XML nodes) or `CSharpFeatureCheckResultItem` (QAction C# Roslyn matches via `context.EachQActionProjectsAndSyntaxTreesAndModelsAndProjectDatas()`).
- Maintain `net48;net10.0` compatibility (`ImplicitUsings=disable`, `Nullable=disable`).

## Testing Rules (`Protocol.FeaturesTests`)
- Add unit tests under `Protocol.FeaturesTests/Features/<DMVersion>/<FeatureName>Tests.cs` covering both positive detection (`IsUsed == true` + `FeatureItems`) and negative/non-matching cases (`IsUsed == false`).
- Always run `Protocol.FeaturesTests` including `GenericFeatureTests`.
