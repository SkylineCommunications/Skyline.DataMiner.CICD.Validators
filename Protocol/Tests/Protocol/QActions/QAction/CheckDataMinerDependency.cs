namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.QAction.CheckDataMinerDependency
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    using NuGet.Versioning;

    using Skyline.DataMiner.CICD.Assemblers.Common.VisualStudio.Projects;
    using Skyline.DataMiner.CICD.Common;
    using Skyline.DataMiner.CICD.Models.Protocol;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckDataMinerDependency, Category.QAction)]
    internal class CheckDataMinerDependency : IValidate/*, ICodeFix, ICompare*/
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
            foreach ((CompiledQActionProject projectData, IQActionsQAction qaction) in context.EachQActionProject(true))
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

                helper.CheckTargetFramework(project.TargetFrameworkMoniker, qaction);
                helper.CheckDevPack(project, qaction);
            }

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
        private readonly string minReqVersionTag;
        private readonly Version minVersion;

        public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results) : base(test, context, results)
        {
            minReqVersionTag = context.ProtocolModel.Protocol?.Compliancies?.MinimumRequiredVersion?.Value;
            if (!DataMinerVersion.TryParse(minReqVersionTag, out DataMinerVersion version))
            {
                // Default in case tag is not present.
                version = context.ValidatorSettings.MinimumSupportedDataMinerVersion;
            }

            minVersion = new Version(version.Major, version.Minor, version.Build);
        }

        public void CheckTargetFramework(string targetFrameworkMoniker, IQActionsQAction qAction)
        {
            if (String.IsNullOrWhiteSpace(targetFrameworkMoniker))
            {
                return;
            }

            if (!NuGetAssetsHelper.IsSupportedQActionTargetFramework(targetFrameworkMoniker))
            {
                results.Add(Error.UnsupportedTargetFramework(test, qAction, qAction, targetFrameworkMoniker, qAction.Id?.RawValue));
            }
        }

        public void CheckDevPack(Project project, IQActionsQAction qAction)
        {
            NuGetAssetsInfo assets = NuGetAssetsHelper.LoadAssets(project);
            HashSet<string> directPackageIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (PackageReference dmPack in project.PackageReferences)
            {
                directPackageIds.Add(dmPack.Name);

                if (!NuGetAssetsHelper.IsDevPackOrFilesPackage(dmPack.Name))
                {
                    continue;
                }

                string versionToCheck = dmPack.Version;
                if (assets != null &&
                    assets.ResolvedPackages.TryGetValue(dmPack.Name, out NuGetTargetPackage resolvedPkg) &&
                    IsHigherVersion(resolvedPkg.Version, versionToCheck))
                {
                    versionToCheck = resolvedPkg.Version;
                }

                CheckPackageVersion(dmPack.Name, versionToCheck, qAction);
            }

            if (assets == null)
            {
                return;
            }

            Dictionary<string, HashSet<string>> dependentsByPackageId = BuildDependentsLookup(assets);
            HashSet<string> rootPackageIds = new HashSet<string>(directPackageIds, StringComparer.OrdinalIgnoreCase);
            foreach (string dep in assets.DirectProjectDependencies)
            {
                rootPackageIds.Add(dep);
            }

            foreach (NuGetTargetPackage pkg in assets.ResolvedPackages.Values)
            {
                if (directPackageIds.Contains(pkg.Id) || !NuGetAssetsHelper.IsDevPackOrFilesPackage(pkg.Id))
                {
                    continue;
                }

                if (IsSolelyDependencyOfDevPack(pkg.Id, rootPackageIds, dependentsByPackageId, new HashSet<string>(StringComparer.OrdinalIgnoreCase)))
                {
                    continue;
                }

                CheckPackageVersion(pkg.Id, pkg.Version, qAction);
            }
        }

        private void CheckPackageVersion(string packageName, string packageVersionRaw, IQActionsQAction qAction)
        {
            if (!TryParseMajorMinorBuild(packageVersionRaw, out Version packageVersion))
            {
                // Unable to parse the version of the DevPack.
                return;
            }

            /*
             * MinimumRequiredVersion = 10.2.0.0 - XXXXX
             *  minVersion == 10.2.0
             *
             * Package Reference = 10.2.0.5 (CU or rerun of package creation)
             *  packageVersion == 10.2.0
             */

            if (minVersion < packageVersion)
            {
                results.Add(Error.MismatchDevPack(test, qAction, qAction, packageName, packageVersionRaw, minReqVersionTag, qAction.Id?.RawValue));
            }
        }

        private static Dictionary<string, HashSet<string>> BuildDependentsLookup(NuGetAssetsInfo assets)
        {
            Dictionary<string, HashSet<string>> dependentsByPackageId = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (NuGetTargetPackage pkg in assets.ResolvedPackages.Values)
            {
                foreach (string depId in pkg.Dependencies.Keys)
                {
                    AddDependent(dependentsByPackageId, depId, pkg.Id);
                }
            }

            foreach (NuGetTargetProject proj in assets.ResolvedProjects)
            {
                foreach (string depId in proj.Dependencies.Keys)
                {
                    AddDependent(dependentsByPackageId, depId, proj.Id);
                }
            }

            return dependentsByPackageId;
        }

        private static void AddDependent(Dictionary<string, HashSet<string>> dependentsByPackageId, string targetPackageId, string parentId)
        {
            if (!dependentsByPackageId.TryGetValue(targetPackageId, out HashSet<string> parents))
            {
                parents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                dependentsByPackageId.Add(targetPackageId, parents);
            }

            parents.Add(parentId);
        }

        private static bool IsSolelyDependencyOfDevPack(
            string packageId,
            HashSet<string> rootPackageIds,
            Dictionary<string, HashSet<string>> dependentsByPackageId,
            HashSet<string> visiting)
        {
            if (rootPackageIds.Contains(packageId))
            {
                return false;
            }

            if (!dependentsByPackageId.TryGetValue(packageId, out HashSet<string> parents) || parents.Count == 0)
            {
                return false;
            }

            if (!visiting.Add(packageId))
            {
                return true;
            }

            foreach (string parentId in parents)
            {
                if (NuGetAssetsHelper.IsDevPackPackage(parentId))
                {
                    continue;
                }

                if (NuGetAssetsHelper.IsDevPackOrFilesPackage(parentId) &&
                    IsSolelyDependencyOfDevPack(parentId, rootPackageIds, dependentsByPackageId, visiting))
                {
                    continue;
                }

                visiting.Remove(packageId);
                return false;
            }

            visiting.Remove(packageId);
            return true;
        }

        private static bool IsHigherVersion(string candidate, string baseline)
        {
            if (!NuGetAssetsHelper.TryParseNuGetVersion(candidate, out NuGetVersion candidateVersion))
            {
                return false;
            }

            if (!NuGetAssetsHelper.TryParseNuGetVersion(baseline, out NuGetVersion baselineVersion))
            {
                return true;
            }

            return candidateVersion > baselineVersion;
        }

        private static bool TryParseMajorMinorBuild(string versionString, out Version normalizedVersion)
        {
            normalizedVersion = null;
            if (String.IsNullOrWhiteSpace(versionString))
            {
                return false;
            }

            if (Version.TryParse(versionString, out Version v))
            {
                normalizedVersion = new Version(v.Major, v.Minor < 0 ? 0 : v.Minor, v.Build < 0 ? 0 : v.Build);
                return true;
            }

            if (NuGetAssetsHelper.TryParseNuGetVersion(versionString, out NuGetVersion nuGetVersion))
            {
                normalizedVersion = new Version(nuGetVersion.Major, nuGetVersion.Minor, nuGetVersion.Patch);
                return true;
            }

            return false;
        }
    }
}