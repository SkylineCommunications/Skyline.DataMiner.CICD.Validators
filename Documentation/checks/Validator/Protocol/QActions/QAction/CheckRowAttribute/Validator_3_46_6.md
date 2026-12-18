---
uid: Validator_3_46_6
---

# CheckRowAttribute

## MissingRowOnWriteColumnTrigger

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

When a QAction is triggered by a table write column (including write bit or button columns), [QAction@row](xref:Protocol.QActions.QAction-row) must be set to `true` so the QAction runs on the updated row context and can identify the modified row key.

### Example code

```xml
<QActions>
    <!-- Valid: row="true" is set when triggered by write column 102 -->
    <QAction id="1" name="HandleWriteColumn" encoding="csharp" triggers="102" row="true">
        ...
    </QAction>
</QActions>
```
