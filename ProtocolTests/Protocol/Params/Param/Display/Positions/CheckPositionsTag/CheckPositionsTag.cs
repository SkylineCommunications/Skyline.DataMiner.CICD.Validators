namespace ProtocolTests.Protocol.Params.Param.Display.Positions.CheckPositionsTag
{
    using System;
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Validators.Common.Data;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.Params.Param.Display.Positions.CheckPositionsTag;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CheckPositionsTag();

        #region Valid Checks

        [TestMethod]
        public void Param_CheckPositionsTag_Valid()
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
        public void Param_CheckPositionsTag_Valid_DVE()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid_DVE",
                ExpectedResults = new List<IValidationResult>()
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckPositionsTag_Valid_DveExports()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Valid,
                FileName = "Valid_DveExports",
                ExpectedResults = new List<IValidationResult>()
            };

            Generic.FullValidate(check, data);
        }

        #endregion

        #region Invalid Checks

        [TestMethod]
        public void Param_CheckPositionsTag_EmptyTag()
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
        [Ignore("Covered by RTDisplay unit test")]
        public void Param_CheckPositionsTag_RTDisplayExpected()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "RTDisplayExpected",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.RTDisplayExpected(null, null, null, ""),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckPositionsTag_OverlappingPosition()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "OverlappingPosition",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.OverlappingPosition(null, null, null, "Page1", "0", "0", "1, 2").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page1", "0", "0", "1"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page1", "0", "0", "2")),

                    Error.OverlappingPosition(null, null, null, "Page1", "1", "0", "10, 11").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page1", "1", "0", "10"),
                        Error.OverlappingPosition_Sub(null, null, null, "page1", "1", "0", "11")),

                    Error.OverlappingPosition(null, null, null, "Page1", "2", "0", "20, 21").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page1", "2", "0", "20"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page1", "2", "0", "21")),

                    Error.OverlappingPosition(null, null, null, "Page1", "3", "0", "30, 31").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page1", "3", "0", "30"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page1", "3", "0", "31")),

                    Error.OverlappingPosition(null, null, null, "Page1", "4", "0", "40, 41").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page1", "4", "0", "40"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page1", "4", "0", "41")),

                    Error.OverlappingPosition(null, null, null, "Page2", "0", "0", "1000, 100").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page2", "0", "0", "1000"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page2", "0", "0", "100")),

                    Error.OverlappingPosition(null, null, null, "Page2", "1", "0", "2000, 3000").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page2", "1", "0", "2000"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page2", "1", "0", "3000")),

                    Error.OverlappingPosition(null, null, null, "Page2", "2", "0", "4000, 4002").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page2", "2", "0", "4000"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page2", "2", "0", "4002")),

                    Error.OverlappingPosition(null, null, null, "Page3", "0", "0", "300, 301, 302").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page3", "0", "0", "300"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page3", "0", "0", "301"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page3", "0", "0", "302")),

                    Error.OverlappingPosition(null, null, null, "Page4", "0", "0", "400, 401").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page4", "0", "0", "400"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page4", "0", "0", "401")),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void Param_CheckPositionsTag_OverlappingPosition_DveExports()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "OverlappingPosition_DveExports",
                ExpectedResults = new List<IValidationResult>
                {
                    Error.OverlappingPosition(null, null, null, "Page1", "0", "0", "1, 2").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page1", "0", "0", "1"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page1", "0", "0", "2")),

                    Error.OverlappingPosition(null, null, null, "Page2", "0", "0", "101, 102").WithSubResults(
                        Error.OverlappingPosition_Sub(null, null, null, "Page2", "0", "0", "101"),
                        Error.OverlappingPosition_Sub(null, null, null, "Page2", "0", "0", "102"))
                         .WithDveExport(1000, "DVE Parent - Child 1"),
                }
            };

            Generic.FullValidate(check, data);
        }

        #endregion
    }

    [TestClass]
    public class NodeChecks
    {
        private readonly IValidate check = new CheckPositionsTag();

        [TestMethod]
        public void Param_CheckPositionsTag_OverlappingPosition_PositionNodes()
        {
            const string xml = @"<Protocol xmlns=""http://www.skyline.be/validatorProtocolUnitTest"">
    <Params>
        <Param id=""1"">
            <Name>MultiPos</Name>
            <Description>MultiPos</Description>
            <Type>read</Type>
            <Display>
                <RTDisplay>true</RTDisplay>
                <Positions>
                    <Position>
                        <Page>Page1</Page>
                        <Column>1</Column>
                        <Row>5</Row>
                    </Position>
                    <Position>
                        <Page>Page2</Page>
                        <Column>0</Column>
                        <Row>0</Row>
                    </Position>
                </Positions>
            </Display>
        </Param>
        <Param id=""2"">
            <Name>Collider</Name>
            <Description>Collider</Description>
            <Type>read</Type>
            <Display>
                <RTDisplay>true</RTDisplay>
                <Positions>
                    <Position>
                        <Page>Page2</Page>
                        <Column>0</Column>
                        <Row>0</Row>
                    </Position>
                </Positions>
            </Display>
        </Param>
    </Params>
</Protocol>";

            ProtocolInputData input = new ProtocolInputData(xml);
            ValidatorContext context = new ValidatorContext(input, new ValidatorSettings());

            List<IValidationResult> results = check.Validate(context);

            results.Should().HaveCount(1);
            IValidationResult parent = results[0];
            parent.ReferenceNode.Should().BeNull();
            parent.PositionNode.Should().BeNull();
            parent.SubResults.Should().HaveCount(2);

            IParamsParam param1 = input.Model.Protocol.Params[0];
            IParamsParam param2 = input.Model.Protocol.Params[1];

            parent.SubResults[0].ReferenceNode.Should().BeSameAs(param1);
            parent.SubResults[0].PositionNode.Should().BeSameAs(param1.Display.Positions[1]);

            parent.SubResults[1].ReferenceNode.Should().BeSameAs(param2);
            parent.SubResults[1].PositionNode.Should().BeSameAs(param2.Display.Positions[0]);
        }
    }

    [TestClass]
    public class CodeFix
    {
        private readonly ICodeFix check = new CheckPositionsTag();

        [TestMethod]
        public void Param_CheckPositionsTag_EmptyTag()
        {
            Generic.FixData data = new Generic.FixData
            {
                FileNameBase = "EmptyTag",
            };

            Generic.Fix(check, data);
        }
    }

    [TestClass]
    public class ErrorMessages
    {
        [TestMethod]
        public void Param_CheckPositionsTag_EmptyTag()
        {
            // Create ErrorMessage
            var message = Error.EmptyTag(null, null, null, "2");

            var expected = new ValidationResult
            {
                ErrorId = 1,
                FullId = "2.57.1",
                Category = Category.Param,
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                Source = Source.Validator,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Missing tag 'Display/Positions' in Param '2'.",
                HasCodeFix = true,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckPositionsTag_RTDisplayExpected()
        {
            // Create ErrorMessage
            var message = Error.RTDisplayExpected(null, null, null, "2");

            var expected = new ValidationResult
            {
                ErrorId = 2,
                FullId = "2.57.2",
                Category = Category.Param,
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                Source = Source.Validator,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "RTDisplay(true) expected on Param '2' which is positioned.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckPositionsTag_OverlappingPosition()
        {
            // Create ErrorMessage
            var message = Error.OverlappingPosition(null, null, null, "General", "0", "1", "10, 11");

            var expected = new ValidationResult
            {
                ErrorId = 3,
                FullId = "2.57.3",
                Category = Category.Param,
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                Source = Source.Validator,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Overlapping positions on Page 'General', Row '0', Column '1'. Param IDs '10, 11'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void Param_CheckPositionsTag_OverlappingPosition_Sub()
        {
            // Create ErrorMessage
            var message = Error.OverlappingPosition_Sub(null, null, null, "General", "0", "1", "10");

            var expected = new ValidationResult
            {
                ErrorId = 4,
                FullId = "2.57.4",
                Category = Category.Param,
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                Source = Source.Validator,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Overlapping position on Page 'General', Row '0', Column '1' for Param '10'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CheckPositionsTag();

        [TestMethod]
        public void Param_CheckPositionsTag_CheckCategory() => Generic.CheckCategory(check, Category.Param);

        [TestMethod]
        public void Param_CheckPositionsTag_CheckId() => Generic.CheckId(check, CheckId.CheckPositionsTag);
    }
}