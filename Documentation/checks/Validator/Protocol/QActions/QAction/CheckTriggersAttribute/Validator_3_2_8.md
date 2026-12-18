---
uid: Validator_3_2_8
---

# CheckTriggersAttribute

## ExcessiveAttributeOnTimer

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

QActions triggered directly by a multi-threaded timer via [Timer@options](xref:Protocol.Timers.Timer-options) (`qaction`, `qactionBefore`, or `qactionAfter`) should not define the [QAction@triggers](xref:Protocol.QActions.QAction-triggers) attribute.

### Example code

```xml
<QActions>
    <!-- Valid: no triggers attribute on a QAction triggered by a multi-threaded timer -->
    <QAction id="200" name="ProcessTimer" encoding="csharp" row="true">
        ...
    </QAction>
</QActions>
<Timers>
    <Timer id="1" options="qaction:200">
        ...
    </Timer>
</Timers>
```
