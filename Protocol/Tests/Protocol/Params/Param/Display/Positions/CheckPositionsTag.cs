namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.Params.Param.Display.Positions.CheckPositionsTag
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckPositionsTag, Category.Param)]
    internal class CheckPositionsTag : IValidate, ICodeFix/*, ICompare*/
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();

            ValidateHelper helper = new ValidateHelper(this, context, results);

            foreach (var param in context.EachParamWithValidId())
            {
                var positions = param.Display?.Positions;
                if (positions == null)
                {
                    continue;
                }

                helper.Validate(param);
            }

            helper.CheckOverlappingPositions();

            return results;
        }

        public ICodeFixResult Fix(CodeFixContext context)
        {
            CodeFixResult result = new CodeFixResult();

            if (context.Protocol.Params == null)
            {
                result.Message = "No Param found";
                return result;
            }

            switch (context.Result.ErrorId)
            {
                case ErrorIds.EmptyTag:
                    {
                        var paramReadNode = (IParamsParam)context.Result.ReferenceNode;
                        var paramEditNode = context.Protocol.Params.Get(paramReadNode);

                        var displayEditNode = paramEditNode.Display;

                        displayEditNode.Cleanup(cleanupSelf: true);

                        // For now, the above cleanup will do.
                        // However, on the long run, we might want to change it to something like the below
                        // Cause the above cleanup might cleanup much more than what we expect it to
                        // It will indeed cleanup any other empty tag and attributes.
                        // The below would only cleanup what we want but is currently not quite working yet.
                        ////displayEditNode.Positions = null;
                        ////bool hasAttributes = displayEditNode.ReadNode.GetAttributes().Any();
                        ////var elements = displayEditNode.ReadNode.GetElements();
                        ////bool hasElements = displayEditNode.ReadNode.GetElements().Any();
                        ////if (!hasAttributes && !hasElements)
                        ////{
                        ////    paramEditNode.Display = null;
                        ////}

                        result.Success = true;
                        break;
                    }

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
        private readonly Dictionary<PositionCoordinate, PositionGroup> positionsMap = new Dictionary<PositionCoordinate, PositionGroup>();

        public ValidateHelper(IValidate test, ValidatorContext context, List<IValidationResult> results)
            : base(test, context, results)
        {
        }

        public void Validate(IParamsParam param)
        {
            var positions = param.Display.Positions;
            if (!positions.Any())
            {
                results.Add(Error.EmptyTag(test, param, positions, param.Id.RawValue));
                return;
            }

            // Param Requiring RTDisplay
            if (HasValidPosition(positions))
            {
                // If no valid position, we want to first have the developer fix or remove invalid positions to be sure no one adds excessive RTDisplay
                IValidationResult rtDisplayError = Error.RTDisplayExpected(test, param, positions, param.Id.RawValue);
                context.CrossData.RtDisplay.AddParam(param, rtDisplayError);
            }

            // Parameters without RTDisplay(true) on the current protocol (Main vs exported DVE) are not displayed in SLElement.
            if (!param.GetRTDisplay())
            {
                return;
            }

            foreach (var position in positions)
            {
                string page = position.Page?.Value?.Trim();
                uint? row = position.Row?.Value;
                uint? column = position.Column?.Value;

                if (String.IsNullOrWhiteSpace(page) || row == null || column == null)
                {
                    continue;
                }

                var coordinate = new PositionCoordinate(page.ToUpperInvariant(), row.Value, column.Value);
                if (!positionsMap.TryGetValue(coordinate, out PositionGroup group))
                {
                    group = new PositionGroup(page);
                    positionsMap.Add(coordinate, group);
                }

                if (group.SeenParams.Add(param))
                {
                    group.Entries.Add((param, position));
                }
            }
        }

        public void CheckOverlappingPositions()
        {
            foreach (var kvp in positionsMap)
            {
                PositionCoordinate coordinate = kvp.Key;
                PositionGroup group = kvp.Value;

                if (group.Entries.Count < 2)
                {
                    continue;
                }

                List<IParamsParam> paramsAtPosition = group.Entries.Select(e => e.Param).ToList();
                if (IsValidPairedPosition(paramsAtPosition))
                {
                    continue;
                }

                string rowString = Convert.ToString(coordinate.Row);
                string columnString = Convert.ToString(coordinate.Column);
                string paramIds = String.Join(", ", paramsAtPosition.Select(p => p.Id.RawValue));

                List<IValidationResult> subResults = new List<IValidationResult>(group.Entries.Count);
                foreach ((IParamsParam param, IParamsParamDisplayPositionsPosition position) in group.Entries)
                {
                    string paramPage = position.Page.Value.Trim();
                    subResults.Add(Error.OverlappingPosition_Sub(test, param, position, paramPage, rowString, columnString, param.Id.RawValue));
                }

                results.Add(
                    Error.OverlappingPosition(test, null, null, group.DisplayPageName, rowString, columnString, paramIds)
                         .WithSubResults(subResults.ToArray()));
            }
        }

        private static bool HasValidPosition(IParamsParamDisplayPositions positions)
        {
            return positions.Any(position => !String.IsNullOrWhiteSpace(position.Page?.Value) && position.Column?.Value != null && position.Row?.Value != null);
        }

        private static bool IsValidPairedPosition(IList<IParamsParam> paramsAtPosition)
        {
            if (!ParamHelper.IsValidParamAssociation(paramsAtPosition))
            {
                return false;
            }

            if (paramsAtPosition.Count <= 1)
            {
                return true;
            }

            IParamsParam param1 = paramsAtPosition[0];
            IParamsParam param2 = paramsAtPosition[1];

            if (param1.IsButton() || param1.IsPageButton() || param2.IsButton() || param2.IsPageButton())
            {
                return false;
            }

            string description1 = param1.Description?.Value?.Trim();
            string description2 = param2.Description?.Value?.Trim();

            if (!String.IsNullOrWhiteSpace(description1) || !String.IsNullOrWhiteSpace(description2))
            {
                return String.Equals(description1, description2, StringComparison.OrdinalIgnoreCase);
            }

            string name1 = param1.Name?.Value?.Trim();
            string name2 = param2.Name?.Value?.Trim();

            return !String.IsNullOrWhiteSpace(name1) && String.Equals(name1, name2, StringComparison.OrdinalIgnoreCase);
        }

        private readonly struct PositionCoordinate : IEquatable<PositionCoordinate>
        {
            public PositionCoordinate(string normalizedPage, uint row, uint column)
            {
                NormalizedPage = normalizedPage;
                Row = row;
                Column = column;
            }

            public string NormalizedPage { get; }

            public uint Row { get; }

            public uint Column { get; }

            public bool Equals(PositionCoordinate other)
            {
                return Row == other.Row &&
                       Column == other.Column &&
                       String.Equals(NormalizedPage, other.NormalizedPage, StringComparison.Ordinal);
            }

            public override bool Equals(object obj)
            {
                return obj is PositionCoordinate other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hashCode = NormalizedPage != null ? StringComparer.Ordinal.GetHashCode(NormalizedPage) : 0;
                    hashCode = (hashCode * 397) ^ (int)Row;
                    hashCode = (hashCode * 397) ^ (int)Column;
                    return hashCode;
                }
            }
        }

        private sealed class PositionGroup
        {
            public PositionGroup(string displayPageName)
            {
                DisplayPageName = displayPageName;
                Entries = new List<(IParamsParam Param, IParamsParamDisplayPositionsPosition Position)>();
                SeenParams = new HashSet<IParamsParam>();
            }

            public string DisplayPageName { get; }

            public List<(IParamsParam Param, IParamsParamDisplayPositionsPosition Position)> Entries { get; }

            public HashSet<IParamsParam> SeenParams { get; }
        }
    }
}