---
uid: Validator_2_38_12
---

# CheckOptionsAttribute

## UnrecommendedSavedColumn

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

Enabling the `;save` option in [ColumnOption@options](xref:Protocol.Params.Param.ArrayOptions.ColumnOption-options) on an SNMP or response-populated column is unrecommended because the column values are already polled from the data source. Persisting polled columns creates unnecessary database overhead on every poll.

<!-- Uncomment to add example code -->
<!--### Example code-->
