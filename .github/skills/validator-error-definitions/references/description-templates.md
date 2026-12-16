# Description Templates & InputParameters Reference

`Protocol/ErrorMessages.xml` defines reusable `<DescriptionTemplate>` elements under `<ValidationChecks><DescriptionTemplates>` so common errors keep consistent phrasing across all 240+ checks.

## How `<Description templateId="...">` Works

1. **Template reference vs. custom format**:
   - Use `<Description templateId="1000">...</Description>` when a matching template exists.
   - Use `<Description><Format>...</Format><InputParameters>...</InputParameters></Description>` only when no template fits.
   - **Never** include `<Format>` alongside `templateId="..."` (`Serializer.ValidateErrorMessage` rejects it).
2. **Fixed values vs. C# method arguments**:
   - `<InputParameter id="0" value="Description">tagName</InputParameter>` bakes `"Description"` directly into `String.Format(..., "Description", ...)` and **removes** `tagName` from the C# `Error.*` method parameters.
   - `<InputParameter id="1">pid</InputParameter>` (no `value` attribute) adds `string pid` to the C# `Error.*` method parameters and passes `pid` to `String.Format(...)`.
3. **Parameter order rule (`Serializer.IsCorrectDescription`)**:
   - Parameters listed in `<ErrorMessage><Description><InputParameters>` appear first in the order written.
   - Any `<InputParameter>` defined in the `<DescriptionTemplate>` whose `id` is omitted from `<ErrorMessage>` is appended in template order.
   - `ValidatorErrorsToMarkdown` resolves `{0}`, `{1}`, ... by `id`/position: fixed `value="..."` becomes literal text and unfixed parameters render as `{paramName}` in generated docs!
4. **Placeholder numbering**:
   - Placeholders `{0}`, `{1}`, ... must be contiguous starting at `0` (`CheckModel.Description`).
   - Parameter names (`InputParameter` text) must start with lowercase (`Char.IsLower`), use alphanumeric characters only (no underscores/spaces), be unique in the message, and not collide with `Settings.ForbiddenStrings`.

## Common `<DescriptionTemplate>` Catalog (`Protocol/ErrorMessages.xml`)

| Template ID | Name | Format |
|---|---|---|
| `1` | `OutOfRangeId` | `Out of range {0} ID '{1}'.` |
| `10` | `ShouldBeAlarmed` | `{0} Param '{1}' should be alarmed.` |
| `11` | `ShouldNotBeTrended` | `{0} Param '{1}' should not be trended.` |
| `1000` / `1001` / `1002` | `MissingTag` / `InItem` / `InSubItem` | `Missing tag '{0}'.` / `... in {1} '{2}'.` / `... {3} {4} '{5}'.` |
| `1010` | `MissingTagWithValue` | `Missing tag '{0}' with expected value '{1}' for {2} '{3}'.` |
| `1020` | `MissingTagForParamDisplayType` | `Missing '{0}' tag for '{1}' Param with ID '{2}'.` |
| `1100` / `1101` / `1111` / `1112` | `MissingAttribute` / `InItem` / `DueTo` | `Missing attribute '{0}'.` / `... in {1} '{2}'.` / `... due to '{1}' '{2}'. {3} {4} '{5}'.` |
| `1200` / `1201` / `1210` / `1211` | `MissingOptionInAttribute*` | `Missing value '{0}' in attribute '{1}'...` |
| `2000` / `2001` | `EmptyTag` / `EmptyTagInItem` | `Empty tag '{0}'.` / `Empty tag '{0}' in {1} '{2}'.` |
| `2100` / `2101` / `2102` | `EmptyAttribute*` | `Empty attribute '{0}'...` |
| `2200` / `2201` / `2210` / `2211` | `EmptyOptionInAttribute*` | `Empty option '{0}' in attribute '{1}'...` |
| `3000` / `3001` | `UntrimmedTag` / `UntrimmedTagInItem` | `Untrimmed tag '{0}'. Current value '{1}'.` / `... in {1} '{2}'. Current value '{3}'.` |
| `3100` / `3101` | `UntrimmedAttribute*` | `Untrimmed attribute '{0}'. Current value '{1}'.` |
| `3200` / `3201` / `3210` / `3211` | `UntrimmedOptionInAttribute*` | `Untrimmed option '{0}' in attribute '{1}'...` |
| `3500` / `3600` / `3601` | `UntrimmedValueInTag` / `InAttribute*` | `Untrimmed value '{0}' in tag/attribute '{1}'...` |
| `4000` / `4001` | `InvalidTagValue` / `InItem` | `Invalid value '{1}' in tag '{0}'.` / `Invalid value '{0}' in tag '{1}'. {2} {4} '{3}'.` |
| `4010` / `4011` / `4021` | `InvalidTagValueWithPossibleValues*` | `Invalid value '{1}' in tag '{0}'. Possible values '{2}'...` |
| `4100` / `4101` / `4102` / `4110` / `4111` | `InvalidAttributeValue*` | `Invalid value '{1}' in attribute '{0}'...` |
| `4200` / `4201` | `InvalidCharsInTag` / `InAttribute` | `Invalid chars '{2}' in tag/attribute '{0}'. Current value '{1}'.` |
| `4300` / `4301` | `InvalidOptionInAttribute` / `InvalidValueInItemForItem` | `Invalid option '{0}'...` / `Invalid value '{0}' in '{1}' for '{2}'...` |
| `4901` / `4902` | `InvalidConditionInItem` / `ConditionCanBeSimplified` | `Invalid condition '{0}'. Reason '{1}'. {2} {3} '{4}'.` / `Condition '{0}' can be simplified...` |
| `5000` / `5001` / `5100` / `5101` / `5201` | `DuplicateValueInTag*` / `Attribute*` / `DuplicateTagInItem` | `Duplicate value '{0}' in tag/attribute '{1}'...` / `Duplicate '{0}' tag found...` |
| `6001` / `6002` / `6100` / `6101` | `MultipleItemsWithSameId*` / `Value*` | `More than one {0} with same ID '{1}'...` / `Duplicated {0} {1} '{2}'...` |
| `7000` / `7001` / `7100` / `7101` / `7102` | `NonExistingRefInTag*` / `Attribute*` | `Tag/Attribute '{0}' references a non-existing '{1}' with {2} '{3}'...` |
| `7200` / `7201` / `7301` | `NonExistingRefInOption*` / `InCSharpMethod` | `Option '{0}' references...` / `Method '{0}' references a non-existing '{1}' with {2} '{3}'. QAction ID '{4}'.` |
| `8000` / `8001` / `8100` / `8101` / `8201` | `NonExistingRefsIn*` | `Tag/Attribute '{0}' references non-existing IDs...` |
| `9000` / `9001` / `9010` / `9011` / `9020` / `9021` / `9030` / `9031` | `IncompatibleValues*` / `Options*` | `Incompatible '{0}' value/option '{1}'...` |
| `10000` / `10001` / `10100` / `10101` / `10111` / `10112` / `10113` | `UnsupportedTag*` / `Attribute*` | `Unsupported tag/attribute '{0}'...` |
| `11000` / `11001` | `UnexpectedValue` / `InItem` | `Current value '{0}'. Expected value '{1}'...` |
| `13000` / `13001` / `13002` | `UnrecommendedTag*` | `Unrecommended tag '{0}'...` |
| `14000` / `14001` / `14100` / `14101` | `ObsoleteTag*` / `Attribute*` | `Obsolete tag/attribute '{0}'...` |
| `100000`..`100009` | `CSharp*` templates | C# method arguments, obsolete directives, magic numbers (`Parameter` class), incompatible/unrecommended methods, constructors, property sets. |

> Search `<DescriptionTemplates>` at the top of `Protocol/ErrorMessages.xml` for full `<InputParameters>` details before choosing or overriding a template ID.
