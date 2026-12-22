---
uid: Validator_3_38_4
---

# CheckAssemblies

## FilesFolderDllConflict

<!-- 'Description' and 'Properties' sections are auto-generated. -->
<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->

### Details

DataMiner loads shared assemblies such as `Newtonsoft.Json.dll` from the DataMiner `Files` folder at runtime.
Directly referencing these packages or local DLL copies, bundling them inside third-party packages, or resolving a different transitive version than the one expected by the DataMiner DevPack can cause runtime binding failures or unexpected behavior.

Use the official `Skyline.DataMiner.Dev.*` / `Skyline.DataMiner.Files.*` NuGet packages and ensure transitive dependencies do not override the version aligned with DataMiner.

<!-- Uncomment to add example code -->
<!--### Example code-->
