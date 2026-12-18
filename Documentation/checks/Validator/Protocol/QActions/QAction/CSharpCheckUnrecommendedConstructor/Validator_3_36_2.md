---
uid: Validator_3_36_2
---

# CSharpCheckUnrecommendedConstructor

## UnrecommendedBinaryFormatterConstructor

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

`System.Runtime.Serialization.Formatters.Binary.BinaryFormatter` is insecure due to remote code execution (deserialization) vulnerabilities and is obsolete/unsupported in modern .NET versions.

Use a safer serialization alternative instead, such as `System.Text.Json`, `Newtonsoft.Json` (with secure type handling), or `System.Xml.Serialization.XmlSerializer`.

### Example code

```csharp
// Avoid:
var formatter = new BinaryFormatter();

// Recommended:
string json = JsonConvert.SerializeObject(data);
```
