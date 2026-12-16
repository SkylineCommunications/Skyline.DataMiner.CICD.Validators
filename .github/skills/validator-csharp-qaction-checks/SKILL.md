---
name: validator-csharp-qaction-checks
description: Implementing CSharp* QAction Roslyn AST/semantic checks and solution/csproj checks in Protocol/Tests/Protocol/QActions/ using QActionAnalyzerBase, RoslynVisitor, CSharpAnalysis.Protocol, and .WithCSharp(). Load for any QAction C# or project/package validation task.
---

# Implementing QAction Checks (`CSharp*` & `.csproj`)

QAction checks live under `Protocol/Tests/Protocol/QActions/` (`Category.QAction`, ID `3`). Load `validator-architecture` first to confirm placement and domain rules.

## 1. Two Flavors of QAction Checks

1. **Roslyn AST / Semantic Checks (`CSharp*`)**:
   Iterate syntax trees and semantic models via `ValidatorContextExtensions`:
   ```csharp
   [Test(CheckId.CSharpMyCheck, Category.QAction)]
   internal class CSharpMyCheck : IValidate
   {
       public List<IValidationResult> Validate(ValidatorContext context)
       {
           List<IValidationResult> results = new List<IValidationResult>();

           foreach ((IQActionsQAction qaction, SyntaxTree syntaxTree, SemanticModel semanticModel, CompiledQActionProject projectData)
               in context.EachQActionProjectsAndSyntaxTreesAndModelsAndProjectDatas())
           {
               Solution solution = projectData.Project.Solution;
               QActionAnalyzer analyzer = new QActionAnalyzer(this, qaction, results, context.ProtocolModel, semanticModel, solution);
               RoslynVisitor parser = new RoslynVisitor(analyzer);

               parser.Visit(syntaxTree.GetRoot());
           }

           return results;
       }
   }
   ```
   - `EachQActionProjectsAndSyntaxTreesAndModelsAndProjectDatas(allowBuildErrors: false)` automatically skips `QAction_Helper`, `QAction_ClassLibrary`, `** Auto-generated Class Library **`, invalid IDs, and projects with compilation errors (unless `allowBuildErrors: true` is explicitly needed).

2. **Solution / `.csproj` Checks (`CheckAssemblies`, `CheckFileEncoding`, `CheckDataMinerDependency`, `CheckDeprecatedDllReferences`)**:
   When inspecting `.csproj` files, `PackageReferences`, or source file encodings (only available when validating a `.sln`/`.slnx` rather than standalone `protocol.xml`):
   ```csharp
   if (!context.HasQActionsAndIsSolution)
   {
       return results;
   }

   foreach ((CompiledQActionProject projectData, IQActionsQAction qaction) in context.EachQActionProject(allowBuildErrors: true))
   {
       var project = Assemblers.Common.VisualStudio.Projects.Project.Load(projectData.Project.FilePath);
       // Inspect project.PackageReferences, project.Files, project.TargetFrameworkMoniker, etc.
   }
   ```

## 2. Writing `QActionAnalyzer : QActionAnalyzerBase`

Declare `QActionAnalyzer` inside the **same** `.cs` file as the check class (`CheckTests.CheckNamespacesOfTests`). Extend `QActionAnalyzerBase` (`Protocol/Helpers/QActionAnalyzerBase.cs`) and override only the visitor callbacks you need:

- `CheckCallingMethod(CallingMethodClass callingMethod)` — method calls (`SLProtocol.*`, `NotifyProtocol`, `NotifyDataMiner`, `QActionTable.*`, `Message.Send`, etc.)
- `CheckClass(ClassClass classClass)` — entry points, interfaces, finalizers
- `CheckObjectCreation(ObjectCreationClass objectCreation)` — constructors (`new ...`)
- `CheckAssignmentExpression(AssignmentExpressionClass assignment)` — property assignments
- `CheckDefineDirective`, `CheckIfDirective`, `CheckCommentLine` — preprocessor directives / comments

## 3. Critical Rules for C# Checks

1. **`PositionNode` MUST be `IQActionsQAction` when calling `.WithCSharp(...)`**:
   - `Generic.Validate` and `Generic.FullValidate` fail if `!(result.PositionNode is IQActionsQAction) && result is ICSharpValidationResult`.
   - When an `ICodeFix` edits a `<Param>` (e.g., `CSharpSLProtocolSetParameter.ParamMissingHistorySet`), pass `param` as `referenceNode` and `qAction` as `positionNode`:
     `Error.ParamMissingHistorySet(test, param, qAction, param.Id.RawValue).WithCSharp(callingMethod)`
2. **Respect `ParamHelper.IsInternalPid(pid)`**:
   - DataMiner internal/system parameters (`64300..69999` and `100000..999999`) are valid without appearing in `<Params>`. Always skip `IsInternalPid(pid)` before flagging missing parameters or magic numbers.
3. **Check settability & `Parameter` class usage**:
   - Use `value.IsParameterClass(semanticModel, solution)` to allow `Parameter.*` constants instead of hard-coded PIDs.
   - Use `QActionHelper.ParameterCanBeSet`, `TableCanBeSet`, and `ColumnCanBeSet` when checking write operations.
4. **Guard `Value` parsing uncertainty**:
   - Check `TryParseToValue(semanticModel, solution, out Value value)` and `if (!value.HasStaticValue) return;` (plus `value.IsMethodArgument`) to avoid false positives on runtime variables.

## Reference Files

- Read [references/roslyn-qaction-patterns.md](references/roslyn-qaction-patterns.md) for `.WithCSharp(...)` details, `CSharpAnalysis.Protocol` extensions, `.NET Framework 4.8` vs `.NET 8/10` Roslyn FQN nuances, and `IsSolution = true` test setup.
