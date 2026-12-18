namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.Params.Param.Measurement.Discreets.CheckDiscreetsTag
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Skyline.DataMiner.CICD.Models.Protocol.Enums;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckDiscreetsTag, Category.Param)]
    internal class CheckDiscreetsTag : IValidate/*, ICodeFix, ICompare*/
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            ValidateHelper helper = new ValidateHelper(this, context, results);

            foreach (IParamsParam param in context.EachParamWithValidId())
            {
                helper.ValidateMissingTag(param);

                if (!context.ProtocolModel.IsExportedProtocolModel)
                {
                    helper.ValidateWriteVsReadDiscreets(param);
                }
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

        public void ValidateMissingTag(IParamsParam param)
        {
            var type = param.Measurement?.Type;
            if (type?.Value == null)
            {
                // No need to check if there isn't a Type.
                return;
            }

            bool hasNoDiscreetsTag = param.Measurement.Discreets == null;

            string typeString = EnumParamMeasurementTypeConverter.ConvertBack(type.Value.Value);
            switch (type.Value)
            {
                case EnumParamMeasurementType.Button:
                case EnumParamMeasurementType.Discreet:
                case EnumParamMeasurementType.Pagebutton:
                    if (hasNoDiscreetsTag)
                    {
                        results.Add(Error.MissingTag(test, param, param.Measurement, typeString, param.Id.RawValue));
                    }

                    break;

                    // Potentially we can add an excessive error later on?
            }
        }

        public void ValidateWriteVsReadDiscreets(IParamsParam param)
        {
            if (!param.IsRead())
            {
                return;
            }

            IParamsParamMeasurementDiscreets readDiscreets = param.Measurement?.Discreets;
            if (readDiscreets == null || readDiscreets.Count == 0)
            {
                return;
            }

            if (!param.TryGetWrite(context.ProtocolModel.RelationManager, out IParamsParam writeParam) || !writeParam.IsWrite())
            {
                return;
            }

            IParamsParamMeasurementDiscreets writeDiscreets = writeParam.Measurement?.Discreets;
            if (writeDiscreets == null || writeDiscreets.Count == 0)
            {
                return;
            }

            bool isPageButton = param.IsPageButton() || writeParam.IsPageButton();

            List<DiscreetEntry> readEntries = ExtractDiscreetEntries(readDiscreets, isPageButton);
            if (readEntries.Count == 0)
            {
                return;
            }

            List<DiscreetEntry> writeEntries = ExtractDiscreetEntries(writeDiscreets, isPageButton);
            if (writeEntries.Count == 0)
            {
                return;
            }

            foreach (DiscreetEntry writeEntry in writeEntries)
            {
                List<DiscreetEntry> compatibleReadEntries = readEntries
                    .Where(r => AreDependencyValuesCompatible(r.DependencyValues, writeEntry.DependencyValues))
                    .ToList();

                if (compatibleReadEntries.Count == 0)
                {
                    continue;
                }

                // An exact Value+Display match in compatible read discreets means this write discreet is consistent.
                if (compatibleReadEntries.Any(r =>
                    String.Equals(r.Value, writeEntry.Value, StringComparison.Ordinal) &&
                    String.Equals(r.NormalizedDisplay, writeEntry.NormalizedDisplay, StringComparison.Ordinal)))
                {
                    continue;
                }

                DiscreetEntry valueConflict = compatibleReadEntries.FirstOrDefault(r =>
                    String.Equals(r.Value, writeEntry.Value, StringComparison.Ordinal) &&
                    !String.Equals(r.NormalizedDisplay, writeEntry.NormalizedDisplay, StringComparison.Ordinal));

                if (valueConflict != null)
                {
                    results.Add(Error.MismatchingDiscreets(
                        test,
                        writeParam,
                        writeEntry.Discreet,
                        writeParam.Id?.RawValue,
                        writeEntry.Display,
                        writeEntry.Value,
                        param.Id?.RawValue,
                        valueConflict.Display,
                        valueConflict.Value));
                    continue;
                }

                DiscreetEntry displayConflict = compatibleReadEntries.FirstOrDefault(r =>
                    String.Equals(r.NormalizedDisplay, writeEntry.NormalizedDisplay, StringComparison.Ordinal) &&
                    !String.Equals(r.Value, writeEntry.Value, StringComparison.Ordinal));

                if (displayConflict != null)
                {
                    results.Add(Error.MismatchingDiscreets(
                        test,
                        writeParam,
                        writeEntry.Discreet,
                        writeParam.Id?.RawValue,
                        writeEntry.Display,
                        writeEntry.Value,
                        param.Id?.RawValue,
                        displayConflict.Display,
                        displayConflict.Value));
                }
            }
        }

        private static List<DiscreetEntry> ExtractDiscreetEntries(IParamsParamMeasurementDiscreets discreets, bool isPageButton)
        {
            List<DiscreetEntry> entries = new List<DiscreetEntry>();

            foreach (IParamsParamMeasurementDiscreetsDiscreet discreet in discreets)
            {
                string display = discreet?.Display?.Value?.Trim();
                string value = discreet?.ValueElement?.Value?.Trim();

                if (String.IsNullOrWhiteSpace(display) || String.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                string normalizedDisplay = NormalizeDisplay(display, isPageButton);
                string[] dependencyValues = ParseDependencyValues(discreet.DependencyValues?.Value);

                entries.Add(new DiscreetEntry(discreet, display, normalizedDisplay, value, dependencyValues));
            }

            return entries;
        }

        private static string NormalizeDisplay(string display, bool isPageButton)
        {
            if (isPageButton)
            {
                return display.Replace(" ", String.Empty).Trim('.');
            }

            return display;
        }

        private static string[] ParseDependencyValues(string rawDependencyValues)
        {
            if (String.IsNullOrWhiteSpace(rawDependencyValues))
            {
                return null;
            }

            string[] parts = rawDependencyValues
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => p.Length > 0)
                .ToArray();

            return parts.Length > 0 ? parts : null;
        }

        private static bool AreDependencyValuesCompatible(string[] readDependencyValues, string[] writeDependencyValues)
        {
            if (readDependencyValues == null || writeDependencyValues == null)
            {
                return true;
            }

            return writeDependencyValues.Any(w => readDependencyValues.Any(r => String.Equals(r, w, StringComparison.OrdinalIgnoreCase)));
        }

        private sealed class DiscreetEntry
        {
            public DiscreetEntry(
                IParamsParamMeasurementDiscreetsDiscreet discreet,
                string display,
                string normalizedDisplay,
                string value,
                string[] dependencyValues)
            {
                Discreet = discreet;
                Display = display;
                NormalizedDisplay = normalizedDisplay;
                Value = value;
                DependencyValues = dependencyValues;
            }

            public IParamsParamMeasurementDiscreetsDiscreet Discreet { get; }

            public string Display { get; }

            public string NormalizedDisplay { get; }

            public string Value { get; }

            public string[] DependencyValues { get; }
        }
    }
}