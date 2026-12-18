namespace ProtocolTests.Protocol.QActions.QAction.CheckRowAttribute
{
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.QAction.CheckRowAttribute;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CheckRowAttribute();

        #region Valid Checks

        [TestMethod]
        public void QAction_CheckRowAttribute_Valid()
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
        public void QAction_CheckRowAttribute_EmptyAttribute()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "EmptyAttribute",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.EmptyAttribute(null, null, null, "1"),
                    Error.EmptyAttribute(null, null, null, "2"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_ExcessiveFalseAttribute()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "ExcessiveFalseAttribute",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.ExcessiveFalseAttribute(null, null, null, "1"),
                    Error.ExcessiveFalseAttribute(null, null, null, "2"),
                    Error.ExcessiveFalseAttribute(null, null, null, "3"),
                    Error.ExcessiveFalseAttribute(null, null, null, "4"),
                    Error.ExcessiveFalseAttribute(null, null, null, "5"),
                    Error.ExcessiveFalseAttribute(null, null, null, "6"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_InvalidRowOnStandaloneTrigger()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "InvalidRowOnStandaloneTrigger",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.InvalidRowOnStandaloneTrigger(null, null, null, "1", "1"),
                    Error.InvalidRowOnStandaloneTrigger(null, null, null, "2", "2"),
                    Error.InvalidRowOnStandaloneTrigger(null, null, null, "3", "3"),
                    Error.InvalidRowOnStandaloneTrigger(null, null, null, "1", "4"),
                    Error.InvalidRowOnStandaloneTrigger(null, null, null, "1", "5"),
                    Error.InvalidRowOnStandaloneTrigger(null, null, null, "2", "5"),
                    Error.InvalidRowOnStandaloneTrigger(null, null, null, "1", "6"),
                    Error.InvalidRowOnStandaloneTrigger(null, null, null, "200", "7"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_InvalidValue()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "InvalidValue",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.InvalidValue(null, null, null, "invalid", "1"),
                    Error.InvalidValue(null, null, null, "1", "2"),
                    Error.InvalidValue(null, null, null, "0", "3"),
                    Error.InvalidValue(null, null, null, "  invalid  ", "4"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_MissingRowOnWriteColumnTrigger()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "MissingRowOnWriteColumnTrigger",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.MissingRowOnWriteColumnTrigger(null, null, null, "102", "1"),
                    Error.MissingRowOnWriteColumnTrigger(null, null, null, "102", "2"),
                    Error.MissingRowOnWriteColumnTrigger(null, null, null, "104", "3"),
                    Error.MissingRowOnWriteColumnTrigger(null, null, null, "106", "4"),
                    Error.MissingRowOnWriteColumnTrigger(null, null, null, "302", "5"),
                    Error.MissingRowOnWriteColumnTrigger(null, null, null, "102", "6"),
                    Error.MissingRowOnWriteColumnTrigger(null, null, null, "102", "7"),
                    Error.MissingRowOnWriteColumnTrigger(null, null, null, "104", "7"),
                    Error.MissingRowOnWriteColumnTrigger(null, null, null, "102", "8"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_UntrimmedAttribute()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UntrimmedAttribute",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UntrimmedAttribute(null, null, null, "1", " true"),
                    Error.UntrimmedAttribute(null, null, null, "2", "true "),
                    Error.UntrimmedAttribute(null, null, null, "3", " true "),
                }
            };

            Generic.Validate(check, data);
        }

        #endregion
    }

    [TestClass]
    public class CodeFix
    {
        private readonly ICodeFix check = new CheckRowAttribute();

        [TestMethod]
        public void QAction_CheckRowAttribute_EmptyAttribute()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "EmptyAttribute",
            };

            Generic.Fix(check, data);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_ExcessiveFalseAttribute()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "ExcessiveFalseAttribute",
            };

            Generic.Fix(check, data);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_MissingRowOnWriteColumnTrigger()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "MissingRowOnWriteColumnTrigger",
            };

            Generic.Fix(check, data);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_UntrimmedAttribute()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "UntrimmedAttribute",
            };

            Generic.Fix(check, data);
        }
    }

    [TestClass]
    public class ErrorMessages
    {
        [TestMethod]
        public void QAction_CheckRowAttribute_EmptyAttribute()
        {
            // Create ErrorMessage
            var message = Error.EmptyAttribute(null, null, null, "qactionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Warning,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Empty attribute 'row' in QAction 'qactionId'.",
                HasCodeFix = true,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_ExcessiveFalseAttribute()
        {
            // Create ErrorMessage
            var message = Error.ExcessiveFalseAttribute(null, null, null, "qactionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Warning,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Excessive attribute 'row' with value 'false' in QAction 'qactionId'.",
                HasCodeFix = true,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_InvalidRowOnStandaloneTrigger()
        {
            // Create ErrorMessage
            var message = Error.InvalidRowOnStandaloneTrigger(null, null, null, "pid", "qactionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Invalid attribute 'row' with value 'true' for standalone Param 'pid'. QAction ID 'qactionId'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_InvalidValue()
        {
            // Create ErrorMessage
            var message = Error.InvalidValue(null, null, null, "attributeValue", "qactionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Invalid value 'attributeValue' in attribute 'row'. Possible values 'true, false'. QAction ID 'qactionId'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_MissingRowOnWriteColumnTrigger()
        {
            // Create ErrorMessage
            var message = Error.MissingRowOnWriteColumnTrigger(null, null, null, "pid", "qactionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Missing attribute 'row' with value 'true' for write column Param 'pid'. QAction ID 'qactionId'.",
                HasCodeFix = true,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CheckRowAttribute_UntrimmedAttribute()
        {
            // Create ErrorMessage
            var message = Error.UntrimmedAttribute(null, null, null, "qactionId", "untrimmedValue");

            var expected = new ValidationResult
            {
                Severity = Severity.Warning,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Untrimmed attribute 'row' in QAction 'qactionId'. Current value 'untrimmedValue'.",
                HasCodeFix = true,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CheckRowAttribute();

        [TestMethod]
        public void QAction_CheckRowAttribute_CheckCategory() => Generic.CheckCategory(check, Category.QAction);

        [TestMethod]
        public void QAction_CheckRowAttribute_CheckId() => Generic.CheckId(check, CheckId.CheckRowAttribute);
    }
}
