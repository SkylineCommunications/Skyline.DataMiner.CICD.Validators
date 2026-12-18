---
uid: Validator_3_49_1
---

# CSharpCheckSameTableDeadlock

## SameTableDeadlockRisk

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

When a QAction has [row](xref:Protocol.QActions.QAction-row) set to `true` and is triggered by a `read` or `read bit` table column, DataMiner executes the QAction synchronously while holding a lock on that table.
Mutating the same table or any of its columns from inside that QAction (via `SLProtocol`, `QActionTable`, or `NotifyProtocol` calls) can cause a deadlock.

To resolve this:
- Add `queued` to the QAction [options](xref:Protocol.QActions.QAction-options) attribute so the QAction runs asynchronously on a separate thread after the table lock is released, or
- Trigger on a `write` / `write bit` column instead when handling user edits.

### Example code

```xml
<QAction id="100" name="UpdateTable" encoding="csharp" triggers="1002" row="true" options="queued">
    <![CDATA[
    ...
    ]]>
</QAction>
```
