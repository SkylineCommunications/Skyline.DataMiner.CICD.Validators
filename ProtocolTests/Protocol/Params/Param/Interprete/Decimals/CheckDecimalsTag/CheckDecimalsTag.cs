namespace ProtocolTests.Protocol.Params.Param.Interprete.Decimals.CheckDecimalsTag
{
    using System;
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.Params.Param.Interprete.Decimals.CheckDecimalsTag;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CheckDecimalsTag();

        #region Valid Checks

        [TestMethod]
        public void Param_CheckDecimalsTag_Valid()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid",
                ExpectedResults = new List<IValidationResult>(),
            };

            Generic.Validate(check, data);
        }

        #endregion

        #region Invalid Checks

        [TestMethod]
        public void Param_CheckDecimalsTag_MissingTagForDateTime()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "MissingTagForDateTime",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.MissingTagForDateTime(null, null, null, "1"),
                    Error.MissingTagForDateTime(null, null, null, "2"),
                    Error.MissingTagForDateTime(null, null, null, "3"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckDecimalsTag_EmptyTag()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "EmptyTag",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.EmptyTag(null, null, null, "1"),
                    Error.EmptyTag(null, null, null, "2"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckDecimalsTag_InvalidValue()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "InvalidValue",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.InvalidValue(null, null, null, "abc", "1"),
                    Error.InvalidValue(null, null, null, "-1", "2"),
                    Error.InvalidValue(null, null, null, "08", "3"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckDecimalsTag_UntrimmedTag()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UntrimmedTag",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UntrimmedTag(null, null, null, "1", " 2 "),
                    Error.UntrimmedTag(null, null, null, "2", " 8 "),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckDecimalsTag_UnexpectedValueForDateTime()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UnexpectedValueForDateTime",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UnexpectedValueForDateTime(null, null, null, "2", "1"),
                    Error.UnexpectedValueForDateTime(null, null, null, "6", "2"),
                }
            };

            Generic.Validate(check, data);
        }

        #endregion
    }

    [TestClass]
    public class CodeFix
    {
        private readonly ICodeFix codeFix = new CheckDecimalsTag();

        [TestMethod]
        public void Param_CheckDecimalsTag_MissingTagForDateTime()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "MissingTagForDateTime",
            };

            Generic.Fix(codeFix, data);
        }

        [TestMethod]
        public void Param_CheckDecimalsTag_UntrimmedTag()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "UntrimmedTag",
            };

            Generic.Fix(codeFix, data);
        }

        [TestMethod]
        public void Param_CheckDecimalsTag_UnexpectedValueForDateTime()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "UnexpectedValueForDateTime",
            };

            Generic.Fix(codeFix, data);
        }
    }

    [TestClass]
    public class ErrorMessages
    {
        [TestMethod]
        public void Param_CheckDecimalsTag_MissingTagForDateTime()
        {
            var message = Error.MissingTagForDateTime(null, null, null, "paramId");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = String.Empty,
                Description = "Missing tag 'Interprete/Decimals' with expected value '8' for DateTime Param 'paramId'.",
                HasCodeFix = true,
            };

            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckDecimalsTag_EmptyTag()
        {
            var message = Error.EmptyTag(null, null, null, "paramId");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = String.Empty,
                Description = "Empty tag 'Interprete/Decimals' in Param 'paramId'.",
                HasCodeFix = false,
            };

            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckDecimalsTag_InvalidValue()
        {
            var message = Error.InvalidValue(null, null, null, "tagValue", "paramId");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = String.Empty,
                Description = "Invalid value 'tagValue' in tag 'Interprete/Decimals'. Param ID 'paramId'.",
                HasCodeFix = false,
            };

            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckDecimalsTag_UntrimmedTag()
        {
            var message = Error.UntrimmedTag(null, null, null, "paramId", "untrimmedValue");

            var expected = new ValidationResult
            {
                Severity = Severity.Warning,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = String.Empty,
                Description = "Untrimmed tag 'Interprete/Decimals' in Param 'paramId'. Current value 'untrimmedValue'.",
                HasCodeFix = true,
            };

            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckDecimalsTag_UnexpectedValueForDateTime()
        {
            var message = Error.UnexpectedValueForDateTime(null, null, null, "currentValue", "paramId");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = String.Empty,
                Description = "Unexpected value 'currentValue' in tag 'Interprete/Decimals' for DateTime Param 'paramId'. Expected value '8'.",
                HasCodeFix = true,
            };

            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CheckDecimalsTag();

        [TestMethod]
        public void Param_CheckDecimalsTag_CheckCategory() => Generic.CheckCategory(check, Category.Param);

        [TestMethod]
        public void Param_CheckDecimalsTag_CheckId() => Generic.CheckId(check, CheckId.CheckDecimalsTag);
    }
}
