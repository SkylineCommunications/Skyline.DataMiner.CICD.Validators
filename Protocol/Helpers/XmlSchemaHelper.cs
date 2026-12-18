namespace Skyline.DataMiner.CICD.Validators.Protocol.Helpers
{
    using System;
    using System.IO;
    using System.Text;
    using System.Xml;
    using System.Xml.Schema;

    using ParsersXmlDocument = Skyline.DataMiner.CICD.Parsers.Common.Xml.XmlDocument;
    using ParsersXmlElement = Skyline.DataMiner.CICD.Parsers.Common.Xml.XmlElement;
    using ParsersXmlNode = Skyline.DataMiner.CICD.Parsers.Common.Xml.XmlNode;

    internal static class XmlSchemaHelper
    {
        internal const string TargetNamespace = "http://www.skyline.be/protocol";
        internal const string UnitTestNamespace = "http://www.skyline.be/validatorProtocolUnitTest";

        private static readonly Lazy<XmlSchemaSet> RelaxedProtocolSchemaSet = new Lazy<XmlSchemaSet>(CreateRelaxedProtocolSchemaSet, true);

        public static XmlSchemaSet GetRelaxedProtocolSchemaSet()
        {
            return RelaxedProtocolSchemaSet.Value;
        }

        public static string GetRawXml(ParsersXmlDocument document)
        {
            if (document == null)
            {
                return null;
            }

            if (document.Children != null && document.Children.Count > 0)
            {
                StringBuilder sb = new StringBuilder();
                foreach (ParsersXmlNode child in document.Children)
                {
                    AppendRawTokens(child, sb);
                }

                if (sb.Length > 0)
                {
                    return sb.ToString();
                }
            }

            return document.GetXml();
        }

        private static void AppendRawTokens(ParsersXmlNode node, StringBuilder sb)
        {
            if (node == null)
            {
                return;
            }

            if (node is ParsersXmlElement element)
            {
                if (element.Token != null)
                {
                    sb.Append(element.Token.Text);
                }

                if (element.Children != null)
                {
                    foreach (ParsersXmlNode child in element.Children)
                    {
                        AppendRawTokens(child, sb);
                    }
                }

                if (element.TokenClose != null && !Object.ReferenceEquals(element.TokenClose, element.Token))
                {
                    sb.Append(element.TokenClose.Text);
                }

                return;
            }

            if (node.Token != null)
            {
                sb.Append(node.Token.Text);
            }
        }

        private static XmlSchemaSet CreateRelaxedProtocolSchemaSet()
        {
            string protocolXsdPath = FindProtocolXsdPath();

            XmlDocument doc = new XmlDocument();
            using (XmlReader reader = XmlReader.Create(protocolXsdPath, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
            {
                doc.Load(reader);
            }

            XmlNamespaceManager nsmgr = new XmlNamespaceManager(doc.NameTable);
            nsmgr.AddNamespace("xs", "http://www.w3.org/2001/XMLSchema");

            ResolveIncludes(doc, nsmgr, Path.GetDirectoryName(protocolXsdPath));
            MakeElementsOptional(doc, nsmgr);
            MakeAttributesOptional(doc, nsmgr);
            RemoveKeysAndKeyReferences(doc, nsmgr);

            XmlSchemaSet schemaSet = new XmlSchemaSet
            {
                XmlResolver = new XmlUrlResolver(),
            };

            using (StringReader stringReader = new StringReader(doc.OuterXml))
            using (XmlReader schemaReader = XmlReader.Create(stringReader, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit }))
            {
                schemaSet.Add(TargetNamespace, schemaReader);
            }

            schemaSet.Compile();
            return schemaSet;
        }

        private static string FindProtocolXsdPath()
        {
            string assemblyDir = Path.GetDirectoryName(typeof(XmlSchemaHelper).Assembly.Location);
            if (!String.IsNullOrEmpty(assemblyDir))
            {
                string candidate = Path.Combine(assemblyDir, "Skyline", "XSD", "protocol.xsd");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (!String.IsNullOrEmpty(baseDir))
            {
                string candidate = Path.Combine(baseDir, "Skyline", "XSD", "protocol.xsd");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            throw new FileNotFoundException("Could not locate 'Skyline\\XSD\\protocol.xsd' in the application output directory.");
        }

        private static void ResolveIncludes(XmlDocument doc, XmlNamespaceManager nsmgr, string xsdDirectory)
        {
            if (String.IsNullOrEmpty(xsdDirectory) || doc.DocumentElement == null)
            {
                return;
            }

            XmlNodeList includeNodes = doc.DocumentElement.SelectNodes(".//xs:include", nsmgr);
            if (includeNodes == null)
            {
                return;
            }

            foreach (XmlNode node in includeNodes)
            {
                XmlAttribute schemaLocationAttr = node.Attributes?["schemaLocation"];
                if (schemaLocationAttr == null || String.IsNullOrWhiteSpace(schemaLocationAttr.Value))
                {
                    continue;
                }

                string includePath = Path.Combine(xsdDirectory, schemaLocationAttr.Value);
                if (File.Exists(includePath))
                {
                    schemaLocationAttr.Value = new Uri(includePath).AbsoluteUri;
                }
            }
        }

        private static void MakeElementsOptional(XmlDocument doc, XmlNamespaceManager nsmgr)
        {
            XmlNodeList elementList = doc.DocumentElement?.SelectNodes(".//xs:element", nsmgr);
            if (elementList == null)
            {
                return;
            }

            foreach (XmlNode node in elementList)
            {
                XmlNodeList minOccursAttrs = node.SelectNodes("./@minOccurs");
                if (minOccursAttrs != null && minOccursAttrs.Count > 0)
                {
                    if (!IsHttpRequestNode(node) && !IsExposerNode(node))
                    {
                        foreach (XmlNode minOccursAttr in minOccursAttrs)
                        {
                            if (!String.Equals(minOccursAttr.Value, "0", StringComparison.Ordinal))
                            {
                                minOccursAttr.Value = "0";
                            }
                        }
                    }
                }
                else
                {
                    bool isRootNode = String.Equals(node.Attributes?["name"]?.Value, "Protocol", StringComparison.Ordinal)
                        && String.Equals(node.ParentNode?.Name, "xs:schema", StringComparison.Ordinal);

                    if (!isRootNode)
                    {
                        XmlAttribute minOccursAttr = doc.CreateAttribute("minOccurs");
                        minOccursAttr.Value = "0";
                        node.Attributes?.Append(minOccursAttr);
                    }
                }
            }
        }

        private static bool IsExposerNode(XmlNode node)
        {
            return String.Equals(node.Attributes?["name"]?.Value, "Exposer", StringComparison.Ordinal);
        }

        private static bool IsHttpRequestNode(XmlNode node)
        {
            string name = node.Attributes?["name"]?.Value;
            string type = node.Attributes?["type"]?.Value;

            if (String.IsNullOrEmpty(name) || String.IsNullOrEmpty(type))
            {
                return false;
            }

            return (String.Equals(name, "Headers", StringComparison.Ordinal)
                    || String.Equals(name, "Parameters", StringComparison.Ordinal)
                    || String.Equals(name, "Data", StringComparison.Ordinal))
                && (String.Equals(type, "HttpRequestHeaders", StringComparison.Ordinal)
                    || String.Equals(type, "HttpRequestData", StringComparison.Ordinal)
                    || String.Equals(type, "HttpRequestParameters", StringComparison.Ordinal));
        }

        private static void MakeAttributesOptional(XmlDocument doc, XmlNamespaceManager nsmgr)
        {
            XmlNodeList attributeList = doc.DocumentElement?.SelectNodes(".//xs:attribute", nsmgr);
            if (attributeList == null)
            {
                return;
            }

            foreach (XmlNode node in attributeList)
            {
                XmlNodeList useAttrs = node.SelectNodes("./@use");
                if (useAttrs != null && useAttrs.Count > 0)
                {
                    foreach (XmlNode useAttr in useAttrs)
                    {
                        if (!String.Equals(useAttr.Value, "optional", StringComparison.Ordinal))
                        {
                            useAttr.Value = "optional";
                        }
                    }
                }
                else
                {
                    XmlAttribute useAttr = doc.CreateAttribute("use");
                    useAttr.Value = "optional";
                    node.Attributes?.Append(useAttr);
                }
            }
        }

        private static void RemoveKeysAndKeyReferences(XmlDocument doc, XmlNamespaceManager nsmgr)
        {
            XmlNodeList keyRefList = doc.DocumentElement?.SelectNodes(".//xs:keyref", nsmgr);
            if (keyRefList != null)
            {
                foreach (XmlNode node in keyRefList)
                {
                    node.ParentNode?.RemoveChild(node);
                }
            }

            XmlNodeList keyList = doc.DocumentElement?.SelectNodes(".//xs:key", nsmgr);
            if (keyList != null)
            {
                foreach (XmlNode node in keyList)
                {
                    node.ParentNode?.RemoveChild(node);
                }
            }
        }
    }
}
