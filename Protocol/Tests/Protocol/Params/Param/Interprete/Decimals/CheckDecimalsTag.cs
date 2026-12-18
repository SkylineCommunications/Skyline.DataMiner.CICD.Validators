namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.Params.Param.Interprete.Decimals.CheckDecimalsTag
{
    using System.Collections.Generic;

    using Skyline.DataMiner.CICD.Models.Protocol.Edit;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Generic;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckDecimalsTag, Category.Param)]
    internal class CheckDecimalsTag : IValidate, ICodeFix/*, ICompare*/
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            if (context?.ProtocolModel?.IsExportedProtocolModel == true)
            {
                return results;
            }

            foreach (IParamsParam param in context.EachParamWithValidId())
            {
                ValidateHelper helper = new ValidateHelper(this, context, results, param);
                helper.Validate();
            }

            return results;
        }

        public ICodeFixResult Fix(CodeFixContext context)
        {
            CodeFixResult result = new CodeFixResult();

            if (context.Protocol?.Params == null)
            {
                result.Message = "No Params found.";
                return result;
            }

            if (!(context.Result.ReferenceNode is IParamsParam readParam))
            {
                result.Message = "'readParam' is null.";
                return result;
            }

            var editParam = context.Protocol.Params.Get(readParam);
            if (editParam == null)
            {
                result.Message = "'editParam' is null.";
                return result;
            }

            switch (context.Result.ErrorId)
            {
                case ErrorIds.MissingTagForDateTime:
                case ErrorIds.UnexpectedValueForDateTime:
                    if (editParam.Interprete == null)
                    {
                        editParam.Interprete = new ParamsParamInterprete();
                    }

                    editParam.Interprete.Decimals = new ElementValue<uint?>(8);
                    result.Success = true;
                    break;

                case ErrorIds.UntrimmedTag:
                    if (editParam.Interprete?.Decimals != null && readParam.Interprete?.Decimals?.Value != null)
                    {
                        editParam.Interprete.Decimals = new ElementValue<uint?>(readParam.Interprete.Decimals.Value);
                        result.Success = true;
                    }

                    break;

                default:
                    result.Message = $"This error ({context.Result.ErrorId}) isn't implemented.";
                    break;
            }

            return result;
        }
    }

    internal class ValidateHelper : ValidateHelperBase
    {
        private const uint ExpectedDateTimeDecimals = 8;
        private readonly IParamsParam param;

        public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results, IParamsParam param)
            : base(test, context, results)
        {
            this.param = param;
        }

        public void Validate()
        {
            bool isDateTime = param.IsDateTime();
            var decimals = param.Interprete?.Decimals;

            if (decimals == null)
            {
                if (isDateTime)
                {
                    IReadable positionNode = (IReadable)param.Interprete ?? param;
                    results.Add(Error.MissingTagForDateTime(test, param, positionNode, param.Id.RawValue));
                }

                return;
            }

            (GenericStatus status, string rawValue, uint? parsedValue) = GenericTests.CheckBasics(decimals, isRequired: isDateTime);

            if (status.HasFlag(GenericStatus.Empty))
            {
                results.Add(Error.EmptyTag(test, param, decimals, param.Id.RawValue));
                return;
            }

            if (status.HasFlag(GenericStatus.Invalid) || !GenericTests.IsPlainNumbers(rawValue))
            {
                results.Add(Error.InvalidValue(test, param, decimals, rawValue, param.Id.RawValue));
                return;
            }

            if (isDateTime && parsedValue != ExpectedDateTimeDecimals)
            {
                results.Add(Error.UnexpectedValueForDateTime(test, param, decimals, rawValue, param.Id.RawValue));
                return;
            }

            if (status.HasFlag(GenericStatus.Untrimmed))
            {
                results.Add(Error.UntrimmedTag(test, param, decimals, param.Id.RawValue, rawValue));
            }
        }
    }
}