---
name: validator-architecture
description: Core architecture, check engine selection, Category IDs, placement decision matrix, TestOrder/CrossData execution, and DataMiner protocol domain nuances for Skyline.DataMiner.CICD.Validators. Load first when designing, adding, extending, or reviewing any validator check, major change check, or feature check.
---

# Validator Architecture & Placement Guide

Load this skill first for any task in `Skyline.DataMiner.CICD.Validators`. It covers which engine to target, where a check belongs, how checks execute and share state, and which DataMiner domain rules prevent false positives.

## 1. Check Engine Selection

| Engine | Target Project & Interfaces | Use When |
|---|---|---|
| **Protocol Validator** | `Protocol` (`IValidate`, optional `ICodeFix`) | Static XML rule, cross-reference, naming/casing, RTDisplay requirement, or QAction C# AST/semantic rule. |
| **Major Change Checker** | `Protocol` (`ICompare` on same tag/attribute check class) | Detecting breaking changes between `PreviousProtocolModel` and `NewProtocolModel` (`Source = MajorChangeChecker`). |
| **Feature Version Checker** | `Protocol.Features` (`IFeatureCheck`) | Identifying which minimum/maximum DataMiner version (`MainRelease` / `FeatureRelease`) an XML feature or QAction API requires. |

## 2. Placement Decision Matrix (Extend vs. Create)

Always search `Protocol/ErrorMessages.xml` and `Protocol/Tests/` before creating a new `CheckId`:

| Scope of Validation | Placement Convention | Action |
|---|---|---|
| Single XML tag (`<Description>`, `<Time>`, `<Name>`) | `Protocol.<Path>.Check<Tag>Tag` | **Extend** the existing `Check<Tag>Tag` with a new `<ErrorMessage>` ID if one exists. |
| Single XML attribute (`@id`, `@options`, `@trending`) | `Protocol.<Path>.Check<Attr>Attribute` | **Extend** the existing `Check<Attr>Attribute` with a new `<ErrorMessage>` ID if one exists. |
| Cross-tag / parent-level feature (`CheckConnections`, `CheckColumnNames`, `CheckCommandLogic`) | `Protocol.<ParentPath>.Check<Scenario>` | Check if a scenario check already covers the parent tag before allocating a new `CheckId`. |
| QAction C# AST/Semantic or `.csproj` check | `Protocol.QActions.QAction.CSharp<Topic>` (or `Protocol.QActions.Check<Topic>`) | Extend existing `CSharpSLProtocol*` / `CSharpNotify*` check if the API matches; otherwise allocate a new `Check` under Category `3`. |
| Version-to-version breaking change on a tag/attribute | `ICompare` on the **same** check class (`Source=MajorChangeChecker`) | Add `<ErrorMessage>` with `<Source>MajorChangeChecker</Source>` inside the existing tag/attribute `<Check>` (see `CheckDescriptionTag`, `CheckNameTag`). |
| Minimum/Maximum DataMiner version detection | `Protocol.Features/Features/<DMVersion>/<FeatureName>.cs` | Create new `IFeatureCheck` (see `validator-feature-checks`). |

## 3. Category ID Mapping (`Common/Model/Category.cs` & `Protocol/ErrorMessages.xml`)

| ID | Category | ID | Category |
|---|---|---|---|
| `0` | `Undefined` *(not for checks)* | `10` | `Command` |
| `1` | `Protocol` | `11` | `Response` |
| `2` | `Param` | `12` | `Ports` |
| `3` | `QAction` | `13` | `Relation` |
| `4` | `Group` | `14` | `Topology` |
| `5` | `Trigger` | `15` | `Chain` |
| `6` | `Action` | `16` | `ParameterGroup` |
| `7` | `Timer` | `17` | `ExportRule` |
| `8` | `HTTP` | `18` | `TreeControl` |
| `9` | `Pair` | `19` | `PortSettings` |

## 4. Execution Order & `CrossData` (`TestOrder`)

`TestCollector` orders `IValidate` checks by `TestAttribute.TestOrder`:
1. `TestOrder.Pre1` (`100`)
2. `TestOrder.Mid` (`200`, default when omitted)
3. `TestOrder.Post1` (`300`)

**Cross-check `RTDisplay` flow (`context.CrossData.RtDisplay`):**
- Checks running in `Pre1` or `Mid` call `context.CrossData.RtDisplay.AddParam(param, rtDisplayError)` to register parameters that allow (`result: null`) or require (`result: Error.*`) `<Display><RTDisplay>true</RTDisplay></Display>`.
- `CheckRTDisplayTag` runs in **`TestOrder.Post1`** (`[Test(CheckId.CheckRTDisplayTag, Category.Param, TestOrder.Post1)]`), consumes `context.CrossData.RtDisplay.GetParamsAllowingRtDisplay()`, and emits `RTDisplayExpected` (wrapping sub-results) and `RTDisplayUnexpected`.
- **Testing implication**: `Generic.Validate` runs a single check in isolation (so `CheckRTDisplayTag` never sees `Mid` registrations). Any unit test asserting `RTDisplayExpected` / `RTDisplayUnexpected` across checks must call **`Generic.FullValidate`**.

## 5. Non-Negotiable Architecture Rules

1. **Stateless Check Classes**: `IValidate` classes cannot declare instance or static fields (except `const` literals and `Regex`) or properties (`BasicChecks.ValidatorChecksShouldNotStoreData`). Put state and helper methods inside `internal class ValidateHelper : ValidateHelperBase` or `internal class QActionAnalyzer : QActionAnalyzerBase`.
2. **Single `.cs` File per Check**: `CheckTests.CheckNamespacesOfTests` maps every `.cs` file path under `Protocol/Tests/` to its class namespace. Never add separate helper `.cs` files under `Protocol/Tests/`—keep helpers in the check `.cs` file or in `Protocol/Helpers/`.
3. **Null Safety on Empty Protocols**: `BasicChecks.CheckBasics` runs every check (except `1.1 CheckProtocolTag`) on `NoProtocol.xml` and `NoSubChildren.xml`. Always guard with `context.Each*WithValidId()` or null-conditional checks.
4. **DVE Export Re-execution**: `Validator.RunValidate` runs all `IValidate` checks again on every exported DVE protocol from `input.Model.GetAllExportedProtocols()`, attaching `.WithDveExport(ep.TablePid, ep.Name)`. Check logic must avoid assumptions that only hold for main protocols (`context.ProtocolModel.IsExportedProtocolModel`).
5. **Cross-TFM Compatibility**: `Common`, `Protocol`, `Protocol.Features`, `ProtocolTests`, and `Protocol.FeaturesTests` compile with `ImplicitUsings=disable`, `Nullable=disable` for both `net48` and `net10.0`.

## Reference Files

- Read [references/domain-edge-cases.md](references/domain-edge-cases.md) for DataMiner connector nuances (`RTDisplay` / `SLElement`, `duplicateAs` tables, Read/Write pairs, buttons, DVE exports, internal PIDs).
- Read [references/helpers-and-models.md](references/helpers-and-models.md) for the catalog of `ValidatorContext` extensions, `RelationManager`, `Mappings`, and `Protocol/Helpers/` utilities.
