---
uid: Validator_3_50_1
---

# CSharpCheckStaticMembers

## StaticSLProtocol

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

Storing an [SLProtocol](xref:InnerWorkingsSLProtocol) or `SLProtocolExt` reference (directly or wrapped inside arrays, collections, tuples, or wrappers such as `List<SLProtocol>`, `SLProtocol[]`, `Lazy<SLProtocol>`, or `ConcurrentDictionary<int, SLProtocol>`) in a `static` field or property is never safe in DataMiner:

- When multiple elements run in the same [SLScripting](xref:InnerWorkingsSLScripting) process, a static `SLProtocol` reference is overwritten across elements, causing QActions for one element to read or mutate parameters of a different element.
- `SLProtocol` instances are scoped to a single QAction execution context and must not outlive the entry point invocation.
- Even when per-element `SLScripting` processes (RN41713) or [Swarming](xref:Swarming) are enabled, storing `SLProtocol` in static members causes stale references, race conditions across concurrent triggers, and memory leaks.

Always pass `SLProtocol` / `SLProtocolExt` as a method parameter or store it only in instance fields of short-lived per-execution helper objects.

### Example code

Not recommended:

```csharp
using Skyline.DataMiner.Scripting;

public class QAction
{
    private static SLProtocol _protocol;

    public static void Run(SLProtocol protocol)
    {
        _protocol = protocol;
    }
}
```

Recommended:

```csharp
using Skyline.DataMiner.Scripting;

public class QAction
{
    public void Run(SLProtocol protocol)
    {
        Helper helper = new Helper(protocol);
        helper.Process();
    }
}

internal sealed class Helper
{
    private readonly SLProtocol protocol;

    public Helper(SLProtocol protocol)
    {
        this.protocol = protocol;
    }

    public void Process()
    {
    }
}
```
