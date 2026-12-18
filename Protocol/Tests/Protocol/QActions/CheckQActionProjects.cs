namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.CheckQActionProjects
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
    using Skyline.DataMiner.CICD.Models.Protocol.Enums;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckQActionProjects, Category.QAction)]
    internal class CheckQActionProjects : IValidate
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            if (!context.HasQActionsAndIsSolution || context.ProtocolModel.IsExportedProtocolModel)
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

        public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results)
            : base(test, context, results)
        {
        }

        public void Validate()
        {
            Dictionary<uint, IQActionsQAction> xmlCSharpQActions = new Dictionary<uint, IQActionsQAction>();
            List<IQActionsQAction> orderedXmlCSharpQActions = new List<IQActionsQAction>();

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

                if (qaction.Encoding?.Value != null && qaction.Encoding.Value != EnumQActionEncoding.Csharp)
                {
                    continue;
                }

                uint id = qaction.Id.Value.Value;
                if (!xmlCSharpQActions.ContainsKey(id))
                {
                    xmlCSharpQActions[id] = qaction;
                    orderedXmlCSharpQActions.Add(qaction);
                }
            }

            List<(string Name, string FilePath)> solutionProjects = CollectSolutionProjects();

            HashSet<uint> linkedQActionIds = new HashSet<uint>();
            List<string> unlinkedProjectNames = new List<string>();

            foreach ((string projectName, string filePath) in solutionProjects)
            {
                string effectiveName = !String.IsNullOrWhiteSpace(projectName)
                    ? projectName
                    : Path.GetFileNameWithoutExtension(filePath);

                if (String.IsNullOrWhiteSpace(effectiveName) || IsHelperOrClassLibraryProject(effectiveName))
                {
                    continue;
                }

                (string disProjectType, string disLinkId) = ReadDisUserProperties(filePath);

                if (String.Equals(disProjectType, "qactionHelperProject", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                bool hasQActionProjectType = String.Equals(disProjectType, "qactionProject", StringComparison.OrdinalIgnoreCase);
                bool hasDisLinkId = !String.IsNullOrWhiteSpace(disLinkId);
                bool matchesQActionName = QActionProjectNameRegex.IsMatch(effectiveName);

                if (!hasQActionProjectType && !hasDisLinkId && !matchesQActionName)
                {
                    continue;
                }

                uint? linkedQActionId = ResolveLinkedQActionId(effectiveName, disLinkId);
                if (linkedQActionId.HasValue && xmlCSharpQActions.ContainsKey(linkedQActionId.Value))
                {
                    linkedQActionIds.Add(linkedQActionId.Value);
                }
                else
                {
                    unlinkedProjectNames.Add(effectiveName);
                }
            }

            foreach (IQActionsQAction qaction in orderedXmlCSharpQActions)
            {
                uint id = qaction.Id.Value.Value;
                if (!linkedQActionIds.Contains(id))
                {
                    results.Add(Error.MissingQActionProject(test, qaction, qaction, qaction.Id.RawValue));
                }
            }

            foreach (string unlinkedProjectName in unlinkedProjectNames)
            {
                results.Add(Error.UnlinkedQActionProject(test, context.ProtocolModel.Protocol.QActions, context.ProtocolModel.Protocol.QActions, unlinkedProjectName));
            }
        }

        private List<(string Name, string FilePath)> CollectSolutionProjects()
        {
            List<(string Name, string FilePath)> projects = new List<(string Name, string FilePath)>();
            HashSet<string> seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> seenNamesWithoutPath = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddProject(string name, string filePath)
            {
                if (!String.IsNullOrWhiteSpace(filePath))
                {
                    string normalizedPath = Path.GetFullPath(filePath);
                    if (seenPaths.Add(normalizedPath))
                    {
                        projects.Add((name, normalizedPath));
                    }
                }
                else if (!String.IsNullOrWhiteSpace(name))
                {
                    if (seenNamesWithoutPath.Add(name))
                    {
                        projects.Add((name, null));
                    }
                }
            }

            Microsoft.CodeAnalysis.Solution roslynSolution = context.CompiledQActions.Values.FirstOrDefault()?.Project?.Solution;
            if (roslynSolution != null)
            {
                if (!String.IsNullOrWhiteSpace(roslynSolution.FilePath) && File.Exists(roslynSolution.FilePath))
                {
                    Assemblers.Common.VisualStudio.Solution vsSolution = Assemblers.Common.VisualStudio.Solution.Load(roslynSolution.FilePath);
                    foreach (ProjectInSolution projectInSolution in vsSolution.Projects)
                    {
                        AddProject(projectInSolution.Name, projectInSolution.AbsolutePath);
                    }
                }

                foreach (Project project in roslynSolution.Projects)
                {
                    string cleanName = !String.IsNullOrWhiteSpace(project.FilePath)
                        ? Path.GetFileNameWithoutExtension(project.FilePath)
                        : project.Name;
                    AddProject(cleanName, project.FilePath);
                }
            }
            else
            {
                foreach (CompiledQActionProject compiledProject in context.CompiledQActions.Values)
                {
                    if (compiledProject?.Project != null)
                    {
                        string cleanName = !String.IsNullOrWhiteSpace(compiledProject.Project.FilePath)
                            ? Path.GetFileNameWithoutExtension(compiledProject.Project.FilePath)
                            : compiledProject.Project.Name;
                        AddProject(cleanName, compiledProject.Project.FilePath);
                    }
                }
            }

            return projects;
        }

        private static uint? ResolveLinkedQActionId(string projectName, string disLinkId)
        {
            if (!String.IsNullOrWhiteSpace(disLinkId))
            {
                if (UInt32.TryParse(disLinkId.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out uint linkId))
                {
                    return linkId;
                }

                return null;
            }

            Match match = QActionProjectNameRegex.Match(projectName);
            if (match.Success && UInt32.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out uint nameId))
            {
                return nameId;
            }

            return null;
        }

        private static (string DisProjectType, string DisLinkId) ReadDisUserProperties(string filePath)
        {
            if (String.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return (null, null);
            }

            try
            {
                XDocument doc = XDocument.Load(filePath);
                XElement userProperties = doc
                    .Root?
                    .Element("ProjectExtensions")?
                    .Element("VisualStudio")?
                    .Element("UserProperties");

                if (userProperties == null)
                {
                    return (null, null);
                }

                string disProjectType = userProperties.Attributes()
                    .FirstOrDefault(a => String.Equals(a.Name.LocalName, "DisProjectType", StringComparison.OrdinalIgnoreCase))?
                    .Value;

                string disLinkId = userProperties.Attributes()
                    .FirstOrDefault(a => String.Equals(a.Name.LocalName, "DisLinkId", StringComparison.OrdinalIgnoreCase))?
                    .Value;

                return (disProjectType, disLinkId);
            }
            catch
            {
                return (null, null);
            }
        }

        private static bool IsHelperOrClassLibraryProject(string projectName)
        {
            return String.Equals(projectName, "QAction_Helper", StringComparison.OrdinalIgnoreCase) ||
                   String.Equals(projectName, "QAction_ClassLibrary", StringComparison.OrdinalIgnoreCase);
        }
    }
}
