---
name: validator-error-definitions
description: Editing Protocol/ErrorMessages.xml, generating exact T4-parity files in Protocol/Error Messages/**/*.cs without the Windows WPF GUI, allocating Check/Error IDs, choosing Severity/Certainty/FixImpact, and creating Documentation/checks/**/*.md files. Load whenever adding or modifying error messages.
---

# Validator Error Definitions & Lockstep Scaffolding

`Protocol/ErrorMessages.xml` is the single source of truth for all `Validator` and `MajorChangeChecker` error definitions. Running *Generate Code* in `Validator Management Tool` **deletes the entire `Protocol/Error Messages/` directory** and regenerates every `.cs` file from `Protocol/ErrorMessages.xml`.

Always keep `Protocol/ErrorMessages.xml`, `Protocol/Error Messages/**/*.cs`, and `Documentation/checks/**/*.md` in **exact T4 lockstep**.

## 1. Step-by-Step Workflow

### Step 1: Locate or Allocate `<Check>` & `<ErrorMessage>` IDs
1. Open `Protocol/ErrorMessages.xml` and find `<Category id="<catId>">` (matching `Category` enum: `1=Protocol`, `2=Param`, `3=QAction`, ..., `19=PortSettings`).
2. **Existing check vs. new check**:
   - **Existing check**: Locate `<Check id="<checkId>">` with matching `<Name namespace="...">...</Name>`. Allocate `ErrorMessage/@id = max(existing ErrorMessage/@id) + 1` inside that check.
   - **New check**: Allocate `Check/@id = max(existing Check/@id in that Category) + 1`. Start `<ErrorMessage id="1">`.
   - **NEVER** renumber or reuse existing `Check/@id` or `ErrorMessage/@id` values (external suppressions and documentation URLs depend on `FullId = "{CategoryId}.{CheckId}.{ErrorId}"`).

### Step 2: Naming & Validation Rules (Enforced by `CheckModel.cs` & `Serializer.cs`)
- **`Namespace`** (`Name/@namespace`): Dot-separated PascalCase XML path (e.g., `Protocol.Params.Param.Description`). Letters only per segment (`Char.IsLetter`), first char uppercase, not in `Settings.ForbiddenStrings`.
- **`CheckName`** (`Check/Name` text): `Check<Tag>Tag`, `Check<Attr>Attribute`, `Check<Scenario>`, or `CSharp<Scenario>`. Letters only, starts with uppercase, not in `ForbiddenStrings`.
- **`ErrorMessage/Name`**: PascalCase identifier, unique within `(Namespace, CheckName, CheckId)`. Letters, digits, and `_` only, starts with uppercase, not in `ForbiddenStrings`. Append `_Sub` for sub-result-only errors (e.g., `WrongCasing_Sub`, `MissingTag_Sub`).
- **Resolved `Description`**: Must be unique within the same `(Namespace, CheckName, CheckId)` (`Serializer.HasDuplicates`). Never combine `Description/@templateId` with `<Format>`!
- **`<InputParameter>` text**: Must start with lowercase (`Char.IsLower`), letters/digits only (no spaces or underscores!), unique within the `<ErrorMessage>`, not `"newParameter"`, and not in `Settings.ForbiddenStrings` (note: `"param"`, `"test"`, `"node"`, `"string"`, `"Error"`, `"Fix"` are forbidden!).

### Step 3: Metadata Choice Rubric

| Field | Values & Guidance |
|---|---|
| `Severity` | `Critical` (breaks driver/system or administrative requirement), `Major` (breaks specific feature), `Minor` (best practice/UX/perf issue), `Warning` (unused/cosmetic, no runtime impact), `BubbleUp` (container wrapping `SubResults`; inherits highest child severity). **Omit `<Severity>` only if severity varies dynamically per finding** (adds `Severity severity` argument to `Error.*`). |
| `Certainty` | `Certain` (confirmed defect) or `Uncertain` (needs human verification). Omit only if dynamic (`Certainty certainty` argument). |
| `Source` | `Validator` (`Error.*` class) or `MajorChangeChecker` (`ErrorCompare.*` class). Note: a single `<Check>` can contain both `Validator` and `MajorChangeChecker` `<ErrorMessage>`s! |
| `FixImpact` | `NonBreaking` or `Breaking` (whether fixing the reported issue breaks backward compatibility for existing elements/templates/integrations). |
| `HasCodeFix` | `True` if `ICodeFix.Fix` implements an automatic fix; otherwise `False`. |
| `GroupDescription` | Empty `<GroupDescription />` unless >=10 findings should auto-group under one summary sentence in `Validator.GroupResults`. |
| `AutoFixWarnings` | Optional `<AutoFixWarnings><AutoFixWarning autoFixPopup="true\|false">...</AutoFixWarning></AutoFixWarnings>` shown to DIS users when applying a CodeFix. |

### Step 4: Update Generated C# Files with Exact T4 Parity
- Update (or create) `Protocol/Error Messages/<NamespacePath>/<CheckName>.cs` following the exact rules in [references/t4-codegen-parity.md](references/t4-codegen-parity.md).
- If creating a **new** check, also scaffold `Protocol/Tests/<NamespacePath>/<CheckName>.cs` and `ProtocolTests/<NamespacePath>/<CheckName>/<CheckName>.cs` using the templates in [references/t4-codegen-parity.md](references/t4-codegen-parity.md).

### Step 5: Create Documentation Markdown File(s)
For every new `<ErrorMessage>`, create:
`Documentation/checks/{Source}/{NamespacePath}/{CheckName}/{Source}_{CategoryId}_{CheckId}_{ErrorId}.md`

```markdown
---
uid: Validator_2_14_10
---

# CheckDescriptionTag

## MissingTableDescriptionAsSuffix

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

<!-- Uncomment to add extra details -->
<!--### Details-->

<!-- Uncomment to add example code -->
<!--### Example code-->
```
- **Critical**: Keep `<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->` verbatim.
- Uncomment `### Details` and/or `### Example code` to add helpful explanation and valid XML/C# examples; use `xref:Protocol.*` links to reference DataMiner protocol docs (`Documentation/xref/dataminerdocsxef.yml`).

## Reference Files

- Read [references/t4-codegen-parity.md](references/t4-codegen-parity.md) for the exact `ErrorMessagesClass.tt`, `TestsClass.tt`, and `UnitTestClass.tt` rules (including argument ordering and `String.Format` vs literal behavior).
- Read [references/description-templates.md](references/description-templates.md) for the catalog of `<DescriptionTemplate>` definitions and how `value="..."` overrides work.
