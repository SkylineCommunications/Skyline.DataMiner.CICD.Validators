namespace Skyline.DataMiner.CICD.Validators.Protocol.Helpers
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Xml.Linq;

    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    using NuGet.Versioning;

    using Skyline.DataMiner.CICD.Assemblers.Common.VisualStudio.Projects;
    using Skyline.DataMiner.CICD.FileSystem;

    internal sealed class DataMinerFilesAssembly
    {
        public DataMinerFilesAssembly(string dllName, params string[] knownPackageIds)
        {
            DllName = dllName;
            KnownPackageIds = knownPackageIds ?? Array.Empty<string>();
        }

        public string DllName { get; }

        public IReadOnlyList<string> KnownPackageIds { get; }
    }

    internal sealed class NuGetAssetsLogEntry
    {
        public NuGetAssetsLogEntry(string code, string libraryId, IReadOnlyList<string> targetGraphs)
        {
            Code = code;
            LibraryId = libraryId;
            TargetGraphs = targetGraphs ?? Array.Empty<string>();
        }

        public string Code { get; }

        public string LibraryId { get; }

        public IReadOnlyList<string> TargetGraphs { get; }
    }

    internal sealed class NuGetTargetProject
    {
        public NuGetTargetProject(string id, string version, IReadOnlyDictionary<string, string> dependencies)
        {
            Id = id;
            Version = version;
            Dependencies = dependencies ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        public string Id { get; }

        public string Version { get; }

        public IReadOnlyDictionary<string, string> Dependencies { get; }
    }

    internal sealed class NuGetTargetPackage
    {
        public NuGetTargetPackage(
            string id,
            string version,
            IReadOnlyDictionary<string, string> dependencies,
            IReadOnlyList<string> compileAssets,
            IReadOnlyList<string> runtimeAssets,
            bool hasAnyTargetAssets,
            bool libraryHasLibOrRefDlls)
        {
            Id = id;
            Version = version;
            Dependencies = dependencies ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            CompileAssets = compileAssets ?? Array.Empty<string>();
            RuntimeAssets = runtimeAssets ?? Array.Empty<string>();
            HasAnyTargetAssets = hasAnyTargetAssets;
            LibraryHasLibOrRefDlls = libraryHasLibOrRefDlls;
        }

        public string Id { get; }

        public string Version { get; }

        public IReadOnlyDictionary<string, string> Dependencies { get; }

        public IReadOnlyList<string> CompileAssets { get; }

        public IReadOnlyList<string> RuntimeAssets { get; }

        public bool HasAnyTargetAssets { get; }

        public bool LibraryHasLibOrRefDlls { get; }
    }

    internal sealed class NuGetAssetsInfo
    {
        public NuGetAssetsInfo(
            string targetName,
            IReadOnlyDictionary<string, NuGetTargetPackage> resolvedPackages,
            IReadOnlyList<NuGetTargetProject> resolvedProjects,
            IReadOnlyList<string> directProjectDependencies,
            IReadOnlyList<NuGetAssetsLogEntry> incompatibleLogs)
        {
            TargetName = targetName;
            ResolvedPackages = resolvedPackages ?? new Dictionary<string, NuGetTargetPackage>(StringComparer.OrdinalIgnoreCase);
            ResolvedProjects = resolvedProjects ?? Array.Empty<NuGetTargetProject>();
            DirectProjectDependencies = directProjectDependencies ?? Array.Empty<string>();
            IncompatibleLogs = incompatibleLogs ?? Array.Empty<NuGetAssetsLogEntry>();
        }

        public string TargetName { get; }

        public IReadOnlyDictionary<string, NuGetTargetPackage> ResolvedPackages { get; }

        public IReadOnlyList<NuGetTargetProject> ResolvedProjects { get; }

        public IReadOnlyList<string> DirectProjectDependencies { get; }

        public IReadOnlyList<NuGetAssetsLogEntry> IncompatibleLogs { get; }
    }

    internal static class NuGetAssetsHelper
    {
        private static readonly Version MinSupportedNetFrameworkVersion = new Version(4, 6, 2);
        private static readonly Version MaxSupportedNetFrameworkVersion = new Version(4, 8, 0);

        private static readonly string[] TargetAssetKeys =
        {
            "compile",
            "runtime",
            "frameworkAssemblies",
            "frameworkReferences",
            "dependencies",
            "build",
            "buildMultiTargeting",
            "contentFiles",
            "tools",
            "native",
            "runtimeTargets",
            "resource",
            "embed"
        };

        public static readonly IReadOnlyList<DataMinerFilesAssembly> KnownFilesAssemblies = new[]
        {
            new DataMinerFilesAssembly("Newtonsoft.Json.dll", "Newtonsoft.Json"),
        };

        public static bool IsDevPackPackage(string packageId)
        {
            if (String.IsNullOrWhiteSpace(packageId))
            {
                return false;
            }

            return packageId.StartsWith("Skyline.DataMiner.Dev.", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsDevPackOrFilesPackage(string packageId)
        {
            if (String.IsNullOrWhiteSpace(packageId))
            {
                return false;
            }

            return packageId.StartsWith("Skyline.DataMiner.Dev.", StringComparison.OrdinalIgnoreCase) ||
                   packageId.StartsWith("Skyline.DataMiner.Files.", StringComparison.OrdinalIgnoreCase) ||
                   String.Equals(packageId, "Skyline.DataMiner.Files", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsHintPathDataMinerFiles(string hintPath)
        {
            if (String.IsNullOrWhiteSpace(hintPath))
            {
                return false;
            }

            string normalized = hintPath.Replace('/', '\\');

            return normalized.IndexOf("Skyline.DataMiner.Dev.", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   normalized.IndexOf("Skyline.DataMiner.Files.", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   normalized.IndexOf(@"\Skyline DataMiner\Files\", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   normalized.StartsWith(@"Skyline DataMiner\Files\", StringComparison.OrdinalIgnoreCase);
        }

        public static bool TryGetFilesAssemblyByPackageId(string packageId, out DataMinerFilesAssembly entry)
        {
            entry = null;
            if (String.IsNullOrWhiteSpace(packageId))
            {
                return false;
            }

            foreach (DataMinerFilesAssembly candidate in KnownFilesAssemblies)
            {
                foreach (string knownId in candidate.KnownPackageIds)
                {
                    if (String.Equals(knownId, packageId, StringComparison.OrdinalIgnoreCase))
                    {
                        entry = candidate;
                        return true;
                    }
                }
            }

            return false;
        }

        public static bool TryGetFilesAssemblyByDllName(string dllName, out DataMinerFilesAssembly entry)
        {
            entry = null;
            if (String.IsNullOrWhiteSpace(dllName))
            {
                return false;
            }

            foreach (DataMinerFilesAssembly candidate in KnownFilesAssemblies)
            {
                if (String.Equals(candidate.DllName, dllName, StringComparison.OrdinalIgnoreCase))
                {
                    entry = candidate;
                    return true;
                }
            }

            return false;
        }

        public static bool IsSupportedQActionTargetFramework(string targetFrameworkMoniker)
        {
            if (String.IsNullOrWhiteSpace(targetFrameworkMoniker))
            {
                return true;
            }

            if (!TryParseFrameworkMoniker(targetFrameworkMoniker, out string identifier, out Version version))
            {
                return false;
            }

            if (!String.Equals(identifier, ".NETFramework", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return version >= MinSupportedNetFrameworkVersion && version <= MaxSupportedNetFrameworkVersion;
        }

        public static bool TryParseNetFrameworkVersion(string tfmOrMoniker, out Version normalizedVersion)
        {
            normalizedVersion = null;
            if (!TryParseFrameworkMoniker(tfmOrMoniker, out string identifier, out Version version))
            {
                return false;
            }

            if (!String.Equals(identifier, ".NETFramework", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            normalizedVersion = version;
            return true;
        }

        public static bool IsAssetPathIncompatibleWithNetFramework(string assetPath, Version projectNetFxVersion)
        {
            if (String.IsNullOrWhiteSpace(assetPath) || projectNetFxVersion == null)
            {
                return false;
            }

            Version normalizedProjectNetFxVersion = NormalizeVersion(projectNetFxVersion);

            string normalized = assetPath.Replace('\\', '/');
            string[] segments = normalized.Split('/');
            if (segments.Length < 3)
            {
                return false;
            }

            if (!String.Equals(segments[0], "lib", StringComparison.OrdinalIgnoreCase) &&
                !String.Equals(segments[0], "ref", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string folder = segments[1];
            if (String.IsNullOrWhiteSpace(folder) ||
                folder.StartsWith("portable-", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!TryParseFrameworkMoniker(folder, out string identifier, out Version assetVersion))
            {
                return false;
            }

            if (String.Equals(identifier, ".NETCoreApp", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (String.Equals(identifier, ".NETStandard", StringComparison.OrdinalIgnoreCase))
            {
                if (assetVersion >= new Version(2, 1, 0))
                {
                    return true;
                }

                if (assetVersion >= new Version(1, 4, 0))
                {
                    return normalizedProjectNetFxVersion < new Version(4, 6, 1);
                }

                if (assetVersion >= new Version(1, 3, 0))
                {
                    return normalizedProjectNetFxVersion < new Version(4, 6, 0);
                }

                return normalizedProjectNetFxVersion < new Version(4, 5, 0);
            }

            if (String.Equals(identifier, ".NETFramework", StringComparison.OrdinalIgnoreCase))
            {
                return assetVersion > normalizedProjectNetFxVersion;
            }

            return false;
        }

        public static bool TryParseFrameworkMoniker(string tfmOrShort, out string frameworkIdentifier, out Version normalizedVersion)
        {
            frameworkIdentifier = null;
            normalizedVersion = null;

            if (String.IsNullOrWhiteSpace(tfmOrShort))
            {
                return false;
            }

            string trimmed = tfmOrShort.Trim();

            // Strip RID if present (e.g., "net48/win-x86" or ".NETFramework,Version=v4.8/win-x86")
            int slashIndex = trimmed.IndexOf('/');
            if (slashIndex >= 0)
            {
                trimmed = trimmed.Substring(0, slashIndex).Trim();
            }

            if (trimmed.IndexOf(',') >= 0)
            {
                string[] parts = trimmed.Split(',');
                string id = parts[0].Trim();
                if (String.IsNullOrWhiteSpace(id))
                {
                    return false;
                }

                string versionStr = null;
                for (int i = 1; i < parts.Length; i++)
                {
                    string part = parts[i].Trim();
                    if (part.StartsWith("Version=", StringComparison.OrdinalIgnoreCase))
                    {
                        versionStr = part.Substring("Version=".Length).Trim();
                        if (versionStr.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                        {
                            versionStr = versionStr.Substring(1);
                        }
                    }
                    else if (part.StartsWith("Profile=", StringComparison.OrdinalIgnoreCase))
                    {
                        string profile = part.Substring("Profile=".Length).Trim();
                        if (!String.IsNullOrWhiteSpace(profile))
                        {
                            return false;
                        }
                    }
                }

                if (String.IsNullOrWhiteSpace(versionStr) || !Version.TryParse(versionStr, out Version parsed))
                {
                    return false;
                }

                frameworkIdentifier = id;
                normalizedVersion = NormalizeVersion(parsed);
                return true;
            }

            if (trimmed.StartsWith("portable-", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // Strip OS/profile suffix (e.g., "net8.0-windows", "net40-client")
            int dashIndex = trimmed.IndexOf('-');
            if (dashIndex >= 0)
            {
                trimmed = trimmed.Substring(0, dashIndex);
            }

            if (trimmed.StartsWith("netcoreapp", StringComparison.OrdinalIgnoreCase))
            {
                string verPart = trimmed.Substring("netcoreapp".Length);
                if (Version.TryParse(verPart, out Version parsed))
                {
                    frameworkIdentifier = ".NETCoreApp";
                    normalizedVersion = NormalizeVersion(parsed);
                    return true;
                }

                return false;
            }

            if (trimmed.StartsWith("netstandard", StringComparison.OrdinalIgnoreCase))
            {
                string verPart = trimmed.Substring("netstandard".Length);
                if (Version.TryParse(verPart, out Version parsed))
                {
                    frameworkIdentifier = ".NETStandard";
                    normalizedVersion = NormalizeVersion(parsed);
                    return true;
                }

                return false;
            }

            if (trimmed.StartsWith("net", StringComparison.OrdinalIgnoreCase) && trimmed.Length > 3)
            {
                string verPart = trimmed.Substring(3);
                if (verPart.IndexOf('.') >= 0)
                {
                    if (Version.TryParse(verPart, out Version parsed))
                    {
                        frameworkIdentifier = parsed.Major >= 5 ? ".NETCoreApp" : ".NETFramework";
                        normalizedVersion = NormalizeVersion(parsed);
                        return true;
                    }

                    return false;
                }

                if (verPart.All(Char.IsDigit))
                {
                    if (verPart.Length == 1)
                    {
                        int singleMajor = Int32.Parse(verPart);
                        frameworkIdentifier = singleMajor >= 5 ? ".NETCoreApp" : ".NETFramework";
                        normalizedVersion = new Version(singleMajor, 0, 0);
                        return true;
                    }

                    if (verPart.Length == 2)
                    {
                        int major = verPart[0] - '0';
                        int minor = verPart[1] - '0';
                        frameworkIdentifier = major >= 5 ? ".NETCoreApp" : ".NETFramework";
                        normalizedVersion = new Version(major, minor, 0);
                        return true;
                    }

                    if (verPart.Length == 3)
                    {
                        int major = verPart[0] - '0';
                        int minor = verPart[1] - '0';
                        int build = verPart[2] - '0';
                        frameworkIdentifier = major >= 5 ? ".NETCoreApp" : ".NETFramework";
                        normalizedVersion = new Version(major, minor, build);
                        return true;
                    }
                }
            }

            return false;
        }

        public static NuGetAssetsInfo LoadAssets(Project project)
        {
            string assetsPath = FindProjectAssetsFilePath(project);
            if (String.IsNullOrWhiteSpace(assetsPath))
            {
                return null;
            }

            JObject root;
            try
            {
                string json = FileSystem.Instance.File.ReadAllText(assetsPath);
                if (String.IsNullOrWhiteSpace(json))
                {
                    return null;
                }

                root = JObject.Parse(json);
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
            catch (JsonException)
            {
                return null;
            }

            string projectTfm = project?.TargetFrameworkMoniker;
            JProperty selectedTargetProp = SelectTargetProperty(root["targets"] as JObject, projectTfm);
            string targetName = selectedTargetProp?.Name;

            Dictionary<string, HashSet<string>> libraryFilesByKey = BuildLibraryFilesLookup(root["libraries"] as JObject);

            Dictionary<string, NuGetTargetPackage> resolvedPackages = new Dictionary<string, NuGetTargetPackage>(StringComparer.OrdinalIgnoreCase);
            List<NuGetTargetProject> resolvedProjects = new List<NuGetTargetProject>();

            if (selectedTargetProp?.Value is JObject targetEntries)
            {
                foreach (JProperty entryProp in targetEntries.Properties())
                {
                    if (!(entryProp.Value is JObject entryObj))
                    {
                        continue;
                    }

                    (string id, string version) = SplitPackageKey(entryProp.Name);
                    if (String.IsNullOrWhiteSpace(id))
                    {
                        continue;
                    }

                    string entryType = entryObj.Value<string>("type");
                    Dictionary<string, string> dependencies = ParseDependencies(entryObj["dependencies"] as JObject);

                    if (String.Equals(entryType, "project", StringComparison.OrdinalIgnoreCase))
                    {
                        resolvedProjects.Add(new NuGetTargetProject(id, version, dependencies));
                        continue;
                    }

                    if (!String.Equals(entryType, "package", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    List<string> compileAssets = ParseAssetKeys(entryObj["compile"] as JObject);
                    List<string> runtimeAssets = ParseAssetKeys(entryObj["runtime"] as JObject);
                    bool hasAnyTargetAssets = HasAnyTargetAssets(entryObj);
                    bool libraryHasLibOrRefDlls = HasLibraryLibOrRefDlls(libraryFilesByKey, entryProp.Name);

                    if (!resolvedPackages.ContainsKey(id))
                    {
                        resolvedPackages.Add(
                            id,
                            new NuGetTargetPackage(
                                id,
                                version,
                                dependencies,
                                compileAssets,
                                runtimeAssets,
                                hasAnyTargetAssets,
                                libraryHasLibOrRefDlls));
                    }
                }
            }

            List<string> directDeps = ParseDirectProjectDependencies(root, projectTfm);
            List<NuGetAssetsLogEntry> incompatibleLogs = ParseIncompatibleLogs(root["logs"] as JArray, targetName, projectTfm);

            return new NuGetAssetsInfo(targetName, resolvedPackages, resolvedProjects, directDeps, incompatibleLogs);
        }

        private static string FindProjectAssetsFilePath(Project project)
        {
            string projectPath = project?.Path;
            if (String.IsNullOrWhiteSpace(projectPath))
            {
                return null;
            }

            string projectDir = FileSystem.Instance.Path.GetDirectoryName(projectPath);
            if (String.IsNullOrWhiteSpace(projectDir))
            {
                return null;
            }

            string customBaseIntermediate = TryGetCustomBaseIntermediateOutputPath(projectPath, projectDir);
            if (!String.IsNullOrWhiteSpace(customBaseIntermediate))
            {
                string customAssetsPath = FileSystem.Instance.Path.Combine(customBaseIntermediate, "project.assets.json");
                if (FileSystem.Instance.File.Exists(customAssetsPath))
                {
                    return customAssetsPath;
                }
            }

            string defaultAssetsPath = FileSystem.Instance.Path.Combine(projectDir, "obj", "project.assets.json");
            if (FileSystem.Instance.File.Exists(defaultAssetsPath))
            {
                return defaultAssetsPath;
            }

            return null;
        }

        private static string TryGetCustomBaseIntermediateOutputPath(string projectPath, string projectDir)
        {
            try
            {
                if (!FileSystem.Instance.File.Exists(projectPath))
                {
                    return null;
                }

                string xml = FileSystem.Instance.File.ReadAllText(projectPath);
                if (String.IsNullOrWhiteSpace(xml))
                {
                    return null;
                }

                XDocument doc = XDocument.Parse(xml);
                XElement baseIntermediateElement = doc.Descendants()
                    .FirstOrDefault(e => String.Equals(e.Name.LocalName, "BaseIntermediateOutputPath", StringComparison.OrdinalIgnoreCase));

                if (baseIntermediateElement == null || String.IsNullOrWhiteSpace(baseIntermediateElement.Value))
                {
                    return null;
                }

                string raw = baseIntermediateElement.Value.Trim();
                raw = raw.Replace("$(MSBuildProjectDirectory)\\", String.Empty)
                         .Replace("$(MSBuildProjectDirectory)/", String.Empty)
                         .Replace("$(MSBuildProjectDirectory)", projectDir);

                if (raw.IndexOf("$(", StringComparison.Ordinal) >= 0)
                {
                    return null;
                }

                return FileSystem.Instance.Path.IsPathRooted(raw)
                    ? raw
                    : FileSystem.Instance.Path.Combine(projectDir, raw);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static JProperty SelectTargetProperty(JObject targetsObj, string projectTfm)
        {
            if (targetsObj == null)
            {
                return null;
            }

            List<JProperty> targetProps = targetsObj.Properties().ToList();
            if (targetProps.Count == 0)
            {
                return null;
            }

            if (!String.IsNullOrWhiteSpace(projectTfm) &&
                TryParseFrameworkMoniker(projectTfm, out string expectedId, out Version expectedVer))
            {
                // Prefer exact / normalized non-RID match first
                foreach (JProperty prop in targetProps)
                {
                    if (prop.Name.IndexOf('/') >= 0)
                    {
                        continue;
                    }

                    if (TryParseFrameworkMoniker(prop.Name, out string targetId, out Version targetVer) &&
                        String.Equals(expectedId, targetId, StringComparison.OrdinalIgnoreCase) &&
                        expectedVer.Equals(targetVer))
                    {
                        return prop;
                    }
                }

                // Fallback to RID-qualified match
                foreach (JProperty prop in targetProps)
                {
                    if (TryParseFrameworkMoniker(prop.Name, out string targetId, out Version targetVer) &&
                        String.Equals(expectedId, targetId, StringComparison.OrdinalIgnoreCase) &&
                        expectedVer.Equals(targetVer))
                    {
                        return prop;
                    }
                }
            }

            // Fallback: first non-RID target, or first target
            return targetProps.FirstOrDefault(p => p.Name.IndexOf('/') < 0) ?? targetProps[0];
        }

        private static Dictionary<string, HashSet<string>> BuildLibraryFilesLookup(JObject librariesObj)
        {
            Dictionary<string, HashSet<string>> lookup = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            if (librariesObj == null)
            {
                return lookup;
            }

            foreach (JProperty libProp in librariesObj.Properties())
            {
                if (!(libProp.Value is JObject libObj))
                {
                    continue;
                }

                JArray filesArray = libObj["files"] as JArray;
                if (filesArray == null || filesArray.Count == 0)
                {
                    continue;
                }

                HashSet<string> files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (JToken token in filesArray)
                {
                    string filePath = token.Value<string>();
                    if (!String.IsNullOrWhiteSpace(filePath))
                    {
                        files.Add(filePath);
                    }
                }

                if (files.Count > 0)
                {
                    lookup[libProp.Name] = files;
                }
            }

            return lookup;
        }

        private static bool HasLibraryLibOrRefDlls(Dictionary<string, HashSet<string>> libraryFilesByKey, string packageKey)
        {
            if (!libraryFilesByKey.TryGetValue(packageKey, out HashSet<string> files))
            {
                return false;
            }

            foreach (string file in files)
            {
                string normalized = file.Replace('\\', '/');
                if ((normalized.StartsWith("lib/", StringComparison.OrdinalIgnoreCase) ||
                     normalized.StartsWith("ref/", StringComparison.OrdinalIgnoreCase)) &&
                    normalized.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasAnyTargetAssets(JObject entryObj)
        {
            foreach (string key in TargetAssetKeys)
            {
                JToken token = entryObj[key];
                if (token == null)
                {
                    continue;
                }

                if (token is JObject obj && obj.HasValues)
                {
                    return true;
                }

                if (token is JArray arr && arr.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static Dictionary<string, string> ParseDependencies(JObject depsObj)
        {
            Dictionary<string, string> dependencies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (depsObj == null)
            {
                return dependencies;
            }

            foreach (JProperty prop in depsObj.Properties())
            {
                string versionOrRange = prop.Value?.Value<string>() ?? String.Empty;
                if (!String.IsNullOrWhiteSpace(prop.Name) && !dependencies.ContainsKey(prop.Name))
                {
                    dependencies.Add(prop.Name, versionOrRange);
                }
            }

            return dependencies;
        }

        private static List<string> ParseAssetKeys(JObject assetsObj)
        {
            List<string> keys = new List<string>();
            if (assetsObj == null)
            {
                return keys;
            }

            foreach (JProperty prop in assetsObj.Properties())
            {
                if (!String.IsNullOrWhiteSpace(prop.Name))
                {
                    keys.Add(prop.Name);
                }
            }

            return keys;
        }

        private static List<string> ParseDirectProjectDependencies(JObject root, string projectTfm)
        {
            List<string> directDeps = new List<string>();
            JObject frameworksObj = root["project"]?["frameworks"] as JObject;
            if (frameworksObj == null)
            {
                return directDeps;
            }

            JProperty matchedFramework = SelectTargetProperty(frameworksObj, projectTfm);
            if (matchedFramework?.Value is JObject frameworkObj &&
                frameworkObj["dependencies"] is JObject depsObj)
            {
                foreach (JProperty prop in depsObj.Properties())
                {
                    if (!String.IsNullOrWhiteSpace(prop.Name))
                    {
                        directDeps.Add(prop.Name);
                    }
                }
            }

            return directDeps;
        }

        private static List<NuGetAssetsLogEntry> ParseIncompatibleLogs(JArray logsArray, string selectedTargetName, string projectTfm)
        {
            List<NuGetAssetsLogEntry> logs = new List<NuGetAssetsLogEntry>();
            if (logsArray == null)
            {
                return logs;
            }

            foreach (JToken token in logsArray)
            {
                if (!(token is JObject logObj))
                {
                    continue;
                }

                string code = logObj.Value<string>("code");
                if (!String.Equals(code, "NU1201", StringComparison.OrdinalIgnoreCase) &&
                    !String.Equals(code, "NU1202", StringComparison.OrdinalIgnoreCase) &&
                    !String.Equals(code, "NU1203", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string libraryId = logObj.Value<string>("libraryId");
                if (String.IsNullOrWhiteSpace(libraryId))
                {
                    continue;
                }

                List<string> targetGraphs = new List<string>();
                if (logObj["targetGraphs"] is JArray graphsArray)
                {
                    foreach (JToken g in graphsArray)
                    {
                        string graphName = g.Value<string>();
                        if (!String.IsNullOrWhiteSpace(graphName))
                        {
                            targetGraphs.Add(graphName);
                        }
                    }
                }

                if (targetGraphs.Count > 0 && !TargetGraphsMatchProject(targetGraphs, selectedTargetName, projectTfm))
                {
                    continue;
                }

                logs.Add(new NuGetAssetsLogEntry(code, libraryId, targetGraphs));
            }

            return logs;
        }

        private static bool TargetGraphsMatchProject(List<string> targetGraphs, string selectedTargetName, string projectTfm)
        {
            foreach (string graph in targetGraphs)
            {
                if (!String.IsNullOrWhiteSpace(selectedTargetName) &&
                    String.Equals(graph, selectedTargetName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (!String.IsNullOrWhiteSpace(projectTfm) &&
                    TryParseFrameworkMoniker(projectTfm, out string expectedId, out Version expectedVer) &&
                    TryParseFrameworkMoniker(graph, out string graphId, out Version graphVer) &&
                    String.Equals(expectedId, graphId, StringComparison.OrdinalIgnoreCase) &&
                    expectedVer.Equals(graphVer))
                {
                    return true;
                }
            }

            return String.IsNullOrWhiteSpace(selectedTargetName) && String.IsNullOrWhiteSpace(projectTfm);
        }

        public static bool TryParseNuGetVersion(string versionOrRange, out NuGetVersion version)
        {
            version = null;
            if (String.IsNullOrWhiteSpace(versionOrRange))
            {
                return false;
            }

            if (NuGetVersion.TryParse(versionOrRange, out version))
            {
                return true;
            }

            if (VersionRange.TryParse(versionOrRange, out VersionRange range) && range.MinVersion != null)
            {
                version = range.MinVersion;
                return true;
            }

            return false;
        }

        private static (string id, string version) SplitPackageKey(string key)
        {
            if (String.IsNullOrWhiteSpace(key))
            {
                return (null, null);
            }

            int slashIndex = key.IndexOf('/');
            if (slashIndex <= 0 || slashIndex >= key.Length - 1)
            {
                return (key, String.Empty);
            }

            return (key.Substring(0, slashIndex), key.Substring(slashIndex + 1));
        }

        private static Version NormalizeVersion(Version v)
        {
            return new Version(
                v.Major,
                v.Minor < 0 ? 0 : v.Minor,
                v.Build < 0 ? 0 : v.Build);
        }
    }
}
