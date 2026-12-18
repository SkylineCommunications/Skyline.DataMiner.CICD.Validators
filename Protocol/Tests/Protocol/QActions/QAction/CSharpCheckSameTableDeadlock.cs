namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.QAction.CSharpCheckSameTableDeadlock
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Text;
    using System.Text.RegularExpressions;

    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    using Skyline.DataMiner.CICD.CSharpAnalysis;
    using Skyline.DataMiner.CICD.CSharpAnalysis.Classes;
    using Skyline.DataMiner.CICD.CSharpAnalysis.Protocol;
    using Skyline.DataMiner.CICD.Models.Protocol;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Models.Protocol.Read.Interfaces;
    using Skyline.DataMiner.CICD.Models.Protocol.Read.Linking;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CSharpCheckSameTableDeadlock, Category.QAction)]
    internal class CSharpCheckSameTableDeadlock : IValidate
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            if (context?.ProtocolModel == null)
            {
                return results;
            }

            RelationManager relationManager = context.ProtocolModel.RelationManager;

            foreach ((CompiledQActionProject projectData, IQActionsQAction projectQAction) in context.EachQActionProject())
            {
                IQActionsQAction qaction = context.ProtocolModel.TryGetObjectByKey(Mappings.QActionsById, projectQAction.Id.RawValue, out IQActionsQAction modelQAction) && modelQAction != null
                    ? modelQAction
                    : projectQAction;

                if (qaction.Row?.Value != true)
                {
                    continue;
                }

                QActionOptions options = qaction.GetOptions();
                if (options?.HasPrecompile == true || options?.HasGroup == true || options?.HasQueued == true)
                {
                    continue;
                }

                if (qaction.GetTriggerTimers(relationManager).Any())
                {
                    continue;
                }

                if (qaction.Triggers?.Value == null)
                {
                    continue;
                }

                if (!TryCollectTriggeredReadColumnTables(context.ProtocolModel, relationManager, qaction, out List<Dictionary<IParamsParam, string>> tablesPerTriggerPosition, out Dictionary<IParamsParam, string> allTriggeredTables))
                {
                    continue;
                }

                DeadlockAnalyzer analyzer = new DeadlockAnalyzer(this, qaction, results, context.ProtocolModel, projectData);
                analyzer.Analyze(tablesPerTriggerPosition, allTriggeredTables);
            }

            return results;
        }

        private static bool TryCollectTriggeredReadColumnTables(
            IProtocolModel protocolModel,
            RelationManager relationManager,
            IQActionsQAction qaction,
            out List<Dictionary<IParamsParam, string>> tablesPerTriggerPosition,
            out Dictionary<IParamsParam, string> allTriggeredTables)
        {
            string[] triggerTokens = qaction.Triggers.Value.Split(';');
            tablesPerTriggerPosition = new List<Dictionary<IParamsParam, string>>(triggerTokens.Length);
            allTriggeredTables = new Dictionary<IParamsParam, string>();

            foreach (string rawTriggerId in triggerTokens)
            {
                Dictionary<IParamsParam, string> positionTables = new Dictionary<IParamsParam, string>();
                tablesPerTriggerPosition.Add(positionTables);

                if (String.IsNullOrWhiteSpace(rawTriggerId) || !UInt32.TryParse(rawTriggerId.Trim(), out uint triggerPid))
                {
                    continue;
                }

                if (!protocolModel.TryGetObjectByKey(Mappings.ParamsById, triggerPid.ToString(), out IParamsParam triggerParam) ||
                    triggerParam == null ||
                    !triggerParam.IsRead())
                {
                    continue;
                }

                foreach (IParamsParam tableParam in GetOwningTablesForReadColumn(triggerParam, triggerPid, relationManager))
                {
                    if (!positionTables.ContainsKey(tableParam))
                    {
                        positionTables[tableParam] = triggerPid.ToString();
                    }

                    if (!allTriggeredTables.ContainsKey(tableParam))
                    {
                        allTriggeredTables[tableParam] = triggerPid.ToString();
                    }
                }
            }

            if (allTriggeredTables.Count == 0)
            {
                // Fallback via RelationManager in case Triggers has formatting differences.
                foreach (IParamsParam triggerParam in qaction.GetTriggerParameters(relationManager))
                {
                    if (triggerParam == null || !triggerParam.IsRead() || triggerParam.Id?.Value == null)
                    {
                        continue;
                    }

                    foreach (IParamsParam tableParam in GetOwningTablesForReadColumn(triggerParam, triggerParam.Id.Value.Value, relationManager))
                    {
                        if (!allTriggeredTables.ContainsKey(tableParam))
                        {
                            allTriggeredTables[tableParam] = triggerParam.Id.RawValue;
                        }
                    }
                }
            }

            return allTriggeredTables.Count > 0;
        }

        private static IEnumerable<IParamsParam> GetOwningTablesForReadColumn(IParamsParam triggerParam, uint triggerPid, RelationManager relationManager)
        {
            bool yieldedAny = false;

            if (triggerParam.Id?.Value == triggerPid)
            {
                foreach (IParamsParam table in triggerParam.GetTables(relationManager))
                {
                    if (table != null)
                    {
                        yieldedAny = true;
                        yield return table;
                    }
                }

                if (!yieldedAny && triggerParam.TryGetTable(relationManager, out IParamsParam singleTable) && singleTable != null)
                {
                    yield return singleTable;
                }
            }
            else
            {
                foreach (IParamsParam table in triggerParam.GetTables(relationManager, triggerPid))
                {
                    if (table != null)
                    {
                        yieldedAny = true;
                        yield return table;
                    }
                }

                if (!yieldedAny && triggerParam.TryGetTable(relationManager, triggerPid, out IParamsParam dupTable) && dupTable != null)
                {
                    yield return dupTable;
                }

                if (!yieldedAny && triggerParam.TryGetTable(relationManager, out IParamsParam fallbackTable) && fallbackTable != null)
                {
                    yield return fallbackTable;
                }
            }
        }
    }

    internal sealed class DeadlockAnalyzer
    {
        private const int MaxMethodVisits = 250;

        private static readonly HashSet<string> SLProtocolSinglePidMethods = new HashSet<string>(StringComparer.Ordinal)
        {
            "SetParameter",
            "SetParameterBinary",
            "SetRow",
            "FillArray",
            "FillArrayNoDelete",
            "FillArrayWithColumn",
            "AddRow",
            "AddRowReturnKey",
            "DeleteRow",
            "ClearAllKeys",
            "SetParameterIndex",
            "SetParameterIndexByKey",
        };

        private static readonly HashSet<string> SLProtocolArrayPidMethods = new HashSet<string>(StringComparer.Ordinal)
        {
            "SetParameters",
            "SetParametersIndex",
            "SetParametersIndexByKey",
        };

        private static readonly HashSet<string> SLProtocolByNameSingleMethods = new HashSet<string>(StringComparer.Ordinal)
        {
            "SetParameterByName",
            "SetReadParameterByName",
            "SetWriteParameterByName",
        };

        private static readonly HashSet<string> SLProtocolByNameArrayMethods = new HashSet<string>(StringComparer.Ordinal)
        {
            "SetParametersByName",
            "SetReadParametersByName",
            "SetWriteParametersByName",
        };

        private static readonly HashSet<string> QActionTableMutatingMethods = new HashSet<string>(StringComparer.Ordinal)
        {
            "AddRow",
            "AddRowReturnKey",
            "DeleteRow",
            "FillArray",
            "FillArrayNoDelete",
            "SetColumn",
            "SetRow",
            "Clear",
        };

        private static readonly Dictionary<int, string> NotifyProtocolSinglePidNames = new Dictionary<int, string>
        {
            { 50, "NotifyProtocol(50/*NT_SET_PARAMETER*/, ...)" },
            { 149, "NotifyProtocol(149/*NT_ADD_ROW*/, ...)" },
            { 156, "NotifyProtocol(156/*NT_DELETE_ROW*/, ...)" },
            { 167, "NotifyProtocol(167/*NT_SET_PARAMETER_WITH_WAIT*/, ...)" },
            { 193, "NotifyProtocol(193/*NT_FILL_ARRAY*/, ...)" },
            { 194, "NotifyProtocol(194/*NT_FILL_ARRAY_NO_DELETE*/, ...)" },
            { 225, "NotifyProtocol(225/*NT_SET_ROW*/, ...)" },
            { 240, "NotifyProtocol(240/*NT_ADD_ROW_RETURN_KEY*/, ...)" },
            { 256, "NotifyProtocol(256/*NT_SET_PARAMETER_WITH_HISTORY*/, ...)" },
            { 293, "NotifyProtocol(293/*NT_INCREMENT_ROW*/, ...)" },
            { 358, "NotifyProtocol(358/*NT_SET_PARAMETER_BY_ID*/, ...)" },
            { 396, "NotifyProtocol(396/*NT_SET_PARAMETER_CHECK_CONDITIONS*/, ...)" },
        };

        private static readonly Dictionary<int, string> NotifyProtocolColumnInfoNames = new Dictionary<int, string>
        {
            { 220, "NotifyProtocol(220/*NT_FILL_ARRAY_WITH_COLUMN*/, ...)" },
            { 336, "NotifyProtocol(336/*NT_FILL_ARRAY_WITH_COLUMN_ONLY_UPDATES*/, ...)" },
        };

        private static readonly HashSet<string> NotifyProtocolStaticMutatingMethods = new HashSet<string>(StringComparer.Ordinal)
        {
            "AddRow",
            "AddRowReturnKey",
            "ClearAllKeys",
            "DeleteRow",
            "FillArray",
            "FillArrayNoDelete",
            "FillArrayWithColumn",
            "SetParameterBinary",
        };

        private static readonly Regex PidDocRegex = new Regex(@"PID:\s*(\d+)", RegexOptions.Compiled);
        private static readonly Regex NonAlnumRegex = new Regex(@"[^a-zA-Z0-9]", RegexOptions.Compiled);

        private readonly IValidate test;
        private readonly IQActionsQAction qAction;
        private readonly List<IValidationResult> results;
        private readonly IProtocolModel protocolModel;
        private readonly RelationManager relationManager;
        private readonly Solution solution;
        private readonly List<(SyntaxTree SyntaxTree, SemanticModel SemanticModel)> treesAndModels;
        private readonly Dictionary<SyntaxTree, SemanticModel> modelsByTree;
        private readonly Dictionary<string, List<IParamsParam>> paramsByName;
        private readonly Dictionary<string, List<IParamsParam>> tablesByNormalizedName;
        private readonly Dictionary<string, int> helperMemberToTablePid;
        private readonly Dictionary<string, int> helperTypeToTablePid;

        private readonly HashSet<IMethodSymbol> activeCallStack = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
        private readonly HashSet<string> visitedCallKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<(SyntaxNode CallNode, IParamsParam TableParam)> reportedFindings = new HashSet<(SyntaxNode, IParamsParam)>();
        private int totalMethodVisits;

        public DeadlockAnalyzer(
            IValidate test,
            IQActionsQAction qAction,
            List<IValidationResult> results,
            IProtocolModel protocolModel,
            CompiledQActionProject projectData)
        {
            this.test = test;
            this.qAction = qAction;
            this.results = results;
            this.protocolModel = protocolModel;
            relationManager = protocolModel.RelationManager;
            solution = projectData.Project.Solution;

            treesAndModels = projectData.EachQActionSyntaxTreesAndModels().ToList();
            modelsByTree = new Dictionary<SyntaxTree, SemanticModel>();
            foreach ((SyntaxTree syntaxTree, SemanticModel semanticModel) in treesAndModels)
            {
                if (!modelsByTree.ContainsKey(syntaxTree))
                {
                    modelsByTree.Add(syntaxTree, semanticModel);
                }
            }

            paramsByName = BuildParamsByNameLookup(protocolModel);
            tablesByNormalizedName = BuildTablesByNormalizedNameLookup(protocolModel);
            (helperMemberToTablePid, helperTypeToTablePid) = BuildQActionHelperTableMaps(solution);
        }

        public void Analyze(
            List<Dictionary<IParamsParam, string>> tablesPerTriggerPosition,
            Dictionary<IParamsParam, string> allTriggeredTables)
        {
            IReadOnlyList<QActionEntryPoints.EntryPoint> entryPoints = qAction.GetEntryPoints()?.EntryPoints;
            bool mapByPosition = entryPoints != null && entryPoints.Count > 1 && entryPoints.Count == tablesPerTriggerPosition.Count;
            bool anyEntryPointMatched = false;

            if (entryPoints != null && entryPoints.Count > 0)
            {
                foreach (QActionEntryPoints.EntryPoint entryPoint in entryPoints)
                {
                    string className = entryPoint.GetClassNameOrDefault();
                    string methodName = entryPoint.GetMethodNameOrDefault();

                    Dictionary<IParamsParam, string> activeTables = mapByPosition
                        ? tablesPerTriggerPosition[(int)entryPoint.Position]
                        : allTriggeredTables;

                    foreach ((MethodDeclarationSyntax methodDecl, SemanticModel semanticModel) in FindMatchingMethods(className, methodName))
                    {
                        anyEntryPointMatched = true;

                        if (activeTables.Count > 0)
                        {
                            AnalyzeMethod(methodDecl, semanticModel, activeTables, BoundArg.EmptyMap);
                        }
                    }
                }
            }

            if (!anyEntryPointMatched)
            {
                // Fallback when no entry point matches (e.g., custom/malformed class signatures).
                foreach ((SyntaxTree syntaxTree, SemanticModel semanticModel) in treesAndModels)
                {
                    MethodVisitor visitor = new MethodVisitor(this, test, results, qAction, semanticModel, solution, allTriggeredTables, BoundArg.EmptyMap);
                    RoslynVisitor parser = new RoslynVisitor(visitor);
                    parser.Visit(syntaxTree.GetRoot());
                }
            }
        }

        private IEnumerable<(MethodDeclarationSyntax Method, SemanticModel Model)> FindMatchingMethods(string className, string methodName)
        {
            foreach ((SyntaxTree syntaxTree, SemanticModel semanticModel) in treesAndModels)
            {
                SyntaxNode root = syntaxTree.GetRoot();
                foreach (MethodDeclarationSyntax methodDecl in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    if (!String.Equals(methodDecl.Identifier.Text, methodName, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (methodDecl.Parent is TypeDeclarationSyntax typeDecl &&
                        String.Equals(typeDecl.Identifier.Text, className, StringComparison.Ordinal))
                    {
                        yield return (methodDecl, semanticModel);
                    }
                }
            }
        }

        private void AnalyzeMethod(
            MethodDeclarationSyntax methodDecl,
            SemanticModel semanticModel,
            Dictionary<IParamsParam, string> activeTables,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            if (totalMethodVisits >= MaxMethodVisits)
            {
                return;
            }

            IMethodSymbol methodSymbol = semanticModel.GetDeclaredSymbol(methodDecl);
            if (methodSymbol != null && !activeCallStack.Add(methodSymbol))
            {
                return;
            }

            try
            {
                string visitKey = BuildVisitKey(methodDecl, activeTables, boundArgs);
                if (!visitedCallKeys.Add(visitKey))
                {
                    return;
                }

                totalMethodVisits++;
                MethodVisitor visitor = new MethodVisitor(this, test, results, qAction, semanticModel, solution, activeTables, boundArgs);
                RoslynVisitor parser = new RoslynVisitor(visitor);
                parser.Visit(methodDecl);
            }
            finally
            {
                if (methodSymbol != null)
                {
                    activeCallStack.Remove(methodSymbol);
                }
            }
        }

        internal void InspectCallingMethod(
            CallingMethodClass callingMethod,
            SemanticModel semanticModel,
            Dictionary<IParamsParam, string> activeTables,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            if (callingMethod == null || callingMethod.SyntaxNode == null)
            {
                return;
            }

            if (callingMethod.IsSLProtocol(semanticModel))
            {
                CheckSLProtocolCall(callingMethod, semanticModel, activeTables, boundArgs);
                CheckNotifyProtocolCall(callingMethod, semanticModel, activeTables, boundArgs);
            }
            else if (callingMethod.IsQActionTable(semanticModel))
            {
                CheckQActionTableCall(callingMethod, semanticModel, activeTables, boundArgs);
            }
            else if (String.Equals(callingMethod.GetFullyQualifiedNameOfParent(semanticModel), "Skyline.DataMiner.Scripting.NotifyProtocol", StringComparison.Ordinal))
            {
                CheckNotifyProtocolStaticCall(callingMethod, semanticModel, activeTables, boundArgs);
            }

            TraceIntraProjectHelperCall(callingMethod, semanticModel, activeTables, boundArgs);
        }

        private void CheckSLProtocolCall(
            CallingMethodClass callingMethod,
            SemanticModel semanticModel,
            Dictionary<IParamsParam, string> activeTables,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            if (callingMethod.Arguments == null || callingMethod.Arguments.Count == 0)
            {
                return;
            }

            string name = callingMethod.Name;

            if (SLProtocolSinglePidMethods.Contains(name))
            {
                string methodName = "SLProtocol." + name;
                int? pid = ResolveSinglePid(callingMethod.Arguments[0], semanticModel, boundArgs);

                if (pid == null && String.Equals(name, "FillArrayWithColumn", StringComparison.Ordinal) && callingMethod.Arguments.Count >= 2)
                {
                    pid = ResolveSinglePid(callingMethod.Arguments[1], semanticModel, boundArgs);
                }

                if (pid.HasValue)
                {
                    ReportIfMutatesTriggeredTable(pid.Value, methodName, callingMethod, activeTables);
                }
            }
            else if (SLProtocolArrayPidMethods.Contains(name))
            {
                string methodName = "SLProtocol." + name;
                foreach (int pid in ResolvePidList(callingMethod.Arguments[0], semanticModel, boundArgs))
                {
                    ReportIfMutatesTriggeredTable(pid, methodName, callingMethod, activeTables);
                }
            }
            else if (SLProtocolByNameSingleMethods.Contains(name))
            {
                string methodName = "SLProtocol." + name;
                string paramName = ResolveSingleString(callingMethod.Arguments[0], semanticModel, boundArgs);
                if (!String.IsNullOrEmpty(paramName))
                {
                    ReportByNameIfMutatesTriggeredTable(paramName, name, methodName, callingMethod, activeTables);
                }
            }
            else if (SLProtocolByNameArrayMethods.Contains(name))
            {
                string methodName = "SLProtocol." + name;
                foreach (string paramName in ResolveStringList(callingMethod.Arguments[0], semanticModel, boundArgs))
                {
                    if (!String.IsNullOrEmpty(paramName))
                    {
                        ReportByNameIfMutatesTriggeredTable(paramName, name, methodName, callingMethod, activeTables);
                    }
                }
            }
        }

        private void CheckQActionTableCall(
            CallingMethodClass callingMethod,
            SemanticModel semanticModel,
            Dictionary<IParamsParam, string> activeTables,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            if (!QActionTableMutatingMethods.Contains(callingMethod.Name))
            {
                return;
            }

            if (!(callingMethod.SyntaxNode.Expression is MemberAccessExpressionSyntax memberAccess))
            {
                return;
            }

            int? tablePid = ResolveQActionTablePid(memberAccess.Expression, semanticModel, boundArgs, new HashSet<SyntaxNode>());
            if (tablePid.HasValue)
            {
                ReportIfMutatesTriggeredTable(tablePid.Value, "QActionTable." + callingMethod.Name, callingMethod, activeTables);
            }
        }

        private void CheckNotifyProtocolCall(
            CallingMethodClass callingMethod,
            SemanticModel semanticModel,
            Dictionary<IParamsParam, string> activeTables,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            if (!String.Equals(callingMethod.Name, "NotifyProtocol", StringComparison.Ordinal) ||
                callingMethod.Arguments == null ||
                callingMethod.Arguments.Count < 2)
            {
                return;
            }

            int? notifyCode = TryResolveNotifyCode(callingMethod, semanticModel, boundArgs);
            if (!notifyCode.HasValue)
            {
                return;
            }

            if (NotifyProtocolSinglePidNames.TryGetValue(notifyCode.Value, out string singleMethodName))
            {
                int? pid = ResolveSingleOrFirstArrayPid(callingMethod.Arguments[1], semanticModel, boundArgs);
                if (pid.HasValue)
                {
                    ReportIfMutatesTriggeredTable(pid.Value, singleMethodName, callingMethod, activeTables);
                }
            }
            else if (NotifyProtocolColumnInfoNames.TryGetValue(notifyCode.Value, out string colInfoMethodName))
            {
                foreach (int pid in ResolvePidList(callingMethod.Arguments[1], semanticModel, boundArgs))
                {
                    ReportIfMutatesTriggeredTable(pid, colInfoMethodName, callingMethod, activeTables);
                }
            }
        }

        private void CheckNotifyProtocolStaticCall(
            CallingMethodClass callingMethod,
            SemanticModel semanticModel,
            Dictionary<IParamsParam, string> activeTables,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            if (!NotifyProtocolStaticMutatingMethods.Contains(callingMethod.Name) ||
                callingMethod.Arguments == null ||
                callingMethod.Arguments.Count < 2)
            {
                return;
            }

            string methodName = "NotifyProtocol." + callingMethod.Name;
            int? pid = ResolveSinglePid(callingMethod.Arguments[1], semanticModel, boundArgs);
            if (pid == null && String.Equals(callingMethod.Name, "FillArrayWithColumn", StringComparison.Ordinal) && callingMethod.Arguments.Count >= 3)
            {
                pid = ResolveSinglePid(callingMethod.Arguments[2], semanticModel, boundArgs);
            }

            if (pid.HasValue)
            {
                ReportIfMutatesTriggeredTable(pid.Value, methodName, callingMethod, activeTables);
            }
        }

        private int? TryResolveNotifyCode(
            CallingMethodClass callingMethod,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            int? resolvedFromArg = ResolveSinglePid(callingMethod.Arguments[0], semanticModel, boundArgs);
            if (resolvedFromArg.HasValue)
            {
                return resolvedFromArg.Value;
            }

            foreach (int id in NotifyProtocolSinglePidNames.Keys)
            {
                if (callingMethod.IsNotifyProtocol(semanticModel, solution, id))
                {
                    return id;
                }
            }

            foreach (int id in NotifyProtocolColumnInfoNames.Keys)
            {
                if (callingMethod.IsNotifyProtocol(semanticModel, solution, id))
                {
                    return id;
                }
            }

            return null;
        }

        private void TraceIntraProjectHelperCall(
            CallingMethodClass callingMethod,
            SemanticModel semanticModel,
            Dictionary<IParamsParam, string> activeTables,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(callingMethod.SyntaxNode);
            IMethodSymbol invokedSymbol = (symbolInfo.Symbol ?? symbolInfo.CandidateSymbols.FirstOrDefault()) as IMethodSymbol;
            if (invokedSymbol == null)
            {
                return;
            }

            IMethodSymbol targetSymbol = (invokedSymbol.ReducedFrom ?? invokedSymbol).OriginalDefinition;
            if (targetSymbol.MethodKind == MethodKind.LocalFunction)
            {
                return;
            }

            foreach (SyntaxReference syntaxRef in targetSymbol.DeclaringSyntaxReferences)
            {
                if (modelsByTree.TryGetValue(syntaxRef.SyntaxTree, out SemanticModel targetModel) &&
                    syntaxRef.GetSyntax() is MethodDeclarationSyntax targetDecl)
                {
                    IReadOnlyDictionary<IParameterSymbol, BoundArg> childBoundArgs = BuildChildBoundArgs(
                        callingMethod.SyntaxNode,
                        invokedSymbol,
                        targetSymbol,
                        semanticModel,
                        boundArgs);

                    AnalyzeMethod(targetDecl, targetModel, activeTables, childBoundArgs);
                }
            }
        }

        private IReadOnlyDictionary<IParameterSymbol, BoundArg> BuildChildBoundArgs(
            InvocationExpressionSyntax invocation,
            IMethodSymbol invokedSymbol,
            IMethodSymbol targetSymbol,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> currentBoundArgs)
        {
            if (targetSymbol.Parameters.Length == 0 || invocation.ArgumentList == null)
            {
                return BoundArg.EmptyMap;
            }

            Dictionary<IParameterSymbol, BoundArg> result = null;
            int paramOffset = invokedSymbol.ReducedFrom != null ? 1 : 0;

            if (paramOffset == 1 &&
                invocation.Expression is MemberAccessExpressionSyntax ma &&
                targetSymbol.Parameters.Length > 0 &&
                IsQActionTableType(targetSymbol.Parameters[0].Type))
            {
                int? receiverPid = ResolveQActionTablePid(ma.Expression, semanticModel, currentBoundArgs, new HashSet<SyntaxNode>());
                if (receiverPid.HasValue)
                {
                    result = new Dictionary<IParameterSymbol, BoundArg>(SymbolEqualityComparer.Default)
                    {
                        [targetSymbol.Parameters[0]] = BoundArg.FromPid(receiverPid.Value)
                    };
                }
            }

            SeparatedSyntaxList<ArgumentSyntax> args = invocation.ArgumentList.Arguments;
            for (int i = 0; i < args.Count; i++)
            {
                ArgumentSyntax argSyntax = args[i];
                IParameterSymbol targetParam = null;

                if (argSyntax.NameColon != null)
                {
                    string argName = argSyntax.NameColon.Name.Identifier.Text;
                    targetParam = targetSymbol.Parameters.FirstOrDefault(p => String.Equals(p.Name, argName, StringComparison.Ordinal));
                }
                else if (i + paramOffset < targetSymbol.Parameters.Length)
                {
                    targetParam = targetSymbol.Parameters[i + paramOffset];
                }

                if (targetParam == null || targetParam.IsParams)
                {
                    continue;
                }

                BoundArg bound = TryBindExpression(argSyntax.Expression, targetParam.Type, semanticModel, currentBoundArgs);
                if (bound != null)
                {
                    if (result == null)
                    {
                        result = new Dictionary<IParameterSymbol, BoundArg>(SymbolEqualityComparer.Default);
                    }

                    result[targetParam] = bound;
                }
            }

            return (IReadOnlyDictionary<IParameterSymbol, BoundArg>)result ?? BoundArg.EmptyMap;
        }

        private BoundArg TryBindExpression(
            ExpressionSyntax expr,
            ITypeSymbol targetParamType,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> currentBoundArgs)
        {
            if (expr == null)
            {
                return null;
            }

            if (IsQActionTableType(targetParamType))
            {
                int? tablePid = ResolveQActionTablePid(expr, semanticModel, currentBoundArgs, new HashSet<SyntaxNode>());
                return tablePid.HasValue ? BoundArg.FromPid(tablePid.Value) : null;
            }

            if (targetParamType != null && targetParamType.TypeKind == TypeKind.Array)
            {
                List<int> pids = ResolvePidListFromExpression(expr, semanticModel, currentBoundArgs);
                if (pids.Count > 0)
                {
                    return BoundArg.FromPidArray(pids);
                }

                List<string> strings = ResolveStringListFromExpression(expr, semanticModel, currentBoundArgs);
                if (strings.Count > 0)
                {
                    return BoundArg.FromStringArray(strings);
                }

                return null;
            }

            int? pid = ResolveSinglePidFromExpression(expr, semanticModel, currentBoundArgs);
            if (pid.HasValue)
            {
                return BoundArg.FromPid(pid.Value);
            }

            string strVal = ResolveSingleStringFromExpression(expr, semanticModel, currentBoundArgs);
            if (strVal != null)
            {
                return BoundArg.FromString(strVal);
            }

            return null;
        }

        private void ReportIfMutatesTriggeredTable(
            int targetPid,
            string methodName,
            CallingMethodClass callingMethod,
            Dictionary<IParamsParam, string> activeTables)
        {
            if (targetPid <= 0 || ParamHelper.IsInternalPid(targetPid))
            {
                return;
            }

            if (!protocolModel.TryGetObjectByKey(Mappings.ParamsById, targetPid.ToString(), out IParamsParam targetParam) || targetParam == null)
            {
                return;
            }

            foreach (KeyValuePair<IParamsParam, string> kvp in activeTables)
            {
                IParamsParam tableParam = kvp.Key;
                string triggerColumnPid = kvp.Value;

                if (!DoesParamMutateTable(targetParam, (uint)targetPid, tableParam))
                {
                    continue;
                }

                EmitFinding(callingMethod, tableParam, triggerColumnPid, methodName);
            }
        }

        private void ReportByNameIfMutatesTriggeredTable(
            string paramName,
            string callMethodName,
            string displayMethodName,
            CallingMethodClass callingMethod,
            Dictionary<IParamsParam, string> activeTables)
        {
            if (!paramsByName.TryGetValue(paramName, out List<IParamsParam> matchingParams))
            {
                return;
            }

            bool requireRead = String.Equals(callMethodName, "SetReadParameterByName", StringComparison.Ordinal) ||
                               String.Equals(callMethodName, "SetReadParametersByName", StringComparison.Ordinal);
            bool requireWrite = String.Equals(callMethodName, "SetWriteParameterByName", StringComparison.Ordinal) ||
                                String.Equals(callMethodName, "SetWriteParametersByName", StringComparison.Ordinal);

            foreach (IParamsParam targetParam in matchingParams)
            {
                if (requireRead && !targetParam.IsRead())
                {
                    continue;
                }

                if (requireWrite && !targetParam.IsWrite())
                {
                    continue;
                }

                if (targetParam.Id?.Value == null)
                {
                    continue;
                }

                foreach (KeyValuePair<IParamsParam, string> kvp in activeTables)
                {
                    IParamsParam tableParam = kvp.Key;
                    string triggerColumnPid = kvp.Value;

                    if (!DoesParamMutateTable(targetParam, targetParam.Id.Value.Value, tableParam))
                    {
                        continue;
                    }

                    EmitFinding(callingMethod, tableParam, triggerColumnPid, displayMethodName);
                }
            }
        }

        private void EmitFinding(
            CallingMethodClass callingMethod,
            IParamsParam tableParam,
            string triggerColumnPid,
            string methodName)
        {
            if (!reportedFindings.Add((callingMethod.SyntaxNode, tableParam)))
            {
                return;
            }

            results.Add(
                Error.SameTableDeadlockRisk(
                        test,
                        qAction,
                        qAction,
                        qAction.Id.RawValue,
                        triggerColumnPid,
                        tableParam.Id.RawValue,
                        methodName)
                     .WithCSharp(callingMethod));
        }

        private bool DoesParamMutateTable(IParamsParam targetParam, uint targetPid, IParamsParam tableParam)
        {
            if (targetParam == tableParam)
            {
                return true;
            }

            if (targetParam.TryGetTableFromReadAndWrite(relationManager, out IParamsParam directTable) && directTable == tableParam)
            {
                return true;
            }

            if (targetParam.Id?.Value == targetPid)
            {
                foreach (IParamsParam t in targetParam.GetTables(relationManager))
                {
                    if (t == tableParam)
                    {
                        return true;
                    }
                }

                if (targetParam.IsWrite() && targetParam.TryGetRead(relationManager, out IParamsParam readCol) && readCol != null)
                {
                    foreach (IParamsParam t in readCol.GetTables(relationManager))
                    {
                        if (t == tableParam)
                        {
                            return true;
                        }
                    }
                }
            }
            else
            {
                foreach (IParamsParam t in targetParam.GetTables(relationManager, targetPid))
                {
                    if (t == tableParam)
                    {
                        return true;
                    }
                }

                if (targetParam.IsWrite() && targetParam.TryGetRead(relationManager, out IParamsParam readCol) && readCol != null)
                {
                    List<string> writeDupIds = targetParam.GetDuplicateAsIds().ToList();
                    int dupIndex = writeDupIds.IndexOf(targetPid.ToString());
                    if (dupIndex >= 0)
                    {
                        List<string> readDupIds = readCol.GetDuplicateAsIds().ToList();
                        if (dupIndex < readDupIds.Count && UInt32.TryParse(readDupIds[dupIndex], out uint matchingReadDupId))
                        {
                            foreach (IParamsParam t in readCol.GetTables(relationManager, matchingReadDupId))
                            {
                                if (t == tableParam)
                                {
                                    return true;
                                }
                            }
                        }
                    }
                }
            }

            return false;
        }

        private int? ResolveQActionTablePid(
            ExpressionSyntax receiver,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs,
            HashSet<SyntaxNode> visitedNodes)
        {
            while (receiver is ParenthesizedExpressionSyntax parenthesized)
            {
                receiver = parenthesized.Expression;
            }

            if (receiver == null || !visitedNodes.Add(receiver))
            {
                return null;
            }

            if (receiver is CastExpressionSyntax castExpr)
            {
                int? castTypePid = ResolveTablePidFromTypeSymbol(semanticModel.GetTypeInfo(castExpr.Type).Type);
                if (castTypePid.HasValue)
                {
                    return castTypePid;
                }

                return ResolveQActionTablePid(castExpr.Expression, semanticModel, boundArgs, visitedNodes);
            }

            if (receiver is ObjectCreationExpressionSyntax objCreation)
            {
                if (objCreation.ArgumentList != null && objCreation.ArgumentList.Arguments.Count >= 2)
                {
                    int? ctorPid = ResolveSinglePidFromExpression(objCreation.ArgumentList.Arguments[1].Expression, semanticModel, boundArgs);
                    if (ctorPid.HasValue)
                    {
                        return ctorPid;
                    }
                }

                return ResolveTablePidFromTypeSymbol(semanticModel.GetTypeInfo(objCreation).Type);
            }

            if (receiver is InvocationExpressionSyntax invExpr)
            {
                string invMethodName = null;
                if (invExpr.Expression is MemberAccessExpressionSyntax invMa)
                {
                    invMethodName = invMa.Name.Identifier.Text;
                }
                else if (invExpr.Expression is IdentifierNameSyntax invId)
                {
                    invMethodName = invId.Identifier.Text;
                }

                if ((String.Equals(invMethodName, "GetTable", StringComparison.Ordinal) ||
                     String.Equals(invMethodName, "GetQActionTable", StringComparison.Ordinal)) &&
                    invExpr.ArgumentList != null &&
                    invExpr.ArgumentList.Arguments.Count >= 1)
                {
                    return ResolveSinglePidFromExpression(invExpr.ArgumentList.Arguments[0].Expression, semanticModel, boundArgs);
                }

                return ResolveTablePidFromTypeSymbol(semanticModel.GetTypeInfo(invExpr).Type);
            }

            if (receiver is MemberAccessExpressionSyntax propAccess)
            {
                ISymbol propSym = semanticModel.GetSymbolInfo(propAccess).Symbol;
                if (propSym is IPropertySymbol propSymbol)
                {
                    int? docPid = ExtractPidFromSymbolDoc(propSymbol);
                    if (docPid.HasValue)
                    {
                        return docPid;
                    }

                    int? typePid = ResolveTablePidFromTypeSymbol(propSymbol.Type);
                    if (typePid.HasValue)
                    {
                        return typePid;
                    }
                }

                string propName = propAccess.Name.Identifier.Text;
                if (helperMemberToTablePid.TryGetValue(propName, out int helperPid))
                {
                    return helperPid;
                }

                int? namePid = MatchTableByNormalizedName(propName);
                if (namePid.HasValue)
                {
                    return namePid;
                }
            }

            if (receiver is IdentifierNameSyntax idExpr)
            {
                ISymbol symbol = semanticModel.GetSymbolInfo(idExpr).Symbol;
                if (symbol is IParameterSymbol paramSym)
                {
                    if (boundArgs.TryGetValue(paramSym, out BoundArg bound) && bound.Pid.HasValue)
                    {
                        return bound.Pid.Value;
                    }

                    return ResolveTablePidFromTypeSymbol(paramSym.Type);
                }

                if (symbol is ILocalSymbol localSym)
                {
                    int? localTypePid = ResolveTablePidFromTypeSymbol(localSym.Type);
                    if (localTypePid.HasValue)
                    {
                        return localTypePid;
                    }

                    foreach (SyntaxReference syntaxRef in localSym.DeclaringSyntaxReferences)
                    {
                        if (syntaxRef.GetSyntax() is VariableDeclaratorSyntax declarator && declarator.Initializer?.Value != null)
                        {
                            SemanticModel declModel = modelsByTree.TryGetValue(syntaxRef.SyntaxTree, out SemanticModel m) ? m : semanticModel;
                            int? initPid = ResolveQActionTablePid(declarator.Initializer.Value, declModel, boundArgs, visitedNodes);
                            if (initPid.HasValue)
                            {
                                return initPid;
                            }
                        }
                    }

                    // Handle separate declaration + assignment in the enclosing method.
                    SyntaxNode scopeNode = (SyntaxNode)idExpr.FirstAncestorOrSelf<MethodDeclarationSyntax>() ?? idExpr.SyntaxTree.GetRoot();
                    foreach (AssignmentExpressionSyntax assign in scopeNode.DescendantNodes().OfType<AssignmentExpressionSyntax>())
                    {
                        ISymbol leftSym = semanticModel.GetSymbolInfo(assign.Left).Symbol;
                        if (SymbolEqualityComparer.Default.Equals(leftSym, localSym))
                        {
                            int? assignPid = ResolveQActionTablePid(assign.Right, semanticModel, boundArgs, visitedNodes);
                            if (assignPid.HasValue)
                            {
                                return assignPid;
                            }
                        }
                    }
                }

                if (symbol is IFieldSymbol fieldSym)
                {
                    int? fieldTypePid = ResolveTablePidFromTypeSymbol(fieldSym.Type);
                    if (fieldTypePid.HasValue)
                    {
                        return fieldTypePid;
                    }

                    foreach (SyntaxReference syntaxRef in fieldSym.DeclaringSyntaxReferences)
                    {
                        if (syntaxRef.GetSyntax() is VariableDeclaratorSyntax declarator && declarator.Initializer?.Value != null)
                        {
                            SemanticModel declModel = modelsByTree.TryGetValue(syntaxRef.SyntaxTree, out SemanticModel m) ? m : semanticModel;
                            int? initPid = ResolveQActionTablePid(declarator.Initializer.Value, declModel, boundArgs, visitedNodes);
                            if (initPid.HasValue)
                            {
                                return initPid;
                            }
                        }
                    }
                }

                if (symbol is IPropertySymbol propSym)
                {
                    int? docPid = ExtractPidFromSymbolDoc(propSym);
                    if (docPid.HasValue)
                    {
                        return docPid;
                    }

                    int? typePid = ResolveTablePidFromTypeSymbol(propSym.Type);
                    if (typePid.HasValue)
                    {
                        return typePid;
                    }

                    if (helperMemberToTablePid.TryGetValue(propSym.Name, out int helperPid))
                    {
                        return helperPid;
                    }
                }
            }

            ITypeSymbol fallbackType = semanticModel.GetTypeInfo(receiver).Type;
            return ResolveTablePidFromTypeSymbol(fallbackType);
        }

        private int? ResolveTablePidFromTypeSymbol(ITypeSymbol typeSymbol)
        {
            if (typeSymbol == null)
            {
                return null;
            }

            string typeName = typeSymbol.Name;
            if (String.Equals(typeName, "QActionTable", StringComparison.Ordinal))
            {
                return null;
            }

            if (helperTypeToTablePid.TryGetValue(typeName, out int helperPid))
            {
                return helperPid;
            }

            if (typeName.EndsWith("QActionTable", StringComparison.Ordinal) && typeName.Length > "QActionTable".Length)
            {
                string tableBaseName = typeName.Substring(0, typeName.Length - "QActionTable".Length);
                return MatchTableByNormalizedName(tableBaseName);
            }

            return null;
        }

        private int? MatchTableByNormalizedName(string rawName)
        {
            string normalized = NormalizeIdentifier(rawName);
            if (String.IsNullOrEmpty(normalized))
            {
                return null;
            }

            if (tablesByNormalizedName.TryGetValue(normalized, out List<IParamsParam> matches) && matches.Count == 1)
            {
                return (int?)matches[0].Id?.Value;
            }

            return null;
        }

        private static int? ExtractPidFromSymbolDoc(ISymbol symbol)
        {
            string docXml = symbol?.GetDocumentationCommentXml();
            if (String.IsNullOrEmpty(docXml))
            {
                return null;
            }

            Match match = PidDocRegex.Match(docXml);
            if (match.Success && Int32.TryParse(match.Groups[1].Value, out int pid))
            {
                return pid;
            }

            return null;
        }

        private int? ResolveSinglePid(
            Argument argument,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            if (argument == null)
            {
                return null;
            }

            int? fromExpr = ResolveSinglePidFromExpression(argument.SyntaxNode?.Expression, semanticModel, boundArgs);
            if (fromExpr.HasValue)
            {
                return fromExpr;
            }

            if (argument.TryParseToValue(semanticModel, solution, out Value value) &&
                value != null &&
                !value.IsMethodArgument &&
                value.HasStaticValue &&
                value.IsNumeric() &&
                value.Type != Value.ValueType.Boolean)
            {
                return value.AsInt32;
            }

            return null;
        }

        private int? ResolveSinglePidFromExpression(
            ExpressionSyntax expr,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            if (expr == null)
            {
                return null;
            }

            while (expr is ParenthesizedExpressionSyntax parenthesized)
            {
                expr = parenthesized.Expression;
            }

            if (expr is IdentifierNameSyntax idSyntax)
            {
                ISymbol sym = semanticModel.GetSymbolInfo(idSyntax).Symbol;
                if (sym is IParameterSymbol paramSym && boundArgs.TryGetValue(paramSym, out BoundArg bound) && bound.Pid.HasValue)
                {
                    return bound.Pid.Value;
                }
            }

            Optional<object> constVal = semanticModel.GetConstantValue(expr);
            if (constVal.HasValue && TryConvertToInt32(constVal.Value, out int constInt))
            {
                return constInt;
            }

            if (RoslynHelper.TryParseValue(expr, semanticModel, solution, out Value value) &&
                value != null &&
                !value.IsMethodArgument &&
                value.HasStaticValue &&
                value.IsNumeric() &&
                value.Type != Value.ValueType.Boolean)
            {
                return value.AsInt32;
            }

            return null;
        }

        private int? ResolveSingleOrFirstArrayPid(
            Argument argument,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            int? single = ResolveSinglePid(argument, semanticModel, boundArgs);
            if (single.HasValue)
            {
                return single.Value;
            }

            List<int> list = ResolvePidList(argument, semanticModel, boundArgs);
            return list.Count > 0 ? list[0] : (int?)null;
        }

        private List<int> ResolvePidList(
            Argument argument,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            List<int> result = new List<int>();
            if (argument == null)
            {
                return result;
            }

            List<int> fromExpr = ResolvePidListFromExpression(argument.SyntaxNode?.Expression, semanticModel, boundArgs);
            if (fromExpr.Count > 0)
            {
                return fromExpr;
            }

            if (argument.TryParseToValue(semanticModel, solution, out Value value) && value != null && !value.IsMethodArgument)
            {
                if (value.Type == Value.ValueType.Array && value.Array != null)
                {
                    foreach (Value elem in value.Array)
                    {
                        if (elem != null && elem.HasStaticValue && elem.IsNumeric() && elem.Type != Value.ValueType.Boolean)
                        {
                            result.Add(elem.AsInt32);
                        }
                    }
                }
                else if (value.HasStaticValue && value.IsNumeric() && value.Type != Value.ValueType.Boolean)
                {
                    result.Add(value.AsInt32);
                }
            }

            return result;
        }

        private List<int> ResolvePidListFromExpression(
            ExpressionSyntax expr,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            List<int> result = new List<int>();
            if (expr == null)
            {
                return result;
            }

            while (expr is ParenthesizedExpressionSyntax parenthesized)
            {
                expr = parenthesized.Expression;
            }

            if (expr is IdentifierNameSyntax idSyntax)
            {
                ISymbol sym = semanticModel.GetSymbolInfo(idSyntax).Symbol;
                if (sym is IParameterSymbol paramSym && boundArgs.TryGetValue(paramSym, out BoundArg bound))
                {
                    if (bound.PidArray != null)
                    {
                        result.AddRange(bound.PidArray);
                        return result;
                    }

                    if (bound.Pid.HasValue)
                    {
                        result.Add(bound.Pid.Value);
                        return result;
                    }
                }

                if (sym is ILocalSymbol localSym)
                {
                    foreach (SyntaxReference syntaxRef in localSym.DeclaringSyntaxReferences)
                    {
                        if (syntaxRef.GetSyntax() is VariableDeclaratorSyntax declarator && declarator.Initializer?.Value != null)
                        {
                            SemanticModel declModel = modelsByTree.TryGetValue(syntaxRef.SyntaxTree, out SemanticModel m) ? m : semanticModel;
                            List<int> initPids = ResolvePidListFromInitializerExpression(declarator.Initializer.Value, declModel, boundArgs);
                            if (initPids.Count > 0)
                            {
                                return initPids;
                            }
                        }
                    }
                }
            }

            List<int> directPids = ResolvePidListFromInitializerExpression(expr, semanticModel, boundArgs);
            if (directPids.Count > 0)
            {
                return directPids;
            }

            return result;
        }

        private List<int> ResolvePidListFromInitializerExpression(
            ExpressionSyntax expr,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            List<int> result = new List<int>();
            IEnumerable<ExpressionSyntax> elements = ExtractArrayElementExpressions(expr);
            if (elements == null)
            {
                return result;
            }

            foreach (ExpressionSyntax elemExpr in elements)
            {
                int? pid = ResolveSinglePidFromExpression(elemExpr, semanticModel, boundArgs);
                if (pid.HasValue)
                {
                    result.Add(pid.Value);
                }
            }

            return result;
        }

        private string ResolveSingleString(
            Argument argument,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            if (argument == null)
            {
                return null;
            }

            string fromExpr = ResolveSingleStringFromExpression(argument.SyntaxNode?.Expression, semanticModel, boundArgs);
            if (fromExpr != null)
            {
                return fromExpr;
            }

            if (argument.TryParseToValue(semanticModel, solution, out Value value) &&
                value != null &&
                !value.IsMethodArgument &&
                value.HasStaticValue &&
                value.Type == Value.ValueType.String)
            {
                return value.AsString;
            }

            return null;
        }

        private string ResolveSingleStringFromExpression(
            ExpressionSyntax expr,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            if (expr == null)
            {
                return null;
            }

            while (expr is ParenthesizedExpressionSyntax parenthesized)
            {
                expr = parenthesized.Expression;
            }

            if (expr is IdentifierNameSyntax idSyntax)
            {
                ISymbol sym = semanticModel.GetSymbolInfo(idSyntax).Symbol;
                if (sym is IParameterSymbol paramSym && boundArgs.TryGetValue(paramSym, out BoundArg bound) && bound.StringVal != null)
                {
                    return bound.StringVal;
                }
            }

            Optional<object> constVal = semanticModel.GetConstantValue(expr);
            if (constVal.HasValue && constVal.Value is string constStr)
            {
                return constStr;
            }

            if (RoslynHelper.TryParseValue(expr, semanticModel, solution, out Value value) &&
                value != null &&
                !value.IsMethodArgument &&
                value.HasStaticValue &&
                value.Type == Value.ValueType.String)
            {
                return value.AsString;
            }

            return null;
        }

        private List<string> ResolveStringList(
            Argument argument,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            List<string> result = new List<string>();
            if (argument == null)
            {
                return result;
            }

            List<string> fromExpr = ResolveStringListFromExpression(argument.SyntaxNode?.Expression, semanticModel, boundArgs);
            if (fromExpr.Count > 0)
            {
                return fromExpr;
            }

            if (argument.TryParseToValue(semanticModel, solution, out Value value) &&
                value != null &&
                !value.IsMethodArgument &&
                value.Type == Value.ValueType.Array &&
                value.Array != null)
            {
                foreach (Value elem in value.Array)
                {
                    if (elem != null && elem.HasStaticValue && elem.Type == Value.ValueType.String && !String.IsNullOrEmpty(elem.AsString))
                    {
                        result.Add(elem.AsString);
                    }
                }
            }

            return result;
        }

        private List<string> ResolveStringListFromExpression(
            ExpressionSyntax expr,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            List<string> result = new List<string>();
            if (expr == null)
            {
                return result;
            }

            while (expr is ParenthesizedExpressionSyntax parenthesized)
            {
                expr = parenthesized.Expression;
            }

            if (expr is IdentifierNameSyntax idSyntax)
            {
                ISymbol sym = semanticModel.GetSymbolInfo(idSyntax).Symbol;
                if (sym is IParameterSymbol paramSym && boundArgs.TryGetValue(paramSym, out BoundArg bound) && bound.StringArray != null)
                {
                    result.AddRange(bound.StringArray);
                    return result;
                }

                if (sym is ILocalSymbol localSym)
                {
                    foreach (SyntaxReference syntaxRef in localSym.DeclaringSyntaxReferences)
                    {
                        if (syntaxRef.GetSyntax() is VariableDeclaratorSyntax declarator && declarator.Initializer?.Value != null)
                        {
                            SemanticModel declModel = modelsByTree.TryGetValue(syntaxRef.SyntaxTree, out SemanticModel m) ? m : semanticModel;
                            List<string> initStrings = ResolveStringListFromInitializerExpression(declarator.Initializer.Value, declModel, boundArgs);
                            if (initStrings.Count > 0)
                            {
                                return initStrings;
                            }
                        }
                    }
                }
            }

            return ResolveStringListFromInitializerExpression(expr, semanticModel, boundArgs);
        }

        private List<string> ResolveStringListFromInitializerExpression(
            ExpressionSyntax expr,
            SemanticModel semanticModel,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            List<string> result = new List<string>();
            IEnumerable<ExpressionSyntax> elements = ExtractArrayElementExpressions(expr);
            if (elements == null)
            {
                return result;
            }

            foreach (ExpressionSyntax elemExpr in elements)
            {
                string strVal = ResolveSingleStringFromExpression(elemExpr, semanticModel, boundArgs);
                if (!String.IsNullOrEmpty(strVal))
                {
                    result.Add(strVal);
                }
            }

            return result;
        }

        private static IEnumerable<ExpressionSyntax> ExtractArrayElementExpressions(ExpressionSyntax expr)
        {
            if (expr is ArrayCreationExpressionSyntax arrayCreation)
            {
                return arrayCreation.Initializer?.Expressions;
            }

            if (expr is ImplicitArrayCreationExpressionSyntax implicitArray)
            {
                return implicitArray.Initializer?.Expressions;
            }

            if (expr is InitializerExpressionSyntax initializer)
            {
                return initializer.Expressions;
            }

            if (expr is CollectionExpressionSyntax collectionExpr)
            {
                return collectionExpr.Elements.OfType<ExpressionElementSyntax>().Select(e => e.Expression);
            }

            return null;
        }

        private static bool IsQActionTableType(ITypeSymbol typeSymbol)
        {
            ITypeSymbol current = typeSymbol;
            while (current != null)
            {
                if (String.Equals(current.ToDisplayString(), "Skyline.DataMiner.Scripting.QActionTable", StringComparison.Ordinal) ||
                    String.Equals(current.Name, "QActionTable", StringComparison.Ordinal))
                {
                    return true;
                }

                current = current.BaseType;
            }

            return false;
        }

        private static bool TryConvertToInt32(object val, out int result)
        {
            switch (val)
            {
                case int i:
                    result = i;
                    return true;
                case uint u when u <= Int32.MaxValue:
                    result = (int)u;
                    return true;
                case short s:
                    result = s;
                    return true;
                case ushort us:
                    result = us;
                    return true;
                case byte b:
                    result = b;
                    return true;
                case sbyte sb:
                    result = sb;
                    return true;
                case long l when l >= Int32.MinValue && l <= Int32.MaxValue:
                    result = (int)l;
                    return true;
                default:
                    result = 0;
                    return false;
            }
        }

        private static Dictionary<string, List<IParamsParam>> BuildParamsByNameLookup(IProtocolModel model)
        {
            Dictionary<string, List<IParamsParam>> lookup = new Dictionary<string, List<IParamsParam>>(StringComparer.OrdinalIgnoreCase);
            foreach (IParamsParam param in model.EachParamWithValidId())
            {
                string name = param.Name?.Value;
                if (String.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                if (!lookup.TryGetValue(name, out List<IParamsParam> list))
                {
                    list = new List<IParamsParam>();
                    lookup[name] = list;
                }

                list.Add(param);
            }

            return lookup;
        }

        private static Dictionary<string, List<IParamsParam>> BuildTablesByNormalizedNameLookup(IProtocolModel model)
        {
            Dictionary<string, List<IParamsParam>> lookup = new Dictionary<string, List<IParamsParam>>(StringComparer.OrdinalIgnoreCase);
            foreach (IParamsParam param in model.EachParamWithValidId())
            {
                if (!param.IsTable())
                {
                    continue;
                }

                string normalized = NormalizeIdentifier(param.Name?.Value);
                if (String.IsNullOrEmpty(normalized))
                {
                    continue;
                }

                if (!lookup.TryGetValue(normalized, out List<IParamsParam> list))
                {
                    list = new List<IParamsParam>();
                    lookup[normalized] = list;
                }

                list.Add(param);
            }

            return lookup;
        }

        private static (Dictionary<string, int> MemberMap, Dictionary<string, int> TypeMap) BuildQActionHelperTableMaps(Solution solution)
        {
            Dictionary<string, int> memberMap = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> typeMap = new Dictionary<string, int>(StringComparer.Ordinal);

            Project helperProject = solution?.Projects.FirstOrDefault(p => String.Equals(p.Name, "QAction_Helper", StringComparison.Ordinal));
            if (helperProject == null)
            {
                return (memberMap, typeMap);
            }

            foreach (Document doc in helperProject.Documents)
            {
                SyntaxTree tree = doc.GetSyntaxTreeAsync().Result;
                if (tree == null)
                {
                    continue;
                }

                SyntaxNode root = tree.GetRoot();
                foreach (AssignmentExpressionSyntax assign in root.DescendantNodes().OfType<AssignmentExpressionSyntax>())
                {
                    if (assign.Left is IdentifierNameSyntax targetProp &&
                        assign.Right is ObjectCreationExpressionSyntax objCreate &&
                        objCreate.ArgumentList != null &&
                        objCreate.ArgumentList.Arguments.Count >= 2 &&
                        objCreate.ArgumentList.Arguments[1].Expression is LiteralExpressionSyntax literal &&
                        Int32.TryParse(literal.Token.ValueText, out int tablePid))
                    {
                        string propName = targetProp.Identifier.Text;
                        if (!memberMap.ContainsKey(propName))
                        {
                            memberMap[propName] = tablePid;
                        }

                        string typeName = objCreate.Type.ToString();
                        if (!String.Equals(typeName, "QActionTable", StringComparison.Ordinal) && !typeMap.ContainsKey(typeName))
                        {
                            typeMap[typeName] = tablePid;
                        }
                    }
                }
            }

            return (memberMap, typeMap);
        }

        private static string NormalizeIdentifier(string input)
        {
            if (String.IsNullOrWhiteSpace(input))
            {
                return String.Empty;
            }

            return NonAlnumRegex.Replace(input, String.Empty);
        }

        private static string BuildVisitKey(
            MethodDeclarationSyntax methodDecl,
            Dictionary<IParamsParam, string> activeTables,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(RuntimeHelpers.GetHashCode(methodDecl.SyntaxTree))
              .Append(':')
              .Append(methodDecl.SpanStart)
              .Append('|');

            foreach (string tablePid in activeTables.Keys.Select(t => t.Id.RawValue).OrderBy(x => x, StringComparer.Ordinal))
            {
                sb.Append(tablePid).Append(',');
            }

            sb.Append('|');
            if (boundArgs != null && boundArgs.Count > 0)
            {
                foreach (KeyValuePair<IParameterSymbol, BoundArg> kvp in boundArgs.OrderBy(k => k.Key.Name, StringComparer.Ordinal))
                {
                    sb.Append(kvp.Key.Name).Append('=').Append(kvp.Value.Key).Append(';');
                }
            }

            return sb.ToString();
        }
    }

    internal sealed class MethodVisitor : QActionAnalyzerBase
    {
        private readonly DeadlockAnalyzer owner;
        private readonly Dictionary<IParamsParam, string> activeTables;
        private readonly IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs;

        public MethodVisitor(
            DeadlockAnalyzer owner,
            IValidate test,
            List<IValidationResult> results,
            IQActionsQAction qAction,
            SemanticModel semanticModel,
            Solution solution,
            Dictionary<IParamsParam, string> activeTables,
            IReadOnlyDictionary<IParameterSymbol, BoundArg> boundArgs)
            : base(test, results, qAction, semanticModel, solution)
        {
            this.owner = owner;
            this.activeTables = activeTables;
            this.boundArgs = boundArgs;
        }

        public override void CheckCallingMethod(CallingMethodClass callingMethod)
        {
            owner.InspectCallingMethod(callingMethod, semanticModel, activeTables, boundArgs);
        }
    }

    internal sealed class BoundArg
    {
        public static readonly IReadOnlyDictionary<IParameterSymbol, BoundArg> EmptyMap = new Dictionary<IParameterSymbol, BoundArg>();

        public int? Pid { get; private set; }

        public string StringVal { get; private set; }

        public IReadOnlyList<int> PidArray { get; private set; }

        public IReadOnlyList<string> StringArray { get; private set; }

        public string Key { get; private set; }

        public static BoundArg FromPid(int pid) => new BoundArg { Pid = pid, Key = "p:" + pid };

        public static BoundArg FromString(string val) => new BoundArg { StringVal = val, Key = "s:" + val };

        public static BoundArg FromPidArray(IReadOnlyList<int> pids) => new BoundArg { PidArray = pids, Key = "pa:" + String.Join(",", pids) };

        public static BoundArg FromStringArray(IReadOnlyList<string> vals) => new BoundArg { StringArray = vals, Key = "sa:" + String.Join(",", vals) };
    }
}
