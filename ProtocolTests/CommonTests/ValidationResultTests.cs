namespace ProtocolTests.CommonTests
{
    using System.Collections.Generic;

    using Microsoft.CodeAnalysis;
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;

    [TestClass]
    public class ValidationResultTests
    {
        [TestMethod]
        public void WithCSharp_MapsValidationResult()
        {
            // Arrange
            var subResult = new ValidationResult { Description = "Sub result" };
            var subResults = new List<IValidationResult> { subResult };
            var warnings = new List<(string Message, bool AutoFixPopup)> { ("Warning", true) };
            var descriptionParameters = new object[] { "Parameter" };

#pragma warning disable CS0618
            var result = new ValidationResult
            {
                CheckId = 1,
                ErrorId = 2,
                FullId = "full-id",
                Category = Category.Protocol,
                Severity = Severity.Major,
                Certainty = Certainty.Certain,
                Source = Source.Validator,
                FixImpact = FixImpact.Breaking,
                GroupDescription = "Group",
                Description = "Description",
                HowToFix = "How to fix",
                ExampleCode = "Example",
                Details = "Details",
                HasCodeFix = true,
                SubResults = subResults,
                AutoFixWarnings = warnings,
                DveExport = (123, "Export"),
                Line = 42,
                DescriptionFormat = "Format",
                DescriptionParameters = descriptionParameters,
            };

            // Act
            ICSharpValidationResult csharpResult = result.WithCSharp(Location.None);

            // Assert
            Assert.IsInstanceOfType(csharpResult, typeof(CSharpValidationResult));
            Assert.AreEqual(result.CheckId, csharpResult.CheckId);
            Assert.AreEqual(result.ErrorId, csharpResult.ErrorId);
            Assert.AreEqual(result.FullId, csharpResult.FullId);
            Assert.AreEqual(result.Category, csharpResult.Category);
            Assert.AreEqual(result.Severity, csharpResult.Severity);
            Assert.AreEqual(result.Certainty, csharpResult.Certainty);
            Assert.AreEqual(result.Source, csharpResult.Source);
            Assert.AreEqual(result.FixImpact, csharpResult.FixImpact);
            Assert.AreEqual(result.GroupDescription, csharpResult.GroupDescription);
            Assert.AreEqual(result.Description, csharpResult.Description);
            Assert.AreEqual(result.HowToFix, csharpResult.HowToFix);
            Assert.AreEqual(result.ExampleCode, csharpResult.ExampleCode);
            Assert.AreEqual(result.Details, csharpResult.Details);
            Assert.AreEqual(result.HasCodeFix, csharpResult.HasCodeFix);
            Assert.AreEqual(result.Line, csharpResult.Line);
            Assert.AreEqual(result.DescriptionFormat, csharpResult.DescriptionFormat);
            Assert.AreEqual(result.DveExport, csharpResult.DveExport);
            Assert.AreSame(Location.None, csharpResult.CSharpLocation);
            Assert.AreEqual(subResult, csharpResult.SubResults[0]);
            Assert.AreNotSame(subResults, csharpResult.SubResults);
            Assert.AreEqual(warnings[0], csharpResult.AutoFixWarnings[0]);
            Assert.AreNotSame(warnings, csharpResult.AutoFixWarnings);
            Assert.AreEqual(descriptionParameters[0], csharpResult.DescriptionParameters[0]);
            Assert.AreNotSame(descriptionParameters, csharpResult.DescriptionParameters);
#pragma warning restore CS0618
        }

        [TestMethod]
        public void WithCSharp_PreservesNullCollections()
        {
            // Arrange
            var result = new ValidationResult
            {
                SubResults = null,
                AutoFixWarnings = null,
                DescriptionParameters = null,
            };

            // Act
            ICSharpValidationResult csharpResult = result.WithCSharp(Location.None);

            // Assert
            Assert.IsNull(csharpResult.SubResults);
            Assert.IsNull(csharpResult.AutoFixWarnings);
            Assert.IsNull(csharpResult.DescriptionParameters);
        }

        [TestMethod]
        public void ValidationResult_BubbleUp()
        {
            // Arrange
            var subResultCritical = new ValidationResult { Severity = Severity.Critical };
            var subResultCritical2 = new ValidationResult { Severity = Severity.Critical };
            var subResultMajor = new ValidationResult { Severity = Severity.Major };

            var result = new ValidationResult
            {
                Severity = Severity.BubbleUp,
                SubResults = new List<IValidationResult>
                {
                    subResultMajor,
                    subResultCritical,
                    subResultCritical2
                }
            };

            // Act
            var bubbleUpResult = (ISeverityBubbleUpResult)result;
            bubbleUpResult.DoSeverityBubbleUp();

            // Assert
            Assert.AreEqual(Severity.Critical, result.Severity);
        }

        [TestMethod]
        public void ValidationResult_BubbleUp_NoHigherSub()
        {
            // Arrange
            var subResultWarning = new ValidationResult { Severity = Severity.Warning };
            var subResultMinor = new ValidationResult { Severity = Severity.Minor };

            var result = new ValidationResult
            {
                Severity = Severity.Major,
                SubResults = new List<IValidationResult>
                {
                    subResultWarning,
                    subResultMinor
                }
            };

            // Act
            var bubbleUpResult = (ISeverityBubbleUpResult)result;
            bubbleUpResult.DoSeverityBubbleUp();

            // Assert
            Assert.AreEqual(Severity.Major, result.Severity);
        }

        [TestMethod]
        public void ValidationResult_BubbleUp_HigherSub()
        {
            // Arrange
            var subResultCritical = new ValidationResult { Severity = Severity.Critical };
            var subResultMinor = new ValidationResult { Severity = Severity.Minor };

            var result = new ValidationResult
            {
                Severity = Severity.Major,
                SubResults = new List<IValidationResult>
                {
                    subResultCritical,
                    subResultMinor
                }
            };

            // Act
            var bubbleUpResult = (ISeverityBubbleUpResult)result;
            bubbleUpResult.DoSeverityBubbleUp();

            // Assert
            Assert.AreEqual(Severity.Critical, result.Severity);
        }
    }
}