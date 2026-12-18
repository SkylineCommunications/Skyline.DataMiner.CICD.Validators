---
uid: Validator_8_4_4
---

# CheckPasswordAttribute

## MissingPasswordOption

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

A parameter referenced by the [password](xref:Protocol.HTTP.Session-password) attribute must include `password` in its [Measurement/Type@options](xref:Protocol.Params.Param.Measurement.Type-options) attribute so the password is masked in the UI and not exposed in plain text.

### Example code

```xml
<Param id="1001">
	<Name>Password</Name>
	<Description>Password</Description>
	<Type>read</Type>
	<Display>
		<RTDisplay>true</RTDisplay>
	</Display>
	<Measurement>
		<Type options="password">string</Type>
	</Measurement>
</Param>
```
