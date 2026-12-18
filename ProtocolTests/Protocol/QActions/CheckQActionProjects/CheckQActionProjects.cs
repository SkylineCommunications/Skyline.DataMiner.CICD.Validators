namespace ProtocolTests.Protocol.QActions.CheckQActionProjects
{
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.CheckQActionProjects;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CheckQActionProjects();

        #region Valid Checks

        [TestMethod]
        public void QAction_CheckQActionProjects_Valid_XmlBased()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid",
                ExpectedResults = new List<IValidationResult>()
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckQActionProjects_Valid()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>()
            };

            Generic.Validate(check, data);
        }

        #endregion

        #region Invalid Checks

        [TestMethod]
        public void QAction_CheckQActionProjects_MissingQActionProject()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "MissingQActionProject",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>
                {
                    Error.MissingQActionProject(null, null, null, "2"),
                    Error.MissingQActionProject(null, null, null, "3"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckQActionProjects_UnlinkedQActionProject()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UnlinkedQActionProject",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UnlinkedQActionProject(null, null, null, "QAction_2"),
                    Error.UnlinkedQActionProject(null, null, null, "CustomQAction"),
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
        public void QAction_CheckQActionProjects_MissingQActionProject()
        {
            var message = Error.MissingQActionProject(null, null, null, "2");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Missing QAction project in solution for QAction ID '2'.",
                HasCodeFix = false,
            };

            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CheckQActionProjects_UnlinkedQActionProject()
        {
            var message = Error.UnlinkedQActionProject(null, null, null, "QAction_2");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "QAction project 'QAction_2' is not linked to any QAction in protocol.xml.",
                HasCodeFix = false,
            };

            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CheckQActionProjects();

        [TestMethod]
        public void QAction_CheckQActionProjects_CheckCategory() => Generic.CheckCategory(check, Category.QAction);

        [TestMethod]
        public void QAction_CheckQActionProjects_CheckId() => Generic.CheckId(check, CheckId.CheckQActionProjects);
    }
}
