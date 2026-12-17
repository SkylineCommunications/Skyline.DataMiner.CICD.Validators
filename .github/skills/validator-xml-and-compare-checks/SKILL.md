---
name: validator-xml-and-compare-checks
description: Implementing XML IValidate checks, ICodeFix automatic fixes, and ICompare Major Change Checker rules in Protocol/Tests/. Load when writing or modifying XML protocol checks, ValidateHelperBase classes, CodeFix mutations, or Compare checks.
---

# Implementing XML Checks (`IValidate`), `ICodeFix`, and `ICompare`

Load `validator-architecture` first so you know where the check lives, which domain edge cases apply, and whether you are extending an existing check or creating a new one.

## 1. Stateless Check Class & `ValidateHelperBase`

Every check class in `Protocol/Tests/<NamespacePath>/<CheckName>.cs` must be stateless (`BasicChecks.ValidatorChecksShouldNotStoreData`) and keep all helper types in the **same** `.cs` file (`CheckTests.CheckNamespacesOfTests`):

```csharp
[Test(CheckId.CheckMyTag, Category.Param)]
internal class CheckMyTag : IValidate, ICodeFix/*, ICompare*/
{
    public List<IValidationResult> Validate(ValidatorContext context)
    {
        List<IValidationResult> results = new List<IValidationResult>();

        ValidateHelper helper = new ValidateHelper(this, context, results);
        foreach (IParamsParam param in context.EachParamWithValidId())
        {
            helper.Validate(param);
        }

        return results;
    }
    // ...
}

internal class ValidateHelper : ValidateHelperBase
{
    public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results)
        : base(test, context, results)
    {
    }

    public void Validate(IParamsParam param)
    {
        // Stateful helpers, RelationManager lookups, and results.Add(...) live here
    }
}
```

### Core XML Validation Patterns
1. **Null-safe iteration**: Use `context.EachParamWithValidId()`, `EachTriggerWithValidId()`, etc. For top-level `<Protocol>` tags, guard `if (context?.ProtocolModel?.Protocol == null) return results;` so `NoProtocol.xml` and `NoSubChildren.xml` pass cleanly.
2. **Basic tag/attribute checks**: Use `GenericTests.CheckBasics(valueTag, isRequired)` to check `Missing`, `Empty`, `Invalid`, and `Untrimmed` in one pass.
3. **Numeric formatting**: Use `GenericTests.IsPlainNumbers(rawValue)` to disallow leading `+` or unnecessary leading zeros (`01`).
4. **Duplicate checks**:
   - Duplicate numeric IDs -> `GenericTests.CheckDuplicateIds(...)`
   - Duplicate names/descriptions -> `GenericTests.CheckDuplicates(..., isValidDuplicate: ParamHelper.IsValidParamAssociation)`
5. **Registering `RTDisplay` requirements**:
   - Never add `RTDisplayExpected` errors directly inside another check if `CheckRTDisplayTag` owns that rule. Instead, call:
     `context.CrossData.RtDisplay.AddParam(param, Error.RTDisplayExpected*(this, param, node, ...));`
   - `CheckRTDisplayTag` runs later in `TestOrder.Post1` and emits `RTDisplayExpected` with your sub-results if `RTDisplay` is missing or `false`.
   - Remember to test `CrossData` interactions using `Generic.FullValidate`!

## 2. Implementing `ICompare` (Major Change Checker)

Add `ICompare` to the **same** tag/attribute check class as `IValidate` when comparing old vs. new protocol versions:

```csharp
public List<IValidationResult> Compare(MajorChangeCheckContext context)
{
    List<IValidationResult> results = new List<IValidationResult>();

    foreach ((IParamsParam oldParam, IParamsParam newParam) in context.EachMatchingParam())
    {
        if (!oldParam.IsInSLElement(context.PreviousProtocolModel.RelationManager) &&
            !oldParam.WillBeExported() &&
            oldParam.Trending?.Value != true &&
            oldParam.Alarm?.Monitored?.Value != true)
        {
            continue;
        }

        // Compare old vs. new state and emit ErrorCompare.*(newNode, positionNode, ...)
    }

    return results;
}
```

### `ICompare` Guidelines
- Always check whether changes matter to existing elements/templates (`IsInSLElement`, `WillBeExported()`, `Trending`, `Alarm.Monitored`, `GetRTDisplay()`, or excluding `Dummy`/`Write`/`WriteBit` where appropriate).
- Guard null properties on both `old*` and `new*` (`context.PreviousProtocolModel.Protocol?.Name` vs `context.NewProtocolModel.Protocol?.Name`).
- Emit `ErrorCompare.*(referenceNode, positionNode, ...)` (pointing to the **new** protocol node when updated/kept, or parent/fallback node when removed, e.g., `(IReadable)newInterprete ?? newParam`).

## 3. Implementing `ICodeFix`

See [references/codefix-and-subresults-patterns.md](references/codefix-and-subresults-patterns.md) for:
- `ReferenceNode` vs. `PositionNode` selection
- Passing state via `internal enum ExtraData` and `.WithExtraData(...)`
- Typed `Models.Protocol.Edit` vs. low-level `EditNode` (`XmlEdit`) mutations and `.Cleanup(cleanupSelf: true)`
- Parent/child `_Sub` grouping, `Helper.AddResultOrGroupedResults`, `Validator.GroupResults`, and `Severity.BubbleUp`
