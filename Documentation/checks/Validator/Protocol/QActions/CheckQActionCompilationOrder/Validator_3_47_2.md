---
uid: Validator_3_47_2
---

# CheckQActionCompilationOrder

## CircularQActionReference

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

A circular reference exists between QActions (for example `QAction 1 -> QAction 1`, or `QAction 1 -> QAction 2 -> QAction 1`).

Because QActions compile sequentially, a cycle in QAction references prevents any valid compilation order and causes compilation failures. Move shared types or helpers into a common QAction earlier in `protocol.xml` (or into a shared class library / `QAction_Helper`) to break the cycle.

<!-- Uncomment to add example code -->
<!--### Example code-->
