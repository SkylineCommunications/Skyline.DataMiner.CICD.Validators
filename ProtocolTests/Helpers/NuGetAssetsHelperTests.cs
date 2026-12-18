namespace ProtocolTests.Helpers
{
    using System;
    using System.IO;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Assemblers.Common.VisualStudio.Projects;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;

    [TestClass]
    public class NuGetAssetsHelperTests
    {
        [TestMethod]
        [DataRow(".NETFramework,Version=v4.6.2", true)]
        [DataRow(".NETFramework,Version=4.6.2", true)]
        [DataRow(".NETFramework,Version=v4.7", true)]
        [DataRow(".NETFramework,Version=v4.7.1", true)]
        [DataRow(".NETFramework,Version=v4.7.2", true)]
        [DataRow(".NETFramework,Version=v4.8", true)]
        [DataRow(".NETFramework,Version=4.8", true)]
        [DataRow(".NETFramework,Version=v4.6.1", false)]
        [DataRow(".NETFramework,Version=v4.5", false)]
        [DataRow(".NETFramework,Version=v4.8.1", false)]
        [DataRow(".NETCoreApp,Version=v8.0", false)]
        [DataRow(".NETStandard,Version=v2.0", false)]
        [DataRow("", true)]
        public void IsSupportedQActionTargetFramework_ReturnsExpected(string tfm, bool expected)
        {
            NuGetAssetsHelper.IsSupportedQActionTargetFramework(tfm).Should().Be(expected);
        }

        [TestMethod]
        [DataRow(@"C:\Skyline DataMiner\Files\Newtonsoft.Json.dll", true)]
        [DataRow(@"../packages/Skyline.DataMiner.Files.Newtonsoft.Json.13.0.2/lib/net48/Newtonsoft.Json.dll", true)]
        [DataRow(@"..\packages\Skyline.DataMiner.Dev.Common.10.2.0\lib\net48\Newtonsoft.Json.dll", true)]
        [DataRow(@"Dlls\Newtonsoft.Json.dll", false)]
        [DataRow(@"..\packages\Newtonsoft.Json.13.0.3\lib\net45\Newtonsoft.Json.dll", false)]
        [DataRow("", false)]
        public void IsHintPathDataMinerFiles_ReturnsExpected(string hintPath, bool expected)
        {
            NuGetAssetsHelper.IsHintPathDataMinerFiles(hintPath).Should().Be(expected);
        }

        [TestMethod]
        [DataRow("lib/net48/Foo.dll", "4.8", false)]
        [DataRow("lib/net462/Foo.dll", "4.8", false)]
        [DataRow("lib/netstandard2.0/Foo.dll", "4.6.2", false)]
        [DataRow("lib/portable-net45+win8/Foo.dll", "4.6.2", false)]
        [DataRow("lib/net48/Foo.dll", "4.6.2", true)]
        [DataRow("lib/net481/Foo.dll", "4.8", true)]
        [DataRow("lib/net5.0/Foo.dll", "4.8", true)]
        [DataRow("lib/net8.0-windows/Foo.dll", "4.8", true)]
        [DataRow("ref/netcoreapp3.1/Foo.dll", "4.8", true)]
        [DataRow("lib/netstandard2.1/Foo.dll", "4.8", true)]
        public void IsAssetPathIncompatibleWithNetFramework_ReturnsExpected(string assetPath, string projectNetFx, bool expected)
        {
            Version version = Version.Parse(projectNetFx);
            NuGetAssetsHelper.IsAssetPathIncompatibleWithNetFramework(assetPath, version).Should().Be(expected);
        }

        [TestMethod]
        public void LoadAssets_MalformedJson_ReturnsNullWithoutThrowing()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "ValidatorAssetsTest_" + Guid.NewGuid().ToString("N"));
            try
            {
                string objDir = Path.Combine(tempDir, "obj");
                Directory.CreateDirectory(objDir);

                string csprojPath = Path.Combine(tempDir, "QAction_1.csproj");
                File.WriteAllText(
                    csprojPath,
                    "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net48</TargetFramework></PropertyGroup></Project>");
                File.WriteAllText(Path.Combine(objDir, "project.assets.json"), "{ invalid json !!!");

                Project project = Project.Load(csprojPath);
                NuGetAssetsHelper.LoadAssets(project).Should().BeNull();
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }
    }
}
