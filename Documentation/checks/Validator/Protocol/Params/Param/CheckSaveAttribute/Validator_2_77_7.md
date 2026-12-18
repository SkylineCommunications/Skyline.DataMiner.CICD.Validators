---
uid: Validator_2_77_7
---

# CheckSaveAttribute

## UnrecommendedSaveOnColumnParam

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

The [save](xref:Protocol.Params.Param-save) attribute on a column `Param` is only applicable to standalone parameters. For table columns, use the `save` option in the [ColumnOption@options](xref:Protocol.Params.Param.ArrayOptions.ColumnOption-options) attribute instead (unless saving the column parameter explicitly is intended).

<!-- Uncomment to add example code -->
<!--### Example code-->
