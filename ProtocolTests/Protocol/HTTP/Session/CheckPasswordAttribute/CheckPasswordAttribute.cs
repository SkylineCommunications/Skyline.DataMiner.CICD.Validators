namespace ProtocolTests.Protocol.HTTP.Session.CheckPasswordAttribute
{
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.HTTP.Session.CheckPasswordAttribute;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CheckPasswordAttribute();

        #region Valid Checks

        [TestMethod]
        public void HTTP_CheckPasswordAttribute_Valid()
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
        public void HTTP_CheckPasswordAttribute_NonExistingId()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "NonExistingId",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.NonExistingId(null, null, null, "1001", "1")
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void HTTP_CheckPasswordAttribute_NonExistingIdNoParamsTag()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "NonExistingIdNoParamsTag",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.NonExistingId(null, null, null, "1001", "1")
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void HTTP_CheckPasswordAttribute_HardcodedCredential()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "HardcodedCredential",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.HardcodedCredential(null, null, null, "test", "1"),
                    Error.HardcodedCredential(null, null, null, "", "2"),
                    Error.HardcodedCredential(null, null, null, "   ", "3"),
                    Error.HardcodedCredential(null, null, null, "+1001", "4"),
                    Error.HardcodedCredential(null, null, null, "01001", "5"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void HTTP_CheckPasswordAttribute_CredentialParamWithDefaultValue()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "CredentialParamWithDefaultValue",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.CredentialParamWithDefaultValue(null, null, null, "1001", "1"),
                    Error.CredentialParamWithDefaultValue(null, null, null, "1002", "2"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void HTTP_CheckPasswordAttribute_MissingPasswordOption()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "MissingPasswordOption",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.MissingPasswordOption(null, null, null, "1001", "1"),
                    Error.MissingPasswordOption(null, null, null, "1002", "2"),
                    Error.MissingPasswordOption(null, null, null, "1003", "3"),
                    Error.MissingPasswordOption(null, null, null, "1006", "4"),
                }
            };

            Generic.Validate(check, data);
        }

        #endregion
    }

    [TestClass]
    public class CodeFix
    {
        private readonly ICodeFix codeFix = new CheckPasswordAttribute();

        [TestMethod]
        public void HTTP_CheckPasswordAttribute_MissingPasswordOption()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "MissingPasswordOption",
            };

            Generic.Fix(codeFix, data);
        }
    }

    [TestClass]
    public class ErrorMessages
    {
        [TestMethod]
        public void HTTP_CheckPasswordAttribute_NonExistingId()
        {
            // Create ErrorMessage
            var message = Error.NonExistingId(null, null, null, "0", "1");

            string description = "Attribute 'password' references a non-existing 'Param' with ID '0'. HTTP Session ID '1'.";

            // Assert
            Assert.AreEqual(description, message.Description);
        }

        [TestMethod]
        public void HTTP_CheckPasswordAttribute_HardcodedCredential()
        {
            // Create ErrorMessage
            var message = Error.HardcodedCredential(null, null, null, "passwordValue", "sessionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Critical,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Invalid value 'passwordValue' in attribute 'password'. Expected a Param ID instead of a hardcoded or empty credential. HTTP Session ID 'sessionId'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void HTTP_CheckPasswordAttribute_CredentialParamWithDefaultValue()
        {
            // Create ErrorMessage
            var message = Error.CredentialParamWithDefaultValue(null, null, null, "paramId", "sessionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Critical,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Param 'paramId' referenced by 'password' attribute has a 'DefaultValue' tag. HTTP Session ID 'sessionId'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void HTTP_CheckPasswordAttribute_MissingPasswordOption()
        {
            // Create ErrorMessage
            var message = Error.MissingPasswordOption(null, null, null, "paramId", "sessionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Critical,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Missing value 'password' in attribute 'Measurement/Type@options' for Param 'paramId'. HTTP Session ID 'sessionId'.",
                HasCodeFix = true,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CheckPasswordAttribute();

        [TestMethod]
        public void HTTP_CheckPasswordAttribute_CheckCategory() => Generic.CheckCategory(check, Category.HTTP);

        [TestMethod]
        public void HTTP_CheckPasswordAttribute_CheckId() => Generic.CheckId(check, CheckId.CheckPasswordAttribute);
    }
}