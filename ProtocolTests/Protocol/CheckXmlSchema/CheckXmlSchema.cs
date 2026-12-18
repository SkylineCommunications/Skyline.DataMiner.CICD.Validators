namespace ProtocolTests.Protocol.CheckXmlSchema
{
    using System;
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.CheckXmlSchema;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CheckXmlSchema();

        #region Valid Checks

        [TestMethod]
        public void Protocol_CheckXmlSchema_Valid()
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
        public void Protocol_CheckXmlSchema_Valid_NoXmlns()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid_NoXmlns",
                ExpectedResults = new List<IValidationResult>()
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Protocol_CheckXmlSchema_Valid_ProtocolNamespace()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid_ProtocolNamespace",
                ExpectedResults = new List<IValidationResult>()
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Protocol_CheckXmlSchema_Valid_Deduplicated()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid_Deduplicated",
                ExpectedResults = new List<IValidationResult>()
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Protocol_CheckXmlSchema_Valid_NotWellFormed()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid_NotWellFormed",
                ExpectedResults = new List<IValidationResult>()
            };

            Generic.Validate(check, data);
        }

        #endregion

        #region Invalid Checks

        [TestMethod]
        public void Protocol_CheckXmlSchema_UnknownElement()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UnknownElement",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UnknownElement(null, null, null, "UnknownTag", "Protocol"),
                    Error.UnknownElement(null, null, null, "UnknownChild", "Protocol/Params/Param"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Protocol_CheckXmlSchema_UnknownAttribute()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UnknownAttribute",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.UnknownAttribute(null, null, null, "unknownAttr", "Protocol"),
                    Error.UnknownAttribute(null, null, null, "unknownParamAttr", "Protocol/Params/Param"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Protocol_CheckXmlSchema_DuplicateElement()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "DuplicateElement",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.DuplicateElement(null, null, null, "Name", "Protocol"),
                    Error.DuplicateElement(null, null, null, "Description", "Protocol/Params/Param"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Protocol_CheckXmlSchema_InvalidSchemaValue()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "InvalidSchemaValue",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.InvalidSchemaValue(null, null, null, "Protocol/Params/Param/Interprete/Type", "The 'Type' element is invalid - The value 'invalid' is invalid according to its datatype 'String' - The Enumeration constraint failed."),
                    Error.InvalidSchemaValue(null, null, null, "Protocol/Params/Param/ArrayOptions/ColumnOption@type", "The 'type' attribute is invalid - The value 'invalid' is invalid according to its datatype 'EnumColumnOptionType' - The Enumeration constraint failed."),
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
        public void Protocol_CheckXmlSchema_UnknownElement()
        {
            // Create ErrorMessage
            var message = Error.UnknownElement(null, null, null, "UnknownTag", "Protocol");

            var expected = new ValidationResult
            {
                Severity = Severity.Minor,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = String.Empty,
                Description = "Unknown XML element 'UnknownTag' in 'Protocol'.",
                HasCodeFix = false
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Protocol_CheckXmlSchema_UnknownAttribute()
        {
            // Create ErrorMessage
            var message = Error.UnknownAttribute(null, null, null, "unknownAttr", "Protocol");

            var expected = new ValidationResult
            {
                Severity = Severity.Minor,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = String.Empty,
                Description = "Unknown XML attribute 'unknownAttr' in 'Protocol'.",
                HasCodeFix = false
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Protocol_CheckXmlSchema_DuplicateElement()
        {
            // Create ErrorMessage
            var message = Error.DuplicateElement(null, null, null, "Name", "Protocol");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = String.Empty,
                Description = "Duplicate XML element 'Name' in 'Protocol'.",
                HasCodeFix = false
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Protocol_CheckXmlSchema_InvalidSchemaValue()
        {
            // Create ErrorMessage
            var message = Error.InvalidSchemaValue(null, null, null, "Protocol/Params/Param/Interprete/Type", "The Enumeration constraint failed.");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = String.Empty,
                Description = "Invalid XML schema value in 'Protocol/Params/Param/Interprete/Type'. The Enumeration constraint failed.",
                HasCodeFix = false
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CheckXmlSchema();

        [TestMethod]
        public void Protocol_CheckXmlSchema_CheckCategory() => Generic.CheckCategory(check, Category.Protocol);

        [TestMethod]
        public void Protocol_CheckXmlSchema_CheckId() => Generic.CheckId(check, CheckId.CheckXmlSchema);
    }
}