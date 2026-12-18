---
uid: Validator_3_46_4
---

# CheckRowAttribute

## ExcessiveFalseAttribute

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

The default value of [QAction@row](xref:Protocol.QActions.QAction-row) is `false`. Explicitly specifying `row="false"` is redundant and can be removed.

### Example code

```xml
<QActions>
    <!-- Valid: omit row attribute instead of specifying row="false" -->
    <QAction id="1" name="HandleParam" encoding="csharp" triggers="1">
        ...
    </QAction>
</QActions>
```
