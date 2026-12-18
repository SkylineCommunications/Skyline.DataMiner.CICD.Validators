---
uid: Validator_8_4_3
---

# CheckPasswordAttribute

## CredentialParamWithDefaultValue

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

A parameter referenced by the [password](xref:Protocol.HTTP.Session-password) attribute must not define a non-empty [DefaultValue](xref:Protocol.Params.Param.Interprete.DefaultValue) tag, as this embeds a default password in the protocol XML.

### Example code

```xml
<Param id="1001">
	<Name>Password</Name>
	<Description>Password</Description>
	<Type>read</Type>
	<Interprete>
		<RawType>other</RawType>
		<Type>string</Type>
		<LengthType>next param</LengthType>
	</Interprete>
	<Measurement>
		<Type options="password">string</Type>
	</Measurement>
</Param>
```
