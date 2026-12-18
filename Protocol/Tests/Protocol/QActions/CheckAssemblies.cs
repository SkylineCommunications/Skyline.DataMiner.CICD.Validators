namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.CheckAssemblies
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    using NuGet.Versioning;

    using Skyline.DataMiner.CICD.Assemblers.Common.VisualStudio.Projects;
    using Skyline.DataMiner.CICD.Models.Protocol;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckAssemblies, Category.QAction)]
    internal class CheckAssemblies : IValidate/*, ICodeFix, ICompare*/
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            if (!context.HasQActionsAndIsSolution)
            {
                // Early skip when no QActions are present or when it is not solution based.
                return results;
            }

            ValidateHelper helper = new ValidateHelper(this, context, results);
            helper.ValidateQActions();

            return results;
        }

        ////public ICodeFixResult Fix(CodeFixContext context)
        ////{
        ////    CodeFixResult result = new CodeFixResult();

        ////    switch (context.Result.ErrorId)
        ////    {

        ////        default:
        ////            result.Message = $"This error ({context.Result.ErrorId}) isn't implemented.";
        ////            break;
        ////    }

        ////    return result;
        ////}

        ////public List<IValidationResult> Compare(MajorChangeCheckContext context)
        ////{
        ////    List<IValidationResult> results = new List<IValidationResult>();

        ////    return results;
        ////}
    }

    internal class ValidateHelper : ValidateHelperBase
    {
        private readonly Dictionary<string, List<(string Version, IQActionsQAction QAction)>> packagesWithVersions =
            new Dictionary<string, List<(string Version, IQActionsQAction QAction)>>(StringComparer.OrdinalIgnoreCase);

        private readonly HashSet<(IQActionsQAction QAction, string PackageName, string DllName)> reportedFilesConflicts =
            new HashSet<(IQActionsQAction QAction, string PackageName, string DllName)>();

        private readonly HashSet<(IQActionsQAction QAction, string PackageName)> reportedIncompatibleTfms =
            new HashSet<(IQActionsQAction QAction, string PackageName)>();

        public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results) : base(test, context, results)
        {
        }

        public void ValidateQActions()
        {
            foreach ((CompiledQActionProject projectData, IQActionsQAction qaction) in context.EachQActionProject(allowBuildErrors: true))
            {
                if (String.IsNullOrWhiteSpace(projectData?.Project?.FilePath))
                {
                    continue;
                }

                Project project;
                try
                {
                    project = Project.Load(projectData.Project.FilePath);
                }
                catch (FileNotFoundException)
                {
                    continue;
                }

                NuGetAssetsInfo assets = NuGetAssetsHelper.LoadAssets(project);
                HashSet<string> directPackageIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (project.PackageReferences.Any())
                {
                    CheckPackageReferences(project, qaction, directPackageIds);
                }

                CheckAssemblyReferences(project, qaction);

                if (assets != null)
                {
                    CheckAssets(project, qaction, assets, directPackageIds);
                }
            }

            CheckUnconsolidatedPackages();
        }

        private void CheckPackageReferences(Project project, IQActionsQAction qaction, HashSet<string> directPackageIds)
        {
            if (!project.PackageReferences.Any(package => package.Name.Equals("Skyline.DataMiner.Utils.SecureCoding.Analyzers", StringComparison.OrdinalIgnoreCase)))
            {
                var missingSecureCodingError = Error.MissingSecureCoding(
                    test,
                    qaction,
                    qaction,
                    qaction.Id?.RawValue);

                results.Add(missingSecureCodingError);
            }

            foreach (PackageReference packageReference in project.PackageReferences)
            {
                directPackageIds.Add(packageReference.Name);
                AddPackageVersion(packageReference.Name, packageReference.Version, qaction);

                if (!NuGetAssetsHelper.IsDevPackOrFilesPackage(packageReference.Name) &&
                    NuGetAssetsHelper.TryGetFilesAssemblyByPackageId(packageReference.Name, out DataMinerFilesAssembly filesEntry))
                {
                    AddFilesConflict(qaction, packageReference.Name, filesEntry.DllName);
                }
            }
        }

        private void CheckAssemblyReferences(Project project, IQActionsQAction qaction)
        {
            foreach (Reference reference in project.References)
            {
                if (String.IsNullOrWhiteSpace(reference.HintPath) ||
                    NuGetAssetsHelper.IsHintPathDataMinerFiles(reference.HintPath))
                {
                    continue;
                }

                string dllName = reference.GetDllName();
                if (NuGetAssetsHelper.TryGetFilesAssemblyByDllName(dllName, out DataMinerFilesAssembly filesEntry))
                {
                    string displayName = GetReferenceDisplayName(reference, filesEntry.DllName);
                    AddFilesConflict(qaction, displayName, filesEntry.DllName);
                }
            }
        }

        private void CheckAssets(Project project, IQActionsQAction qaction, NuGetAssetsInfo assets, HashSet<string> directPackageIds)
        {
            foreach (NuGetTargetPackage pkg in assets.ResolvedPackages.Values)
            {
                if (!directPackageIds.Contains(pkg.Id) && !String.IsNullOrWhiteSpace(pkg.Version))
                {
                    AddPackageVersion(pkg.Id, pkg.Version, qaction);
                }
            }

            CheckAssetsFilesConflicts(qaction, assets);
            CheckAssetsTargetFrameworkCompatibility(project, qaction, assets);
        }

        private void CheckAssetsFilesConflicts(IQActionsQAction qaction, NuGetAssetsInfo assets)
        {
            Dictionary<string, List<NuGetVersion>> expectedDevVersionsByPackageId =
                new Dictionary<string, List<NuGetVersion>>(StringComparer.OrdinalIgnoreCase);

            foreach (NuGetTargetPackage pkg in assets.ResolvedPackages.Values)
            {
                if (!NuGetAssetsHelper.IsDevPackPackage(pkg.Id))
                {
                    continue;
                }

                foreach (KeyValuePair<string, string> dep in pkg.Dependencies)
                {
                    if (!NuGetAssetsHelper.TryGetFilesAssemblyByPackageId(dep.Key, out _))
                    {
                        continue;
                    }

                    if (!NuGetAssetsHelper.TryParseNuGetVersion(dep.Value, out NuGetVersion expectedVersion))
                    {
                        continue;
                    }

                    if (!expectedDevVersionsByPackageId.TryGetValue(dep.Key, out List<NuGetVersion> expectedList))
                    {
                        expectedList = new List<NuGetVersion>();
                        expectedDevVersionsByPackageId.Add(dep.Key, expectedList);
                    }

                    expectedList.Add(expectedVersion);
                }
            }

            foreach (NuGetTargetPackage pkg in assets.ResolvedPackages.Values)
            {
                if (NuGetAssetsHelper.IsDevPackOrFilesPackage(pkg.Id))
                {
                    continue;
                }

                if (NuGetAssetsHelper.TryGetFilesAssemblyByPackageId(pkg.Id, out DataMinerFilesAssembly knownEntry))
                {
                    if (!expectedDevVersionsByPackageId.TryGetValue(pkg.Id, out List<NuGetVersion> expectedVersions) ||
                        expectedVersions.Count == 0)
                    {
                        AddFilesConflict(qaction, pkg.Id, knownEntry.DllName);
                    }
                    else if (NuGetAssetsHelper.TryParseNuGetVersion(pkg.Version, out NuGetVersion resolvedVersion))
                    {
                        if (!expectedVersions.Any(expected => expected.Equals(resolvedVersion)))
                        {
                            AddFilesConflict(qaction, pkg.Id, knownEntry.DllName);
                        }
                    }
                    else if (!expectedVersions.Any(expected => String.Equals(expected.ToNormalizedString(), pkg.Version, StringComparison.OrdinalIgnoreCase)))
                    {
                        AddFilesConflict(qaction, pkg.Id, knownEntry.DllName);
                    }

                    continue;
                }

                foreach (string assetPath in pkg.RuntimeAssets.Concat(pkg.CompileAssets))
                {
                    string assetFileName = GetAssetFileName(assetPath);
                    if (NuGetAssetsHelper.TryGetFilesAssemblyByDllName(assetFileName, out DataMinerFilesAssembly shippedEntry))
                    {
                        AddFilesConflict(qaction, pkg.Id, shippedEntry.DllName);
                    }
                }
            }
        }

        private void CheckAssetsTargetFrameworkCompatibility(Project project, IQActionsQAction qaction, NuGetAssetsInfo assets)
        {
            string targetFrameworkDisplay = !String.IsNullOrWhiteSpace(project.TargetFrameworkMoniker)
                ? project.TargetFrameworkMoniker
                : (assets.TargetName ?? String.Empty);

            foreach (NuGetAssetsLogEntry log in assets.IncompatibleLogs)
            {
                AddIncompatibleTfm(qaction, log.LibraryId, targetFrameworkDisplay);
            }

            bool hasProjectNetFx = NuGetAssetsHelper.TryParseNetFrameworkVersion(project.TargetFrameworkMoniker, out Version projectNetFxVersion);

            foreach (NuGetTargetPackage pkg in assets.ResolvedPackages.Values)
            {
                if (hasProjectNetFx)
                {
                    foreach (string assetPath in pkg.RuntimeAssets.Concat(pkg.CompileAssets))
                    {
                        if (NuGetAssetsHelper.IsAssetPathIncompatibleWithNetFramework(assetPath, projectNetFxVersion))
                        {
                            AddIncompatibleTfm(qaction, pkg.Id, targetFrameworkDisplay);
                            break;
                        }
                    }
                }

                if (!pkg.HasAnyTargetAssets && pkg.LibraryHasLibOrRefDlls)
                {
                    AddIncompatibleTfm(qaction, pkg.Id, targetFrameworkDisplay);
                }
            }
        }

        private void CheckUnconsolidatedPackages()
        {
            foreach (KeyValuePair<string, List<(string Version, IQActionsQAction QAction)>> packagesWithVersion in packagesWithVersions)
            {
                string packageName = packagesWithVersion.Key;

                if (packagesWithVersion.Value.Select(tuple => tuple.Version).Distinct().Count() <= 1)
                {
                    // No multiple versions found.
                    continue;
                }

                IValidationResult mainError = Error.UnconsolidatedPackageReference(
                    test,
                    context.ProtocolModel.Protocol.QActions,
                    context.ProtocolModel.Protocol.QActions,
                    packageName);

                foreach ((string version, IQActionsQAction qAction) in packagesWithVersion.Value)
                {
                    mainError.WithSubResults(Error.UnconsolidatedPackageReference_Sub(test, qAction, qAction, qAction.Id.RawValue, packageName, version));
                }

                results.Add(mainError);
            }
        }

        private void AddPackageVersion(string packageName, string version, IQActionsQAction qaction)
        {
            if (!packagesWithVersions.TryGetValue(packageName, out var list))
            {
                list = new List<(string Version, IQActionsQAction QAction)>();
                packagesWithVersions.Add(packageName, list);
            }

            list.Add((version, qaction));
        }

        private void AddFilesConflict(IQActionsQAction qaction, string packageName, string dllName)
        {
            if (String.IsNullOrWhiteSpace(packageName) || String.IsNullOrWhiteSpace(dllName))
            {
                return;
            }

            var dedupKey = (qaction, packageName.ToLowerInvariant(), dllName.ToLowerInvariant());
            if (!reportedFilesConflicts.Add(dedupKey))
            {
                return;
            }

            results.Add(Error.FilesFolderDllConflict(test, qaction, qaction, packageName, dllName, qaction.Id?.RawValue));
        }

        private void AddIncompatibleTfm(IQActionsQAction qaction, string packageName, string targetFramework)
        {
            if (String.IsNullOrWhiteSpace(packageName))
            {
                return;
            }

            var dedupKey = (qaction, packageName.ToLowerInvariant());
            if (!reportedIncompatibleTfms.Add(dedupKey))
            {
                return;
            }

            results.Add(Error.IncompatibleNuGetTargetFramework(test, qaction, qaction, packageName, targetFramework, qaction.Id?.RawValue));
        }

        private static string GetReferenceDisplayName(Reference reference, string fallbackDllName)
        {
            if (String.IsNullOrWhiteSpace(reference.Name))
            {
                return fallbackDllName;
            }

            int commaIndex = reference.Name.IndexOf(',');
            string simpleName = commaIndex >= 0 ? reference.Name.Substring(0, commaIndex) : reference.Name;
            simpleName = simpleName.Trim();

            return String.IsNullOrWhiteSpace(simpleName) ? fallbackDllName : simpleName;
        }

        private static string GetAssetFileName(string assetPath)
        {
            if (String.IsNullOrWhiteSpace(assetPath))
            {
                return String.Empty;
            }

            string normalized = assetPath.Replace('\\', '/');
            int lastSlash = normalized.LastIndexOf('/');
            return lastSlash >= 0 ? normalized.Substring(lastSlash + 1) : normalized;
        }
    }
}