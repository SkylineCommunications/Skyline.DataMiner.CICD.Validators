namespace ProtocolTests.Protocol.QActions.QAction.CSharpCheckStaticMembers
{
    using System.Collections.Generic;

    using FluentAssertions;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.QAction.CSharpCheckStaticMembers;

    [TestClass]
    public class Validate
    {
        private readonly IValidate check = new CSharpCheckStaticMembers();

        #region Valid Checks

        [TestMethod]
        public void QAction_CSharpCheckStaticMembers_Valid()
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
        public void QAction_CSharpCheckStaticMembers_StaticSLProtocol()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "StaticSLProtocol",
                ExpectedResults = new List<IValidationResult>
                {
                    // QAction 1
                    Error.StaticSLProtocol(null, null, null, "DirectField", "PrecompiledHolder", "1"),
                    Error.StaticSLProtocol(null, null, null, "ReadonlyExtField", "PrecompiledHolder", "1"),
                    Error.StaticSLProtocol(null, null, null, "GetterOnlyProp", "PrecompiledHolder", "1"),
                    Error.StaticSLProtocol(null, null, null, "ExprProp", "PrecompiledHolder", "1"),

                    // QAction 10
                    Error.StaticSLProtocol(null, null, null, "_entryPointProtocol", "QAction", "10"),
                    Error.StaticSLProtocol(null, null, null, "_protocolList", "QAction", "10"),

                    // QAction 20
                    Error.StaticSLProtocol(null, null, null, "_protocolArray", "QAction", "20"),
                    Error.StaticSLProtocol(null, null, null, "_lazyProtocol", "QAction", "20"),
                    Error.StaticSLProtocol(null, null, null, "_protocolTuple", "QAction", "20"),
                    Error.StaticSLProtocol(null, null, null, "_protocolValueTuple", "QAction", "20"),
                    Error.StaticSLProtocol(null, null, null, "ProtocolMap", "QAction", "20"),
                    Error.StaticSLProtocol(null, null, null, "NestedProtocol", "NestedHelper", "20"),
                }
            };

            Generic.Validate(check, data);
        }

        [TestMethod]
        public void QAction_CSharpCheckStaticMembers_StaticMutableMember()
        {
            Generic.ValidateData data = new Generic.ValidateData
            {
                TestType = Generic.TestType.Invalid,
                FileName = "StaticMutableMember",
                ExpectedResults = new List<IValidationResult>
                {
                    // QAction 1
                    Error.StaticMutableMember(null, null, null, "Counter", "SharedState", "1"),
                    Error.StaticMutableMember(null, null, null, "LastMessage", "SharedState", "1"),
                    Error.StaticMutableMember(null, null, null, "Items", "SharedState", "1"),
                    Error.StaticMutableMember(null, null, null, "Numbers", "SharedState", "1"),
                    Error.StaticMutableMember(null, null, null, "SyncLock", "SharedState", "1"),
                    Error.StaticMutableMember(null, null, null, "Builder", "SharedState", "1"),
                    Error.StaticMutableMember(null, null, null, "MutableImmutableArray", "SharedState", "1"),
                    Error.StaticMutableMember(null, null, null, "MutableProp", "SharedState", "1"),
                    Error.StaticMutableMember(null, null, null, "PrivateSetProp", "SharedState", "1"),
                    Error.StaticMutableMember(null, null, null, "DictProp", "SharedState", "1"),

                    // QAction 10
                    Error.StaticMutableMember(null, null, null, "_a", "QAction", "10"),
                    Error.StaticMutableMember(null, null, null, "_b", "QAction", "10"),
                    Error.StaticMutableMember(null, null, null, "_cache", "QAction", "10"),
                    Error.StaticMutableMember(null, null, null, "IsInitialized", "QAction", "10"),
                    Error.StaticMutableMember(null, null, null, "HelperCount", "Helper", "10"),

                    // QAction 20
                    Error.StaticMutableMember(null, null, null, "InnerCount", "InnerHelper", "20"),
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
        public void QAction_CSharpCheckStaticMembers_StaticSLProtocol()
        {
            // Create ErrorMessage
            var message = Error.StaticSLProtocol(null, null, null, "memberName", "className", "qactionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Critical,
                Certainty = Certainty.Certain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "SLProtocol member 'memberName' in class 'className' should never be stored in a static field or property. QAction ID 'qactionId'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }

        [TestMethod]
        public void QAction_CSharpCheckStaticMembers_StaticMutableMember()
        {
            // Create ErrorMessage
            var message = Error.StaticMutableMember(null, null, null, "memberName", "className", "qactionId");

            var expected = new ValidationResult
            {
                Severity = Severity.Major,
                Certainty = Certainty.Uncertain,
                FixImpact = FixImpact.NonBreaking,
                GroupDescription = "",
                Description = "Static member 'memberName' in class 'className' stores mutable or shared state which is not safe across SLScripting processes or Swarming. QAction ID 'qactionId'.",
                HasCodeFix = false,
            };

            // Assert
            message.Should().BeEquivalentTo(expected, Generic.ExcludePropertiesForErrorMessages);
        }
    }

    [TestClass]
    public class Attribute
    {
        private readonly IRoot check = new CSharpCheckStaticMembers();

        [TestMethod]
        public void QAction_CSharpCheckStaticMembers_CheckCategory() => Generic.CheckCategory(check, Category.QAction);

        [TestMethod]
        public void QAction_CSharpCheckStaticMembers_CheckId() => Generic.CheckId(check, CheckId.CSharpCheckStaticMembers);
    }
}
