namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.CheckXmlWellFormedness
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Xml;

    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Enums;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckXmlWellFormedness, Category.Protocol, TestOrder.Pre1)]
    internal class CheckXmlWellFormedness : IValidate
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            if (context?.ProtocolModel?.IsExportedProtocolModel == true)
            {
                return results;
            }

            string rawXml = XmlSchemaHelper.GetRawXml(context?.Document);
            if (String.IsNullOrWhiteSpace(rawXml))
            {
                return results;
            }

            XmlReaderSettings settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
            };

            try
            {
                using (StringReader stringReader = new StringReader(rawXml))
                using (XmlReader reader = XmlReader.Create(stringReader, settings))
                {
                    while (reader.Read())
                    {
                        // Traverse the entire XML document to detect any well-formedness errors.
                    }
                }
            }
            catch (XmlException ex)
            {
                var protocol = context.ProtocolModel?.Protocol;
                IValidationResult error = Error.NotWellFormed(
                    this,
                    protocol,
                    protocol,
                    Convert.ToString(ex.LineNumber, CultureInfo.InvariantCulture),
                    Convert.ToString(ex.LinePosition, CultureInfo.InvariantCulture),
                    ex.Message);

                if (protocol == null && ex.LineNumber > 0 && error is ValidationResult validationResult)
                {
                    validationResult.Line = ex.LineNumber;
                }

                results.Add(error);
            }

            return results;
        }
    }
}
