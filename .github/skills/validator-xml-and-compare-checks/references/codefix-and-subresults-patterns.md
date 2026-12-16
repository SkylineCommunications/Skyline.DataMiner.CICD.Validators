# CodeFix, ExtraData, SubResults & Severity.BubbleUp Patterns

## 1. `ReferenceNode` vs. `PositionNode`

Every `Error.*` call takes `(test, referenceNode, positionNode, ...)`:

| Parameter | Purpose | Typical Value |
|---|---|---|
| `referenceNode` | Node retrieved in `ICodeFix.Fix` via `context.Protocol.<Collection>.Get(readNode)`. | Parent entity (`param`, `trigger`, `group`) when fixing child tags/attributes, OR the node itself if `Get` operates directly on it (`CheckNameTag` uses `model.Protocol`, `CheckIdAttribute` uses `param`). |
| `positionNode` | XML element/attribute highlighted in DIS editor squiggles (`FirstCharOffset`). | Specific offending tag or attribute (`param.Description`, `param.Display.RTDisplay`, `param.Id`), or `param` itself when the tag is missing! |

> **Pitfall**: If a parent result summarizes multiple children (e.g., `Error.DuplicatedValue(this, null, null, ...)` or `Error.WrongCasing(this, null, null)`), `referenceNode` and `positionNode` are `null`, and `HasCodeFix` is `False` on the parent while individual `SubResults` hold the real nodes and `HasCodeFix = true`.

## 2. `ICodeFix.Fix(CodeFixContext)` Patterns

```csharp
public ICodeFixResult Fix(CodeFixContext context)
{
    CodeFixResult result = new CodeFixResult();

    if (context.Protocol?.Params == null)
    {
        result.Message = "No Params found.";
        return result;
    }

    var readParam = (IParamsParam)context.Result.ReferenceNode;
    if (readParam == null)
    {
        result.Message = "'readParam' is null.";
        return result;
    }

    var editParam = context.Protocol.Params.Get(readParam);
    if (editParam == null)
    {
        result.Message = "'editParam' is null.";
        return result;
    }

    switch (context.Result.ErrorId)
    {
        case ErrorIds.UntrimmedTag:
            editParam.Description.Value = readParam.Description.Value.Trim();
            result.Success = true;
            break;

        case ErrorIds.WrongCasing_Sub:
            editParam.Description.Value = Convert.ToString(context.Result.ExtraData[ExtraData.ExpectedDescription]);
            result.Success = true;
            break;

        default:
            result.Message = $"This error ({context.Result.ErrorId}) isn't implemented.";
            break;
    }

    return result;
}
```

### Common Mutation Techniques
- **Trimming / updating a tag**: `editParam.Description.Value = readParam.Description.Value.Trim();`
- **Creating missing optional tag**: `ElementValue<string> editNode = context.Protocol.GetOrCreateName();`
- **Removing an attribute or empty tag**:
  - `editNode.Alarm.Options = null;`
  - `paramEditNode.Display.Cleanup(cleanupSelf: true);` (removes empty parent `<Display>` cleanly)
- **Editing an XML attribute via `EditNode` (`XmlEdit`)**:
  ```csharp
  var idAttribute = editParam?.EditNode.Attribute["id"];
  if (idAttribute != null)
  {
      idAttribute.Value = idAttribute.Value.Trim();
      result.Success = true;
  }
  ```

## 3. Passing Computed Data with `ExtraData`

When `Validate` computes values needed by `Fix`, declare an `internal enum ExtraData` in the same check `.cs` file and attach values via `.WithExtraData(key, value)`:

```csharp
internal enum ExtraData
{
    ExpectedDescription,
    TableDescription,
}

// Inside Validate:
results.Add(
    Error.WrongCasing_Sub(test, param, description, descriptionRaw, expectedDescription, param.Id.RawValue)
         .WithExtraData(ExtraData.ExpectedDescription, expectedDescription));
```
Remember to attach `.WithExtraData(...)` in `ProtocolTests` `ExpectedResults` too if desired (note `Generic.ExcludePropertiesForGeneric` excludes `ExtraData` during equivalency, while `CheckDescriptionTag` explicitly populates it in `ExpectedResults` for clarity).

## 4. SubResults, Grouping & `Severity.BubbleUp`

| Pattern | When to Use | Example |
|---|---|---|
| **Direct if 1, Parent wrapper if >=2** | Per-parent or per-table child issues where a single issue shouldn't wrap unnecessarily (`Helper.AddResultOrGroupedResults` or `if (subResults.Count > 1)`). | `CheckDescriptionTag.ValidateTablesAndColumns` (`MissingTableDescriptionAsSuffix` vs `MissingTableDescriptionAsSuffixes`) |
| **Always Parent + SubResults** | Duplicate checks (`GenericTests.CheckDuplicateIds` / `CheckDuplicates`), or container issues with child findings (`CheckMessageTag`, `CheckAssemblies`). | `CheckNameTag` (`DuplicatedValue`), `CheckMessageTag` (`MissingTag` + `MissingTag_Sub`) |
| **Automatic `GroupDescription` grouping** | When >=10 top-level results share the same non-empty `GroupDescription`, `Validator.GroupResults` wraps them automatically at runtime (`HasCodeFix = false` on parent). | `CheckNameTag.UnrecommendedChars` |
| **`Severity.BubbleUp`** | Container result whose severity should equal the max severity of its `SubResults`. **Invariant**: never emit a `Severity.BubbleUp` result with 0 `SubResults` (`Generic.Validate` fails!). | `CheckMessageTag.MissingTag`, `CSharpSLProtocolGetParameters.UnexpectedImplementation` |
