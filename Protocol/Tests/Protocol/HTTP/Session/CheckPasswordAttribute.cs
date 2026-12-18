namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.HTTP.Session.CheckPasswordAttribute
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Skyline.DataMiner.CICD.Models.Protocol.Edit;
    using Skyline.DataMiner.CICD.Models.Protocol.Enums;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Models.Protocol.Read.Linking;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Generic;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckPasswordAttribute, Category.HTTP)]
    internal class CheckPasswordAttribute : IValidate, ICodeFix/*, ICompare*/
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            ValidateHelper helper = new ValidateHelper(this, context, results);
            foreach (IHTTPSession session in context.EachHttpSessionWithValidId())
            {
                helper.Validate(session);
            }

            return results;
        }

        public ICodeFixResult Fix(CodeFixContext context)
        {
            CodeFixResult result = new CodeFixResult();

            switch (context.Result.ErrorId)
            {
                case ErrorIds.MissingPasswordOption:
                    {
                        if (!(context.Result.ReferenceNode is IParamsParam readParam))
                        {
                            result.Message = $"'{nameof(readParam)}' is null.";
                            return result;
                        }

                        var editParam = context.Protocol?.Params?.Get(readParam);
                        if (editParam == null)
                        {
                            result.Message = $"'{nameof(editParam)}' is null.";
                            return result;
                        }

                        if (editParam.Measurement == null)
                        {
                            editParam.Measurement = new ParamsParamMeasurement();
                        }

                        if (editParam.Measurement.Type == null)
                        {
                            editParam.Measurement.Type = new ParamsParamMeasurementType(EnumParamMeasurementType.String);
                        }
                        else if (!editParam.Measurement.Type.Value.HasValue)
                        {
                            editParam.Measurement.Type.Value = EnumParamMeasurementType.String;
                        }

                        string existingOptions = editParam.Measurement.Type.Options?.Value;
                        if (String.IsNullOrWhiteSpace(existingOptions))
                        {
                            editParam.Measurement.Type.Options = new AttributeValue<string>("password");
                        }
                        else
                        {
                            List<string> options = existingOptions.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                            if (!options.Any(o => String.Equals(o.Trim(), "password", StringComparison.OrdinalIgnoreCase)))
                            {
                                options.Add("password");
                            }

                            editParam.Measurement.Type.Options = new AttributeValue<string>(String.Join(";", options));
                        }

                        result.Success = true;
                        break;
                    }

                default:
                    result.Message = String.Format("This error ({0}) isn't implemented.", context.Result.ErrorId.ToString());
                    break;
            }

            return result;
        }

        ////public List<IValidationResult> Compare(MajorChangeCheckContext context)
        ////{
        ////    List<IValidationResult> results = new List<IValidationResult>();

        ////    return results;
        ////}
    }

    internal class ValidateHelper : ValidateHelperBase
    {
        public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results)
            : base(test, context, results)
        {
        }

        public void Validate(IHTTPSession session)
        {
            if (session.Password == null)
            {
                return;
            }

            (GenericStatus valueStatus, uint _) = GenericTests.CheckBasics<uint>(session.Password.Value);

            if (valueStatus.HasFlag(GenericStatus.Empty) ||
                valueStatus.HasFlag(GenericStatus.Invalid) ||
                !GenericTests.IsPlainNumbers(session.Password.Value))
            {
                results.Add(Error.HardcodedCredential(test, session, session, session.Password.RawValue, session.Id.RawValue));
                return;
            }

            if (!context.ProtocolModel.TryGetObjectByKey<IParamsParam>(Mappings.ParamsById, session.Password.Value, out IParamsParam credParam))
            {
                results.Add(Error.NonExistingId(test, session, session, session.Password.Value, session.Id.RawValue));
                return;
            }

            RelationManager relationManager = context.ProtocolModel.RelationManager;
            bool hasPartner = TryGetPairedParam(credParam, relationManager, out IParamsParam partnerParam);

            CheckDefaultValue(credParam, session);
            if (hasPartner)
            {
                CheckDefaultValue(partnerParam, session);
            }

            CheckPasswordOption(credParam, hasPartner, partnerParam, relationManager, session);
        }

        private void CheckDefaultValue(IParamsParam param, IHTTPSession session)
        {
            if (param.Interprete?.DefaultValue != null && !String.IsNullOrEmpty(param.Interprete.DefaultValue.Value))
            {
                results.Add(Error.CredentialParamWithDefaultValue(test, param, param.Interprete.DefaultValue, param.Id.RawValue, session.Id.RawValue));
            }
        }

        private void CheckPasswordOption(IParamsParam credParam, bool hasPartner, IParamsParam partnerParam, RelationManager relationManager, IHTTPSession session)
        {
            bool credHasPassword = credParam.Measurement?.Type?.GetOptions()?.HasPassword == true;

            if (!hasPartner)
            {
                if (!credHasPassword)
                {
                    AddMissingPasswordOptionError(credParam, session);
                }

                return;
            }

            bool partnerHasPassword = partnerParam.Measurement?.Type?.GetOptions()?.HasPassword == true;
            bool credDisplayed = credParam.IsInSLElement(relationManager) || credParam.GetRTDisplay();
            bool partnerDisplayed = partnerParam.IsInSLElement(relationManager) || partnerParam.GetRTDisplay();

            if (!credHasPassword && !partnerHasPassword)
            {
                if (!credDisplayed && partnerDisplayed)
                {
                    AddMissingPasswordOptionError(partnerParam, session);
                }
                else if (credDisplayed && partnerDisplayed)
                {
                    AddMissingPasswordOptionError(credParam, session);
                    AddMissingPasswordOptionError(partnerParam, session);
                }
                else
                {
                    AddMissingPasswordOptionError(credParam, session);
                }
            }
            else if (!credHasPassword && partnerHasPassword)
            {
                if (credDisplayed)
                {
                    AddMissingPasswordOptionError(credParam, session);
                }
            }
            else if (credHasPassword && !partnerHasPassword)
            {
                if (partnerDisplayed)
                {
                    AddMissingPasswordOptionError(partnerParam, session);
                }
            }
        }

        private void AddMissingPasswordOptionError(IParamsParam param, IHTTPSession session)
        {
            IReadable positionNode = (IReadable)param.Measurement?.Type?.Options
                                     ?? (IReadable)param.Measurement?.Type
                                     ?? (IReadable)param.Measurement
                                     ?? param;

            results.Add(Error.MissingPasswordOption(test, param, positionNode, param.Id.RawValue, session.Id.RawValue));
        }

        private static bool TryGetPairedParam(IParamsParam param, RelationManager relationManager, out IParamsParam pairedParam)
        {
            pairedParam = null;

            if (param.IsRead())
            {
                return param.TryGetWrite(relationManager, out pairedParam);
            }

            if (param.IsWrite())
            {
                return param.TryGetRead(relationManager, out pairedParam);
            }

            return false;
        }
    }
}