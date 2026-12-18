namespace ProtocolTests.Protocol.Params.Param.Measurement.Discreets.CheckDiscreetsTag
{
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.Params.Param.Measurement.Discreets.CheckDiscreetsTag;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CheckDiscreetsTag();

        #region Valid Checks

        [TestMethod]
        public void Param_CheckDiscreetsTag_Valid()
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
        public void Param_CheckDiscreetsTag_MissingTag()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "MissingTag",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.MissingTag(null, null, null, "discreet", "1"),
                    Error.MissingTag(null, null, null, "button", "2"),
                    Error.MissingTag(null, null, null, "pagebutton", "3"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckDiscreetsTag_MismatchingDiscreets()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "MismatchingDiscreets",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.MismatchingDiscreets(null, null, null, "150", "Disabled", "0", "100", "Off", "0"),
                    Error.MismatchingDiscreets(null, null, null, "250", "On", "2", "200", "On", "1"),
                    Error.MismatchingDiscreets(null, null, null, "350", "On", "0", "300", "Off", "0"),
                    Error.MismatchingDiscreets(null, null, null, "350", "Off", "1", "300", "On", "1"),
                    Error.MismatchingDiscreets(null, null, null, "450", "Active", "1", "400", "High", "1"),
                    Error.MismatchingDiscreets(null, null, null, "551", "Mode C", "0", "501", "Mode A", "0"),
                    Error.MismatchingDiscreets(null, null, null, "650", "Settings...", "1", "600", "Settings", "1"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckDiscreetsTag_MismatchingDiscreets_Dve()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "MismatchingDiscreets_Dve",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.MismatchingDiscreets(null, null, null, "1052", "Disabled", "0", "1002", "Off", "0"),
                }
            };

            Generic.FullValidate(check, data);
        }

        #endregion
    }

    [TestClass]
    public class ErrorMessages
    {
        [TestMethod]
        public void Param_CheckDiscreetsTag_MismatchingDiscreets()
        {
            // Create ErrorMessage
            var message = Error.MismatchingDiscreets(null, null, null, "150", "WriteDisp", "1", "100", "ReadDisp", "1");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Write Param '150' Discreet 'WriteDisp' (Value '1') does not match read Param '100' Discreet 'ReadDisp' (Value '1').",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckDiscreetsTag_MissingTag()
        {
            // Create ErrorMessage
            var message = Error.MissingTag(null, null, null, "button", "0");

            string description = "Missing 'Measurement/Discreets' tag for 'button' Param with ID '0'.";

            // Assert
            Assert.AreEqual(description, message.Description);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CheckDiscreetsTag();

        [TestMethod]
        public void Param_CheckDiscreetsTag_CheckCategory() => Generic.CheckCategory(check, Category.Param);

        [TestMethod]
        public void Param_CheckDiscreetsTag_CheckId() => Generic.CheckId(check, CheckId.CheckDiscreetsTag);
    }
}