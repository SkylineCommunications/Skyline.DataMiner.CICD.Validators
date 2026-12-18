namespace ProtocolTests.Protocol.CheckXmlWellFormedness
{
    using System;
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.CheckXmlWellFormedness;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CheckXmlWellFormedness();

        #region Valid Checks

        [TestMethod]
        public void Protocol_CheckXmlWellFormedness_Valid()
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
        public void Protocol_CheckXmlWellFormedness_Valid_NoDeclaration()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid_NoDeclaration",
                ExpectedResults = new List<IValidationResult>()
            };

            Generic.Validate(check, data);
        }

        #endregion

        #region Invalid Checks

        [TestMethod]
        public void Protocol_CheckXmlWellFormedness_NotWellFormed()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "NotWellFormed",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.NotWellFormed(null, null, null, "3", "14", "The 'Name' start tag on line 3 position 3 does not match the end tag of 'Invalid'. Line 3, position 14."),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Protocol_CheckXmlWellFormedness_DtdProhibited()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "DtdProhibited",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.NotWellFormed(null, null, null, "0", "0", "For security reasons DTD is prohibited in this XML document. To enable DTD processing set the DtdProcessing property on XmlReaderSettings to Parse and pass the settings into XmlReader.Create method."),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Protocol_CheckXmlWellFormedness_UnescapedAmpersand()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "UnescapedAmpersand",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.NotWellFormed(null, null, null, "3", "11", "An error occurred while parsing EntityName. Line 3, position 11."),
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
        public void Protocol_CheckXmlWellFormedness_NotWellFormed()
        {
            // Create ErrorMessage
            var message = Error.NotWellFormed(null, null, null, "10", "5", "Unexpected end of file.");

            var expected = new ValidationResult
            {
                Severity = Severity.Critical,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = String.Empty,
                Description = "XML is not well-formed (line 10, position 5): Unexpected end of file.",
                HasCodeFix = false
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CheckXmlWellFormedness();

        [TestMethod]
        public void Protocol_CheckXmlWellFormedness_CheckCategory() => Generic.CheckCategory(check, Category.Protocol);

        [TestMethod]
        public void Protocol_CheckXmlWellFormedness_CheckId() => Generic.CheckId(check, CheckId.CheckXmlWellFormedness);
    }
}