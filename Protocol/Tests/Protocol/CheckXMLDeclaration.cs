namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.CheckXMLDeclaration
{
    using System;
    using System.Collections.Generic;

    using Skyline.DataMiner.CICD.Parsers.Common.XmlEdit;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckXMLDeclaration, Category.Protocol)]
    internal class CheckXMLDeclaration : IValidate, ICodeFix
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            if (context?.Document == null || context.ProtocolModel?.Protocol == null || context.ProtocolModel.IsExportedProtocolModel)
            {
                return results;
            }

            var protocol = context.ProtocolModel.Protocol;
            var declaration = context.Document.Declaration;
            if (declaration == null)
            {
                results.Add(Error.MissingDeclaration(this, protocol, protocol));
                return results;
            }

            string encoding = declaration.Encoding;
            if (encoding == null)
            {
                results.Add(Error.MissingEncoding(this, protocol, protocol));
                return results;
            }

            if (!String.Equals(encoding, "UTF-8", StringComparison.OrdinalIgnoreCase))
            {
                results.Add(Error.InvalidDeclaration(this, protocol, protocol, encoding, "UTF-8"));
            }

            return results;
        }

        public ICodeFixResult Fix(CodeFixContext context)
        {
            CodeFixResult result = new CodeFixResult();

            if (context?.Document == null)
            {
                result.Message = "XML document is null.";
                return result;
            }

            switch (context.Result.ErrorId)
            {
                case ErrorIds.InvalidDeclaration:
                case ErrorIds.MissingEncoding:
                    {
                        var declaration = context.Document.Declaration;
                        if (declaration != null)
                        {
                            declaration.Encoding = "UTF-8";
                            result.Success = true;
                        }
                        else
                        {
                            result.Message = "XML declaration is null.";
                        }

                        break;
                    }

                case ErrorIds.MissingDeclaration:
                    {
                        context.Document.Declaration = new XmlDeclaration("1.0")
                        {
                            Encoding = "utf-8",
                        };

                        if (context.Document.Children.Count >= 2 && !(context.Document.Children[1] is XmlText))
                        {
                            context.Document.Children.Insert(1, new XmlText(Environment.NewLine));
                        }

                        result.Success = true;
                        break;
                    }

                default:
                    result.Message = $"This error ({context.Result.ErrorId}) isn't implemented.";
                    break;
            }

            return result;
        }
    }
}