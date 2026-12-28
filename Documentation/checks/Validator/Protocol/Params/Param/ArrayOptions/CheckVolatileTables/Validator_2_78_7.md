---
uid: Validator_2_78_7
---

# CheckVolatileTables

## IncompatibleVolatileTable_Trending

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

Tables with trended columns should not be volatile. Trending is supported by default when a column has `RTDisplay` set to true, unless `trending="false"` is specified. The active trend template determines whether a supported column is actually trended.

An explicit `trending="true"` is also reported if `RTDisplay` is missing or false; trending requires `RTDisplay` to be true.
