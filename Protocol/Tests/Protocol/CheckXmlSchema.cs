namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.CheckXmlSchema
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.IO;
    using System.Xml;
    using System.Xml.Schema;

    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Models.Protocol.Read.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Common.Tools;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    using ParserXmlAttribute = Skyline.DataMiner.CICD.Parsers.Common.Xml.XmlAttribute;
    using ParserXmlElement = Skyline.DataMiner.CICD.Parsers.Common.Xml.XmlElement;

    [Test(CheckId.CheckXmlSchema, Category.Protocol)]
    internal class CheckXmlSchema : IValidate
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            if (context?.Document == null || context.ProtocolModel?.Protocol == null || context.ProtocolModel.IsExportedProtocolModel)
            {
                return results;
            }

            string rawXml = XmlSchemaHelper.GetRawXml(context.Document);
            if (String.IsNullOrWhiteSpace(rawXml))
            {
                return results;
            }

            ValidateHelper helper = new ValidateHelper(this, context, results, rawXml);
            helper.Validate();

            return results;
        }
    }

    internal class ValidateHelper : ValidateHelperBase
    {
        private static readonly HashSet<string> GroupContentChoiceElements = new HashSet<string>(StringComparer.Ordinal)
        {
            "Action",
            "Pair",
            "Param",
            "Session",
            "Trigger",
        };

        private static readonly HashSet<string> CoveredInvalidValuePaths = new HashSet<string>(StringComparer.Ordinal)
        {
            "Protocol/SNMP",
            "Protocol/SNMP@includepages",
            "Protocol/Type",
            "Protocol/Compliancies/MinimumRequiredVersion",
            "Protocol/Params/Param@id",
            "Protocol/Params/Param/Name",
            "Protocol/Params/Param/Type",
            "Protocol/Params/Param/Display/RTDisplay",
            "Protocol/Params/Param/Display/Units",
            "Protocol/Params/Param/Display/Range/Low",
            "Protocol/Params/Param/Display/Range/High",
            "Protocol/Params/Param/Display/Positions/Position/Row",
            "Protocol/Params/Param/Display/Positions/Position/Column",
            "Protocol/Params/Param/Alarm/Monitored",
            "Protocol/Params/Param/Alarm/Monitored@disabledIf",
            "Protocol/Params/Param/Measurement/Type",
            "Protocol/Params/Param/Measurement/Type@width",
            "Protocol/Params/Param/Measurement/Type@link",
            "Protocol/Params/Param/Measurement/Discreets@dependencyId",
            "Protocol/Params/Param/Interprete/LengthType",
            "Protocol/Params/Param/Interprete/Length",
            "Protocol/Params/Param/Interprete/Exceptions/Exception/Display@state",
            "Protocol/Params/Param/ArrayOptions@index",
            "Protocol/Params/Param/SNMP/OID@id",
            "Protocol/QActions/QAction@id",
            "Protocol/QActions/QAction@triggers",
            "Protocol/QActions/QAction@encoding",
            "Protocol/Groups/Group@id",
            "Protocol/Groups/Group@connectionPID",
            "Protocol/Groups/Group/Content/Param",
            "Protocol/Groups/Group/Content/Action",
            "Protocol/Groups/Group/Content/Pair",
            "Protocol/Groups/Group/Content/Session",
            "Protocol/Groups/Group/Content/Trigger",
            "Protocol/Triggers/Trigger@id",
            "Protocol/Triggers/Trigger/On@id",
            "Protocol/Triggers/Trigger/Content/Id",
            "Protocol/Actions/Action@id",
            "Protocol/Actions/Action/On",
            "Protocol/Actions/Action/On@id",
            "Protocol/Actions/Action/On@nr",
            "Protocol/Actions/Action/Type",
            "Protocol/Timers/Timer@id",
            "Protocol/Timers/Timer/Time",
            "Protocol/Timers/Timer/Content/Group",
            "Protocol/HTTP/Session@id",
            "Protocol/HTTP/Session/Connection@id",
            "Protocol/HTTP/Session/Connection/Request@pid",
            "Protocol/HTTP/Session/Connection/Request/Data@pid",
            "Protocol/HTTP/Session/Connection/Request/Headers/Header@pid",
            "Protocol/HTTP/Session/Connection/Request/Parameters/Parameter@pid",
            "Protocol/HTTP/Session/Connection/Response@statusCode",
            "Protocol/HTTP/Session/Connection/Response/Content@pid",
            "Protocol/HTTP/Session/Connection/Response/Headers/Header@pid",
            "Protocol/Pairs/Pair@id",
            "Protocol/Pairs/Pair/Content/Command",
            "Protocol/Pairs/Pair/Content/Response",
            "Protocol/Pairs/Pair/Content/ResponseOnBadCommand",
            "Protocol/Commands/Command@id",
            "Protocol/Commands/Command@ascii",
            "Protocol/Commands/Command/Content/Param",
            "Protocol/Responses/Response@id",
            "Protocol/Responses/Response/Content/Param",
            "Protocol/Relations/Relation@path",
            "Protocol/ParameterGroups/Group@id",
            "Protocol/ParameterGroups/Group@dynamicId",
            "Protocol/ExportRules/ExportRule@table",
            "Protocol/TreeControls/TreeControl@parameterId",
            "Protocol/TreeControls/TreeControl/Hierarchy@path",
            "Protocol/TreeControls/TreeControl/Hierarchy/Table@id",
            "Protocol/TreeControls/TreeControl/Hierarchy/Table@parent",
            "Protocol/TreeControls/TreeControl/Hierarchy/Table@condition",
            "Protocol/TreeControls/TreeControl/ExtraDetails/LinkedDetails@detailsTableId",
            "Protocol/TreeControls/TreeControl/ExtraDetails/LinkedDetails@discreetColumnId",
            "Protocol/TreeControls/TreeControl/ExtraTab/Tab@parameter",
            "Protocol/TreeControls/TreeControl/ExtraTab/Tab@tableId",
            "Protocol/TreeControls/TreeControl/HiddenColumns",
            "Protocol/TreeControls/TreeControl/OverrideDisplayColumns",
            "Protocol/TreeControls/TreeControl/OverrideIconColumns",
            "Protocol/TreeControls/TreeControl/ReadonlyColumns",
        };

        private static readonly HashSet<string> CoveredEmptyValuePaths = new HashSet<string>(StringComparer.Ordinal)
        {
            "Protocol/Type@options",
            "Protocol/Type@advanced",
            "Protocol/Display@defaultPage",
            "Protocol/Display@pageOrder",
            "Protocol/Display@wideColumnPages",
            "Protocol/Params/Param@trending",
            "Protocol/Params/Param/Description",
            "Protocol/Params/Param/Type@id",
            "Protocol/Params/Param/Type@virtual",
            "Protocol/Params/Param/Alarm@options",
            "Protocol/Params/Param/Measurement/Discreets/Discreet/Display",
            "Protocol/Params/Param/Interprete/LengthType@id",
            "Protocol/Params/Param/Interprete/Exceptions/Exception/Display",
            "Protocol/Params/Param/ArrayOptions@options",
            "Protocol/Params/Param/ArrayOptions/ColumnOption@pid",
            "Protocol/Params/Param/SNMP/OID@options",
            "Protocol/Params/Param/SNMP/TrapOID@mapAlarm",
            "Protocol/ParameterGroups/Group@name",
            "Protocol/ExportRules/ExportRule@whereTag",
            "Protocol/ExportRules/ExportRule@whereAttribute",
            "Protocol/Ports/PortSettings@name",
            "Protocol/PortSettings@name",
        };

        private readonly string rawXml;
        private readonly Lazy<SimpleLineInfoProvider> lineInfoProvider;

        public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results, string rawXml)
            : base(test, context, results)
        {
            this.rawXml = rawXml;
            lineInfoProvider = new Lazy<SimpleLineInfoProvider>(() => new SimpleLineInfoProvider(rawXml));
        }

        public void Validate()
        {
            XmlSchemaSet schemaSet = XmlSchemaHelper.GetRelaxedProtocolSchemaSet();

            XmlReaderSettings innerSettings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
            };

            XmlReaderSettings validationSettings = new XmlReaderSettings
            {
                ValidationType = ValidationType.Schema,
            };
            validationSettings.Schemas.Add(schemaSet);

            List<IValidationResult> pendingResults = new List<IValidationResult>();
            TrackingNormalizingXmlReader tracker = null;
            XmlReader validatingReader = null;

            validationSettings.ValidationEventHandler += (sender, e) =>
            {
                HandleValidationEvent(e, tracker, validatingReader, pendingResults);
            };

            try
            {
                using (StringReader stringReader = new StringReader(rawXml))
                using (XmlReader innerReader = XmlReader.Create(stringReader, innerSettings))
                using (TrackingNormalizingXmlReader normalizingReader = new TrackingNormalizingXmlReader(innerReader))
                using (XmlReader reader = XmlReader.Create(normalizingReader, validationSettings))
                {
                    tracker = normalizingReader;
                    validatingReader = reader;

                    while (reader.Read())
                    {
                        // Read entire XML stream to collect all schema validation events.
                    }
                }
            }
            catch (XmlException)
            {
                // Non-well-formed XML is reported by CheckXmlWellFormedness (1.32).
                return;
            }

            results.AddRange(pendingResults);
        }

        private void HandleValidationEvent(
            ValidationEventArgs e,
            TrackingNormalizingXmlReader tracker,
            XmlReader reader,
            List<IValidationResult> pendingResults)
        {
            if (e.Severity != XmlSeverityType.Error || tracker == null || reader == null)
            {
                return;
            }

            string rawMessage = e.Message ?? String.Empty;

            // Identity constraints (xs:unique) are handled with DataMiner semantics by dedicated checks (IDs, Names, Discreets, etc.).
            if (ContainsOrdinalIgnoreCase(rawMessage, "duplicate key sequence") ||
                ContainsOrdinalIgnoreCase(rawMessage, "unique identity constraint"))
            {
                return;
            }

            string elementPath = tracker.CurrentElementPath;
            string parentPath = tracker.CurrentParentPath;
            string elementName = tracker.CurrentElementName;

            if (IsUnderConnections(elementPath))
            {
                // Protocol/Connections is validated by CheckConnections (1.23).
                return;
            }

            IReadable readableNode = ResolveReadableNode(e.Exception);

            // 1. DuplicateElement (1.33.3)
            if (ContainsOrdinalIgnoreCase(rawMessage, "cannot appear more than once") ||
                ContainsOrdinalIgnoreCase(rawMessage, "already exists in the content model"))
            {
                if (String.Equals(elementPath, "Protocol/Params/Param/Interprete/RawType", StringComparison.Ordinal))
                {
                    // Covered by CheckDuplicateTags.DuplicateRawTypeTag (1.31.1).
                    return;
                }

                string parentDisplay = String.IsNullOrEmpty(parentPath) ? "(document)" : parentPath;
                pendingResults.Add(Error.DuplicateElement(test, readableNode, readableNode, elementName, parentDisplay));
                return;
            }

            // 2. UnknownAttribute (1.33.2)
            if (reader.NodeType == XmlNodeType.Attribute &&
                (ContainsOrdinalIgnoreCase(rawMessage, "attribute is not declared") ||
                 ContainsOrdinalIgnoreCase(rawMessage, "Could not find schema information for the attribute") ||
                 ContainsOrdinalIgnoreCase(rawMessage, "attribute is not allowed") ||
                 ContainsOrdinalIgnoreCase(rawMessage, "attribute cannot be present")))
            {
                string attributeName = reader.LocalName;
                pendingResults.Add(Error.UnknownAttribute(test, readableNode, readableNode, attributeName, elementPath));
                return;
            }

            // 3. UnknownElement (1.33.1)
            if (ContainsOrdinalIgnoreCase(rawMessage, "has invalid child element") ||
                ContainsOrdinalIgnoreCase(rawMessage, "cannot contain child element") ||
                ContainsOrdinalIgnoreCase(rawMessage, "Element is not allowed when") ||
                ContainsOrdinalIgnoreCase(rawMessage, "element is not declared") ||
                ContainsOrdinalIgnoreCase(rawMessage, "Could not find schema information for the element") ||
                ContainsOrdinalIgnoreCase(rawMessage, "element is not supported in this context"))
            {
                if (String.Equals(parentPath, "Protocol/Groups/Group/Content", StringComparison.Ordinal) &&
                    GroupContentChoiceElements.Contains(elementName))
                {
                    // Mixed types in Group/Content are covered by CheckContentTag.MixedTypes (4.10.2).
                    return;
                }

                string parentDisplay = String.IsNullOrEmpty(parentPath) ? "(document)" : parentPath;
                pendingResults.Add(Error.UnknownElement(test, readableNode, readableNode, elementName, parentDisplay));
                return;
            }

            // 4. InvalidSchemaValue (1.33.4)
            string targetPath = reader.NodeType == XmlNodeType.Attribute
                ? $"{elementPath}@{reader.LocalName}"
                : elementPath;

            if (CoveredInvalidValuePaths.Contains(targetPath))
            {
                return;
            }

            if (ContainsOrdinalIgnoreCase(rawMessage, "The value '' is invalid") &&
                CoveredEmptyValuePaths.Contains(targetPath))
            {
                return;
            }

            string cleanedMessage = CleanSchemaMessage(rawMessage);
            pendingResults.Add(Error.InvalidSchemaValue(test, readableNode, readableNode, targetPath, cleanedMessage));
        }

        private IReadable ResolveReadableNode(XmlSchemaException exception)
        {
            IProtocol protocol = context.ProtocolModel?.Protocol;
            ParserXmlElement root = context.Document?.Root;
            if (root == null || exception == null || exception.LineNumber <= 0)
            {
                return protocol;
            }

            SimpleLineInfoProvider info = lineInfoProvider.Value;
            int lineIndex = exception.LineNumber - 1;
            if (lineIndex < 0 || lineIndex >= info.Lines)
            {
                return protocol;
            }

            int columnIndex = Math.Max(0, exception.LinePosition - 1);
            int offset = info.GetOffset(lineIndex, columnIndex);

            ParserXmlElement deepest = FindDeepestElementAtOffset(root, offset);
            if (deepest == null || deepest == protocol?.ReadNode)
            {
                return protocol;
            }

            return new SchemaReadableNode(deepest, context.ProtocolModel);
        }

        private static ParserXmlElement FindDeepestElementAtOffset(ParserXmlElement current, int offset)
        {
            if (current == null || offset < current.FirstCharOffset || offset > current.LastCharOffset)
            {
                return null;
            }

            if (current.Children != null)
            {
                foreach (var child in current.Children)
                {
                    if (child is ParserXmlElement childElement)
                    {
                        ParserXmlElement found = FindDeepestElementAtOffset(childElement, offset);
                        if (found != null)
                        {
                            return found;
                        }
                    }
                }
            }

            return current;
        }

        private static bool IsUnderConnections(string elementPath)
        {
            return String.Equals(elementPath, "Protocol/Connections", StringComparison.Ordinal) ||
                   elementPath.StartsWith("Protocol/Connections/", StringComparison.Ordinal);
        }

        private static bool ContainsOrdinalIgnoreCase(string source, string value)
        {
            return source != null && source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string CleanSchemaMessage(string rawMessage)
        {
            if (String.IsNullOrEmpty(rawMessage))
            {
                return String.Empty;
            }

            string cleaned = rawMessage.Replace($"{XmlSchemaHelper.TargetNamespace}:", String.Empty);

            int expectedListIndex = cleaned.IndexOf(" List of possible elements expected:", StringComparison.Ordinal);
            if (expectedListIndex >= 0)
            {
                cleaned = cleaned.Substring(0, expectedListIndex);
            }

            return cleaned.Trim();
        }
    }

    internal sealed class SchemaReadableNode : IReadable
    {
        public SchemaReadableNode(ParserXmlElement readNode, IProtocolModel model)
        {
            ReadNode = readNode;
            Model = model;
        }

        public event PropertyChangedEventHandler PropertyChanged
        {
            add { }
            remove { }
        }

        public string TagName => ReadNode?.Name;

        public ParserXmlElement ReadNode { get; }

        public ParserXmlAttribute ReadAttribute => null;

        public IProtocolModel Model { get; }

        public IReadable Parent => Model?.Protocol;

        public T TryFindParent<T>() where T : IReadable
        {
            return Parent is T typedParent ? typedParent : default(T);
        }

        public void Accept(ProtocolVisitor visitor)
        {
        }
    }

    internal sealed class TrackingNormalizingXmlReader : XmlReader, IXmlLineInfo
    {
        private readonly XmlReader inner;
        private readonly IXmlLineInfo lineInfo;
        private readonly List<string> path = new List<string>();
        private bool pendingPop;

        public TrackingNormalizingXmlReader(XmlReader inner)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
            lineInfo = inner as IXmlLineInfo;
        }

        public string CurrentElementPath => String.Join("/", path);

        public string CurrentParentPath => path.Count <= 1 ? String.Empty : String.Join("/", path.GetRange(0, path.Count - 1));

        public string CurrentElementName => path.Count > 0 ? path[path.Count - 1] : String.Empty;

        public override XmlNodeType NodeType => inner.NodeType;

        public override string LocalName => inner.LocalName;

        public override string Prefix => inner.Prefix;

        public override string NamespaceURI
        {
            get
            {
                string ns = inner.NamespaceURI;
                if (inner.NodeType == XmlNodeType.Element || inner.NodeType == XmlNodeType.EndElement)
                {
                    return ShouldNormalizeElementNamespace(ns) ? XmlSchemaHelper.TargetNamespace : ns;
                }

                return ns;
            }
        }

        public override string Value
        {
            get
            {
                if (inner.NodeType == XmlNodeType.Attribute &&
                    String.Equals(inner.Name, "xmlns", StringComparison.Ordinal) &&
                    ShouldNormalizeElementNamespace(inner.Value))
                {
                    return XmlSchemaHelper.TargetNamespace;
                }

                return inner.Value;
            }
        }

        public override int Depth => inner.Depth;

        public override string BaseURI => inner.BaseURI;

        public override bool IsEmptyElement => inner.IsEmptyElement;

        public override int AttributeCount => inner.AttributeCount;

        public override bool EOF => inner.EOF;

        public override ReadState ReadState => inner.ReadState;

        public override XmlNameTable NameTable => inner.NameTable;

        public int LineNumber => lineInfo != null ? lineInfo.LineNumber : 0;

        public int LinePosition => lineInfo != null ? lineInfo.LinePosition : 0;

        public bool HasLineInfo() => lineInfo != null && lineInfo.HasLineInfo();

        public override bool Read()
        {
            if (pendingPop && path.Count > 0)
            {
                path.RemoveAt(path.Count - 1);
                pendingPop = false;
            }

            if (!inner.Read())
            {
                return false;
            }

            if (inner.NodeType == XmlNodeType.Element)
            {
                while (path.Count > inner.Depth)
                {
                    path.RemoveAt(path.Count - 1);
                }

                path.Add(inner.LocalName);
                if (inner.IsEmptyElement)
                {
                    pendingPop = true;
                }
            }
            else if (inner.NodeType == XmlNodeType.EndElement)
            {
                pendingPop = true;
            }

            return true;
        }

        public override string LookupNamespace(string prefix)
        {
            string ns = inner.LookupNamespace(prefix);
            if (String.IsNullOrEmpty(prefix) && ShouldNormalizeElementNamespace(ns))
            {
                return XmlSchemaHelper.TargetNamespace;
            }

            return ns;
        }

        public override string GetAttribute(int i) => inner.GetAttribute(i);

        public override string GetAttribute(string name) => inner.GetAttribute(name);

        public override string GetAttribute(string name, string namespaceURI) => inner.GetAttribute(name, namespaceURI);

        public override bool MoveToAttribute(string name) => inner.MoveToAttribute(name);

        public override bool MoveToAttribute(string name, string ns) => inner.MoveToAttribute(name, ns);

        public override bool MoveToFirstAttribute() => inner.MoveToFirstAttribute();

        public override bool MoveToNextAttribute() => inner.MoveToNextAttribute();

        public override bool MoveToElement() => inner.MoveToElement();

        public override void ResolveEntity() => inner.ResolveEntity();

        public override bool ReadAttributeValue() => inner.ReadAttributeValue();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }

            base.Dispose(disposing);
        }

        private static bool ShouldNormalizeElementNamespace(string ns)
        {
            return String.IsNullOrEmpty(ns) || String.Equals(ns, XmlSchemaHelper.UnitTestNamespace, StringComparison.Ordinal);
        }
    }
}
