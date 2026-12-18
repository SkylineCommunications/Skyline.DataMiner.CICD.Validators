namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.HTTP.Session.CheckUsernameAttribute
{
    using System;
    using System.Collections.Generic;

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

    [Test(CheckId.CheckUsernameAttribute, Category.HTTP)]
    internal class CheckUsernameAttribute : IValidate/*, ICodeFix, ICompare*/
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

        ////public ICodeFixResult Fix(CodeFixContext context)
        ////{
        ////    CodeFixResult result = new CodeFixResult();

        ////    switch (context.Result.ErrorId)
        ////    {

        ////        default:
        ////            result.Message = String.Format("This error ({0}) isn't implemented.", context.Result.ErrorId.ToString());
        ////            break;
        ////    }

        ////    return result;
        ////}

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
            if (session.UserName == null)
            {
                return;
            }

            (GenericStatus valueStatus, uint _) = GenericTests.CheckBasics<uint>(session.UserName.Value);

            if (valueStatus.HasFlag(GenericStatus.Empty) ||
                valueStatus.HasFlag(GenericStatus.Invalid) ||
                !GenericTests.IsPlainNumbers(session.UserName.Value))
            {
                results.Add(Error.HardcodedCredential(test, session, session, session.UserName.RawValue, session.Id.RawValue));
                return;
            }

            if (!context.ProtocolModel.TryGetObjectByKey<IParamsParam>(Mappings.ParamsById, session.UserName.Value, out IParamsParam credParam))
            {
                results.Add(Error.NonExistingId(test, session, session, session.UserName.Value, session.Id.RawValue));
                return;
            }

            RelationManager relationManager = context.ProtocolModel.RelationManager;

            CheckDefaultValue(credParam, session);
            if (TryGetPairedParam(credParam, relationManager, out IParamsParam partnerParam))
            {
                CheckDefaultValue(partnerParam, session);
            }
        }

        private void CheckDefaultValue(IParamsParam param, IHTTPSession session)
        {
            if (param.Interprete?.DefaultValue != null && !String.IsNullOrEmpty(param.Interprete.DefaultValue.Value))
            {
                results.Add(Error.CredentialParamWithDefaultValue(test, param, param.Interprete.DefaultValue, param.Id.RawValue, session.Id.RawValue));
            }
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