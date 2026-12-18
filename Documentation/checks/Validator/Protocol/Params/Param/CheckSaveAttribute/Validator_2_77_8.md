---
uid: Validator_2_77_8
---

# CheckSaveAttribute

## UnsupportedSaveOnTable

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

Using `save="true"` on a table parameter (`Param/Type` set to `array`) is unsupported behavior and causes unnecessary serialization overhead and potential runtime issues. Use the `save` option in [ColumnOption@options](xref:Protocol.Params.Param.ArrayOptions.ColumnOption-options) on individual persistent columns instead.

<!-- Uncomment to add example code -->
<!--### Example code-->
