---
uid: Validator_2_1_15
---

# CheckIdAttribute

## NonAscendingParamId

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

`<Param>` elements in `<Params>` should appear in monotonically ascending `id` order in XML document order to keep the protocol easy to navigate and maintain.

Paired write parameters (`write` or `write bit`) that follow their corresponding read parameter with a read/write ID offset (either interleaved per pair or grouped in a separate write block) are allowed as long as they remain ascending relative to prior write parameters.

### Example code

```xml
<Params>
    <!-- Valid: ascending order (with paired write offset) -->
    <Param id="100">
        <Name>Setting</Name>
        <Type>read</Type>
    </Param>
    <Param id="200">
        <Name>Setting</Name>
        <Type>write</Type>
    </Param>
    <Param id="101">
        <Name>OtherSetting</Name>
        <Type>read</Type>
    </Param>
    <Param id="201">
        <Name>OtherSetting</Name>
        <Type>write</Type>
    </Param>
</Params>
```
