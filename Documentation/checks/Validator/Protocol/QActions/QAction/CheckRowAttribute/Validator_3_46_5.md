---
uid: Validator_3_46_5
---

# CheckRowAttribute

## InvalidRowOnStandaloneTrigger

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

Setting [QAction@row](xref:Protocol.QActions.QAction-row) to `true` is only valid when the QAction is triggered by a table, a table column (read or write), a group ([QAction@options](xref:Protocol.QActions.QAction-options) containing `group`), or a multi-threaded timer. Standalone parameters do not have rows.

### Example code

```xml
<QActions>
    <!-- Invalid: Param 1 is a standalone parameter -->
    <QAction id="1" name="HandleStandalone" encoding="csharp" triggers="1" row="true">
        ...
    </QAction>

    <!-- Valid: remove row="true" for standalone parameters -->
    <QAction id="2" name="HandleStandalone" encoding="csharp" triggers="1">
        ...
    </QAction>
</QActions>
```
