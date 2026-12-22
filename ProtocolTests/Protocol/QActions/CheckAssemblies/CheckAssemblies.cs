namespace ProtocolTests.Protocol.QActions.CheckAssemblies
{
    using System;
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.CheckAssemblies;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CheckAssemblies();

        #region Valid Checks

        [TestMethod]
        public void QAction_CheckAssemblies_Valid_XmlBased()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid",
                ExpectedResults = new List<IValidationResult>(),
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckAssemblies_Valid()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>(),
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckAssemblies_ValidWithAssets()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "ValidWithAssets",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>(),
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_SecureCoding_Valid()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>(),
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_SecureCoding_Invalid()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "MissingSecureCoding",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>
                {
                    Error.MissingSecureCoding(null, null, null, "1"),
                    Error.MissingSecureCoding(null, null, null, "2"),
                }
            };

            Generic.Validate(check, data);
        }

        #endregion

        #region Invalid Checks

        [TestMethod]
        [Ignore("Isn't really relevant and causes other checks to fail")]
        public void QAction_CheckAssemblies_UnconsolidatedPackageReference_XmlBased()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UnconsolidatedPackageReference",
                ExpectedResults = new List<IValidationResult>(),
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        [Ignore("Isn't really relevant and causes other checks to fail")]
        public void QAction_CheckAssemblies_SecureCoding_XmlBased()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "MissingSecureCoding",
                ExpectedResults = new List<IValidationResult>(),
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckAssemblies_UnconsolidatedPackageReference()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UnconsolidatedPackageReference",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UnconsolidatedPackageReference(null, null, null, "Skyline.DataMiner.Core.DataMinerSystem.Protocol").WithSubResults(
                        Error.UnconsolidatedPackageReference_Sub(null, null, null, "1", "Skyline.DataMiner.Core.DataMinerSystem.Protocol", "1.1.1.8"),
                        Error.UnconsolidatedPackageReference_Sub(null, null, null, "2", "Skyline.DataMiner.Core.DataMinerSystem.Protocol", "1.1.1.9")),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckAssemblies_TransitiveUnconsolidatedPackageReference()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "TransitiveUnconsolidatedPackageReference",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UnconsolidatedPackageReference(null, null, null, "SharedTransitivePkg").WithSubResults(
                        Error.UnconsolidatedPackageReference_Sub(null, null, null, "1", "SharedTransitivePkg", "1.2.0"),
                        Error.UnconsolidatedPackageReference_Sub(null, null, null, "2", "SharedTransitivePkg", "2.0.0")),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckAssemblies_FilesFolderDllConflict()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "FilesFolderDllConflict",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>
                {
                    Error.FilesFolderDllConflict(null, null, null, "Newtonsoft.Json", "Newtonsoft.Json.dll", "1"),
                    Error.FilesFolderDllConflict(null, null, null, "Newtonsoft.Json", "Newtonsoft.Json.dll", "2"),
                    Error.FilesFolderDllConflict(null, null, null, "Newtonsoft.Json", "Newtonsoft.Json.dll", "3"),
                    Error.FilesFolderDllConflict(null, null, null, "Skyline.BundledVendorLib", "Newtonsoft.Json.dll", "4"),
                    Error.FilesFolderDllConflict(null, null, null, "Newtonsoft.Json", "Newtonsoft.Json.dll", "4"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckAssemblies_FilesFolderDllConflictDirectSameVersion()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "FilesFolderDllConflictDirectSameVersion",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>
                {
                    Error.FilesFolderDllConflict(null, null, null, "Newtonsoft.Json", "Newtonsoft.Json.dll", "1"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckAssemblies_IncompatibleNuGetTargetFramework()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "IncompatibleNuGetTargetFramework",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>
                {
                    Error.IncompatibleNuGetTargetFramework(null, null, null, "Skyline.Net8OnlyPkg", ".NETFramework,Version=v4.8", "1"),
                    Error.IncompatibleNuGetTargetFramework(null, null, null, "Net8ProjectRef", ".NETFramework,Version=v4.8", "1"),
                    Error.IncompatibleNuGetTargetFramework(null, null, null, "SuppressedNet8Pkg", ".NETFramework,Version=v4.8", "1"),
                    Error.IncompatibleNuGetTargetFramework(null, null, null, "NetCoreAppPkg", ".NETFramework,Version=v4.8", "1"),
                    Error.IncompatibleNuGetTargetFramework(null, null, null, "NetStandard21Pkg", ".NETFramework,Version=v4.8", "1"),
                    Error.IncompatibleNuGetTargetFramework(null, null, null, "EmptyAssetsPkg", ".NETFramework,Version=v4.8", "1"),
                    Error.IncompatibleNuGetTargetFramework(null, null, null, "Skyline.Net48OnlyPkg", ".NETFramework,Version=v4.6.2", "2"),
                }
            };

            Generic.Validate(check, data);
        }

        #endregion
    }

    [TestClass]
    public class ErrorMessages
    {
        [TestMethod]
        public void QAction_CheckAssemblies_UnconsolidatedPackageReference()
        {
            // Create ErrorMessage
            var message = Error.UnconsolidatedPackageReference(null, null, null, "packageId");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Package 'packageId' has multiple versions across different QActions.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CheckAssemblies_UnconsolidatedPackageReference_Sub()
        {
            // Create ErrorMessage
            var message = Error.UnconsolidatedPackageReference_Sub(null, null, null, "qactionId", "packageId", "packageVersion");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "QAction 'qactionId' has package 'packageId' with version 'packageVersion'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CheckAssemblies_MissingSecureCoding()
        {
            // Create ErrorMessage
            var message = Error.MissingSecureCoding(null, null, null, "qactionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Critical,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Missing Skyline.DataMiner.Utils.SecureCoding.Analyzers NuGet package. QAction ID 'qactionId'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CheckAssemblies_FilesFolderDllConflict()
        {
            // Create ErrorMessage
            var message = Error.FilesFolderDllConflict(null, null, null, "packageName", "dllName", "qactionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Critical,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Package or reference 'packageName' conflicts with DataMiner Files DLL 'dllName'. QAction ID 'qactionId'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CheckAssemblies_IncompatibleNuGetTargetFramework()
        {
            // Create ErrorMessage
            var message = Error.IncompatibleNuGetTargetFramework(null, null, null, "packageName", "targetFramework", "qactionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Critical,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Package 'packageName' is not compatible with target framework 'targetFramework'. QAction ID 'qactionId'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CheckAssemblies();

        [TestMethod]
        public void QAction_CheckAssemblies_CheckCategory() => Generic.CheckCategory(check, Category.QAction);

        [TestMethod]
        public void QAction_CheckAssemblies_CheckId() => Generic.CheckId(check, CheckId.CheckAssemblies);
    }
}