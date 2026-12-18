namespace ProtocolTests.Protocol.Params.Param.CheckSaveAttribute
{
    using System;
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.Params.Param.CheckSaveAttribute;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CheckSaveAttribute();

        #region Valid Checks

        [TestMethod]
        public void Param_CheckSaveAttribute_Valid()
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
        public void Param_CheckSaveAttribute_ValidUnsavedReadParamInResponse()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "ValidUnsavedReadParamInResponse",
                ExpectedResults = new List<IValidationResult>()
            };

            Generic.Validate(check, data);
        }

        #endregion

        #region Invalid Checks

        [TestMethod]
        public void Param_CheckSaveAttribute_EmptyAttribute()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "EmptyAttribute",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.EmptyAttribute(null, null, null, "100"),
                    Error.EmptyAttribute(null, null, null, "101"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_InvalidValue()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "InvalidValue",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.InvalidValue(null, null, null, "invalid", "100"),
                    Error.InvalidValue(null, null, null, "  1  ", "101"),
                    Error.InvalidValue(null, null, null, "yes", "102"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UntrimmedAttribute()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UntrimmedAttribute",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UntrimmedAttribute(null, null, null, "100", " true"),
                    Error.UntrimmedAttribute(null, null, null, "101", "true "),
                    Error.UntrimmedAttribute(null, null, null, "102", " true "),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_ExcessiveFalseAttribute()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "ExcessiveFalseAttribute",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.ExcessiveFalseAttribute(null, null, null, "100"),
                    Error.ExcessiveFalseAttribute(null, null, null, "101"),
                    Error.ExcessiveFalseAttribute(null, null, null, "102"),
                    Error.ExcessiveFalseAttribute(null, null, null, "103"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UnsupportedSaveOnWriteParam()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UnsupportedSaveOnWriteParam",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UnsupportedSaveOnWriteParam(null, null, null, "write", "100"),
                    Error.UnsupportedSaveOnWriteParam(null, null, null, "write bit", "101"),
                    Error.UnsupportedSaveOnWriteParam(null, null, null, "write", "1051"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UnrecommendedSaveOnColumnParam()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UnrecommendedSaveOnColumnParam",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UnrecommendedSaveOnColumnParam(null, null, null, "1001"),
                    Error.UnrecommendedSaveOnColumnParam(null, null, null, "1002"),
                    Error.UnrecommendedSaveOnColumnParam(null, null, null, "1003"),
                    Error.UnrecommendedSaveOnColumnParam(null, null, null, "2001"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UnsupportedSaveOnTable()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UnsupportedSaveOnTable",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UnsupportedSaveOnTable(null, null, null, "1000"),
                    Error.UnsupportedSaveOnTable(null, null, null, "2000"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UnrecommendedSavedReadParam()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UnrecommendedSavedReadParam",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UnrecommendedSavedReadParam(null, null, null, "1001"),
                }
            };

            Generic.Validate(check, data);
        }

        #endregion
    }

    [TestClass]
    public class CodeFix
    {
        private readonly ICodeFix codeFix = new CheckSaveAttribute();

        [TestMethod]
        public void Param_CheckSaveAttribute_EmptyAttribute()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "EmptyAttribute",
            };

            Generic.Fix(codeFix, data);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UntrimmedAttribute()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "UntrimmedAttribute",
            };

            Generic.Fix(codeFix, data);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_ExcessiveFalseAttribute()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "ExcessiveFalseAttribute",
            };

            Generic.Fix(codeFix, data);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UnsupportedSaveOnWriteParam()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "UnsupportedSaveOnWriteParam",
            };

            Generic.Fix(codeFix, data);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UnsupportedSaveOnTable()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "UnsupportedSaveOnTable",
            };

            Generic.Fix(codeFix, data);
        }
    }

    [TestClass]
    public class ErrorMessages
    {
        [TestMethod]
        public void Param_CheckSaveAttribute_UndesiredSavedReadParam()
        {
            // Create ErrorMessage
            var message = Error.UnrecommendedSavedReadParam(null, null, null, "1001");

            var expected = new ValidationResult
            {
                Severity = Severity.Minor,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Unrecommended use of 'save' attribute. Param ID '1001'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_EmptyAttribute()
        {
            // Create ErrorMessage
            var message = Error.EmptyAttribute(null, null, null, "paramId");

            var expected = new ValidationResult
            {
                Severity = Severity.Warning,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Empty attribute 'Param@save' in Param 'paramId'.",
                HasCodeFix = true,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_InvalidValue()
        {
            // Create ErrorMessage
            var message = Error.InvalidValue(null, null, null, "attributeValue", "paramId");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Invalid value 'attributeValue' in attribute 'Param@save'. Possible values 'true, false'. Param ID 'paramId'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UntrimmedAttribute()
        {
            // Create ErrorMessage
            var message = Error.UntrimmedAttribute(null, null, null, "paramId", "untrimmedValue");

            var expected = new ValidationResult
            {
                Severity = Severity.Warning,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Untrimmed attribute 'Param@save' in Param 'paramId'. Current value 'untrimmedValue'.",
                HasCodeFix = true,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_ExcessiveFalseAttribute()
        {
            // Create ErrorMessage
            var message = Error.ExcessiveFalseAttribute(null, null, null, "paramId");

            var expected = new ValidationResult
            {
                Severity = Severity.Warning,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Excessive attribute 'Param@save' with value 'false'. Param ID 'paramId'.",
                HasCodeFix = true,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UnsupportedSaveOnWriteParam()
        {
            // Create ErrorMessage
            var message = Error.UnsupportedSaveOnWriteParam(null, null, null, "write", "paramId");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Unsupported attribute 'Param@save' in combination with 'Param/Type' 'write'. Param ID 'paramId'.",
                HasCodeFix = true,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UnrecommendedSaveOnColumnParam()
        {
            // Create ErrorMessage
            var message = Error.UnrecommendedSaveOnColumnParam(null, null, null, "columnPid");

            var expected = new ValidationResult
            {
                Severity = Severity.Minor,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Unrecommended use of 'Param@save' attribute on column Param 'columnPid'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckSaveAttribute_UnsupportedSaveOnTable()
        {
            // Create ErrorMessage
            var message = Error.UnsupportedSaveOnTable(null, null, null, "tablePid");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Unsupported attribute 'Param@save' in Table 'tablePid'.",
                HasCodeFix = true,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CheckSaveAttribute();

        [TestMethod]
        public void Param_CheckSaveAttribute_CheckCategory() => Generic.CheckCategory(check, Category.Param);

        [TestMethod]
        public void Param_CheckSaveAttribute_CheckId() => Generic.CheckId(check, CheckId.CheckSaveAttribute);
    }
}