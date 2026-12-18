---
uid: Validator_8_5_3
---

# CheckUsernameAttribute

## CredentialParamWithDefaultValue

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

A parameter referenced by the [userName](xref:Protocol.HTTP.Session-userName) attribute must not define a non-empty [DefaultValue](xref:Protocol.Params.Param.Interprete.DefaultValue) tag, as this embeds a default username in the protocol XML.

### Example code

```xml
<Param id="1001">
	<Name>Username</Name>
	<Description>Username</Description>
	<Type>read</Type>
	<Interprete>
		<RawType>other</RawType>
		<Type>string</Type>
		<LengthType>next param</LengthType>
	</Interprete>
</Param>
```
