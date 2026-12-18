namespace ProtocolTests.Protocol.QActions.CheckQActionCompilationOrder
{
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.CheckQActionCompilationOrder;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CheckQActionCompilationOrder();

        #region Valid Checks

        [TestMethod]
        public void QAction_CheckQActionCompilationOrder_Valid_XmlBased()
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
        public void QAction_CheckQActionCompilationOrder_Valid()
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
        public void QAction_CheckQActionCompilationOrder_IncorrectPrecompileOrder_XmlBased()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "IncorrectPrecompileOrder",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.IncorrectPrecompileOrder(null, null, null, "1", "2"),
                    Error.IncorrectPrecompileOrder(null, null, null, "1", "3"),
                    Error.IncorrectPrecompileOrder(null, null, null, "2", "4"),
                    Error.IncorrectPrecompileOrder(null, null, null, "4", "5"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckQActionCompilationOrder_IncorrectPrecompileOrder()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "IncorrectPrecompileOrder",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>
                {
                    Error.IncorrectPrecompileOrder(null, null, null, "1", "2"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckQActionCompilationOrder_CircularQActionReference_XmlBased()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "CircularQActionReference",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.CircularQActionReference(null, null, null, "1 -> 1"),
                    Error.CircularQActionReference(null, null, null, "2 -> 3 -> 2"),
                    Error.CircularQActionReference(null, null, null, "5 -> 10 -> 20 -> 5"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckQActionCompilationOrder_CircularQActionReference()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "CircularQActionReference",
                IsSolution = true,
                ExpectedResults = new List<IValidationResult>
                {
                    Error.CircularQActionReference(null, null, null, "1 -> 2 -> 1"),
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
        public void QAction_CheckQActionCompilationOrder_IncorrectPrecompileOrder()
        {
            var message = Error.IncorrectPrecompileOrder(null, null, null, "1", "2");

            var expected = new ValidationResult
            {
                Severity = Severity.Critical,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "QAction '1' references QAction '2', which must appear before it in protocol.xml.",
                HasCodeFix = false,
            };

            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CheckQActionCompilationOrder_CircularQActionReference()
        {
            var message = Error.CircularQActionReference(null, null, null, "1 -> 2 -> 1");

            var expected = new ValidationResult
            {
                Severity = Severity.Critical,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Circular reference detected between QActions: '1 -> 2 -> 1'.",
                HasCodeFix = false,
            };

            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CheckQActionCompilationOrder();

        [TestMethod]
        public void QAction_CheckQActionCompilationOrder_CheckCategory() => Generic.CheckCategory(check, Category.QAction);

        [TestMethod]
        public void QAction_CheckQActionCompilationOrder_CheckId() => Generic.CheckId(check, CheckId.CheckQActionCompilationOrder);
    }
}
