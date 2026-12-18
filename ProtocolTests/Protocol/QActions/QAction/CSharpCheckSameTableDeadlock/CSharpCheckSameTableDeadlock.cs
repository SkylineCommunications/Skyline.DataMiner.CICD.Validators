namespace ProtocolTests.Protocol.QActions.QAction.CSharpCheckSameTableDeadlock
{
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.QAction.CSharpCheckSameTableDeadlock;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CSharpCheckSameTableDeadlock();

        #region Valid Checks

        [TestMethod]
        public void QAction_CSharpCheckSameTableDeadlock_Valid()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid",
                ExpectedResults = new List<IValidationResult>()
            };

            Generic.Validate(check, data);
        }

        #endregion

        #region Invalid Checks

        [TestMethod]
        public void QAction_CSharpCheckSameTableDeadlock_SameTableDeadlockRisk_SLProtocol()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "SameTableDeadlockRisk_SLProtocol",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetParameter"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetParameter"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetParameterBinary"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.FillArray"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.FillArrayNoDelete"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.FillArrayWithColumn"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.AddRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.AddRowReturnKey"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.DeleteRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.ClearAllKeys"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetParameterIndex"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetParameterIndexByKey"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetParameters"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetParametersIndex"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetParametersIndexByKey"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetParameterByName"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetReadParameterByName"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetWriteParameterByName"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetParametersByName"),

                    Error.SameTableDeadlockRisk(null, null, null, "101", "1005", "1000", "SLProtocol.SetRow"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CSharpCheckSameTableDeadlock_SameTableDeadlockRisk_QActionTable()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "SameTableDeadlockRisk_QActionTable",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "QActionTable.AddRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "QActionTable.AddRowReturnKey"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "QActionTable.DeleteRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "QActionTable.FillArray"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "QActionTable.FillArrayNoDelete"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "QActionTable.SetColumn"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "QActionTable.SetRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "QActionTable.DeleteRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "QActionTable.DeleteRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "QActionTable.SetRow"),

                    Error.SameTableDeadlockRisk(null, null, null, "101", "2002", "2000", "QActionTable.AddRow"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CSharpCheckSameTableDeadlock_SameTableDeadlockRisk_NotifyProtocol()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "SameTableDeadlockRisk_NotifyProtocol",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(50/*NT_SET_PARAMETER*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(149/*NT_ADD_ROW*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(156/*NT_DELETE_ROW*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(167/*NT_SET_PARAMETER_WITH_WAIT*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(193/*NT_FILL_ARRAY*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(194/*NT_FILL_ARRAY_NO_DELETE*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(220/*NT_FILL_ARRAY_WITH_COLUMN*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(225/*NT_SET_ROW*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(240/*NT_ADD_ROW_RETURN_KEY*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(256/*NT_SET_PARAMETER_WITH_HISTORY*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(293/*NT_INCREMENT_ROW*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(336/*NT_FILL_ARRAY_WITH_COLUMN_ONLY_UPDATES*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(358/*NT_SET_PARAMETER_BY_ID*/, ...)"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "NotifyProtocol(396/*NT_SET_PARAMETER_CHECK_CONDITIONS*/, ...)"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CSharpCheckSameTableDeadlock_SameTableDeadlockRisk_HelpersAndDuplicateAs()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "SameTableDeadlockRisk_HelpersAndDuplicateAs",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.DeleteRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.DeleteRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "100", "1002", "1000", "SLProtocol.SetParameter"),

                    Error.SameTableDeadlockRisk(null, null, null, "101", "3002", "3000", "SLProtocol.SetRow"),
                    Error.SameTableDeadlockRisk(null, null, null, "101", "3002", "3000", "SLProtocol.SetParameter"),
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
        public void QAction_CSharpCheckSameTableDeadlock_SameTableDeadlockRisk()
        {
            // Create ErrorMessage
            var message = Error.SameTableDeadlockRisk(null, null, null, "qactionId", "triggerColumnPid", "tablePid", "methodName");

            var expected = new ValidationResult
            {
                ErrorId = 1,
                FullId = "3.49.1",
                Category = Category.QAction,
                Severity = Severity.Critical,
                Certainty = Certainty.Certain,
                Source = Source.Validator,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "QAction 'qactionId' with row=\"true\" triggered by read column 'triggerColumnPid' mutates the same table 'tablePid' via 'methodName', which can cause a deadlock.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CSharpCheckSameTableDeadlock();

        [TestMethod]
        public void QAction_CSharpCheckSameTableDeadlock_CheckCategory() => Generic.CheckCategory(check, Category.QAction);

        [TestMethod]
        public void QAction_CSharpCheckSameTableDeadlock_CheckId() => Generic.CheckId(check, CheckId.CSharpCheckSameTableDeadlock);
    }
}
