---
uid: Validator_3_12_5
---

# CSharpCheckEntryPoints

## StaticEntryPointWithStaticMembers

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

Declaring a [QAction](xref:LogicQActions) entry point class as `static` and storing state in static fields or properties is not safe in DataMiner:

- Starting from DataMiner 10.4.0 / 10.4.2 (RN41713), each element can run in its own [SLScripting](xref:InnerWorkingsSLScripting) process instead of sharing a single `SLScripting` process across elements.
- With [Swarming](xref:Swarming) enabled ([Preparing scripts and connectors for Swarming](xref:SwarmingPrepare)), elements can move between DataMiner Agents, meaning any in-memory static state is lost or inconsistent across agents.
- Static state in a `static` entry point class is shared across threads or elements within the same process and prevents clean per-element isolation.

Use an instantiated (non-static) entry point class so each element execution context or instance manages per-element state safely. Compile-time `const` fields and `static readonly` fields or getter-only static properties of immutable types (such as primitives, `string`, `enum`, `DateTime`, `TimeSpan`, `Guid`, `Regex`, or `System.Collections.Immutable` collections of immutable types) are exempted.

### Example code

Not recommended:

```csharp
using System.Collections.Generic;
using Skyline.DataMiner.Scripting;

public static class QAction
{
    private static readonly Dictionary<int, string> Cache = new Dictionary<int, string>();

    public static void Run(SLProtocol protocol)
    {
    }
}
```

Recommended:

```csharp
using System.Collections.Generic;
using Skyline.DataMiner.Scripting;

public class QAction
{
    private readonly Dictionary<int, string> cache = new Dictionary<int, string>();

    public void Run(SLProtocol protocol)
    {
    }
}
```
