# Roslyn & QAction Patterns Reference

## 1. `.WithCSharp(...)` Overloads (`ValidationResultExtensions`)

Attach exact C# source `Location` for IDE/DIS squiggles inside QActions:
- `.WithCSharp(ICSharpObject<T> csharp)` — e.g., `callingMethod`, `value`, `classClass`, `objectCreation`
- `.WithCSharp(SyntaxNode node)`
- `.WithCSharp(SyntaxTrivia trivia)`
- `.WithCSharp(Location location)`

Always ensure `positionNode` passed to `Error.*(test, referenceNode, positionNode, ...)` is `qAction` (`IQActionsQAction`).

## 2. `CSharpAnalysis.Protocol` Semantic Helpers

Common extensions used on `CallingMethodClass` and `Value`:
- `callingMethod.IsSLProtocol(semanticModel)`
- `callingMethod.IsQActionTable(semanticModel)`
- `callingMethod.IsNotifyProtocol(semanticModel, solution, <ntCode>)` (e.g., `193`, `220`, etc.)
- `callingMethod.IsNotifyDataMiner(semanticModel, solution, <ntCode>)`
- `callingMethod.GetFullyQualifiedNameOfParent(semanticModel)`
- `argument.TryParseToValue(semanticModel, solution, out Value value)`
- `argument.GetFullyQualifiedName(semanticModel)`
- `value.IsNumeric()`, `value.HasStaticValue`, `value.AsInt32`, `value.Type`, `value.ArrayType`, `value.Array`, `value.IsMethodArgument`
- `value.IsParameterClass(semanticModel, solution)`
- `RoslynHelper.GetSymbol(node, semanticModel)` and `RoslynHelper.GetFullyQualifiedName(semanticModel, node)`

## 3. Handling `.NET Framework 4.8` vs. `.NET 6/8/10` Symbol Differences

When a QAction project fails to resolve NuGet assemblies on one TFM or across SDK versions, `GetFullyQualifiedName` can return a short type name instead of a full namespace-qualified name. Look at `CSharpCoreInterAppBrokerSupport.cs` for the defensive pattern:

```csharp
string fqn = callingMethod.GetFullyQualifiedNameOfParent(semanticModel);

return String.Equals(fqn, "Message", StringComparison.InvariantCultureIgnoreCase) || // .NET 8 / partial symbol fallback
       String.Equals(fqn, "Skyline.DataMiner.Core.InterAppCalls.Common.CallSingle.Message", StringComparison.InvariantCultureIgnoreCase); // Full symbol (.NET Framework / .NET 6)
```

When comparing `PackageReference.Version` (e.g., NuGet minimum versions), parse safely or guard pre-release suffixes rather than assuming plain `Version.Parse` without stripping `-...`.

## 4. SubResults in C# Checks

When a single QAction call has multiple offending items (such as `SLProtocol.GetParameters(new uint[] { 10, 20 })`), collect `subResults` with `.WithCSharp(element)` on each item and wrap them if `subResults.Count > 1` using a `Severity.BubbleUp` parent result (`Error.UnexpectedImplementation(...).WithSubResults(subResults.ToArray()).WithCSharp(callingMethod)`), or emit `subResults[0]` directly when `subResults.Count == 1` (`CSharpSLProtocolGetParameters.cs`).

## 5. Testing QAction Checks (`Samples` Layout)

- **XML-embedded QActions**: Place `<QAction id="100"><![CDATA[...]]></QAction>` inside `Samples/Validate/Valid/Valid.xml` and `Samples/Validate/Invalid/<ErrorName>.xml`. Do **not** include `<Compliancies><MinimumRequiredVersion>` in XML-only samples (causes `CheckQActionCompilation` issues with newer C# expectations).
- **Solution-based QActions (`IsSolution = true`)**: Place a minimal `.sln` (or `.slnx`), `protocol.xml`, `QAction_Helper/QAction_Helper.csproj`, and `QAction_<N>/QAction_<N>.csproj` under `Samples/Validate/Valid/Valid/` and `Samples/Validate/Invalid/<ErrorName>/`. Note `ProtocolTests.csproj` automatically includes `Protocol/**/Samples/**` as `Content`, and `CheckFiles` expects `Samples/Validate/<TestType>/<FileName>/protocol.xml`.
- If a solution sample triggers Roslyn build limitations specifically on `.NET Framework 4.8`, guard that single test method with:
  ```csharp
  #if NETFRAMEWORK
  [Ignore("Roslyn part gives build errors, so no QActions can be properly checked in .NET Framework")]
  #endif
  ```
