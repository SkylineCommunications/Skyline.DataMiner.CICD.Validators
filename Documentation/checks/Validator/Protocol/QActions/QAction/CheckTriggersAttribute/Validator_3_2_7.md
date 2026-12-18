---
uid: Validator_3_2_7
---

# CheckTriggersAttribute

## ExcessiveAttributeOnPrecompile

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

QActions with [QAction@options](xref:Protocol.QActions.QAction-options) containing `precompile` compile a shared library and are not executed by parameter or group triggers. Defining [QAction@triggers](xref:Protocol.QActions.QAction-triggers) on a precompiled QAction is redundant and should be removed.

### Example code

```xml
<QActions>
    <!-- Valid: no triggers attribute on a precompiled QAction -->
    <QAction id="1" name="PrecompiledLibrary" encoding="csharp" options="precompile">
        ...
    </QAction>
</QActions>
```
