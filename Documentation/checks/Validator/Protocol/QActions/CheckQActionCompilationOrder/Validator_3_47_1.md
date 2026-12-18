---
uid: Validator_3_47_1
---

# CheckQActionCompilationOrder

## IncorrectPrecompileOrder

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

When a precompiled QAction references another QAction (via a `ProjectReference` in the solution or via the [dllImport](xref:Protocol.QActions.QAction-dllImport) attribute in `protocol.xml`), DataMiner compiles QActions sequentially in the order they appear in `<QActions>`.

If the referring QAction appears before the referenced QAction in `protocol.xml`, compilation fails at runtime because the referenced QAction assembly has not been compiled yet.

To fix this, reorder the [QAction](xref:Protocol.QActions.QAction) tags in `protocol.xml` so that every referenced QAction appears before the QActions that depend on it.

### Example code

```xml
<QActions>
	<!-- Referenced QAction must appear first -->
	<QAction id="2" name="Shared Logic" encoding="csharp" options="precompile" />
	<QAction id="1" name="Main" encoding="csharp" dllImport="[ProtocolName].[ProtocolVersion].QAction.2.dll" />
</QActions>
```
