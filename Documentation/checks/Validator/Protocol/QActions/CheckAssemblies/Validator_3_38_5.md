---
uid: Validator_3_38_5
---

# CheckAssemblies

## IncompatibleNuGetTargetFramework

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

DataMiner QActions run on .NET Framework. Referencing a NuGet package (directly or transitively) that only targets an incompatible framework such as .NET 5+, .NET Core, .NET Standard 2.1+, or a higher .NET Framework version than the QAction project will fail to compile or fail at runtime on a DataMiner Agent.

Ensure all direct and transitive NuGet packages are compatible with the QAction's .NET Framework target.

<!-- Uncomment to add example code -->
<!--### Example code-->
