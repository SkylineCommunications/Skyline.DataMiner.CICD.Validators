---
uid: Validator_8_5_2
---

# CheckUsernameAttribute

## HardcodedCredential

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

Specifying a hardcoded or empty value directly in the [userName](xref:Protocol.HTTP.Session-userName) attribute exposes credentials in the protocol XML. Always reference the ID of a parameter containing the username instead.

### Example code

```xml
<Params>
	<Param id="1001">
		<Name>Username</Name>
		<Description>Username</Description>
		<Type>read</Type>
	</Param>
</Params>

<HTTP>
	<Session id="1" name="Session 1" userName="1001">
	</Session>
</HTTP>
```
