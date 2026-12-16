# Helpers, Contexts & Models Catalog

Reuse existing repository helpers and model extensions instead of re-implementing XML traversal, linking, or parsing.

## 1. Context Types

| Type | Key Properties |
|---|---|
| `ValidatorContext` (`Protocol/Common/ValidatorContext.cs`) | `InputData`, `Document` (`Parsers.Common.Xml.XmlDocument`), `ProtocolModel` (`IProtocolModel`), `ValidatorSettings`, `CompiledQActions` (`IReadOnlyDictionary<ProjectId, CompiledQActionProject>`), `CrossData`, `Helpers` (`TitleCasing`), `HasQActionsAndIsSolution`, `HasQActionsAndIsNotSolution`. |
| `MajorChangeCheckContext` (`Protocol/Common/MajorChangeCheckContext.cs`) | `NewInputData`, `OldInputData`, `NewProtocolModel`, `NewDocument`, `PreviousProtocolModel`, `PreviousDocument`, `ValidatorSettings`. |
| `CodeFixContext` (`Protocol/Common/CodeFixContext.cs`) | `Document` (`XmlEdit.XmlDocument`), `Protocol` (`Models.Protocol.Edit.Protocol`), `Result` (`ValidationResult`, including `ReferenceNode`, `PositionNode`, `ErrorId`, `ExtraData`), `ValidatorSettings`. |

## 2. Context Extension Methods

### `ValidatorContextExtensions` (`Protocol/Common/Extensions/ValidatorContextExtensions.cs`)
Safe null-guarded iterators that skip missing containers and invalid/missing IDs:
- `context.EachParamWithValidId()`
- `context.EachParameterGroupWithValidId()`
- `context.EachQActionWithValidId()`
- `context.EachHttpSessionWithValidId()` / `context.EachHttpConnectionWithValidId(httpSession)`
- `context.EachCommandWithValidId()` / `context.EachResponseWithValidId()` / `context.EachPairWithValidId()`
- `context.EachGroupWithValidId()` / `context.EachTriggerWithValidId()` / `context.EachActionWithValidId()` / `context.EachTimerWithValidId()`
- `context.EachTreeControlWithValidParameterId()`
- **QAction / Roslyn iterators**:
  - `context.EachQActionProject(bool allowBuildErrors = false)` — skips `QAction_Helper`, `QAction_ClassLibrary`, `** Auto-generated Class Library **`, and invalid IDs.
  - `projectData.EachQActionSyntaxTreesAndModels()`
  - `context.EachQActionProjectsAndSyntaxTreesAndModelsAndProjectDatas(bool allowBuildErrors = false)`

### `MajorChangeCheckContextExtensions` (`Protocol/Common/Extensions/MajorChangeCheckContextExtensions.cs`)
- `context.EachMatchingParam()` -> `IEnumerable<(IParamsParam oldParam, IParamsParam newParam)>`
- `context.EachMatchingParameterGroup()` -> `IEnumerable<(IParameterGroupsGroup oldGroup, IParameterGroupsGroup newGroup)>`

### `ValidationResultExtensions` & `ValidationResultListExtensions`
- `.WithCSharp(ICSharpObject<T> | Location | SyntaxNode | SyntaxTrivia)` -> converts to `CSharpValidationResult` and sets `CSharpLocation` (`PositionNode` **must** be `IQActionsQAction`).
- `.WithSubResults(params IValidationResult[])`
- `.WithExtraData(Enum key, object value)`
- `.WithWarning(string warning, bool autoFixPopup = true)` / `.WithWarnings(...)`
- `.WithDveExport(int tablePid, string name)` (used by `Validator.RunValidate`)
- `results.AddIfNotNull(resultOrEnumerable)`

## 3. Protocol Model Linking (`IProtocolModel.RelationManager` & `Mappings`)

From `Skyline.DataMiner.CICD.Models.Protocol.Read.Linking`:
- `protocolModel.TryGetObjectByKey(Mappings.ParamsById, pidString, out IParamsParam param)` (and `Mappings.GroupsById`, `Mappings.TriggersById`, `Mappings.ActionsById`, `Mappings.TimersById`, `Mappings.QActionsById`, `Mappings.CommandsById`, `Mappings.ResponsesById`, `Mappings.PairsById`).
- `param.GetColumns(relationManager, returnBaseColumnsIfDuplicateAs: ...)`
- `param.TryGetTable(relationManager, out IParamsParam tableParam)` / `param.TryGetTableFromReadAndWrite(relationManager, out IParamsParam tableParam)`
- `columnParam.TryGetWrite(relationManager, out IParamsParam writeColumn)`
- `param.IsInSLElement(relationManager)` / `param.GetRTDisplay()` / `param.WillBeExported()`
- `param.IsRead()`, `param.IsButton()`, `param.IsPageButton()`, `param.IsTitle()`, `param.IsTitleBegin()`, `param.IsTitleEnd()`, `param.IsTable()`, `param.IsLoggerTable()`, `param.IsMatrix()`, `param.IsTreeControl(relationManager)`, `param.IsContextMenu()`, `param.IsQActionFeedback()`.

## 4. `GenericTests` (`Protocol/Generic/GenericTests.cs`)

- `GenericTests.CheckBasics<T>(IValueTag<T> valueTag, bool isRequired)` -> `(GenericStatus status, string rawValue, T value)` checking `Missing`, `Empty`, `Invalid`, and `Untrimmed` in one call.
- `GenericTests.CheckBasics<T>(string value)` -> checks split option/string tokens.
- `GenericTests.CheckDuplicateIds<T>(...)` -> groups by `uint?` ID and creates summary + sub-results.
- `GenericTests.CheckDuplicates<T>(..., isValidDuplicate: ...)` -> case-insensitive string grouping (with optional `ParamHelper.IsValidParamAssociation` bypass).
- `GenericTests.CheckDuplicatesNonModel<T>(...)`
- `GenericTests.IsPlainNumbers(string value)` -> rejects leading `+` or leading `0` (except `"0"`).

## 5. `Protocol/Helpers/` Utilities

| Helper Class / File | Key Capabilities |
|---|---|
| `ValidateHelperBase` | Base class for stateful XML check helpers (`test`, `context`, `results`). |
| `QActionAnalyzerBase` | Base class extending `CSharpAnalyzerBase` (`test`, `results`, `qAction`, `semanticModel`, `solution`). |
| `HelperCollection` (`context.Helpers`) | Exposes `TitleCasing` (`IsTitleCase(value, out expectedValue)` and `ToTitleCase`). |
| `Helper` (`Protocol/Helpers/Helper.cs`) | `IsUntrimmed`, `HasLeadingChar`, `TryMatchRegex`, `CheckInvalidChars`, `AddResultOrGroupedResults` (adds single result directly or wraps >=2 into parent), `IsCriticalActionCaption`. |
| `ParamHelper` | `IsInternalPid`, `IsGeneralParam`, `IsRestrictedParamName`, `IsValidParamAssociation`, `TryFindTableParamForColumnPid`, `IsColumnOfTypeSnmp`, `IsCorrectSlaParam`, `IsCorrectEnhancedServiceParam`, `IsCorrectSpectrumParam`, `GetParamNameUnrecommendedChars`, `ReplaceParamName*`. |
| `QActionHelper` | `DeprecatedDlls`, `ParameterCanBeSet`, `TableCanBeSet`, `ColumnCanBeSet` (and `BasedOnType` / `BasedOnOptions` / `BasedOnTimerOptions`), `TryToGetParamFromValue`, `TryToGetParamFromValueLite`. |
| `ProtocolHelper` | `RestrictedProtocolNameChars`, `RestrictedProtocolNamePrefixes`, `ReplaceProtocolNameInvalidChars`, `GetProtocolNameInvalidPrefix`, `RemoveProtocolNameInvalidPrefix`. |
| `TriggerHelper` | `IsValidOnTimeTriggerCombination(EnumTriggerOn, EnumTriggerTime)`. |
| `HttpHelper` | `IsRedundantHttpRequestHeader(string header)`. |
| `DcfHelper` | `RestrictedParameterGroupNameChars`. |
| `ConnectionHelper` | `CreateConnectionName(IProtocol, IPortSettingsBase)`. |
| `Conditions/Condition` | Parses DataMiner `<Condition>` strings (`ConditionMember`, `ConditionOperator`, `Variant`, `InvalidConditionException`). |
