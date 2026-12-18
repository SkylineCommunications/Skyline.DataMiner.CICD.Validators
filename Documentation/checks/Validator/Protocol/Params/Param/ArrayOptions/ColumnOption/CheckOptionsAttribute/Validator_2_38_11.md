---
uid: Validator_2_38_11
---

# CheckOptionsAttribute

## MissingDisableHeaderSumOnDateTimeColumn

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

Because `enableHeaderSum` is enabled by default on numeric monitored columns, Date and DateTime columns with alarm monitoring enabled (`Alarm/Monitored=true`) must explicitly specify `;disableHeaderSum` in [ColumnOption@options](xref:Protocol.Params.Param.ArrayOptions.ColumnOption-options).

<!-- Uncomment to add example code -->
<!--### Example code-->
