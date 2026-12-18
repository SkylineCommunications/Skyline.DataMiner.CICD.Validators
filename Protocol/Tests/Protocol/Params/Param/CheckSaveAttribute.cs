namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.Params.Param.CheckSaveAttribute
{
    using System.Collections.Generic;
    using System.Linq;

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

    [Test(CheckId.CheckSaveAttribute, Category.Param)]
    internal class CheckSaveAttribute : IValidate, ICodeFix/*, ICompare*/
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            if (context.ProtocolModel?.Protocol?.Params == null)
            {
                return results;
            }

            ValidateHelper helper = new ValidateHelper(this, context, results);
            foreach (IParamsParam param in context.EachParamWithValidId())
            {
                helper.Validate(param);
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

            var paramReadNode = context.Result.ReferenceNode as IParamsParam;
            if (paramReadNode == null)
            {
                result.Message = "'paramReadNode' is null.";
                return result;
            }

            var paramEditNode = context.Protocol.Params.Get(paramReadNode);
            if (paramEditNode == null)
            {
                result.Message = "'paramEditNode' is null.";
                return result;
            }

            switch (context.Result.ErrorId)
            {
                case ErrorIds.EmptyAttribute:
                case ErrorIds.ExcessiveFalseAttribute:
                case ErrorIds.UnsupportedSaveOnWriteParam:
                case ErrorIds.UnsupportedSaveOnTable:
                    paramEditNode.Save = null;
                    result.Success = true;
                    break;

                case ErrorIds.UntrimmedAttribute:
                    if (paramEditNode.Save == null)
                    {
                        result.Message = "Save attribute was already removed.";
                        result.Success = true;
                        break;
                    }

                    paramEditNode.Save.Value = paramReadNode.Save.Value;
                    result.Success = true;
                    break;

                default:
                    result.Message = $"This error ({context.Result.ErrorId}) isn't implemented.";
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
        private readonly RelationManager relationManager;

        public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results)
            : base(test, context, results)
        {
            relationManager = context.ProtocolModel.RelationManager;
        }

        public void Validate(IParamsParam param)
        {
            var save = param.Save;
            if (save == null)
            {
                return;
            }

            (GenericStatus status, string saveRawValue, bool? saveValue) = GenericTests.CheckBasics(save, isRequired: false);

            // Empty
            if (status.HasFlag(GenericStatus.Empty))
            {
                results.Add(Error.EmptyAttribute(test, param, save, param.Id.RawValue));
                return;
            }

            // Invalid
            if (status.HasFlag(GenericStatus.Invalid) || saveValue == null)
            {
                results.Add(Error.InvalidValue(test, param, save, saveRawValue, param.Id.RawValue));
                return;
            }

            if (!saveValue.Value)
            {
                results.Add(Error.ExcessiveFalseAttribute(test, param, save, param.Id.RawValue));
            }
            else if (param.IsTable())
            {
                results.Add(Error.UnsupportedSaveOnTable(test, param, save, param.Id.RawValue));
            }
            else if (param.Type?.Value == EnumParamType.Write || param.Type?.Value == EnumParamType.WriteBit)
            {
                results.Add(Error.UnsupportedSaveOnWriteParam(test, param, save, param.Type.RawValue, param.Id.RawValue));
            }
            else if (param.TryGetTableFromReadAndWrite(relationManager, out _))
            {
                results.Add(Error.UnrecommendedSaveOnColumnParam(test, param, save, param.Id.RawValue));
            }
            else if (param.GetResponses(relationManager).Any())
            {
                results.Add(Error.UnrecommendedSavedReadParam(test, param, save, param.Id.RawValue));
            }

            // Untrimmed
            if (status.HasFlag(GenericStatus.Untrimmed))
            {
                results.Add(Error.UntrimmedAttribute(test, param, save, param.Id.RawValue, saveRawValue));
            }
        }
    }
}