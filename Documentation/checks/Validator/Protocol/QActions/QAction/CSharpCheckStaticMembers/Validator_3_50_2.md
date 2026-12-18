---
uid: Validator_3_50_2
---

# CSharpCheckStaticMembers

## StaticMutableMember

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

Static fields and properties that hold mutable or shared state in [QActions](xref:LogicQActions) are unsafe across [SLScripting](xref:InnerWorkingsSLScripting) processes and [Swarming](xref:Swarming):

- Starting from DataMiner 10.4.0 / 10.4.2 (RN41713), each element can run in its own `SLScripting` process, so static state is not shared across elements. Conversely, when multiple elements share an `SLScripting` process, static state leaks across elements.
- With Swarming enabled ([Preparing scripts and connectors for Swarming](xref:SwarmingPrepare)), elements can move between DataMiner Agents, losing all in-memory static state.
- Mutable static collections, objects, or writable properties are also prone to race conditions across concurrent trigger executions.

Prefer instance state on instantiated QAction classes, DataMiner parameters, or `SLProtocol` mechanisms instead of mutable static members. Compile-time `const` fields and `static readonly` fields or getter-only static properties of immutable types (such as primitives, `string`, `enum`, `DateTime`, `TimeSpan`, `Guid`, `Regex`, or `System.Collections.Immutable` collections of immutable types) are exempted.

### Example code

Not recommended:

```csharp
using System.Collections.Generic;
using Skyline.DataMiner.Scripting;

public class QAction
{
    private static readonly Dictionary<int, string> Cache = new Dictionary<int, string>();

    public static void Run(SLProtocol protocol)
    {
    }
}
```

Recommended:

```csharp
using System.Text.RegularExpressions;
using Skyline.DataMiner.Scripting;

public class QAction
{
    private const int MaxRetries = 3;
    private static readonly Regex IdPattern = new Regex(@"^\d+$", RegexOptions.Compiled);

    public void Run(SLProtocol protocol)
    {
    }
}
```
