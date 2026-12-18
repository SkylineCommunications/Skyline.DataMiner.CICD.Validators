---
uid: Validator_2_51_2
---

# CheckDiscreetsTag

## MismatchingDiscreets

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

When a Read/ReadBit parameter and its paired Write/WriteBit parameter both define [Measurement/Discreets](xref:Protocol.Params.Param.Measurement.Discreets), discreet entries sharing the same [Discreet/Value](xref:Protocol.Params.Param.Measurement.Discreets.Discreet.Value) should have matching [Discreet/Display](xref:Protocol.Params.Param.Measurement.Discreets.Discreet.Display) text, and discreet entries sharing the same [Discreet/Display](xref:Protocol.Params.Param.Measurement.Discreets.Discreet.Display) should have matching [Discreet/Value](xref:Protocol.Params.Param.Measurement.Discreets.Discreet.Value).

Additional read-only discreets on the Read parameter (such as `N/A` or `Unknown`) that are omitted on the Write parameter are allowed.

<!-- Uncomment to add example code -->
<!--### Example code-->
