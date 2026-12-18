---
uid: Validator_2_1_16
---

# CheckIdAttribute

## TableColumnIdGap

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

Column parameter IDs within a table should normally be consecutive without gaps in both the read-column block and the paired write-column block.

Intentional offsets between read columns and their paired write columns (for example `+50` or `+100`) and view tables using `duplicateAs` columns are ignored.

### Example code

```xml
<Params>
    <Param id="1000">
        <Name>ExampleTable</Name>
        <Type>array</Type>
        <ArrayOptions index="0">
            <ColumnOption idx="0" pid="1001" type="retrieved"/>
            <ColumnOption idx="1" pid="1002" type="retrieved"/>
            <!-- Missing 1003 creates a gap -->
            <ColumnOption idx="2" pid="1004" type="retrieved"/>
        </ArrayOptions>
    </Param>
    <Param id="1001">
        <Name>ExampleTable_Instance</Name>
        <Type>read</Type>
    </Param>
    <Param id="1002">
        <Name>ExampleTable_Col2</Name>
        <Type>read</Type>
    </Param>
    <Param id="1004">
        <Name>ExampleTable_Col4</Name>
        <Type>read</Type>
    </Param>
</Params>
```
