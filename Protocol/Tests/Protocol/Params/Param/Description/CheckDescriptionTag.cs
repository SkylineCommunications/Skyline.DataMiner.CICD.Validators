namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.Params.Param.Description.CheckDescriptionTag
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Generic;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckDescriptionTag, Category.Param)]
    internal class CheckDescriptionTag : ICompare, IValidate, ICodeFix
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();
            List<IValidationResult> casingResults = new List<IValidationResult>();

            ValidateHelper helper = new ValidateHelper(this, context, results);

            var parameters = context.EachParamWithValidId().ToList();

            foreach (IParamsParam param in parameters)
            {
                if (!param.IsInSLElement(context.ProtocolModel.RelationManager))
                {
                    // If param is not in SLElement, we don't mind the description
                    continue;
                }

                GenericStatus status = helper.ValidateBasics(param, casingResults);
                helper.ValidateTablesAndColumns(param, status);
            }

            // Duplicate (Non-title)
            var nonTitleParams = parameters.Where(p => !p.IsTitle()).ToList();

            var duplicateResults = GenericTests.CheckDuplicates(
                items: nonTitleParams,
                getDuplicationIdentifier: p => p.Description?.Value,
                getId: p => p.Id?.RawValue,
                isValidDuplicate: ParamHelper.IsValidParamAssociation,
                generateSubResult: x => Error.DuplicatedValue(this, x.item, x.item?.Description ?? (IReadable)x.item, x.duplicateValue, x.id),
                generateSummaryResult: x => Error.DuplicatedValue(this, null, null, x.duplicateValue, String.Join(", ", x.ids)).WithSubResults(x.subResults)
                );

            results.AddRange(duplicateResults);

            helper.ValidatePairedNames(nonTitleParams);

            // Duplicate (title begin)
            var duplicateTitleResults = GenericTests.CheckDuplicates(
                items: parameters.Where(p => p.IsTitleBegin()),
                getDuplicationIdentifier: p => p.Description?.Value,
                getId: p => p.Id?.RawValue,
                generateSubResult: x => Error.DuplicatedValue(this, x.item, x.item?.Description ?? (IReadable)x.item, x.duplicateValue, x.id),
                generateSummaryResult: x => Error.DuplicatedValue(this, null, null, x.duplicateValue, String.Join(", ", x.ids)).WithSubResults(x.subResults)
                );

            results.AddRange(duplicateTitleResults);

            // Title Casing
            if (casingResults.Count > 0)
            {
                results.Add(Error.WrongCasing(this, null, null).WithSubResults(casingResults.ToArray()));
            }

            return results;
        }

        public List<IValidationResult> Compare(MajorChangeCheckContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            foreach ((IParamsParam oldParam, IParamsParam newParam) in context.EachMatchingParam())
            {
                if (!oldParam.IsInSLElement(context.PreviousProtocolModel.RelationManager) &&
                        !oldParam.WillBeExported() &&
                        oldParam.Trending?.Value != true &&
                        oldParam.Alarm?.Monitored?.Value != true)
                {
                    continue;
                }

                string newPid = newParam.Id?.RawValue;

                string oldDescriptionValue = oldParam.Description?.Value;
                if (String.IsNullOrWhiteSpace(oldDescriptionValue))
                {
                    continue;
                }

                string newDescriptionValue = newParam.Description?.Value;
                if (newDescriptionValue == null)
                {
                    if (!newParam.IsTitleEnd() && !newParam.IsTreeControl(context.NewProtocolModel.RelationManager))
                    {
                        results.Add(ErrorCompare.RemovedItem(newParam, newParam, oldDescriptionValue, newPid));
                    }

                    continue;
                }

                // Adding/removing spaces is allowed
                newDescriptionValue = Regex.Replace(newDescriptionValue, @"\s*", String.Empty, RegexOptions.IgnoreCase).Trim();
                oldDescriptionValue = Regex.Replace(oldDescriptionValue, @"\s*", String.Empty, RegexOptions.IgnoreCase).Trim();

                // Adding/removing [IDX] indication is allowed
                newDescriptionValue = Regex.Replace(newDescriptionValue, @"(\[idx\])", String.Empty, RegexOptions.IgnoreCase).Trim();
                oldDescriptionValue = Regex.Replace(oldDescriptionValue, @"(\[idx\])", String.Empty, RegexOptions.IgnoreCase).Trim();

                // Adding the table name as suffix to a column description is allowed
                if (newParam.TryGetTable(context.NewProtocolModel.RelationManager, out IParamsParam tableParam) &&
                    !String.IsNullOrWhiteSpace(tableParam.Description?.Value))
                {
                    string tableSuffix = Regex.Replace($"({tableParam.Description.Value})", @"\s*", String.Empty).Replace("[idx]", String.Empty);
                    if (newDescriptionValue.EndsWith(tableSuffix, StringComparison.OrdinalIgnoreCase) &&
                        !oldDescriptionValue.EndsWith(tableSuffix, StringComparison.OrdinalIgnoreCase))
                    {
                        newDescriptionValue = newDescriptionValue.Substring(0, newDescriptionValue.Length - tableSuffix.Length);
                    }
                }

                if (!oldDescriptionValue.Equals(newDescriptionValue, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(ErrorCompare.UpdatedValue(newParam, newParam, newPid, oldParam.Description?.RawValue, newParam.Description?.RawValue));
                }
            }

            return results;
        }

        public ICodeFixResult Fix(CodeFixContext context)
        {
            CodeFixResult result = new CodeFixResult();

            var readParam = (IParamsParam)context.Result.ReferenceNode;
            if (readParam == null)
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
                case ErrorIds.UntrimmedTag:
                    {
                        editParam.Description.Value = readParam.Description.Value.Trim();
                        result.Success = true;

                        break;
                    }

                case ErrorIds.WrongCasing_Sub:
                    {
                        editParam.Description.Value = Convert.ToString(context.Result.ExtraData[ExtraData.ExpectedDescription]);
                        result.Success = true;

                        break;
                    }

                case ErrorIds.MissingTableDescriptionAsSuffix:
                    {
                        editParam.Description.Value = $"{editParam.Description.Value.Trim()} ({context.Result.ExtraData[ExtraData.TableDescription]})";
                        result.Success = true;

                        break;
                    }

                default:
                    result.Message = $"This error ({context.Result.ErrorId}) is not implemented.";
                    break;
            }

            return result;
        }
    }

    internal enum ExtraData
    {
        ExpectedDescription,
        TableDescription,
    }

    internal class ValidateHelper : ValidateHelperBase
    {
	    public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results) : base(test, context, results)
	    {
	    }

		public GenericStatus ValidateBasics(IParamsParam param, List<IValidationResult> casingResults)
        {
            var description = param.Description;
            (GenericStatus status, string descriptionRaw, string _) = GenericTests.CheckBasics(description, isRequired: true);

            // Missing
            if (status.HasFlag(GenericStatus.Missing))
            {
                if (IsDescriptionMandatory())
                {
                    results.Add(Error.MissingTag(test, param, param, param.Id.RawValue));
                }

                return status;
            }

            // Empty
            if (status.HasFlag(GenericStatus.Empty))
            {
                if (IsDescriptionMandatory())
                {
                    results.Add(Error.EmptyTag(test, param, description, param.Id.RawValue));
                }

                return status;
            }

            // Title Casing
            if (!context.Helpers.TitleCasing.IsTitleCase(descriptionRaw, out string expectedDescription))
            {
                //Dictionary<Enum, object> extraData = new Dictionary<Enum, object>
                //{
                //    { ExtraData.ExpectedDescription, expectedDescription },
                //};

                var error = Error.WrongCasing_Sub(test, param, description, descriptionRaw, expectedDescription, param.Id.RawValue)
                                 .WithExtraData(ExtraData.ExpectedDescription, expectedDescription);

                casingResults.Add(error);
                //casingResults.Add(Error.WrongCasing_Sub(this, param, description, descriptionRaw, expectedDescription, param.Id.RawValue, null, extraData));
            }

            // Untrimmed
            if (status.HasFlag(GenericStatus.Untrimmed))
            {
                results.Add(Error.UntrimmedTag(test, param, description, param.Id.RawValue, descriptionRaw));
            }

            return status;

            bool IsDescriptionMandatory()
            {
	            return !param.IsButton() &&
	                   !param.IsPageButton() &&
	                   !param.IsTitleEnd();
            }
        }

        public void ValidateTablesAndColumns(IParamsParam param, GenericStatus status)
        {
	        if (!param.IsTable() || status.HasFlag(GenericStatus.Missing) || status.HasFlag(GenericStatus.Empty))
	        {
                // If the param is not a table, or if the description is missing or empty, we don't need to check the columns.
                return;
	        }

	        string tableDescription = param.Description.Value.Trim();
	        List<IValidationResult> subResults = new List<IValidationResult>();

	        foreach ((uint? _, string _, IParamsParam columnParam) in param.GetColumns(context.ProtocolModel.RelationManager, returnBaseColumnsIfDuplicateAs: false))
	        {
		        // Columns created through duplicateAs belong to the source table and must not be checked here.
		        if (columnParam == null)
		        {
			        continue;
		        }

		        AddColumnDescriptionResult(columnParam);

		        if (columnParam.TryGetWrite(context.ProtocolModel.RelationManager, out var writeColumn))
		        {
			        AddColumnDescriptionResult(writeColumn);
		        }
	        }

	        if (subResults.Count > 1)
	        {
		        results.Add(Error.MissingTableDescriptionAsSuffixes(test, param, param, tableDescription, param.Id.RawValue)
		                         .WithSubResults(subResults.ToArray()));
	        }
	        else if (subResults.Count == 1)
	        {
		        results.Add(subResults[0]);
	        }

	        void AddColumnDescriptionResult(IParamsParam column)
	        {
		        if (!String.IsNullOrWhiteSpace(column.Description?.Value) &&
		            !column.Description.Value.EndsWith($" ({tableDescription})"))
		        {
			        subResults.Add(Error.MissingTableDescriptionAsSuffix(test, column, column.Description, tableDescription, column.Description.RawValue, column.Id?.RawValue)
			                            .WithExtraData(ExtraData.TableDescription, tableDescription));
		        }
	        }
        }

        public void ValidatePairedNames(IEnumerable<IParamsParam> nonTitleParams)
        {
            if (context.ProtocolModel.IsExportedProtocolModel)
            {
                return;
            }

            var groups = nonTitleParams.GroupBy(p => p.Description?.Value?.Trim(), StringComparer.OrdinalIgnoreCase);
            foreach (var group in groups)
            {
                if (String.IsNullOrWhiteSpace(group.Key))
                {
                    continue;
                }

                List<IParamsParam> sameDescriptionParams = group.ToList();
                if (sameDescriptionParams.Count != 2 || !ParamHelper.IsValidParamAssociation(sameDescriptionParams))
                {
                    continue;
                }

                IParamsParam param1 = sameDescriptionParams[0];
                IParamsParam param2 = sameDescriptionParams[1];

                IParamsParam writeParam = param1.IsWrite() ? param1 : param2;
                IParamsParam pairedParam = ReferenceEquals(writeParam, param1) ? param2 : param1;

                string writeName = writeParam.Name?.Value?.Trim();
                string pairedName = pairedParam.Name?.Value?.Trim();

                if (String.IsNullOrWhiteSpace(writeName) || String.IsNullOrWhiteSpace(pairedName))
                {
                    continue;
                }

                if (!String.Equals(writeName, pairedName, StringComparison.OrdinalIgnoreCase))
                {
                    results.Add(Error.MismatchingNames(
                        test,
                        writeParam,
                        writeParam.Description,
                        writeParam.Id?.RawValue,
                        writeName,
                        pairedParam.Id?.RawValue,
                        pairedName,
                        writeParam.Description?.Value ?? group.Key));
                }
            }
        }
    }
}