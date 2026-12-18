---
uid: Validator_8_4_2
---

# CheckPasswordAttribute

## HardcodedCredential

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

Specifying a hardcoded or empty value directly in the [password](xref:Protocol.HTTP.Session-password) attribute exposes credentials in the protocol XML. Always reference the ID of a parameter containing the password instead.

### Example code

```xml
<Params>
	<Param id="1001">
		<Name>Password</Name>
		<Description>Password</Description>
		<Type>read</Type>
		<Measurement>
			<Type options="password">string</Type>
		</Measurement>
	</Param>
</Params>

<HTTP>
	<Session id="1" name="Session 1" password="1001">
	</Session>
</HTTP>
```
