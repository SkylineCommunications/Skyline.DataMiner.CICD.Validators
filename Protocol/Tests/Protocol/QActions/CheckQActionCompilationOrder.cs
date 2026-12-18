namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.CheckQActionCompilationOrder
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Xml.Linq;

    using Microsoft.CodeAnalysis;

    using Skyline.DataMiner.CICD.Assemblers.Common.VisualStudio;
    using Skyline.DataMiner.CICD.Models.Protocol;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    using VsProject = Skyline.DataMiner.CICD.Assemblers.Common.VisualStudio.Projects.Project;
    using VsProjectReference = Skyline.DataMiner.CICD.Assemblers.Common.VisualStudio.Projects.ProjectReference;

    [Test(CheckId.CheckQActionCompilationOrder, Category.QAction)]
    internal class CheckQActionCompilationOrder : IValidate
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            if (context?.ProtocolModel?.Protocol?.QActions == null || context.ProtocolModel.IsExportedProtocolModel)
            {
                return results;
            }

            ValidateHelper helper = new ValidateHelper(this, context, results);
            helper.Validate();

            return results;
        }
    }

    internal class ValidateHelper : ValidateHelperBase
    {
        private static readonly Regex QActionProjectNameRegex = new Regex(@"^QAction_(\d+)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private readonly Dictionary<uint, int> xmlOrderIndex = new Dictionary<uint, int>();
        private readonly Dictionary<uint, IQActionsQAction> qactionsById = new Dictionary<uint, IQActionsQAction>();
        private readonly List<uint> orderedQActionIds = new List<uint>();
        private readonly Dictionary<string, uint> customDllNameToQActionId = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<uint, HashSet<uint>> edges = new Dictionary<uint, HashSet<uint>>();

        public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results)
            : base(test, context, results)
        {
        }

        public void Validate()
        {
            CollectQActions();
            if (orderedQActionIds.Count == 0)
            {
                return;
            }

            BuildDependencyGraph();
            DetectCyclesAndIncorrectOrder();
        }

        private void CollectQActions()
        {
            int index = 0;
            foreach (IQActionsQAction qaction in context.EachQActionWithValidId())
            {
                if (qaction.Name?.RawValue == "** Auto-generated Class Library **")
                {
                    continue;
                }

                if (qaction.Id?.Value == null)
                {
                    continue;
                }

                uint id = qaction.Id.Value.Value;
                if (xmlOrderIndex.ContainsKey(id))
                {
                    continue;
                }

                xmlOrderIndex[id] = index++;
                qactionsById[id] = qaction;
                orderedQActionIds.Add(id);
                edges[id] = new HashSet<uint>();

                string customDllName = qaction.GetOptions()?.CustomDllName;
                if (!String.IsNullOrWhiteSpace(customDllName) && !customDllNameToQActionId.ContainsKey(customDllName))
                {
                    customDllNameToQActionId[customDllName] = id;
                }
            }
        }

        private void BuildDependencyGraph()
        {
            if (context.HasQActionsAndIsSolution)
            {
                CollectSolutionDependencies();
            }

            CollectXmlDllImportDependencies();
        }

        private void CollectSolutionDependencies()
        {
            Dictionary<string, uint> projectPathToQActionId = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            List<(CompiledQActionProject projectData, IQActionsQAction qaction)> compiledProjects = context.EachQActionProject(allowBuildErrors: true).ToList();

            foreach ((CompiledQActionProject projectData, IQActionsQAction qaction) in compiledProjects)
            {
                if (qaction.Id?.Value == null || String.IsNullOrWhiteSpace(projectData.Project?.FilePath))
                {
                    continue;
                }

                string fullPath = Path.GetFullPath(projectData.Project.FilePath);
                if (!projectPathToQActionId.ContainsKey(fullPath))
                {
                    projectPathToQActionId[fullPath] = qaction.Id.Value.Value;
                }
            }

            HashSet<string> processedProjectPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach ((CompiledQActionProject projectData, IQActionsQAction qaction) in compiledProjects)
            {
                if (qaction.Id?.Value == null)
                {
                    continue;
                }

                uint fromId = qaction.Id.Value.Value;
                if (!edges.ContainsKey(fromId))
                {
                    continue;
                }

                foreach (ProjectReference projectReference in projectData.Project.ProjectReferences)
                {
                    if (TryResolveTargetQActionId(projectReference.ProjectId, projectData.Project.Solution, projectPathToQActionId, out uint targetId))
                    {
                        AddEdge(fromId, targetId);
                    }
                }

                string filePath = projectData.Project.FilePath;
                if (!String.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
                {
                    processedProjectPaths.Add(Path.GetFullPath(filePath));
                    CollectVsProjectReferences(fromId, filePath, projectPathToQActionId);
                }
            }

            // Also inspect projects from the .sln file directly in case custom-named DisLinkId projects or uncompiled projects exist.
            Microsoft.CodeAnalysis.Solution roslynSolution = context.CompiledQActions.Values.FirstOrDefault()?.Project?.Solution;
            if (roslynSolution?.FilePath != null && File.Exists(roslynSolution.FilePath))
            {
                Assemblers.Common.VisualStudio.Solution vsSolution = Assemblers.Common.VisualStudio.Solution.Load(roslynSolution.FilePath);
                foreach (ProjectInSolution projInSol in vsSolution.Projects)
                {
                    if (IsIgnoredHelperProjectName(projInSol.Name) || String.IsNullOrWhiteSpace(projInSol.AbsolutePath) || !File.Exists(projInSol.AbsolutePath))
                    {
                        continue;
                    }

                    string fullPath = Path.GetFullPath(projInSol.AbsolutePath);
                    if (processedProjectPaths.Contains(fullPath))
                    {
                        continue;
                    }

                    if (TryResolveQActionIdFromNameOrPath(projInSol.Name, fullPath, projectPathToQActionId, out uint fromId) && edges.ContainsKey(fromId))
                    {
                        processedProjectPaths.Add(fullPath);
                        CollectVsProjectReferences(fromId, fullPath, projectPathToQActionId);
                    }
                }
            }
        }

        private void CollectVsProjectReferences(uint fromId, string projectFilePath, IReadOnlyDictionary<string, uint> projectPathToQActionId)
        {
            VsProject vsProject = VsProject.Load(projectFilePath);
            string projectDirectory = Path.GetDirectoryName(projectFilePath);

            foreach (VsProjectReference projRef in vsProject.ProjectReferences)
            {
                if (IsIgnoredHelperProjectName(projRef.Name) || IsIgnoredHelperProjectPath(projRef.Path))
                {
                    continue;
                }

                if (Assemblers.Protocol.Helper.TryGetQActionId(projRef, out int targetIntId) && targetIntId >= 0)
                {
                    AddEdge(fromId, (uint)targetIntId);
                    continue;
                }

                if (!String.IsNullOrWhiteSpace(projRef.Path) && !String.IsNullOrWhiteSpace(projectDirectory))
                {
                    string targetFullPath = Path.GetFullPath(Path.Combine(projectDirectory, projRef.Path));
                    if (TryResolveQActionIdFromNameOrPath(projRef.Name, targetFullPath, projectPathToQActionId, out uint targetId))
                    {
                        AddEdge(fromId, targetId);
                    }
                }
            }
        }

        private bool TryResolveTargetQActionId(
            ProjectId targetProjectId,
            Microsoft.CodeAnalysis.Solution solution,
            IReadOnlyDictionary<string, uint> projectPathToQActionId,
            out uint targetId)
        {
            targetId = 0;

            if (context.CompiledQActions.TryGetValue(targetProjectId, out CompiledQActionProject targetCompiled))
            {
                if (IsIgnoredHelperProjectName(targetCompiled.Project?.Name) ||
                    targetCompiled.QAction?.Name?.RawValue == "** Auto-generated Class Library **")
                {
                    return false;
                }

                if (targetCompiled.QAction?.Id?.Value != null)
                {
                    targetId = targetCompiled.QAction.Id.Value.Value;
                    return edges.ContainsKey(targetId);
                }
            }

            Project targetProject = solution?.GetProject(targetProjectId);
            if (targetProject == null || IsIgnoredHelperProjectName(targetProject.Name))
            {
                return false;
            }

            return TryResolveQActionIdFromNameOrPath(targetProject.Name, targetProject.FilePath, projectPathToQActionId, out targetId);
        }

        private bool TryResolveQActionIdFromNameOrPath(
            string projectName,
            string projectFilePath,
            IReadOnlyDictionary<string, uint> projectPathToQActionId,
            out uint qactionId)
        {
            qactionId = 0;

            if (!String.IsNullOrWhiteSpace(projectFilePath))
            {
                string fullPath = Path.GetFullPath(projectFilePath);
                if (projectPathToQActionId.TryGetValue(fullPath, out qactionId))
                {
                    return edges.ContainsKey(qactionId);
                }

                if (TryReadDisLinkId(fullPath, out qactionId))
                {
                    return edges.ContainsKey(qactionId);
                }
            }

            string cleanName = !String.IsNullOrWhiteSpace(projectFilePath)
                ? Path.GetFileNameWithoutExtension(projectFilePath)
                : projectName;

            if (!String.IsNullOrWhiteSpace(cleanName))
            {
                Match match = QActionProjectNameRegex.Match(cleanName);
                if (match.Success && UInt32.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out qactionId))
                {
                    return edges.ContainsKey(qactionId);
                }
            }

            return false;
        }

        private static bool TryReadDisLinkId(string projectFilePath, out uint linkId)
        {
            linkId = 0;
            if (!File.Exists(projectFilePath))
            {
                return false;
            }

            try
            {
                XDocument doc = XDocument.Load(projectFilePath);
                XElement userProperties = doc
                    .Root?
                    .Element("ProjectExtensions")?
                    .Element("VisualStudio")?
                    .Element("UserProperties");

                if (userProperties == null)
                {
                    return false;
                }

                string disProjectType = userProperties.Attributes()
                    .FirstOrDefault(a => String.Equals(a.Name.LocalName, "DisProjectType", StringComparison.OrdinalIgnoreCase))?
                    .Value;

                if (String.Equals(disProjectType, "qactionHelperProject", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                string disLinkId = userProperties.Attributes()
                    .FirstOrDefault(a => String.Equals(a.Name.LocalName, "DisLinkId", StringComparison.OrdinalIgnoreCase))?
                    .Value;

                if (!String.IsNullOrWhiteSpace(disLinkId) &&
                    UInt32.TryParse(disLinkId.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out linkId))
                {
                    return true;
                }
            }
            catch
            {
                return false;
            }

            return false;
        }

        private void CollectXmlDllImportDependencies()
        {
            string protocolName = context.ProtocolModel.Protocol?.Name?.Value;
            string protocolVersion = context.ProtocolModel.Protocol?.Version?.Value;
            string literalPrefix = !String.IsNullOrWhiteSpace(protocolName) && !String.IsNullOrWhiteSpace(protocolVersion)
                ? $"{protocolName}.{protocolVersion}."
                : null;

            foreach (uint fromId in orderedQActionIds)
            {
                IQActionsQAction qaction = qactionsById[fromId];

                foreach (IQActionsQAction referencedQAction in qaction.GetReferencedQActions())
                {
                    if (referencedQAction?.Name?.RawValue == "** Auto-generated Class Library **")
                    {
                        continue;
                    }

                    if (referencedQAction?.Id?.Value != null)
                    {
                        AddEdge(fromId, referencedQAction.Id.Value.Value);
                    }
                }

                if (literalPrefix == null)
                {
                    continue;
                }

                foreach (string dllImport in qaction.GetDllImports())
                {
                    if (String.IsNullOrWhiteSpace(dllImport) || !dllImport.StartsWith(literalPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string suffix = dllImport.Substring(literalPrefix.Length);

                    if ((suffix.StartsWith("QAction.", StringComparison.OrdinalIgnoreCase) ||
                         suffix.StartsWith("QAction_", StringComparison.OrdinalIgnoreCase)) &&
                        suffix.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) &&
                        suffix.Length > 12)
                    {
                        string idPart = suffix.Substring(8, suffix.Length - 12);
                        if (UInt32.TryParse(idPart, NumberStyles.None, CultureInfo.InvariantCulture, out uint targetId))
                        {
                            AddEdge(fromId, targetId);
                        }
                    }

                    if (customDllNameToQActionId.TryGetValue(suffix, out uint customTargetId))
                    {
                        AddEdge(fromId, customTargetId);
                    }
                }
            }
        }

        private void AddEdge(uint fromId, uint targetId)
        {
            if (edges.TryGetValue(fromId, out HashSet<uint> targets) && edges.ContainsKey(targetId))
            {
                targets.Add(targetId);
            }
        }

        private void DetectCyclesAndIncorrectOrder()
        {
            Dictionary<uint, List<uint>> sortedAdj = new Dictionary<uint, List<uint>>();
            foreach (uint id in orderedQActionIds)
            {
                sortedAdj[id] = edges[id].OrderBy(x => x).ToList();
            }

            Dictionary<uint, int> sccId = ComputeStronglyConnectedComponents(sortedAdj, out List<List<uint>> sccs);

            // Emit self-references and elementary cycles (canonicalized with smallest QAction ID first).
            HashSet<string> reportedCycles = new HashSet<string>(StringComparer.Ordinal);
            List<(uint anchorId, string cyclePath)> cycleFindings = new List<(uint, string)>();

            foreach (uint id in orderedQActionIds.OrderBy(x => x))
            {
                if (edges[id].Contains(id))
                {
                    string selfCycle = $"{qactionsById[id].Id.RawValue} -> {qactionsById[id].Id.RawValue}";
                    if (reportedCycles.Add(selfCycle))
                    {
                        cycleFindings.Add((id, selfCycle));
                    }
                }
            }

            foreach (List<uint> scc in sccs)
            {
                if (scc.Count <= 1)
                {
                    continue;
                }

                List<uint> sortedSccNodes = scc.OrderBy(x => x).ToList();
                HashSet<uint> sccNodeSet = new HashSet<uint>(sortedSccNodes);

                foreach (uint startId in sortedSccNodes)
                {
                    FindCyclesFromStartNode(startId, sortedAdj, sccNodeSet, reportedCycles, cycleFindings);
                }
            }

            foreach ((uint anchorId, string cyclePath) in cycleFindings.OrderBy(c => xmlOrderIndex[c.anchorId]).ThenBy(c => c.cyclePath, StringComparer.Ordinal))
            {
                IQActionsQAction qaction = qactionsById[anchorId];
                results.Add(Error.CircularQActionReference(test, qaction, qaction, cyclePath));
            }

            // Emit IncorrectPrecompileOrder only for acyclic edges where target appears after source in protocol.xml.
            foreach (uint fromId in orderedQActionIds)
            {
                int fromOrder = xmlOrderIndex[fromId];
                foreach (uint targetId in edges[fromId].OrderBy(t => xmlOrderIndex[t]))
                {
                    if (fromId == targetId || sccId[fromId] == sccId[targetId])
                    {
                        continue;
                    }

                    if (xmlOrderIndex[targetId] > fromOrder)
                    {
                        IQActionsQAction fromQAction = qactionsById[fromId];
                        IQActionsQAction targetQAction = qactionsById[targetId];
                        results.Add(Error.IncorrectPrecompileOrder(test, fromQAction, fromQAction, fromQAction.Id.RawValue, targetQAction.Id.RawValue));
                    }
                }
            }
        }

        private Dictionary<uint, int> ComputeStronglyConnectedComponents(
            IReadOnlyDictionary<uint, List<uint>> sortedAdj,
            out List<List<uint>> sccs)
        {
            Dictionary<uint, int> indexMap = new Dictionary<uint, int>();
            Dictionary<uint, int> lowLink = new Dictionary<uint, int>();
            HashSet<uint> onStack = new HashSet<uint>();
            Stack<uint> stack = new Stack<uint>();
            Dictionary<uint, int> sccId = new Dictionary<uint, int>();
            List<List<uint>> localSccs = new List<List<uint>>();
            int nextIndex = 0;

            void StrongConnect(uint v)
            {
                indexMap[v] = nextIndex;
                lowLink[v] = nextIndex;
                nextIndex++;
                stack.Push(v);
                onStack.Add(v);

                foreach (uint w in sortedAdj[v])
                {
                    if (!indexMap.ContainsKey(w))
                    {
                        StrongConnect(w);
                        if (lowLink[w] < lowLink[v])
                        {
                            lowLink[v] = lowLink[w];
                        }
                    }
                    else if (onStack.Contains(w))
                    {
                        if (indexMap[w] < lowLink[v])
                        {
                            lowLink[v] = indexMap[w];
                        }
                    }
                }

                if (lowLink[v] == indexMap[v])
                {
                    int componentId = localSccs.Count;
                    List<uint> component = new List<uint>();
                    uint w;
                    do
                    {
                        w = stack.Pop();
                        onStack.Remove(w);
                        sccId[w] = componentId;
                        component.Add(w);
                    }
                    while (w != v);

                    localSccs.Add(component);
                }
            }

            foreach (uint id in orderedQActionIds.OrderBy(x => x))
            {
                if (!indexMap.ContainsKey(id))
                {
                    StrongConnect(id);
                }
            }

            sccs = localSccs;
            return sccId;
        }

        private void FindCyclesFromStartNode(
            uint startId,
            IReadOnlyDictionary<uint, List<uint>> sortedAdj,
            HashSet<uint> sccNodeSet,
            HashSet<string> reportedCycles,
            List<(uint anchorId, string cyclePath)> cycleFindings)
        {
            List<uint> path = new List<uint>();
            HashSet<uint> blocked = new HashSet<uint>();
            Dictionary<uint, HashSet<uint>> blockedMap = new Dictionary<uint, HashSet<uint>>();

            void Unblock(uint u)
            {
                blocked.Remove(u);
                if (blockedMap.TryGetValue(u, out HashSet<uint> dependents))
                {
                    foreach (uint w in dependents.ToList())
                    {
                        if (blocked.Contains(w))
                        {
                            Unblock(w);
                        }
                    }

                    dependents.Clear();
                }
            }

            bool Circuit(uint v)
            {
                bool foundCycle = false;
                path.Add(v);
                blocked.Add(v);

                foreach (uint w in sortedAdj[v])
                {
                    if (!sccNodeSet.Contains(w) || w < startId)
                    {
                        continue;
                    }

                    if (w == startId)
                    {
                        if (path.Count >= 2)
                        {
                            string cyclePath = String.Join(" -> ", path.Select(id => qactionsById[id].Id.RawValue)) + " -> " + qactionsById[startId].Id.RawValue;
                            if (reportedCycles.Add(cyclePath))
                            {
                                cycleFindings.Add((startId, cyclePath));
                            }

                            foundCycle = true;
                        }
                    }
                    else if (!blocked.Contains(w))
                    {
                        if (Circuit(w))
                        {
                            foundCycle = true;
                        }
                    }
                }

                if (foundCycle)
                {
                    Unblock(v);
                }
                else
                {
                    foreach (uint w in sortedAdj[v])
                    {
                        if (!sccNodeSet.Contains(w) || w < startId || w == startId)
                        {
                            continue;
                        }

                        if (!blockedMap.TryGetValue(w, out HashSet<uint> dependents))
                        {
                            dependents = new HashSet<uint>();
                            blockedMap[w] = dependents;
                        }

                        dependents.Add(v);
                    }
                }

                path.RemoveAt(path.Count - 1);
                return foundCycle;
            }

            Circuit(startId);
        }

        private static bool IsIgnoredHelperProjectName(string projectName)
        {
            return String.Equals(projectName, "QAction_Helper", StringComparison.OrdinalIgnoreCase) ||
                   String.Equals(projectName, "QAction_ClassLibrary", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsIgnoredHelperProjectPath(string projectPath)
        {
            if (String.IsNullOrWhiteSpace(projectPath))
            {
                return false;
            }

            string fileName = Path.GetFileNameWithoutExtension(projectPath);
            return IsIgnoredHelperProjectName(fileName);
        }
    }
}
