namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.QActions.QAction.CheckRowAttribute
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Skyline.DataMiner.CICD.Models.Protocol.Edit;
    using Skyline.DataMiner.CICD.Models.Protocol.Enums;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Models.Protocol.Read.Interfaces;
    using Skyline.DataMiner.CICD.Models.Protocol.Read.Linking;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Generic;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckRowAttribute, Category.QAction)]
    internal class CheckRowAttribute : IValidate, ICodeFix/*, ICompare*/
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            if (context?.ProtocolModel == null)
            {
                return results;
            }

            ValidateHelper helper = new ValidateHelper(this, context, results);
            foreach (IQActionsQAction qAction in context.EachQActionWithValidId())
            {
                helper.Validate(qAction);
            }

            return results;
        }

        public ICodeFixResult Fix(CodeFixContext context)
        {
            CodeFixResult result = new CodeFixResult();

            switch (context.Result.ErrorId)
            {
                case ErrorIds.EmptyAttribute:
                case ErrorIds.ExcessiveFalseAttribute:
                    if (TryGetEditQAction(context, result, out _, out var editQAction))
                    {
                        editQAction.Row = null;
                        result.Success = true;
                    }

                    break;

                case ErrorIds.UntrimmedAttribute:
                    if (TryGetEditQAction(context, result, out var readQAction, out editQAction))
                    {
                        if (editQAction.Row == null)
                        {
                            result.Message = "'editQAction.Row' is null.";
                            break;
                        }

                        editQAction.Row.Value = readQAction.Row.Value;
                        result.Success = true;
                    }

                    break;

                case ErrorIds.MissingRowOnWriteColumnTrigger:
                    if (TryGetEditQAction(context, result, out _, out editQAction))
                    {
                        editQAction.Row = true;
                        result.Success = true;
                    }

                    break;

                default:
                    result.Message = $"This error ({context.Result.ErrorId}) isn't implemented.";
                    break;
            }

            return result;
        }

        private static bool TryGetEditQAction(CodeFixContext context, CodeFixResult result, out IQActionsQAction readQAction, out QActionsQAction editQAction)
        {
            readQAction = context.Result.ReferenceNode as IQActionsQAction;
            if (readQAction == null)
            {
                result.Message = "'readQAction' is null.";
                editQAction = null;
                return false;
            }

            editQAction = context.Protocol?.QActions?.Get(readQAction);
            if (editQAction == null)
            {
                result.Message = "'editQAction' is null.";
                return false;
            }

            return true;
        }

        ////public List<IValidationResult> Compare(MajorChangeCheckContext context)
        ////{
        ////    List<IValidationResult> results = new List<IValidationResult>();

        ////    return results;
        ////}
    }

    internal class ValidateHelper : ValidateHelperBase
    {
        private readonly IProtocolModel protocolModel;
        private readonly RelationManager relationManager;

        public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results)
            : base(test, context, results)
        {
            protocolModel = context.ProtocolModel;
            relationManager = protocolModel.RelationManager;
        }

        public void Validate(IQActionsQAction qAction)
        {
            var row = qAction.Row;
            bool? rowValue = null;

            if (row != null)
            {
                (GenericStatus status, string rawValue, bool? value) = GenericTests.CheckBasics(row, isRequired: false);

                // Empty
                if (status.HasFlag(GenericStatus.Empty))
                {
                    results.Add(Error.EmptyAttribute(test, qAction, row, qAction.Id.RawValue));
                    return;
                }

                // Invalid
                if (status.HasFlag(GenericStatus.Invalid))
                {
                    results.Add(Error.InvalidValue(test, qAction, row, rawValue, qAction.Id.RawValue));
                    return;
                }

                rowValue = value;

                // Untrimmed (only when value == true; value == false is handled as ExcessiveFalse or MissingRowOnWriteColumn)
                if (value == true && status.HasFlag(GenericStatus.Untrimmed))
                {
                    results.Add(Error.UntrimmedAttribute(test, qAction, row, qAction.Id.RawValue, rawValue));
                }
            }

            var options = qAction.GetOptions();
            bool isTriggeredByGroup = options?.HasGroup == true;
            bool isPrecompile = options?.HasPrecompile == true;
            bool isTriggeredByTimer = qAction.GetTriggerTimers(relationManager).Any();

            if (rowValue == true)
            {
                if (!isTriggeredByGroup && !isPrecompile && !isTriggeredByTimer)
                {
                    ValidateRowTrueTriggers(qAction);
                }

                return;
            }

            bool hasMissingRowOnWriteColumn = false;
            if (!isTriggeredByGroup && !isPrecompile && !isTriggeredByTimer)
            {
                hasMissingRowOnWriteColumn = ValidateMissingRowOnWriteColumn(qAction);
            }

            if (rowValue == false && !hasMissingRowOnWriteColumn)
            {
                results.Add(Error.ExcessiveFalseAttribute(test, qAction, row, qAction.Id.RawValue));
            }
        }

        private void ValidateRowTrueTriggers(IQActionsQAction qAction)
        {
            foreach (uint triggerId in qAction.GetTriggers().Distinct())
            {
                if (triggerId <= Int32.MaxValue && ParamHelper.IsInternalPid((int)triggerId))
                {
                    continue;
                }

                if (!protocolModel.TryGetObjectByKey(Mappings.ParamsById, Convert.ToString(triggerId), out IParamsParam triggerParam))
                {
                    continue;
                }

                if (triggerParam.IsTable() || (triggerParam.Type?.Value == EnumParamType.Array && !triggerParam.IsMatrix()) || triggerParam.TryGetTableFromReadAndWrite(relationManager, out _))
                {
                    continue;
                }

                results.Add(Error.InvalidRowOnStandaloneTrigger(test, qAction, qAction.Row, Convert.ToString(triggerId), qAction.Id.RawValue));
            }
        }

        private bool ValidateMissingRowOnWriteColumn(IQActionsQAction qAction)
        {
            bool hasWriteColumnTrigger = false;

            foreach (uint triggerId in qAction.GetTriggers().Distinct())
            {
                if (triggerId <= Int32.MaxValue && ParamHelper.IsInternalPid((int)triggerId))
                {
                    continue;
                }

                if (!protocolModel.TryGetObjectByKey(Mappings.ParamsById, Convert.ToString(triggerId), out IParamsParam triggerParam))
                {
                    continue;
                }

                if (triggerParam.IsWrite() && triggerParam.TryGetTableFromReadAndWrite(relationManager, out _))
                {
                    hasWriteColumnTrigger = true;
                    results.Add(Error.MissingRowOnWriteColumnTrigger(test, qAction, qAction.Row ?? (IReadable)qAction, Convert.ToString(triggerId), qAction.Id.RawValue));
                }
            }

            return hasWriteColumnTrigger;
        }
    }
}