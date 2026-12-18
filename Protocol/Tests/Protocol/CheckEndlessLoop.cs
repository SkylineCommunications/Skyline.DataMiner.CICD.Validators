namespace Skyline.DataMiner.CICD.Validators.Protocol.Tests.Protocol.CheckEndlessLoop
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    using Skyline.DataMiner.CICD.CSharpAnalysis;
    using Skyline.DataMiner.CICD.CSharpAnalysis.Classes;
    using Skyline.DataMiner.CICD.CSharpAnalysis.Protocol;
    using Skyline.DataMiner.CICD.Models.Protocol;
    using Skyline.DataMiner.CICD.Models.Protocol.Enums;
    using Skyline.DataMiner.CICD.Models.Protocol.Read;
    using Skyline.DataMiner.CICD.Models.Protocol.Read.Interfaces;
    using Skyline.DataMiner.CICD.Models.Protocol.Read.Linking;
    using Skyline.DataMiner.CICD.Validators.Common.Interfaces;
    using Skyline.DataMiner.CICD.Validators.Common.Model;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Attributes;
    using Skyline.DataMiner.CICD.Validators.Protocol.Common.Extensions;
    using Skyline.DataMiner.CICD.Validators.Protocol.Helpers;
    using Skyline.DataMiner.CICD.Validators.Protocol.Interfaces;

    [Test(CheckId.CheckEndlessLoop, Category.Protocol)]
    internal class CheckEndlessLoop : IValidate
    {
        public List<IValidationResult> Validate(ValidatorContext context)
        {
            List<IValidationResult> results = new List<IValidationResult>();
            var model = context.ProtocolModel;

            var triggers = context.EachTriggerWithValidId().ToList();
            LoopInfo info = new LoopInfo(this, model, context, triggers, results);

            foreach (ITriggersTrigger trigger in triggers)
            {
                info.Clean();
                info.CreatePath(ItemTypes.Trigger, trigger.Id.Value.Value, info.Paths[0]);
            }

            var actions = context.EachActionWithValidId().ToList();
            foreach (IActionsAction action in actions)
            {
                info.Clean();
                info.CreatePath(ItemTypes.Action, action.Id.Value.Value, info.Paths[0]);
            }

            foreach (IQActionsQAction qaction in context.EachQActionWithValidId())
            {
                if (info.IsItemHandled(qaction))
                {
                    continue;
                }

                info.Clean();
                info.CreatePath(ItemTypes.QAction, qaction.Id.Value.Value, info.Paths[0]);
            }

            return results;
        }

        private sealed class LoopInfo
        {
            #region Fields

            private readonly ValidatorContext _validatorContext;
            private readonly IProtocol _protocol;
            private readonly List<IValidationResult> _results;
            private readonly CheckEndlessLoop _ref;
            private readonly List<ITriggersTrigger> _triggers;
            private readonly Dictionary<uint, List<QActionEdge>> _qactionEdges;

            #endregion Fields

            #region Constructor

            public LoopInfo(CheckEndlessLoop checkEndlessLoop, IProtocolModel model, ValidatorContext validatorContext, List<ITriggersTrigger> triggers, List<IValidationResult> results)
            {
                _validatorContext = validatorContext;
                _protocol = model?.Protocol;
                _results = results;
                _ref = checkEndlessLoop;
                _triggers = triggers;
                PathClass start = new PathClass();
                Paths = new List<PathClass>();
                HandledItems = new List<IReadable>();
                Paths.Add(start);
                _qactionEdges = BuildQActionEdges();
            }

            #endregion Constructor

            #region Properties

            public List<IReadable> HandledItems { get; }

            public List<PathClass> Paths { get; private set; }

            #endregion Properties

            #region Methods

            /// <summary>
            /// The loop to go through all flows.
            /// </summary>
            /// <param name="currentItemType">Current item type.</param>
            /// <param name="currentItemId">Current item ID.</param>
            /// <param name="pathClass">Path Class.</param>
            public void CreatePath(ItemTypes currentItemType, uint currentItemId, PathClass pathClass)
            {
                var currentItem = GetItem(currentItemType, currentItemId);
                if (currentItem == null)
                {
                    return;
                }

                if (IsItemHandled(currentItem))
                {
                    return;
                }

                bool hasPassedAlready = pathClass.ContainsItemInPath(currentItemType, currentItemId);
                if (hasPassedAlready)
                {
                    pathClass.Path.Add(new Info(currentItemId, currentItemType));
                    if (pathClass.HasCondition)
                    {
                        _results.Add(Error.PotentialEndlessLoop(_ref, currentItem, currentItem, pathClass.PathToString()));
                    }
                    else
                    {
                        _results.Add(Error.EndlessLoop(_ref, currentItem, currentItem, pathClass.PathToString()));
                    }

                    return;
                }

                switch (currentItemType)
                {
                    case ItemTypes.Trigger:
                        TriggerFlow(pathClass, currentItem as ITriggersTrigger);
                        break;

                    case ItemTypes.Action:
                        ActionFlow(pathClass, currentItem as IActionsAction);
                        break;

                    case ItemTypes.Group:
                        GroupFlow(currentItemId, pathClass, currentItem as IGroupsGroup);
                        break;

                    case ItemTypes.QAction:
                        QActionFlow(currentItemId, pathClass, currentItem as IQActionsQAction);
                        break;

                    case ItemTypes.Command:
                        CommandFlow(currentItemId, pathClass, currentItem as ICommandsCommand);
                        break;

                    case ItemTypes.Response:
                        ResponseFlow(currentItemId, pathClass, currentItem as IResponsesResponse);
                        break;

                    case ItemTypes.Pair:
                        PairFlow(currentItemId, pathClass, currentItem as IPairsPair);
                        break;

                    case ItemTypes.Param:
                        ParameterFlow(currentItemId, pathClass, currentItem as IParamsParam);
                        break;

                    case ItemTypes.Timer:
                        TimerFlow(currentItemId, pathClass, currentItem as ITimersTimer);
                        break;

                    case ItemTypes.Session:
                        SessionFlow(currentItemId, pathClass, currentItem as IHTTPSession);
                        break;

                    default: break;
                }

                HandledItems.Add(currentItem);
            }

            /// <summary>
            /// The flow when the check comes to an action.
            /// </summary>
            /// <param name="pathClass">TriggerPath object of current path.</param>
            /// <param name="action">The action.</param>
            private void ActionFlow(PathClass pathClass, IActionsAction action)
            {
                ItemTypes nextType = ItemTypes.Action;

                if (action?.On?.Value == null)
                {
                    return;
                }

                if (action.Type?.Value == null)
                {
                    return;
                }

                EnumActionOn on = action.On.Value.Value;
                var onIds = action.On.GetId();

                EnumActionType type = action.Type.Value.Value;

                string condition = action.Condition?.Value;
                if (!String.IsNullOrWhiteSpace(condition))
                {
                    pathClass.HasCondition = true;
                }

                // The "On" value type
                switch (on)
                {
                    case EnumActionOn.Parameter:
                        EnumActionType[] allowedTypes = new[]
                        {
                            EnumActionType.Aggregate, // should be added, but needs to wait onto a change by MOD
                            EnumActionType.ChangeLength,
                            EnumActionType.Go,
                            EnumActionType.Increment,
                            EnumActionType.Multiply,
                            EnumActionType.Pow,
                            EnumActionType.RunActions
                        };

                        if (allowedTypes.Contains(type))
                        {
                            nextType = ItemTypes.Param;
                            if (type == EnumActionType.RunActions)
                            {
                                pathClass.IsRunAction = true;
                            }
                        }

                        break;

                    case EnumActionOn.Pair:
                        EnumActionType[] excludedPairTypes =
                        {
                            EnumActionType.Timeout,
                            EnumActionType.SetNext
                        };

                        if (!excludedPairTypes.Contains(type))
                        {
                            // Continue path if the type is not excluded.
                            nextType = ItemTypes.Pair;
                        }

                        break;

                    case EnumActionOn.Command:
                        if (action.Type?.Value != EnumActionType.Make && action.Type?.Value != EnumActionType.Crc)
                        {
                            nextType = ItemTypes.Command;
                        }

                        break;

                    case EnumActionOn.Group:
                        nextType = ItemTypes.Group;
                        if (action.Type?.Value == EnumActionType.Set)
                        {
                            pathClass.IsActionSet = true;
                        }

                        break;

                    case EnumActionOn.Response:
                        break;

                    case EnumActionOn.Timer:
                        if (type != EnumActionType.Stop)
                        {
                            nextType = ItemTypes.Timer;
                        }

                        break;

                    default: break;
                }

                if (action.Id?.Value != null)
                {
                    pathClass.Path.Add(new Info(action.Id.Value.Value, ItemTypes.Action));
                }

                var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);
                if (nextType == ItemTypes.Action || onIds.Count == 0)
                {
                    return;
                }

                // All "on" links
                if (nextType == ItemTypes.Param && type == EnumActionType.Aggregate)
                {
                    if (action.Type.Options == null)
                    {
                        return;
                    }

                    var typeOption = action.Type?.Options.Value;
                    if (UInt32.TryParse(typeOption, out uint param))
                    {
                        CreatePath(nextType, param, startPath);
                    }
                    else
                    {
                        var aggregateOptions = action.Type?.GetOptionsByType()?.Aggregate;

                        if (aggregateOptions?.DefaultIf?.Value != null)
                        {
                            pathClass.HasCondition = true;
                        }

                        var defaultValue = aggregateOptions?.DefaultValue?.ColumnPid;
                        var returnValues = aggregateOptions?.Return;
                        var groupbyValues = aggregateOptions?.GroupBy?.Values;
                        var ids = GetAggregationTriggers(defaultValue, returnValues, groupbyValues);

                        for (int i = 0; i < ids.Length; i++)
                        {
                            var currentPath = pathClass;
                            if (i != 0)
                            {
                                currentPath = new PathClass(startPath.Path, startPath.HasCondition);
                                Paths.Add(currentPath);
                            }

                            CreatePath(nextType, ids[i], currentPath);
                        }
                    }

                    //After change by MOD this should be updated to continue the flow based on the option.
                }
                else
                {
                    for (int i = 0; i < onIds.Count; i++)
                    {
                        var currentPath = pathClass;
                        if (i != 0)
                        {
                            currentPath = new PathClass(startPath.Path, startPath.HasCondition);
                            Paths.Add(currentPath);
                        }

                        CreatePath(nextType, onIds[i], currentPath);
                    }
                }
            }

            /// <summary>
            /// The flow when the check comes to a trigger.
            /// </summary>
            /// <param name="pathClass">TriggerPath object of current path.</param>
            /// <param name="trigger">The trigger.</param>
            private void TriggerFlow(PathClass pathClass, ITriggersTrigger trigger)
            {
                // Add new trigger to the flow
                if (trigger.Id?.Value != null)
                {
                    pathClass.Path.Add(new Info(trigger.Id.Value.Value, ItemTypes.Trigger));
                }
                else
                {
                    return;
                }

                string condition = trigger.Condition?.Value;
                if (!String.IsNullOrWhiteSpace(condition))
                {
                    pathClass.HasCondition = true;
                }

                var content = trigger.Content;
                if (content == null)
                {
                    return;
                }

                ItemTypes triggerType;
                if (trigger.Type?.Value != null)
                {
                    triggerType = trigger.Type.Value == EnumTriggerType.Action ? ItemTypes.Action : ItemTypes.Trigger;
                }
                else
                {
                    triggerType = ItemTypes.Action;
                }

                var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);

                // Loop through the content of the Trigger
                for (int i = 0; i < content.Count; i++)
                {
                    if (!content[i].Value.HasValue)
                    {
                        continue;
                    }

                    if (i != 0)
                    {
                        var newPath = new PathClass(startPath.Path, startPath.HasCondition);
                        Paths.Add(newPath);
                        CreatePath(triggerType, content[i].Value.Value, newPath);
                    }
                    else
                    {
                        CreatePath(triggerType, content[i].Value.Value, pathClass);
                    }
                }
            }

            /// <summary>
            /// The flow when the check comes to a group.
            /// </summary>
            /// <param name="id">Trigger id.</param>
            /// <param name="pathClass">TriggerPath object of current path.</param>
            /// <param name="group">The group.</param>
            private void GroupFlow(uint id, PathClass pathClass, IGroupsGroup group)
            {
                int counter = 0;

                FindTriggersOnId(EnumTriggerOn.Group, id, out List<ITriggersTrigger> triggersBefore, out List<ITriggersTrigger> triggersAfter);

                string condition = group.Condition?.Value;
                if (!String.IsNullOrWhiteSpace(condition))
                {
                    pathClass.HasCondition = true;
                }

                if (group.Id?.Value != null)
                {
                    pathClass.Path.Add(new Info(group.Id.Value.Value, ItemTypes.Group));
                }

                var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);

                if (triggersBefore.Count > 0)
                {
                    // Flow with before trigger, content, after trigger.
                    for (int i = 0; i < triggersBefore.Count; i++)
                    {
                        var beforePath = pathClass;
                        if (i != 0)
                        {
                            beforePath = new PathClass(startPath.Path, startPath.HasCondition);
                            Paths.Add(beforePath);
                        }

                        if (triggersBefore[i].Id != null && triggersBefore[i].Id.Value.HasValue)
                        {
                            CreatePath(ItemTypes.Trigger, triggersBefore[i].Id.Value.Value, beforePath);
                        }

                        var startPathContent = new PathClass(beforePath.Path, beforePath.HasCondition);

                        if (group.Content == null || pathClass.IsActionSet)
                        {
                            pathClass.IsActionSet = false;
                            continue;
                        }

                        for (int k = 0; k < group.Content.Count; k++)
                        {
                            var currentPath = beforePath;
                            if (counter != 0)
                            {
                                currentPath = new PathClass(startPathContent.Path, startPathContent.HasCondition);
                                Paths.Add(currentPath);
                            }

                            var contentItem = group.Content[k];
                            uint contentId;
                            switch (contentItem)
                            {
                                case IGroupsGroupContentAction contentAction:
                                    if (UInt32.TryParse(contentAction.Value, out contentId))
                                    {
                                        CreatePath(ItemTypes.Action, contentId, currentPath);
                                    }

                                    break;

                                case IGroupsGroupContentPair contentPair:
                                    if (contentPair.Value.HasValue)
                                    {
                                        CreatePath(ItemTypes.Pair, contentPair.Value.Value, currentPath);
                                    }

                                    break;

                                case IGroupsGroupContentParam contentParam:
                                    if (UInt32.TryParse(contentParam.Value, out contentId))
                                    {
                                        CreatePath(ItemTypes.Param, contentId, currentPath);
                                    }

                                    break;

                                case IGroupsGroupContentSession contentSession:
                                    if (contentSession.Value.HasValue)
                                    {
                                        CreatePath(ItemTypes.Session, contentSession.Value.Value, currentPath);
                                    }

                                    break;

                                case IGroupsGroupContentTrigger contentTrigger:
                                    if (UInt32.TryParse(contentTrigger.Value, out contentId))
                                    {
                                        CreatePath(ItemTypes.Trigger, contentId, currentPath);
                                    }

                                    break;

                                default: break;
                            }

                            var startPathAfter = new PathClass(currentPath.Path, currentPath.HasCondition);
                            for (int j = 0; j < triggersAfter.Count; j++)
                            {
                                var afterpath = currentPath;
                                if (j != 0)
                                {
                                    afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                                    Paths.Add(afterpath);
                                }

                                if (triggersAfter[j].Id != null && triggersAfter[j].Id.Value.HasValue)
                                {
                                    CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                                }
                            }

                            counter++;
                        }
                    }
                }
                else if ((group.Content == null || group.Content.Count == 0) && triggersAfter.Count > 0)
                {
                    // The flow when only after Trigger is present.
                    pathClass.IsActionSet = false;

                    var startPathAfter = new PathClass(pathClass.Path, pathClass.HasCondition);
                    for (int j = 0; j < triggersAfter.Count; j++)
                    {
                        var afterpath = pathClass;
                        if (j != 0)
                        {
                            afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                            Paths.Add(afterpath);
                        }

                        if (triggersAfter[j].Id != null && triggersAfter[j].Id.Value.HasValue)
                        {
                            CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                        }
                    }
                }
                else
                {
                    // Path if no before or after trigger is present.
                    if (group.Content == null || pathClass.IsActionSet)
                    {
                        pathClass.IsActionSet = false;
                    }
                    else
                    {
                        for (int k = 0; k < group.Content.Count; k++)
                        {
                            var currentPath = pathClass;
                            if (counter != 0)
                            {
                                currentPath = new PathClass(startPath.Path, pathClass.HasCondition);

                                Paths.Add(currentPath);
                            }

                            var contentItem = group.Content[k];
                            uint contentId;
                            switch (contentItem)
                            {
                                case IGroupsGroupContentAction contentAction:
                                    if (UInt32.TryParse(contentAction.Value, out contentId))
                                    {
                                        CreatePath(ItemTypes.Action, contentId, currentPath);
                                    }

                                    break;

                                case IGroupsGroupContentPair contentPair:
                                    if (contentPair.Value.HasValue)
                                    {
                                        CreatePath(ItemTypes.Pair, contentPair.Value.Value, currentPath);
                                    }

                                    break;

                                case IGroupsGroupContentParam contentParam:
                                    if (UInt32.TryParse(contentParam.Value, out contentId))
                                    {
                                        CreatePath(ItemTypes.Param, contentId, currentPath);
                                    }

                                    break;

                                case IGroupsGroupContentSession contentSession:
                                    if (contentSession.Value.HasValue)
                                    {
                                        CreatePath(ItemTypes.Session, contentSession.Value.Value, currentPath);
                                    }

                                    break;

                                case IGroupsGroupContentTrigger contentTrigger:
                                    if (UInt32.TryParse(contentTrigger.Value, out contentId))
                                    {
                                        CreatePath(ItemTypes.Trigger, contentId, currentPath);
                                    }

                                    break;

                                default: break;
                            }

                            var startPathAfter = new PathClass(currentPath.Path, currentPath.HasCondition);
                            for (int j = 0; j < triggersAfter.Count; j++)
                            {
                                var afterpath = currentPath;
                                if (j != 0)
                                {
                                    afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                                    Paths.Add(afterpath);
                                }

                                if (triggersAfter[j].Id != null && triggersAfter[j].Id.Value.HasValue)
                                {
                                    CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                                }
                            }

                            counter++;
                        }
                    }

                    if (triggersAfter != null && triggersAfter.Count > 0)
                    {
                        var startPathAfter = new PathClass(pathClass.Path, pathClass.HasCondition);
                        for (int j = 0; j < triggersAfter.Count; j++)
                        {
                            var afterpath = pathClass;
                            if (j != 0)
                            {
                                afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                                Paths.Add(afterpath);
                            }

                            if (triggersAfter[j].Id != null && triggersAfter[j].Id.Value.HasValue)
                            {
                                CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                            }
                        }
                    }
                }
            }

            /// <summary>
            /// The flow when the check comes to a command.
            /// </summary>
            /// <param name="id">Trigger id.</param>
            /// <param name="pathClass">TriggerPath object of current path.</param>
            /// <param name="command">The command.</param>
            private void CommandFlow(uint id, PathClass pathClass, ICommandsCommand command)
            {
                List<ITriggersTrigger> triggersBefore;
                List<ITriggersTrigger> triggersAfter;
                FindTriggersOnId(EnumTriggerOn.Command, id, out triggersBefore, out triggersAfter);
                if (command.Id?.Value != null)
                {
                    pathClass.Path.Add(new Info(command.Id.Value.Value, ItemTypes.Command));
                }

                if (triggersBefore.Count > 0)
                {
                    // The before flow
                    var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);
                    for (int i = 0; i < triggersBefore.Count; i++)
                    {
                        var beforePath = pathClass;
                        if (i != 0)
                        {
                            beforePath = new PathClass(startPath.Path, startPath.HasCondition);
                            Paths.Add(beforePath);
                        }

                        if (triggersBefore[i].Id != null && triggersBefore[i].Id.Value.HasValue)
                        {
                            CreatePath(ItemTypes.Trigger, triggersBefore[i].Id.Value.Value, beforePath);
                        }

                        var startPathAfter = new PathClass(beforePath.Path, beforePath.HasCondition);

                        // The after trigger content.
                        for (int j = 0; j < triggersAfter.Count; j++)
                        {
                            var afterpath = beforePath;
                            if (j != 0)
                            {
                                afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                                Paths.Add(afterpath);
                            }

                            if (triggersAfter[j].Id != null && triggersAfter[j].Id.Value.HasValue)
                            {
                                CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                            }
                        }
                    }
                }
                else
                {
                    // When no before trigger was available.

                    var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);
                    for (int j = 0; j < triggersAfter.Count; j++)
                    {
                        var afterpath = pathClass;
                        if (j != 0)
                        {
                            afterpath = new PathClass(startPath.Path, startPath.HasCondition);
                            Paths.Add(afterpath);
                        }

                        if (triggersAfter[j].Id != null && triggersAfter[j].Id.Value.HasValue)
                        {
                            CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                        }
                    }
                }
            }

            /// <summary>
            /// The flow when the check comes to a response.
            /// </summary>
            /// <param name="id">Trigger id.</param>
            /// <param name="pathClass">TriggerPath object of current path.</param>
            /// <param name="response">The response.</param>
            private void ResponseFlow(uint id, PathClass pathClass, IResponsesResponse response)
            {
                int counter = 0;

                List<ITriggersTrigger> triggersBefore;
                List<ITriggersTrigger> triggersAfter;
                FindTriggersOnId(EnumTriggerOn.Response, id, out triggersBefore, out triggersAfter);

                if (response.Id?.Value != null)
                {
                    pathClass.Path.Add(new Info(response.Id.Value.Value, ItemTypes.Response));
                }

                if (triggersBefore.Count > 0)
                {
                    var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);
                    for (int i = 0; i < triggersBefore.Count; i++)
                    {
                        // The before trigger flow
                        var beforePath = pathClass;
                        if (i != 0)
                        {
                            beforePath = new PathClass(startPath.Path, startPath.HasCondition);
                            Paths.Add(beforePath);
                        }

                        if (triggersBefore[i].Id != null && triggersBefore[i].Id.Value.HasValue)
                        {
                            CreatePath(ItemTypes.Trigger, triggersBefore[i].Id.Value.Value, beforePath);
                        }

                        var startPathContent = new PathClass(beforePath.Path, beforePath.HasCondition);
                        foreach (var contentItem in response.Content)
                        {
                            var currentPath = beforePath;
                            if (counter != 0)
                            {
                                currentPath = new PathClass(startPathContent.Path, startPathContent.HasCondition);
                                Paths.Add(currentPath);
                            }

                            if (contentItem.Value == null)
                            {
                                continue;
                            }

                            if (contentItem.Value.HasValue)
                            {
                                CreatePath(ItemTypes.Param, contentItem.Value.Value, currentPath);
                            }

                            var startPathAfter = new PathClass(currentPath.Path, currentPath.HasCondition);
                            for (int j = 0; j < triggersAfter.Count; j++)
                            {
                                var afterpath = currentPath;
                                if (j != 0)
                                {
                                    afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                                    Paths.Add(afterpath);
                                }

                                if (triggersAfter[j].Id?.Value != null)
                                {
                                    CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                                }
                            }

                            counter++;
                        }
                    }
                }
                else if (response.Content == null || response.Content.Count == 0)
                {
                    // When the content is empty or not existing.
                    var startPathAfter = new PathClass(pathClass.Path, pathClass.HasCondition);

                    for (int j = 0; j < triggersAfter.Count; j++)
                    {
                        var afterpath = pathClass;
                        if (j != 0)
                        {
                            afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                            Paths.Add(afterpath);
                        }

                        if (triggersAfter[j].Id?.Value != null)
                        {
                            CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                        }
                    }
                }
                else
                {
                    // Containing content flow -> default flow
                    var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);
                    foreach (var contentItem in response.Content)
                    {
                        var currentPath = pathClass;
                        if (counter != 0)
                        {
                            currentPath = new PathClass(startPath.Path, startPath.HasCondition);
                            Paths.Add(currentPath);
                        }

                        if (contentItem.Value == null)
                        {
                            continue;
                        }

                        if (contentItem.Value.HasValue)
                        {
                            CreatePath(ItemTypes.Param, contentItem.Value.Value, currentPath);
                        }

                        var startPathAfter = new PathClass(currentPath.Path, currentPath.HasCondition);
                        for (int j = 0; j < triggersAfter.Count; j++)
                        {
                            var afterpath = currentPath;
                            if (j != 0)
                            {
                                afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                                Paths.Add(afterpath);
                            }

                            if (triggersAfter[j].Id?.Value != null)
                            {
                                CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                            }
                        }

                        counter++;
                    }
                }
            }

            /// <summary>
            /// The flow when the check comes to a pair.
            /// </summary>
            /// <param name="id">Trigger id.</param>
            /// <param name="pathClass">TriggerPath object of current path.</param>
            /// <param name="pair">The pair.</param>
            private void PairFlow(uint id, PathClass pathClass, IPairsPair pair)
            {
                var triggersAfter = _triggers.Where(x =>
                     x.On?.Value == EnumTriggerOn.Pair && IsTriggeredOnEachOrId(x, id)
                     && (EnumTriggerTimeConverter.Convert(x.Time?.Value) == EnumTriggerTime.Succeeded
                     || EnumTriggerTimeConverter.Convert(x.Time?.Value) == EnumTriggerTime.Timeout
                     || EnumTriggerTimeConverter.Convert(x.Time?.Value) == EnumTriggerTime.TimeoutAfterRetries)
                 ).ToList();

                if (pair.Id?.Value != null)
                {
                    pathClass.Path.Add(new Info(pair.Id.Value.Value, ItemTypes.Pair));
                }

                var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);

                // Check if content is empty.
                if (pair.Content == null || pair.Content.Count == 0)
                {
                    var currentPath = pathClass;
                    var startPathAfter = new PathClass(currentPath.Path, currentPath.HasCondition);
                    for (int j = 0; j < triggersAfter.Count; j++)
                    {
                        var afterpath = currentPath;
                        if (j != 0)
                        {
                            afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                            Paths.Add(afterpath);
                        }

                        if (triggersAfter[j].Id != null && triggersAfter[j].Id.Value.HasValue)
                        {
                            CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                        }
                    }

                    return;
                }

                int counter = 0;
                foreach (var contentItem in pair.Content)
                {
                    var currentPath = pathClass;

                    if (counter != 0)
                    {
                        currentPath = new PathClass(startPath.Path, startPath.HasCondition);
                        Paths.Add(currentPath);
                    }

                    switch (contentItem)
                    {
                        case IPairsPairContentCommand contentCommand:
                            if (contentCommand.Value.HasValue)
                            {
                                CreatePath(ItemTypes.Command, contentCommand.Value.Value, currentPath);
                            }

                            break;

                        case IPairsPairContentResponse contentResponse:
                            if (contentResponse.Value.HasValue)
                            {
                                CreatePath(ItemTypes.Response, contentResponse.Value.Value, currentPath);
                            }

                            break;

                        default: break;
                    }

                    var startPathAfter = new PathClass(currentPath.Path, currentPath.HasCondition);
                    for (int j = 0; j < triggersAfter.Count; j++)
                    {
                        var afterpath = currentPath;
                        if (j != 0)
                        {
                            afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                            Paths.Add(afterpath);
                        }

                        if (triggersAfter[j].Id != null && triggersAfter[j].Id.Value.HasValue)
                        {
                            CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                        }
                    }

                    counter++;
                }
            }

            /// <summary>
            /// The flow when the check comes to a Timer.
            /// </summary>
            /// <param name="id">Trigger id.</param>
            /// <param name="pathClass">TriggerPath object of current path.</param>
            /// <param name="timer">The timer.</param>
            private void TimerFlow(uint id, PathClass pathClass, ITimersTimer timer)
            {
                int counter = 0;

                var triggersBefore = _triggers.Where(t =>
                    t.On?.Value == EnumTriggerOn.Timer && IsTriggeredOnEachOrId(t, id)
                    && EnumTriggerTimeConverter.Convert(t.Time?.Value) == EnumTriggerTime.Before
                    ).ToList();

                if (timer.Id?.Value != null)
                {
                    pathClass.Path.Add(new Info(timer.Id.Value.Value, ItemTypes.Timer));
                }

                var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);
                if (triggersBefore.Count > 0)
                {
                    for (int i = 0; i < triggersBefore.Count; i++)
                    {
                        var beforePath = pathClass;
                        if (i != 0)
                        {
                            beforePath = new PathClass(startPath.Path, startPath.HasCondition);
                            Paths.Add(beforePath);
                        }

                        if (triggersBefore[i].Id != null && triggersBefore[i].Id.Value.HasValue)
                        {
                            CreatePath(ItemTypes.Trigger, triggersBefore[i].Id.Value.Value, beforePath);
                        }

                        var startPathContent = new PathClass(beforePath.Path, beforePath.HasCondition);
                        foreach (var contentItem in timer.Content)
                        {
                            var currentPath = beforePath;
                            if (counter != 0)
                            {
                                currentPath = new PathClass(startPathContent.Path, startPathContent.HasCondition);
                                Paths.Add(currentPath);
                            }

                            if (UInt32.TryParse(contentItem.Value, out uint contentId))
                            {
                                CreatePath(ItemTypes.Group, contentId, currentPath);
                            }

                            counter++;
                        }
                    }
                }
                else
                {
                    foreach (var contentItem in timer.Content)
                    {
                        var currentPath = pathClass;
                        if (counter != 0)
                        {
                            currentPath = new PathClass(startPath.Path, startPath.HasCondition);
                            Paths.Add(currentPath);
                        }

                        if (UInt32.TryParse(contentItem.Value, out uint contentId))
                        {
                            CreatePath(ItemTypes.Group, contentId, currentPath);
                        }

                        counter++;
                    }
                }
            }

            /// <summary>
            /// The flow when the check comes to a parameter.
            /// </summary>
            /// <param name="id">Trigger id.</param>
            /// <param name="pathClass">TriggerPath object of current path.</param>
            /// <param name="parameter">The parameter.</param>
            private void ParameterFlow(uint id, PathClass pathClass, IParamsParam parameter)
            {
                List<EnumTriggerTime?> allowedTriggerTimes = new List<EnumTriggerTime?>
                {
                    EnumTriggerTime.Change,
                    EnumTriggerTime.ChangeAfterResponse,
                    EnumTriggerTime.Timeout,
                    EnumTriggerTime.TimeoutAfterRetries,
                };

                var triggersAfter = _triggers.Where(t =>
                    t.On?.Value == EnumTriggerOn.Parameter && IsTriggeredOnEachOrId(t, id)
                    && t.Time?.Value != null && allowedTriggerTimes.Contains(EnumTriggerTimeConverter.Convert(t.Time.Value))).ToList();

                var qactionTriggers = _validatorContext.EachQActionWithValidId()
                    .Where(x => x.GetOptions()?.HasGroup != true && x.GetTriggers().Contains(id))
                    .ToList();

                if (parameter.Id?.Value != null)
                {
                    pathClass.Path.Add(new Info(parameter.Id.Value.Value, ItemTypes.Param));
                }

                if (pathClass.IsRunAction)
                {
                    triggersAfter.Clear();
                    pathClass.IsRunAction = false;
                }
                else
                {
                    pathClass.IsRunAction = false;
                }

                var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);
                int branchCount = 0;

                for (int j = 0; j < triggersAfter.Count; j++)
                {
                    if (triggersAfter[j].Id == null || !triggersAfter[j].Id.Value.HasValue)
                    {
                        continue;
                    }

                    var afterpath = branchCount == 0
                        ? pathClass
                        : new PathClass(startPath.Path, startPath.HasCondition);

                    if (branchCount != 0)
                    {
                        Paths.Add(afterpath);
                    }

                    branchCount++;
                    CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                }

                for (int k = 0; k < qactionTriggers.Count; k++)
                {
                    if (qactionTriggers[k].Id == null || !qactionTriggers[k].Id.Value.HasValue)
                    {
                        continue;
                    }

                    var qactionPath = branchCount == 0
                        ? pathClass
                        : new PathClass(startPath.Path, startPath.HasCondition);

                    if (branchCount != 0)
                    {
                        Paths.Add(qactionPath);
                    }

                    branchCount++;
                    CreatePath(ItemTypes.QAction, qactionTriggers[k].Id.Value.Value, qactionPath);
                }
            }

            /// <summary>
            /// The flow when the check comes to a QAction.
            /// </summary>
            /// <param name="id">QAction ID.</param>
            /// <param name="pathClass">TriggerPath object of current path.</param>
            /// <param name="qaction">The QAction.</param>
            private void QActionFlow(uint id, PathClass pathClass, IQActionsQAction qaction)
            {
                pathClass.Path.Add(new Info(id, ItemTypes.QAction));

                if (qaction == null)
                {
                    return;
                }

                if (!String.IsNullOrWhiteSpace(qaction.Condition?.Value))
                {
                    pathClass.HasCondition = true;
                }

                if (!_qactionEdges.TryGetValue(id, out List<QActionEdge> edges) || edges.Count == 0)
                {
                    return;
                }

                var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);
                for (int i = 0; i < edges.Count; i++)
                {
                    QActionEdge edge = edges[i];
                    var currentPath = i == 0
                        ? pathClass
                        : new PathClass(startPath.Path, startPath.HasCondition);

                    if (i != 0)
                    {
                        Paths.Add(currentPath);
                    }

                    currentPath.HasCondition |= edge.IsConditional;
                    CreatePath(edge.TargetType, edge.TargetId, currentPath);
                }
            }

            /// <summary>
            /// The flow when the check comes to a session.
            /// </summary>
            /// <param name="id">Trigger id.</param>
            /// <param name="pathClass">TriggerPath object of current path.</param>
            /// <param name="session">The session.</param>
            private void SessionFlow(uint id, PathClass pathClass, IHTTPSession session)
            {
                var triggersAfter = _triggers.Where(t =>
                    t.On?.Value == EnumTriggerOn.Session && IsTriggeredOnEachOrId(t, id)
                    && EnumTriggerTimeConverter.Convert(t.Time?.Value) == EnumTriggerTime.Timeout
                    ).ToList();

                if (session.Id?.Value != null)
                {
                    pathClass.Path.Add(new Info(session.Id.Value.Value, ItemTypes.Session));
                }

                var startPath = new PathClass(pathClass.Path, pathClass.HasCondition);

                int counter = 0;
                foreach (var contentItem in session)
                {
                    var currentPath = pathClass;
                    if (counter != 0)
                    {
                        currentPath = new PathClass(startPath.Path, startPath.HasCondition);
                        Paths.Add(currentPath);
                    }

                    if (contentItem?.Response?.Content?.Pid?.Value != null)
                    {
                        CreatePath(ItemTypes.Param, contentItem.Response.Content.Pid.Value.Value, currentPath);
                    }

                    if (contentItem?.Response?.StatusCode?.Value != null)
                    {
                        CreatePath(ItemTypes.Param, contentItem.Response.StatusCode.Value.Value, currentPath);
                    }

                    var startPathAfter = new PathClass(startPath.Path, startPath.HasCondition);
                    for (int j = 0; j < triggersAfter.Count; j++)
                    {
                        var afterpath = startPathAfter;
                        if (j != 0)
                        {
                            afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                            Paths.Add(afterpath);
                        }

                        if (triggersAfter[j].Id != null && triggersAfter[j].Id.Value.HasValue)
                        {
                            CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                        }
                    }

                    counter++;
                }

                if (session.Count == 0)
                {
                    var currentPath = pathClass;
                    var startPathAfter = new PathClass(currentPath.Path, currentPath.HasCondition);
                    for (int j = 0; j < triggersAfter.Count; j++)
                    {
                        var afterpath = currentPath;
                        if (j != 0)
                        {
                            afterpath = new PathClass(startPathAfter.Path, startPathAfter.HasCondition);
                            Paths.Add(afterpath);
                        }

                        if (triggersAfter[j].Id != null && triggersAfter[j].Id.Value.HasValue)
                        {
                            CreatePath(ItemTypes.Trigger, triggersAfter[j].Id.Value.Value, afterpath);
                        }
                    }
                }
            }

            private void FindTriggersOnId(EnumTriggerOn onType, uint onId, out List<ITriggersTrigger> triggersBefore, out List<ITriggersTrigger> triggersAfter)
            {
                triggersBefore = new List<ITriggersTrigger>();
                triggersAfter = new List<ITriggersTrigger>();

                foreach (var trigger in _triggers)
                {
                    if (trigger.On?.Value == null || trigger.Time?.Value == null)
                    {
                        continue;
                    }

                    if (trigger.On.Value != onType || !IsTriggeredOnEachOrId(trigger, onId))
                    {
                        continue;
                    }

                    if (EnumTriggerTimeConverter.Convert(trigger.Time.Value) == EnumTriggerTime.Before)
                    {
                        triggersBefore.Add(trigger);
                    }
                    else if (EnumTriggerTimeConverter.Convert(trigger.Time.Value) == EnumTriggerTime.After)
                    {
                        triggersAfter.Add(trigger);
                    }
                }
            }

            private IReadable GetItem(ItemTypes type, uint id)
            {
                switch (type)
                {
                    case ItemTypes.Trigger:
                        if (_protocol.Model.TryGetObjectByKey(Mappings.TriggersById, Convert.ToString(id), out ITriggersTrigger trigger))
                        {
                            return trigger;
                        }

                        break;

                    case ItemTypes.Action:
                        if (_protocol.Model.TryGetObjectByKey(Mappings.ActionsById, Convert.ToString(id), out IActionsAction action))
                        {
                            return action;
                        }

                        break;

                    case ItemTypes.Group:
                        if (_protocol.Model.TryGetObjectByKey(Mappings.GroupsById, Convert.ToString(id), out IGroupsGroup group))
                        {
                            return group;
                        }

                        break;

                    case ItemTypes.QAction:
                        if (_protocol.Model.TryGetObjectByKey(Mappings.QActionsById, Convert.ToString(id), out IQActionsQAction qaction))
                        {
                            return qaction;
                        }

                        break;

                    case ItemTypes.Command:
                        if (_protocol.Model.TryGetObjectByKey(Mappings.CommandsById, Convert.ToString(id), out ICommandsCommand command))
                        {
                            return command;
                        }

                        break;

                    case ItemTypes.Response:
                        if (_protocol.Model.TryGetObjectByKey(Mappings.ResponsesById, Convert.ToString(id), out IResponsesResponse response))
                        {
                            return response;
                        }

                        break;

                    case ItemTypes.Pair:
                        if (_protocol.Model.TryGetObjectByKey(Mappings.PairsById, Convert.ToString(id), out IPairsPair pair))
                        {
                            return pair;
                        }

                        break;

                    case ItemTypes.Param:
                        if (_protocol.Model.TryGetObjectByKey(Mappings.ParamsById, Convert.ToString(id), out IParamsParam param))
                        {
                            return param;
                        }

                        break;

                    case ItemTypes.Timer:
                        if (_protocol.Model.TryGetObjectByKey(Mappings.TimersById, Convert.ToString(id), out ITimersTimer timer))
                        {
                            return timer;
                        }

                        break;

                    case ItemTypes.Session:
                        if (_protocol.Model.TryGetObjectByKey(Mappings.SessionsById, Convert.ToString(id), out IHTTPSession session))
                        {
                            return session;
                        }

                        break;

                    default: return null;
                }

                return null;
            }

            public bool IsItemHandled(IReadable item)
            {
                return HandledItems.Contains(item);
            }

            private Dictionary<uint, List<QActionEdge>> BuildQActionEdges()
            {
                Dictionary<uint, List<QActionEdge>> edgesByQAction = new Dictionary<uint, List<QActionEdge>>();

                if (_validatorContext?.ProtocolModel?.Protocol?.QActions == null || _validatorContext.CompiledQActions == null || _validatorContext.CompiledQActions.Count == 0)
                {
                    return edgesByQAction;
                }

                Dictionary<string, List<IParamsParam>> paramsByName = BuildParamsByNameLookup();

                foreach ((CompiledQActionProject projectData, IQActionsQAction qaction) in _validatorContext.EachQActionProject())
                {
                    if (qaction?.Id?.Value == null)
                    {
                        continue;
                    }

                    bool isPrecompile = qaction.GetOptions()?.HasPrecompile == true;
                    if (isPrecompile &&
                        qaction.GetTriggers().Count == 0 &&
                        !qaction.GetTriggerTimers(_validatorContext.ProtocolModel.RelationManager).Any())
                    {
                        continue;
                    }

                    QActionEdgeExtractor extractor = new QActionEdgeExtractor(_validatorContext.ProtocolModel, paramsByName, qaction, projectData);
                    List<QActionEdge> edges = extractor.ExtractEdges();
                    if (edges.Count > 0)
                    {
                        edgesByQAction[qaction.Id.Value.Value] = edges;
                    }
                }

                return edgesByQAction;
            }

            private Dictionary<string, List<IParamsParam>> BuildParamsByNameLookup()
            {
                Dictionary<string, List<IParamsParam>> lookup = new Dictionary<string, List<IParamsParam>>(StringComparer.Ordinal);
                foreach (IParamsParam param in _validatorContext.EachParamWithValidId())
                {
                    string name = param.Name?.Value;
                    if (String.IsNullOrEmpty(name))
                    {
                        continue;
                    }

                    if (!lookup.TryGetValue(name, out List<IParamsParam> list))
                    {
                        list = new List<IParamsParam>();
                        lookup[name] = list;
                    }

                    list.Add(param);
                }

                return lookup;
            }

            private static bool IsTriggeredOnEachOrId(ITriggersTrigger trigger, uint id)
            {
                TriggerOnId onId = trigger.On.GetId();
                if (onId == null)
                {
                    return false;
                }

                return onId.Each || onId.Id == id;
            }

            private static uint[] GetAggregationTriggers(uint? defaultValue, ActionTypeOptions.ReturnClass returnValues, IReadOnlyCollection<(uint? columnIdx, uint? columnPid, bool shouldHavePid)> groupbyValues)
            {
                List<uint> ids = new List<uint>();

                if (defaultValue != null)
                {
                    ids.Add(defaultValue.Value);
                }

                if (returnValues != null)
                {
                    if (returnValues.Value1 != null)
                    {
                        ids.Add(returnValues.Value1.Value);
                    }

                    if (returnValues.Value2 != null)
                    {
                        ids.Add(returnValues.Value2.Value);
                    }

                    if (returnValues.Value3 != null)
                    {
                        ids.Add(returnValues.Value3.Value);
                    }

                    if (returnValues.Value4 != null)
                    {
                        ids.Add(returnValues.Value4.Value);
                    }
                }

                if (groupbyValues == null || groupbyValues.Count <= 0)
                {
                    return ids.ToArray();
                }

                foreach ((uint? _, uint? columnPid, bool _) in groupbyValues)
                {
                    if (columnPid != null)
                    {
                        ids.Add(columnPid.Value);
                    }
                }

                return ids.ToArray();
            }

            public void Clean()
            {
                Paths = new List<PathClass>();
                PathClass start = new PathClass();

                Paths.Add(start);
            }
            #endregion Methods
        }

        private sealed class PathClass
        {
            #region Constructor

            public PathClass()
            {
                Path = new List<Info>();
                LoopStartPositionInPath = -1;
            }

            public PathClass(IEnumerable<Info> path, bool hasCondition)
            {
                Path = path.Select(info => info.Clone() as Info).ToList();
                HasCondition = hasCondition;
            }

            #endregion Constructor

            #region Property

            public List<Info> Path { get; }

            private int LoopStartPositionInPath;

            public bool IsRunAction { get; set; }

            public bool HasCondition { get; set; }

            public bool IsActionSet { get; set; }

            #endregion Property

            #region Methods

            public string PathToString()
            {
                if (LoopStartPositionInPath > 0)
                {
                    Path.RemoveRange(0, LoopStartPositionInPath);
                }

                return String.Join("->", Path);
            }

            public bool ContainsItemInPath(ItemTypes type, uint id)
            {
                for (int i = 0; i < Path.Count; i++)
                {
                    if (Path[i].Id == id && Path[i].Type == type)
                    {
                        LoopStartPositionInPath = i;
                        return true;
                    }
                }

                return false;
            }

            #endregion Methods
        }

        private sealed class Info : ICloneable
        {
            public Info(uint id, ItemTypes type)
            {
                Id = id;
                Type = type;
            }

            public uint Id { get; }

            public ItemTypes Type { get; }

            public override string ToString()
            {
                return $"{Type} {Id}";
            }

            public object Clone()
            {
                Info info = new Info(Id, Type);
                return info;
            }
        }

        private enum ItemTypes
        {
            Param,
            Action,
            Group,
            Pair,
            Command,
            Response,
            Timer,
            QAction,
            Trigger,
            Session
        }

        private enum ParamNameMatchKind
        {
            Default,
            ReadOnly,
            WriteOnly
        }

        private sealed class QActionEdge
        {
            public QActionEdge(ItemTypes targetType, uint targetId, bool isConditional)
            {
                TargetType = targetType;
                TargetId = targetId;
                IsConditional = isConditional;
            }

            public ItemTypes TargetType { get; }

            public uint TargetId { get; }

            public bool IsConditional { get; set; }
        }

        private sealed class QActionEdgeExtractor
        {
            private const int MaxMethodStates = 64;
            private static readonly Regex PidDocRegex = new Regex(@"PID:\s*(\d+)", RegexOptions.Compiled);

            private readonly IProtocolModel _protocolModel;
            private readonly IReadOnlyDictionary<string, List<IParamsParam>> _paramsByName;
            private readonly IQActionsQAction _qaction;
            private readonly CompiledQActionProject _projectData;
            private readonly Solution _solution;
            private readonly Dictionary<SyntaxTree, SemanticModel> _treesAndModels;
            private readonly HashSet<IMethodSymbol> _activeMethods;
            private readonly Dictionary<string, bool> _visitedMethodStates;
            private readonly Dictionary<(ItemTypes TargetType, uint TargetId), QActionEdge> _edgeMap;
            private readonly List<QActionEdge> _edges;
            private Dictionary<ITypeSymbol, uint> _qactionTablePidsByType;
            private INamedTypeSymbol _concreteSLProtocolExtType;
            private bool _slProtocolTypesLookedUp;

            public QActionEdgeExtractor(
                IProtocolModel protocolModel,
                IReadOnlyDictionary<string, List<IParamsParam>> paramsByName,
                IQActionsQAction qaction,
                CompiledQActionProject projectData)
            {
                _protocolModel = protocolModel;
                _paramsByName = paramsByName;
                _qaction = qaction;
                _projectData = projectData;
                _solution = projectData.Project.Solution;
                _treesAndModels = new Dictionary<SyntaxTree, SemanticModel>();
                foreach ((SyntaxTree syntaxTree, SemanticModel semanticModel) in projectData.EachQActionSyntaxTreesAndModels())
                {
                    _treesAndModels[syntaxTree] = semanticModel;
                }

                _activeMethods = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
                _visitedMethodStates = new Dictionary<string, bool>(StringComparer.Ordinal);
                _edgeMap = new Dictionary<(ItemTypes TargetType, uint TargetId), QActionEdge>();
                _edges = new List<QActionEdge>();
            }

            public List<QActionEdge> ExtractEdges()
            {
                if (_treesAndModels.Count == 0)
                {
                    return _edges;
                }

                List<(MethodDeclarationSyntax MethodSyntax, IMethodSymbol MethodSymbol, SemanticModel SemanticModel)> entryPointMethods = FindEntryPointMethods();
                if (entryPointMethods.Count > 0)
                {
                    foreach ((MethodDeclarationSyntax methodSyntax, IMethodSymbol methodSymbol, SemanticModel semanticModel) in entryPointMethods)
                    {
                        AnalyzeMethod(
                            methodSyntax,
                            methodSymbol,
                            semanticModel,
                            callerIsConditional: false,
                            parameterValues: null,
                            tableParamBindings: null);
                    }
                }
                else
                {
                    List<(MethodDeclarationSyntax MethodSyntax, IMethodSymbol MethodSymbol, SemanticModel SemanticModel)> allMethods = CollectAllMethods();
                    HashSet<IMethodSymbol> calledIntraProjectMethods = CollectCalledIntraProjectMethods(allMethods);

                    bool anyVisited = false;
                    foreach ((MethodDeclarationSyntax methodSyntax, IMethodSymbol methodSymbol, SemanticModel semanticModel) in allMethods)
                    {
                        if (!calledIntraProjectMethods.Contains(methodSymbol))
                        {
                            anyVisited = true;
                            AnalyzeMethod(
                                methodSyntax,
                                methodSymbol,
                                semanticModel,
                                callerIsConditional: false,
                                parameterValues: null,
                                tableParamBindings: null);
                        }
                    }

                    if (!anyVisited)
                    {
                        foreach ((MethodDeclarationSyntax methodSyntax, IMethodSymbol methodSymbol, SemanticModel semanticModel) in allMethods)
                        {
                            AnalyzeMethod(
                                methodSyntax,
                                methodSymbol,
                                semanticModel,
                                callerIsConditional: false,
                                parameterValues: null,
                                tableParamBindings: null);
                        }
                    }
                }

                return _edges;
            }

            private List<(MethodDeclarationSyntax MethodSyntax, IMethodSymbol MethodSymbol, SemanticModel SemanticModel)> FindEntryPointMethods()
            {
                List<(MethodDeclarationSyntax, IMethodSymbol, SemanticModel)> matched = new List<(MethodDeclarationSyntax, IMethodSymbol, SemanticModel)>();
                IReadOnlyList<QActionEntryPoints.EntryPoint> entryPoints = _qaction.GetEntryPoints().EntryPoints;
                if (entryPoints == null || entryPoints.Count == 0)
                {
                    return matched;
                }

                foreach (KeyValuePair<SyntaxTree, SemanticModel> kvp in _treesAndModels)
                {
                    SyntaxNode root = kvp.Key.GetRoot();
                    foreach (MethodDeclarationSyntax methodDecl in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
                    {
                        IMethodSymbol methodSymbol = kvp.Value.GetDeclaredSymbol(methodDecl);
                        if (methodSymbol == null)
                        {
                            continue;
                        }

                        bool isEntryPoint = false;
                        foreach (QActionEntryPoints.EntryPoint entryPoint in entryPoints)
                        {
                            string expectedMethodName = entryPoint.GetMethodNameOrDefault();
                            string expectedClassName = entryPoint.GetClassNameOrDefault();

                            if (String.Equals(methodSymbol.Name, expectedMethodName, StringComparison.Ordinal) &&
                                IsMatchingClassName(methodSymbol.ContainingType, expectedClassName))
                            {
                                isEntryPoint = true;
                                break;
                            }
                        }

                        if (isEntryPoint)
                        {
                            matched.Add((methodDecl, methodSymbol, kvp.Value));
                        }
                    }
                }

                return matched;
            }

            private List<(MethodDeclarationSyntax MethodSyntax, IMethodSymbol MethodSymbol, SemanticModel SemanticModel)> CollectAllMethods()
            {
                List<(MethodDeclarationSyntax, IMethodSymbol, SemanticModel)> methods = new List<(MethodDeclarationSyntax, IMethodSymbol, SemanticModel)>();
                foreach (KeyValuePair<SyntaxTree, SemanticModel> kvp in _treesAndModels)
                {
                    SyntaxNode root = kvp.Key.GetRoot();
                    foreach (MethodDeclarationSyntax methodDecl in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
                    {
                        IMethodSymbol methodSymbol = kvp.Value.GetDeclaredSymbol(methodDecl);
                        if (methodSymbol != null)
                        {
                            methods.Add((methodDecl, methodSymbol, kvp.Value));
                        }
                    }
                }

                return methods;
            }

            private HashSet<IMethodSymbol> CollectCalledIntraProjectMethods(
                List<(MethodDeclarationSyntax MethodSyntax, IMethodSymbol MethodSymbol, SemanticModel SemanticModel)> allMethods)
            {
                HashSet<IMethodSymbol> called = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
                foreach ((MethodDeclarationSyntax methodSyntax, IMethodSymbol _, SemanticModel semanticModel) in allMethods)
                {
                    foreach (InvocationExpressionSyntax invocation in methodSyntax.DescendantNodes().OfType<InvocationExpressionSyntax>())
                    {
                        IMethodSymbol callee = semanticModel.GetSymbolInfo(invocation).Symbol as IMethodSymbol;
                        if (callee == null)
                        {
                            continue;
                        }

                        callee = callee.ReducedFrom ?? callee;
                        if (callee.DeclaringSyntaxReferences.Any(r => _treesAndModels.ContainsKey(r.SyntaxTree)))
                        {
                            called.Add(callee);
                        }
                    }
                }

                return called;
            }

            private static bool IsMatchingClassName(INamedTypeSymbol type, string expectedClass)
            {
                if (type == null || String.IsNullOrWhiteSpace(expectedClass))
                {
                    return false;
                }

                string fullDisplay = type.ToDisplayString();
                return String.Equals(type.Name, expectedClass, StringComparison.Ordinal) ||
                       String.Equals(fullDisplay, expectedClass, StringComparison.Ordinal) ||
                       fullDisplay.EndsWith("." + expectedClass, StringComparison.Ordinal);
            }

            private void AnalyzeMethod(
                SyntaxNode methodSyntax,
                IMethodSymbol methodSymbol,
                SemanticModel semanticModel,
                bool callerIsConditional,
                IReadOnlyDictionary<IParameterSymbol, Value> parameterValues,
                IReadOnlyDictionary<IParameterSymbol, uint> tableParamBindings)
            {
                SyntaxNode bodyRoot = GetMethodBodyRoot(methodSyntax);
                if (bodyRoot == null)
                {
                    return;
                }

                if (methodSymbol != null)
                {
                    if (!_activeMethods.Add(methodSymbol))
                    {
                        return;
                    }

                    string stateKey = BuildMethodStateKey(methodSymbol, parameterValues, tableParamBindings);
                    if (_visitedMethodStates.TryGetValue(stateKey, out bool prevConditional))
                    {
                        if (!prevConditional || callerIsConditional)
                        {
                            _activeMethods.Remove(methodSymbol);
                            return;
                        }
                    }
                    else if (_visitedMethodStates.Count >= MaxMethodStates)
                    {
                        _activeMethods.Remove(methodSymbol);
                        return;
                    }

                    _visitedMethodStates[stateKey] = callerIsConditional;
                }

                try
                {
                    QActionMethodAnalyzer analyzer = new QActionMethodAnalyzer(
                        this,
                        bodyRoot,
                        semanticModel,
                        callerIsConditional,
                        parameterValues,
                        tableParamBindings);

                    RoslynVisitor visitor = new RoslynVisitor(analyzer);
                    visitor.Visit(bodyRoot);
                }
                finally
                {
                    if (methodSymbol != null)
                    {
                        _activeMethods.Remove(methodSymbol);
                    }
                }
            }

            private static string BuildMethodStateKey(
                IMethodSymbol methodSymbol,
                IReadOnlyDictionary<IParameterSymbol, Value> parameterValues,
                IReadOnlyDictionary<IParameterSymbol, uint> tableParamBindings)
            {
                string methodId = methodSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                if ((parameterValues == null || parameterValues.Count == 0) &&
                    (tableParamBindings == null || tableParamBindings.Count == 0))
                {
                    return methodId;
                }

                List<string> parts = new List<string> { methodId };
                if (parameterValues != null)
                {
                    foreach (KeyValuePair<IParameterSymbol, Value> kvp in parameterValues.OrderBy(k => k.Key.Ordinal))
                    {
                        parts.Add($"P{kvp.Key.Ordinal}={FormatValueKey(kvp.Value)}");
                    }
                }

                if (tableParamBindings != null)
                {
                    foreach (KeyValuePair<IParameterSymbol, uint> kvp in tableParamBindings.OrderBy(k => k.Key.Ordinal))
                    {
                        parts.Add($"T{kvp.Key.Ordinal}={kvp.Value}");
                    }
                }

                return String.Join("|", parts);
            }

            private static string FormatValueKey(Value value)
            {
                if (value == null)
                {
                    return "null";
                }

                if (value.Type == Value.ValueType.Array && value.Array != null)
                {
                    return "[" + String.Join(",", value.Array.Select(FormatValueKey)) + "]";
                }

                return Convert.ToString(value.Object) ?? String.Empty;
            }

            private static SyntaxNode GetMethodBodyRoot(SyntaxNode methodSyntax)
            {
                if (methodSyntax is MethodDeclarationSyntax methodDecl)
                {
                    return (SyntaxNode)methodDecl.Body ?? methodDecl.ExpressionBody;
                }

                if (methodSyntax is LocalFunctionStatementSyntax localFunc)
                {
                    return (SyntaxNode)localFunc.Body ?? localFunc.ExpressionBody;
                }

                return null;
            }

            private void AddEdge(ItemTypes targetType, uint targetId, bool isConditional)
            {
                if (targetId == 0)
                {
                    return;
                }

                if (targetType == ItemTypes.Param && targetId <= Int32.MaxValue && ParamHelper.IsInternalPid((int)targetId))
                {
                    return;
                }

                var key = (targetType, targetId);
                if (_edgeMap.TryGetValue(key, out QActionEdge existing))
                {
                    // An unconditional call dominates a conditional call to the same target.
                    existing.IsConditional &= isConditional;
                }
                else
                {
                    QActionEdge edge = new QActionEdge(targetType, targetId, isConditional);
                    _edgeMap[key] = edge;
                    _edges.Add(edge);
                }
            }

            private void AddTableMutationEdges(uint tablePid, bool isConditional, bool expandColumns)
            {
                AddEdge(ItemTypes.Param, tablePid, isConditional);

                if (!expandColumns)
                {
                    return;
                }

                if (!_protocolModel.TryGetObjectByKey(Mappings.ParamsById, Convert.ToString(tablePid), out IParamsParam tableParam) ||
                    tableParam == null ||
                    !tableParam.IsTable())
                {
                    return;
                }

                foreach ((uint? _, string _, IParamsParam columnParam) in tableParam.GetColumns(_protocolModel.RelationManager, returnBaseColumnsIfDuplicateAs: true))
                {
                    if (columnParam == null || columnParam.Id?.Value == null)
                    {
                        continue;
                    }

                    // Write/button columns are never updated by FillArray/SetRow/AddRow.
                    if (columnParam.IsWrite())
                    {
                        continue;
                    }

                    uint colPid = columnParam.Id.Value.Value;
                    if (colPid == tablePid)
                    {
                        continue;
                    }

                    AddEdge(ItemTypes.Param, colPid, isConditional: true);
                }
            }

            private void AddTableIndexColumnEdge(uint tablePid, int oneBasedColumnIndex, bool isConditional)
            {
                if (!_protocolModel.TryGetObjectByKey(Mappings.ParamsById, Convert.ToString(tablePid), out IParamsParam tableParam) ||
                    tableParam == null ||
                    !tableParam.IsTable())
                {
                    return;
                }

                if (oneBasedColumnIndex >= 1)
                {
                    uint targetIdx = (uint)(oneBasedColumnIndex - 1);
                    foreach ((uint? colIdx, string _, IParamsParam columnParam) in tableParam.GetColumns(_protocolModel.RelationManager, returnBaseColumnsIfDuplicateAs: true))
                    {
                        if (colIdx == targetIdx && columnParam?.Id?.Value != null && !columnParam.IsWrite())
                        {
                            AddEdge(ItemTypes.Param, columnParam.Id.Value.Value, isConditional);
                            break;
                        }
                    }

                    return;
                }

                foreach ((uint? _, string _, IParamsParam columnParam) in tableParam.GetColumns(_protocolModel.RelationManager, returnBaseColumnsIfDuplicateAs: true))
                {
                    if (columnParam?.Id?.Value != null && !columnParam.IsWrite() && columnParam.Id.Value.Value != tablePid)
                    {
                        AddEdge(ItemTypes.Param, columnParam.Id.Value.Value, isConditional: true);
                    }
                }
            }

            private void AddParamByName(string paramName, bool isConditional, ParamNameMatchKind matchKind)
            {
                if (String.IsNullOrWhiteSpace(paramName))
                {
                    return;
                }

                if (!_paramsByName.TryGetValue(paramName, out List<IParamsParam> matches) || matches.Count == 0)
                {
                    return;
                }

                IParamsParam target = null;
                switch (matchKind)
                {
                    case ParamNameMatchKind.ReadOnly:
                        target = matches.FirstOrDefault(p => p.IsRead());
                        break;

                    case ParamNameMatchKind.WriteOnly:
                        target = matches.FirstOrDefault(p => p.IsWrite());
                        break;

                    default:
                        target = matches.FirstOrDefault(p => p.IsWrite()) ?? matches[0];
                        break;
                }

                if (target?.Id?.Value != null)
                {
                    AddEdge(ItemTypes.Param, target.Id.Value.Value, isConditional);
                }
            }

            private void EnsureSLProtocolTypesLookedUp(SemanticModel semanticModel)
            {
                if (_slProtocolTypesLookedUp)
                {
                    return;
                }

                _slProtocolTypesLookedUp = true;
                _qactionTablePidsByType = new Dictionary<ITypeSymbol, uint>(SymbolEqualityComparer.Default);

                INamedTypeSymbol slProtocolExt = semanticModel.Compilation.GetTypeByMetadataName("Skyline.DataMiner.Scripting.SLProtocolExt");
                if (slProtocolExt != null)
                {
                    foreach (IPropertySymbol prop in slProtocolExt.GetMembers().OfType<IPropertySymbol>())
                    {
                        if (TryExtractPidFromDocComment(prop, out uint pid))
                        {
                            _qactionTablePidsByType[prop.Type] = pid;
                        }
                    }
                }

                _concreteSLProtocolExtType = semanticModel.Compilation.GetTypeByMetadataName("Skyline.DataMiner.Scripting.ConcreteSLProtocolExt");
            }

            private static bool TryExtractPidFromDocComment(ISymbol symbol, out uint pid)
            {
                pid = 0;
                if (symbol == null)
                {
                    return false;
                }

                string xml = symbol.GetDocumentationCommentXml();
                if (String.IsNullOrWhiteSpace(xml))
                {
                    return false;
                }

                Match match = PidDocRegex.Match(xml);
                return match.Success && UInt32.TryParse(match.Groups[1].Value, out pid);
            }

            private bool TryResolveQActionTableTypePid(ITypeSymbol typeSymbol, SemanticModel semanticModel, out uint tablePid)
            {
                tablePid = 0;
                if (typeSymbol == null)
                {
                    return false;
                }

                EnsureSLProtocolTypesLookedUp(semanticModel);
                if (_qactionTablePidsByType.TryGetValue(typeSymbol, out tablePid))
                {
                    return true;
                }

                if (_concreteSLProtocolExtType != null &&
                    !String.Equals(typeSymbol.Name, "QActionTable", StringComparison.Ordinal) &&
                    IsQActionTableTypeSymbol(typeSymbol))
                {
                    foreach (IMethodSymbol ctor in _concreteSLProtocolExtType.Constructors)
                    {
                        foreach (SyntaxReference syntaxRef in ctor.DeclaringSyntaxReferences)
                        {
                            if (!(syntaxRef.GetSyntax() is ConstructorDeclarationSyntax ctorDecl))
                            {
                                continue;
                            }

                            foreach (ObjectCreationExpressionSyntax creation in ctorDecl.DescendantNodes().OfType<ObjectCreationExpressionSyntax>())
                            {
                                if (String.Equals(creation.Type.ToString(), typeSymbol.Name, StringComparison.Ordinal) &&
                                    creation.ArgumentList != null &&
                                    creation.ArgumentList.Arguments.Count >= 2)
                                {
                                    SemanticModel helperModel = GetSemanticModelForSyntaxTree(creation.SyntaxTree);
                                    if (helperModel != null &&
                                        RoslynHelper.TryParseValue(creation.ArgumentList.Arguments[1].Expression, helperModel, _solution, out Value pidVal) &&
                                        TryGetPositiveUint(pidVal, out tablePid))
                                    {
                                        _qactionTablePidsByType[typeSymbol] = tablePid;
                                        return true;
                                    }
                                }
                            }
                        }
                    }
                }

                return false;
            }

            private SemanticModel GetSemanticModelForSyntaxTree(SyntaxTree syntaxTree)
            {
                if (syntaxTree == null)
                {
                    return null;
                }

                if (_treesAndModels.TryGetValue(syntaxTree, out SemanticModel model))
                {
                    return model;
                }

                Document doc = _solution?.GetDocument(syntaxTree);
                return doc?.GetSemanticModelAsync().Result;
            }

            private static bool IsQActionTableTypeSymbol(ITypeSymbol typeSymbol)
            {
                ITypeSymbol current = typeSymbol;
                while (current != null)
                {
                    if (String.Equals(current.Name, "QActionTable", StringComparison.Ordinal) &&
                        String.Equals(current.ContainingNamespace?.ToDisplayString(), "Skyline.DataMiner.Scripting", StringComparison.Ordinal))
                    {
                        return true;
                    }

                    current = current.BaseType;
                }

                return false;
            }

            private static bool TryGetPositiveUint(Value value, out uint id)
            {
                id = 0;
                if (value == null || !value.HasStaticValue || !value.IsNumeric() || value.IsMethodArgument)
                {
                    return false;
                }

                if (value.Object is uint uintVal)
                {
                    id = uintVal;
                    return id > 0;
                }

                int intVal = value.AsInt32;
                if (intVal <= 0)
                {
                    return false;
                }

                id = (uint)intVal;
                return true;
            }

            private sealed class QActionMethodAnalyzer : CSharpAnalyzerBase
            {
                private readonly QActionEdgeExtractor _extractor;
                private readonly SyntaxNode _bodyRoot;
                private readonly SemanticModel _semanticModel;
                private readonly bool _callerIsConditional;
                private readonly IReadOnlyDictionary<IParameterSymbol, Value> _parameterValues;
                private readonly IReadOnlyDictionary<IParameterSymbol, uint> _tableParamBindings;

                public QActionMethodAnalyzer(
                    QActionEdgeExtractor extractor,
                    SyntaxNode bodyRoot,
                    SemanticModel semanticModel,
                    bool callerIsConditional,
                    IReadOnlyDictionary<IParameterSymbol, Value> parameterValues,
                    IReadOnlyDictionary<IParameterSymbol, uint> tableParamBindings)
                {
                    _extractor = extractor;
                    _bodyRoot = bodyRoot;
                    _semanticModel = semanticModel;
                    _callerIsConditional = callerIsConditional;
                    _parameterValues = parameterValues;
                    _tableParamBindings = tableParamBindings;
                }

                public override void CheckCallingMethod(CallingMethodClass callingMethod)
                {
                    InvocationExpressionSyntax invocation = callingMethod?.SyntaxNode;
                    if (invocation == null || IsInsideNestedLocalFunction(invocation, _bodyRoot))
                    {
                        return;
                    }

                    bool isConditional = _callerIsConditional || IsCallConditional(invocation, _bodyRoot);

                    if (HandleSLProtocolMethod(callingMethod, isConditional))
                    {
                        return;
                    }

                    if (HandleStaticNotifyProtocolHelper(callingMethod, isConditional))
                    {
                        return;
                    }

                    if (HandleQActionTableMethod(callingMethod, isConditional))
                    {
                        return;
                    }

                    FollowIntraProjectHelperCall(invocation, isConditional);
                }

                public override void CheckAssignmentExpression(AssignmentExpressionClass assignment)
                {
                    AssignmentExpressionSyntax assignmentSyntax = assignment?.SyntaxNode;
                    if (assignmentSyntax == null || IsInsideNestedLocalFunction(assignmentSyntax, _bodyRoot))
                    {
                        return;
                    }

                    if (!(assignmentSyntax.Left is MemberAccessExpressionSyntax leftMember))
                    {
                        return;
                    }

                    ISymbol symbol = _semanticModel.GetSymbolInfo(leftMember).Symbol;
                    if (!(symbol is IPropertySymbol propSymbol))
                    {
                        return;
                    }

                    if (IsQActionTableTypeSymbol(propSymbol.Type))
                    {
                        return;
                    }

                    string containingTypeName = propSymbol.ContainingType?.Name;
                    string containingNs = propSymbol.ContainingType?.ContainingNamespace?.ToDisplayString();
                    if (!String.Equals(containingNs, "Skyline.DataMiner.Scripting", StringComparison.Ordinal))
                    {
                        return;
                    }

                    bool isConditional = _callerIsConditional || IsCallConditional(assignmentSyntax, _bodyRoot);

                    if (String.Equals(containingTypeName, "WriteParameters", StringComparison.Ordinal))
                    {
                        if (TryExtractPidFromDocComment(propSymbol, out uint pid))
                        {
                            _extractor.AddEdge(ItemTypes.Param, pid, isConditional);
                        }
                    }
                    else if (String.Equals(containingTypeName, "SLProtocolExt", StringComparison.Ordinal))
                    {
                        _extractor.EnsureSLProtocolTypesLookedUp(_semanticModel);
                        if (_extractor._concreteSLProtocolExtType != null)
                        {
                            IPropertySymbol concreteProp = _extractor._concreteSLProtocolExtType
                                .GetMembers(propSymbol.Name)
                                .OfType<IPropertySymbol>()
                                .FirstOrDefault();

                            if (TryExtractPidFromDocComment(concreteProp, out uint pid))
                            {
                                _extractor.AddEdge(ItemTypes.Param, pid, isConditional);
                            }
                        }
                    }
                }

                private bool HandleSLProtocolMethod(CallingMethodClass callingMethod, bool isConditional)
                {
                    if (!IsSLProtocolReceiver(callingMethod))
                    {
                        return false;
                    }

                    string methodName = GetMethodName(callingMethod);
                    switch (methodName)
                    {
                        case "SetParameter":
                        case "SetParameterBinary":
                            if (callingMethod.Arguments.Count >= 2 &&
                                TryResolveNumericId(callingMethod.Arguments[0], out uint setPid))
                            {
                                _extractor.AddEdge(ItemTypes.Param, setPid, isConditional);
                            }

                            return true;

                        case "SetParameters":
                            if (callingMethod.Arguments.Count >= 2)
                            {
                                EmitNumericParamsFromArrayArgument(callingMethod.Arguments[0], isConditional);
                            }

                            return true;

                        case "SetRow":
                            if (callingMethod.Arguments.Count >= 3 &&
                                TryResolveNumericId(callingMethod.Arguments[0], out uint setRowTablePid))
                            {
                                _extractor.AddTableMutationEdges(setRowTablePid, isConditional, expandColumns: true);
                            }

                            return true;

                        case "FillArray":
                        case "FillArrayNoDelete":
                        case "AddRow":
                            if (callingMethod.Arguments.Count >= 2 &&
                                TryResolveNumericId(callingMethod.Arguments[0], out uint fillTablePid))
                            {
                                _extractor.AddTableMutationEdges(fillTablePid, isConditional, expandColumns: true);
                            }

                            return true;

                        case "AddRowReturnKey":
                            if (callingMethod.Arguments.Count >= 1 &&
                                TryResolveNumericId(callingMethod.Arguments[0], out uint addRowKeyTablePid))
                            {
                                _extractor.AddTableMutationEdges(addRowKeyTablePid, isConditional, expandColumns: true);
                            }

                            return true;

                        case "DeleteRow":
                            if (callingMethod.Arguments.Count >= 2 &&
                                TryResolveNumericId(callingMethod.Arguments[0], out uint deleteRowTablePid))
                            {
                                _extractor.AddTableMutationEdges(deleteRowTablePid, isConditional, expandColumns: false);
                            }

                            return true;

                        case "ClearAllKeys":
                            if (callingMethod.Arguments.Count >= 1 &&
                                TryResolveNumericId(callingMethod.Arguments[0], out uint clearTablePid))
                            {
                                _extractor.AddTableMutationEdges(clearTablePid, isConditional, expandColumns: false);
                            }

                            return true;

                        case "FillArrayWithColumn":
                            if (callingMethod.Arguments.Count >= 2)
                            {
                                if (TryResolveNumericId(callingMethod.Arguments[0], out uint fawcTablePid))
                                {
                                    _extractor.AddEdge(ItemTypes.Param, fawcTablePid, isConditional);
                                }

                                if (TryResolveNumericId(callingMethod.Arguments[1], out uint fawcColPid))
                                {
                                    _extractor.AddEdge(ItemTypes.Param, fawcColPid, isConditional);
                                }
                            }

                            return true;

                        case "SetParameterIndex":
                        case "SetParameterIndexByKey":
                            if (callingMethod.Arguments.Count >= 4 &&
                                TryResolveNumericId(callingMethod.Arguments[0], out uint spiTablePid))
                            {
                                _extractor.AddEdge(ItemTypes.Param, spiTablePid, isConditional);
                                int colPos = TryResolveNumericInt(callingMethod.Arguments[2], out int resolvedCol)
                                    ? resolvedCol
                                    : -1;
                                _extractor.AddTableIndexColumnEdge(spiTablePid, colPos, isConditional);
                            }

                            return true;

                        case "SetParametersIndex":
                        case "SetParametersIndexByKey":
                            if (callingMethod.Arguments.Count >= 4)
                            {
                                HandleSetParametersIndex(callingMethod.Arguments[0], callingMethod.Arguments[2], isConditional);
                            }

                            return true;

                        case "SetParameterByName":
                            if (callingMethod.Arguments.Count >= 2)
                            {
                                EmitParamByNameArgument(callingMethod.Arguments[0], isConditional, ParamNameMatchKind.Default);
                            }

                            return true;

                        case "SetReadParameterByName":
                            if (callingMethod.Arguments.Count >= 2)
                            {
                                EmitParamByNameArgument(callingMethod.Arguments[0], isConditional, ParamNameMatchKind.ReadOnly);
                            }

                            return true;

                        case "SetWriteParameterByName":
                            if (callingMethod.Arguments.Count >= 2)
                            {
                                EmitParamByNameArgument(callingMethod.Arguments[0], isConditional, ParamNameMatchKind.WriteOnly);
                            }

                            return true;

                        case "SetParametersByName":
                            if (callingMethod.Arguments.Count >= 2)
                            {
                                EmitParamsByNameArrayArgument(callingMethod.Arguments[0], isConditional, ParamNameMatchKind.Default);
                            }

                            return true;

                        case "SetReadParametersByName":
                            if (callingMethod.Arguments.Count >= 2)
                            {
                                EmitParamsByNameArrayArgument(callingMethod.Arguments[0], isConditional, ParamNameMatchKind.ReadOnly);
                            }

                            return true;

                        case "SetWriteParametersByName":
                            if (callingMethod.Arguments.Count >= 2)
                            {
                                EmitParamsByNameArrayArgument(callingMethod.Arguments[0], isConditional, ParamNameMatchKind.WriteOnly);
                            }

                            return true;

                        case "CheckTrigger":
                            if (callingMethod.Arguments.Count >= 1 &&
                                TryResolveNumericId(callingMethod.Arguments[0], out uint triggerId))
                            {
                                _extractor.AddEdge(ItemTypes.Trigger, triggerId, isConditional);
                            }

                            return true;

                        case "NotifyProtocol":
                            HandleNotifyProtocol(callingMethod, isConditional);
                            return true;

                        default:
                            return false;
                    }
                }

                private bool HandleStaticNotifyProtocolHelper(CallingMethodClass callingMethod, bool isConditional)
                {
                    string fqn = callingMethod.GetFullyQualifiedNameOfParent(_semanticModel);
                    if (!String.Equals(fqn, "Skyline.DataMiner.Scripting.NotifyProtocol", StringComparison.Ordinal))
                    {
                        return false;
                    }

                    switch (callingMethod.Name)
                    {
                        case "SetParameterBinary":
                            if (callingMethod.Arguments.Count >= 3 &&
                                TryResolveNumericId(callingMethod.Arguments[1], out uint pid))
                            {
                                _extractor.AddEdge(ItemTypes.Param, pid, isConditional);
                            }

                            return true;

                        case "FillArray":
                        case "FillArrayNoDelete":
                        case "AddRow":
                            if (callingMethod.Arguments.Count >= 3 &&
                                TryResolveNumericId(callingMethod.Arguments[1], out uint tablePid))
                            {
                                _extractor.AddTableMutationEdges(tablePid, isConditional, expandColumns: true);
                            }

                            return true;

                        case "AddRowReturnKey":
                            if (callingMethod.Arguments.Count >= 2 &&
                                TryResolveNumericId(callingMethod.Arguments[1], out uint addKeyTablePid))
                            {
                                _extractor.AddTableMutationEdges(addKeyTablePid, isConditional, expandColumns: true);
                            }

                            return true;

                        case "DeleteRow":
                            if (callingMethod.Arguments.Count >= 3 &&
                                TryResolveNumericId(callingMethod.Arguments[1], out uint deleteTablePid))
                            {
                                _extractor.AddTableMutationEdges(deleteTablePid, isConditional, expandColumns: false);
                            }

                            return true;

                        case "ClearAllKeys":
                            if (callingMethod.Arguments.Count >= 2 &&
                                TryResolveNumericId(callingMethod.Arguments[1], out uint clearTablePid))
                            {
                                _extractor.AddTableMutationEdges(clearTablePid, isConditional, expandColumns: false);
                            }

                            return true;

                        case "FillArrayWithColumn":
                            if (callingMethod.Arguments.Count >= 3)
                            {
                                if (TryResolveNumericId(callingMethod.Arguments[1], out uint fawcTablePid))
                                {
                                    _extractor.AddEdge(ItemTypes.Param, fawcTablePid, isConditional);
                                }

                                if (TryResolveNumericId(callingMethod.Arguments[2], out uint fawcColPid))
                                {
                                    _extractor.AddEdge(ItemTypes.Param, fawcColPid, isConditional);
                                }
                            }

                            return true;

                        default:
                            return false;
                    }
                }

                private bool HandleQActionTableMethod(CallingMethodClass callingMethod, bool isConditional)
                {
                    ExpressionSyntax receiver = GetReceiverExpression(callingMethod.SyntaxNode);
                    bool isQActionTable = callingMethod.IsQActionTable(_semanticModel) ||
                                          (receiver != null && IsQActionTableTypeSymbol(_semanticModel.GetTypeInfo(receiver).Type));

                    if (!isQActionTable)
                    {
                        return false;
                    }

                    uint tablePid = 0;
                    bool hasTablePid = receiver != null && TryResolveQActionTablePid(receiver, new HashSet<ISymbol>(SymbolEqualityComparer.Default), out tablePid);

                    string methodName = GetMethodName(callingMethod);
                    switch (methodName)
                    {
                        case "SetRow":
                        case "FillArray":
                        case "FillArrayNoDelete":
                        case "AddRow":
                        case "AddRowReturnKey":
                            if (hasTablePid)
                            {
                                _extractor.AddTableMutationEdges(tablePid, isConditional, expandColumns: true);
                            }

                            return true;

                        case "DeleteRow":
                            if (hasTablePid)
                            {
                                _extractor.AddTableMutationEdges(tablePid, isConditional, expandColumns: false);
                            }

                            return true;

                        case "SetColumn":
                            if (hasTablePid)
                            {
                                _extractor.AddEdge(ItemTypes.Param, tablePid, isConditional);
                            }

                            if (callingMethod.Arguments.Count >= 1 &&
                                TryResolveNumericId(callingMethod.Arguments[0], out uint colPid))
                            {
                                _extractor.AddEdge(ItemTypes.Param, colPid, isConditional);

                                if (!hasTablePid &&
                                    _extractor._protocolModel.TryGetObjectByKey(Mappings.ParamsById, Convert.ToString(colPid), out IParamsParam colParam) &&
                                    colParam.TryGetTable(_extractor._protocolModel.RelationManager, out IParamsParam tableParam) &&
                                    tableParam?.Id?.Value != null)
                                {
                                    _extractor.AddEdge(ItemTypes.Param, tableParam.Id.Value.Value, isConditional);
                                }
                            }

                            return true;

                        default:
                            return false;
                    }
                }

                private bool IsSLProtocolReceiver(CallingMethodClass callingMethod)
                {
                    if (callingMethod.IsSLProtocol(_semanticModel))
                    {
                        return true;
                    }

                    ExpressionSyntax receiver = GetReceiverExpression(callingMethod.SyntaxNode);
                    return receiver != null && IsSLProtocolTypeSymbol(_semanticModel.GetTypeInfo(receiver).Type);
                }

                private static bool IsSLProtocolTypeSymbol(ITypeSymbol typeSymbol)
                {
                    if (typeSymbol == null)
                    {
                        return false;
                    }

                    if (IsSLProtocolInterface(typeSymbol))
                    {
                        return true;
                    }

                    foreach (INamedTypeSymbol iface in typeSymbol.AllInterfaces)
                    {
                        if (IsSLProtocolInterface(iface))
                        {
                            return true;
                        }
                    }

                    return false;
                }

                private static bool IsSLProtocolInterface(ITypeSymbol typeSymbol)
                {
                    return (String.Equals(typeSymbol.Name, "SLProtocol", StringComparison.Ordinal) ||
                            String.Equals(typeSymbol.Name, "SLProtocolExt", StringComparison.Ordinal)) &&
                           String.Equals(typeSymbol.ContainingNamespace?.ToDisplayString(), "Skyline.DataMiner.Scripting", StringComparison.Ordinal);
                }

                private static string GetMethodName(CallingMethodClass callingMethod)
                {
                    if (!String.IsNullOrEmpty(callingMethod.Name))
                    {
                        return callingMethod.Name;
                    }

                    if (callingMethod.SyntaxNode?.Expression is MemberBindingExpressionSyntax memberBinding)
                    {
                        return memberBinding.Name.Identifier.Text;
                    }

                    return null;
                }

                private void HandleNotifyProtocol(CallingMethodClass callingMethod, bool isConditional)
                {
                    if (callingMethod.Arguments.Count < 2)
                    {
                        return;
                    }

                    if (!TryResolveNumericInt(callingMethod.Arguments[0], out int ntType))
                    {
                        return;
                    }

                    Argument arg1 = callingMethod.Arguments[1];
                    switch (ntType)
                    {
                        case 50:  // NT_SET_PARAMETER
                        case 167: // NT_SET_PARAMETER_WITH_WAIT
                        case 256: // NT_SET_PARAMETER_WITH_HISTORY
                        case 358: // NT_SET_PARAMETER_BY_ID
                        case 396: // NT_SET_PARAMETER_CHECK_CONDITIONS
                            if (TryResolveValue(arg1, out Value setVal))
                            {
                                if (TryGetPositiveUint(setVal, out uint singlePid))
                                {
                                    _extractor.AddEdge(ItemTypes.Param, singlePid, isConditional);
                                }
                                else if (setVal.Type == Value.ValueType.Array && !setVal.IsMethodArgument && setVal.Array != null)
                                {
                                    foreach (Value element in setVal.Array)
                                    {
                                        if (TryGetPositiveUint(element, out uint arrPid))
                                        {
                                            _extractor.AddEdge(ItemTypes.Param, arrPid, isConditional);
                                        }
                                    }
                                }
                            }

                            break;

                        case 84: // NT_SET_PARAMETER_BY_NAME
                            EmitParamOrArrayByName(arg1, isConditional, ParamNameMatchKind.Default);
                            break;

                        case 342: // NT_SET_READ_PARAMETER_BY_NAME
                            EmitParamOrArrayByName(arg1, isConditional, ParamNameMatchKind.ReadOnly);
                            break;

                        case 343: // NT_SET_WRITE_PARAMETER_BY_NAME
                            EmitParamOrArrayByName(arg1, isConditional, ParamNameMatchKind.WriteOnly);
                            break;

                        case 134: // NT_CHECK_TRIGGER
                            if (TryResolveNumericId(arg1, out uint triggerId))
                            {
                                _extractor.AddEdge(ItemTypes.Trigger, triggerId, isConditional);
                            }

                            break;

                        case 221: // NT_RUN_ACTION
                            if (TryResolveNumericId(arg1, out uint actionId))
                            {
                                _extractor.AddEdge(ItemTypes.Action, actionId, isConditional);
                            }

                            break;

                        case 149: // NT_ADD_ROW
                        case 240: // NT_ADD_ROW_RETURN_KEY
                            if (TryResolveNumericId(arg1, out uint addTablePid))
                            {
                                _extractor.AddTableMutationEdges(addTablePid, isConditional, expandColumns: true);
                            }

                            break;

                        case 156: // NT_DELETE_ROW
                            if (TryResolveNumericId(arg1, out uint deleteTablePid))
                            {
                                _extractor.AddTableMutationEdges(deleteTablePid, isConditional, expandColumns: false);
                            }

                            break;

                        case 193: // NT_FILL_ARRAY
                        case 194: // NT_FILL_ARRAY_NO_DELETE
                        case 225: // NT_SET_ROW
                        case 293: // NT_INCREMENT_ROW
                            if (TryResolveTablePidFromScalarOrArray(arg1, out uint tablePid))
                            {
                                _extractor.AddTableMutationEdges(tablePid, isConditional, expandColumns: true);
                            }

                            break;

                        case 220: // NT_FILL_ARRAY_WITH_COLUMN
                        case 336: // NT_FILL_ARRAY_WITH_COLUMN_ONLY_UPDATES
                            if (TryResolveValue(arg1, out Value colInfo) &&
                                colInfo.Type == Value.ValueType.Array &&
                                !colInfo.IsMethodArgument &&
                                colInfo.Array != null &&
                                colInfo.Array.Count > 0)
                            {
                                if (TryGetPositiveUint(colInfo.Array[0], out uint fawcTablePid))
                                {
                                    _extractor.AddEdge(ItemTypes.Param, fawcTablePid, isConditional);
                                }

                                for (int i = 1; i < colInfo.Array.Count; i++)
                                {
                                    if (TryGetPositiveUint(colInfo.Array[i], out uint fawcColPid))
                                    {
                                        _extractor.AddEdge(ItemTypes.Param, fawcColPid, isConditional);
                                    }
                                }
                            }

                            break;
                    }
                }

                private void HandleSetParametersIndex(Argument tableIdsArg, Argument colIndicesArg, bool isConditional)
                {
                    if (!TryResolveValue(tableIdsArg, out Value tableIdsVal) ||
                        tableIdsVal.Type != Value.ValueType.Array ||
                        tableIdsVal.IsMethodArgument ||
                        tableIdsVal.Array == null)
                    {
                        return;
                    }

                    Value colIndicesVal = null;
                    if (TryResolveValue(colIndicesArg, out Value resolvedCols) &&
                        resolvedCols.Type == Value.ValueType.Array &&
                        !resolvedCols.IsMethodArgument)
                    {
                        colIndicesVal = resolvedCols;
                    }

                    for (int i = 0; i < tableIdsVal.Array.Count; i++)
                    {
                        if (!TryGetPositiveUint(tableIdsVal.Array[i], out uint tablePid))
                        {
                            continue;
                        }

                        _extractor.AddEdge(ItemTypes.Param, tablePid, isConditional);

                        int colPos = -1;
                        if (colIndicesVal?.Array != null &&
                            i < colIndicesVal.Array.Count &&
                            colIndicesVal.Array[i] != null &&
                            colIndicesVal.Array[i].HasStaticValue &&
                            colIndicesVal.Array[i].IsNumeric() &&
                            !colIndicesVal.Array[i].IsMethodArgument)
                        {
                            colPos = colIndicesVal.Array[i].AsInt32;
                        }

                        _extractor.AddTableIndexColumnEdge(tablePid, colPos, isConditional);
                    }
                }

                private void EmitNumericParamsFromArrayArgument(Argument arg, bool isConditional)
                {
                    if (!TryResolveValue(arg, out Value val) ||
                        val.Type != Value.ValueType.Array ||
                        val.IsMethodArgument ||
                        val.Array == null)
                    {
                        return;
                    }

                    foreach (Value element in val.Array)
                    {
                        if (TryGetPositiveUint(element, out uint pid))
                        {
                            _extractor.AddEdge(ItemTypes.Param, pid, isConditional);
                        }
                    }
                }

                private void EmitParamOrArrayByName(Argument arg, bool isConditional, ParamNameMatchKind matchKind)
                {
                    if (!TryResolveValue(arg, out Value val) || val.IsMethodArgument)
                    {
                        return;
                    }

                    if (val.Type == Value.ValueType.String && val.HasStaticValue)
                    {
                        _extractor.AddParamByName(val.AsString, isConditional, matchKind);
                    }
                    else if (val.Type == Value.ValueType.Array && val.Array != null)
                    {
                        foreach (Value element in val.Array)
                        {
                            if (element != null && element.Type == Value.ValueType.String && element.HasStaticValue && !element.IsMethodArgument)
                            {
                                _extractor.AddParamByName(element.AsString, isConditional, matchKind);
                            }
                        }
                    }
                }

                private void EmitParamByNameArgument(Argument arg, bool isConditional, ParamNameMatchKind matchKind)
                {
                    if (TryResolveValue(arg, out Value val) &&
                        !val.IsMethodArgument &&
                        val.Type == Value.ValueType.String &&
                        val.HasStaticValue)
                    {
                        _extractor.AddParamByName(val.AsString, isConditional, matchKind);
                    }
                }

                private void EmitParamsByNameArrayArgument(Argument arg, bool isConditional, ParamNameMatchKind matchKind)
                {
                    if (!TryResolveValue(arg, out Value val) ||
                        val.Type != Value.ValueType.Array ||
                        val.IsMethodArgument ||
                        val.Array == null)
                    {
                        return;
                    }

                    foreach (Value element in val.Array)
                    {
                        if (element != null && element.Type == Value.ValueType.String && element.HasStaticValue && !element.IsMethodArgument)
                        {
                            _extractor.AddParamByName(element.AsString, isConditional, matchKind);
                        }
                    }
                }

                private bool TryResolveTablePidFromScalarOrArray(Argument arg, out uint tablePid)
                {
                    tablePid = 0;
                    if (!TryResolveValue(arg, out Value val))
                    {
                        return false;
                    }

                    if (TryGetPositiveUint(val, out tablePid))
                    {
                        return true;
                    }

                    if (val.Type == Value.ValueType.Array &&
                        !val.IsMethodArgument &&
                        val.Array != null &&
                        val.Array.Count > 0)
                    {
                        return TryGetPositiveUint(val.Array[0], out tablePid);
                    }

                    return false;
                }

                private bool TryResolveNumericId(Argument arg, out uint id)
                {
                    id = 0;
                    return TryResolveValue(arg, out Value val) && TryGetPositiveUint(val, out id);
                }

                private bool TryResolveNumericInt(Argument arg, out int result)
                {
                    result = 0;
                    if (!TryResolveValue(arg, out Value val) || !val.HasStaticValue || !val.IsNumeric() || val.IsMethodArgument)
                    {
                        return false;
                    }

                    result = val.AsInt32;
                    return true;
                }

                private bool TryResolveValue(Argument arg, out Value val)
                {
                    val = null;
                    if (arg == null)
                    {
                        return false;
                    }

                    if (!arg.TryParseToValue(_semanticModel, _extractor._solution, out val))
                    {
                        return false;
                    }

                    if (val != null &&
                        val.IsMethodArgument &&
                        _parameterValues != null &&
                        arg.SyntaxNode?.Expression != null)
                    {
                        IParameterSymbol paramSymbol = _semanticModel.GetSymbolInfo(arg.SyntaxNode.Expression).Symbol as IParameterSymbol;
                        if (paramSymbol != null && _parameterValues.TryGetValue(paramSymbol, out Value boundValue))
                        {
                            val = boundValue;
                        }
                    }

                    return val != null;
                }

                private bool TryResolveQActionTablePid(ExpressionSyntax expr, HashSet<ISymbol> visitedSymbols, out uint tablePid)
                {
                    tablePid = 0;
                    if (expr == null)
                    {
                        return false;
                    }

                    ITypeSymbol typeSymbol = _semanticModel.GetTypeInfo(expr).Type;
                    if (typeSymbol != null &&
                        !String.Equals(typeSymbol.Name, "QActionTable", StringComparison.Ordinal) &&
                        _extractor.TryResolveQActionTableTypePid(typeSymbol, _semanticModel, out tablePid))
                    {
                        return true;
                    }

                    if (expr is ParenthesizedExpressionSyntax paren)
                    {
                        return TryResolveQActionTablePid(paren.Expression, visitedSymbols, out tablePid);
                    }

                    if (expr is ObjectCreationExpressionSyntax creation)
                    {
                        if (creation.ArgumentList != null && creation.ArgumentList.Arguments.Count >= 2)
                        {
                            if (RoslynHelper.TryParseValue(creation.ArgumentList.Arguments[1].Expression, _semanticModel, _extractor._solution, out Value pidVal) &&
                                TryGetPositiveUint(pidVal, out tablePid))
                            {
                                return true;
                            }
                        }

                        return false;
                    }

                    ISymbol symbol = _semanticModel.GetSymbolInfo(expr).Symbol;
                    if (symbol is IPropertySymbol propSym)
                    {
                        if (TryExtractPidFromDocComment(propSym, out tablePid) ||
                            _extractor.TryResolveQActionTableTypePid(propSym.Type, _semanticModel, out tablePid))
                        {
                            return true;
                        }
                    }

                    if (symbol is IParameterSymbol paramSym &&
                        _tableParamBindings != null &&
                        _tableParamBindings.TryGetValue(paramSym, out tablePid))
                    {
                        return true;
                    }

                    if (symbol != null && visitedSymbols.Add(symbol))
                    {
                        foreach (SyntaxReference syntaxRef in symbol.DeclaringSyntaxReferences)
                        {
                            if (syntaxRef.GetSyntax() is VariableDeclaratorSyntax varDecl && varDecl.Initializer?.Value != null)
                            {
                                SemanticModel declModel = _extractor.GetSemanticModelForSyntaxTree(syntaxRef.SyntaxTree);
                                if (declModel != null &&
                                    Object.ReferenceEquals(declModel, _semanticModel) &&
                                    TryResolveQActionTablePid(varDecl.Initializer.Value, visitedSymbols, out tablePid))
                                {
                                    return true;
                                }
                            }
                        }

                        if (symbol is ILocalSymbol || symbol is IParameterSymbol)
                        {
                            foreach (AssignmentExpressionSyntax assign in _bodyRoot.DescendantNodes().OfType<AssignmentExpressionSyntax>())
                            {
                                if (assign.SpanStart < expr.SpanStart)
                                {
                                    ISymbol leftSymbol = _semanticModel.GetSymbolInfo(assign.Left).Symbol;
                                    if (SymbolEqualityComparer.Default.Equals(leftSymbol, symbol) &&
                                        TryResolveQActionTablePid(assign.Right, visitedSymbols, out tablePid))
                                    {
                                        return true;
                                    }
                                }
                            }
                        }
                    }

                    return false;
                }

                private void FollowIntraProjectHelperCall(InvocationExpressionSyntax invocation, bool isConditional)
                {
                    IMethodSymbol symbol = _semanticModel.GetSymbolInfo(invocation).Symbol as IMethodSymbol;
                    if (symbol == null)
                    {
                        return;
                    }

                    IMethodSymbol targetSymbol = symbol.ReducedFrom ?? symbol;

                    SyntaxReference targetDeclRef = targetSymbol.DeclaringSyntaxReferences.FirstOrDefault(r => _extractor._treesAndModels.ContainsKey(r.SyntaxTree));
                    if (targetDeclRef == null)
                    {
                        return;
                    }

                    SyntaxNode targetSyntax = targetDeclRef.GetSyntax();
                    if (!(targetSyntax is MethodDeclarationSyntax || targetSyntax is LocalFunctionStatementSyntax))
                    {
                        return;
                    }

                    SemanticModel targetSemanticModel = _extractor._treesAndModels[targetDeclRef.SyntaxTree];
                    (Dictionary<IParameterSymbol, Value> paramValues, Dictionary<IParameterSymbol, uint> tableBindings) = BindInvocationArguments(invocation, symbol, targetSymbol);

                    _extractor.AnalyzeMethod(
                        targetSyntax,
                        targetSymbol,
                        targetSemanticModel,
                        isConditional,
                        paramValues,
                        tableBindings);
                }

                private (Dictionary<IParameterSymbol, Value> ParamValues, Dictionary<IParameterSymbol, uint> TableBindings) BindInvocationArguments(
                    InvocationExpressionSyntax invocation,
                    IMethodSymbol invokedSymbol,
                    IMethodSymbol targetSymbol)
                {
                    Dictionary<IParameterSymbol, Value> paramValues = null;
                    Dictionary<IParameterSymbol, uint> tableBindings = null;

                    if (invocation.ArgumentList == null || invocation.ArgumentList.Arguments.Count == 0)
                    {
                        return (null, null);
                    }

                    int parameterOffset = 0;
                    if (invokedSymbol.ReducedFrom != null && targetSymbol.IsExtensionMethod && targetSymbol.Parameters.Length > 0)
                    {
                        parameterOffset = 1;
                    }

                    SeparatedSyntaxList<ArgumentSyntax> args = invocation.ArgumentList.Arguments;
                    for (int i = 0; i < args.Count; i++)
                    {
                        ArgumentSyntax argSyntax = args[i];
                        IParameterSymbol targetParam = null;

                        if (argSyntax.NameColon != null)
                        {
                            string argName = argSyntax.NameColon.Name.Identifier.Text;
                            targetParam = targetSymbol.Parameters.FirstOrDefault(p => String.Equals(p.Name, argName, StringComparison.Ordinal));
                        }
                        else if (i + parameterOffset < targetSymbol.Parameters.Length)
                        {
                            targetParam = targetSymbol.Parameters[i + parameterOffset];
                        }

                        if (targetParam == null || targetParam.IsParams)
                        {
                            continue;
                        }

                        if (IsQActionTableTypeSymbol(targetParam.Type) &&
                            TryResolveQActionTablePid(argSyntax.Expression, new HashSet<ISymbol>(SymbolEqualityComparer.Default), out uint resolvedTablePid))
                        {
                            if (tableBindings == null)
                            {
                                tableBindings = new Dictionary<IParameterSymbol, uint>(SymbolEqualityComparer.Default);
                            }

                            tableBindings[targetParam] = resolvedTablePid;
                            continue;
                        }

                        if (RoslynHelper.TryParseValue(argSyntax.Expression, _semanticModel, _extractor._solution, out Value parsedVal))
                        {
                            if (parsedVal.IsMethodArgument && _parameterValues != null)
                            {
                                IParameterSymbol callerParam = _semanticModel.GetSymbolInfo(argSyntax.Expression).Symbol as IParameterSymbol;
                                if (callerParam != null && _parameterValues.TryGetValue(callerParam, out Value callerBoundVal))
                                {
                                    parsedVal = callerBoundVal;
                                }
                            }

                            if (!parsedVal.IsMethodArgument &&
                                ((parsedVal.HasStaticValue && (parsedVal.IsNumeric() || parsedVal.Type == Value.ValueType.String)) ||
                                 (parsedVal.Type == Value.ValueType.Array && parsedVal.Array != null)))
                            {
                                if (paramValues == null)
                                {
                                    paramValues = new Dictionary<IParameterSymbol, Value>(SymbolEqualityComparer.Default);
                                }

                                paramValues[targetParam] = parsedVal;
                            }
                        }
                    }

                    return (paramValues, tableBindings);
                }

                private static ExpressionSyntax GetReceiverExpression(InvocationExpressionSyntax invocation)
                {
                    if (invocation?.Expression is MemberAccessExpressionSyntax memberAccess)
                    {
                        return memberAccess.Expression;
                    }

                    if (invocation?.Expression is MemberBindingExpressionSyntax && invocation.Parent is ConditionalAccessExpressionSyntax condAccess)
                    {
                        return condAccess.Expression;
                    }

                    return null;
                }

                private static bool IsInsideNestedLocalFunction(SyntaxNode node, SyntaxNode bodyRoot)
                {
                    SyntaxNode current = node.Parent;
                    while (current != null && current != bodyRoot)
                    {
                        if (current is LocalFunctionStatementSyntax)
                        {
                            return true;
                        }

                        current = current.Parent;
                    }

                    return false;
                }

                private static bool IsCallConditional(SyntaxNode node, SyntaxNode bodyRoot)
                {
                    SyntaxNode child = node;
                    SyntaxNode current = node.Parent;

                    while (current != null && current != bodyRoot)
                    {
                        if (current is IfStatementSyntax ifStatement)
                        {
                            if (child != ifStatement.Condition)
                            {
                                return true;
                            }
                        }
                        else if (current is ElseClauseSyntax)
                        {
                            return true;
                        }
                        else if (current is SwitchStatementSyntax switchStatement)
                        {
                            if (child != switchStatement.Expression)
                            {
                                return true;
                            }
                        }
                        else if (current is SwitchExpressionSyntax switchExpression)
                        {
                            if (child != switchExpression.GoverningExpression)
                            {
                                return true;
                            }
                        }
                        else if (current is ConditionalExpressionSyntax conditionalExpression)
                        {
                            if (child != conditionalExpression.Condition)
                            {
                                return true;
                            }
                        }
                        else if (current is ConditionalAccessExpressionSyntax conditionalAccess)
                        {
                            if (child != conditionalAccess.Expression)
                            {
                                return true;
                            }
                        }
                        else if (current is CatchClauseSyntax ||
                                 current is WhileStatementSyntax ||
                                 current is DoStatementSyntax ||
                                 current is ForStatementSyntax ||
                                 current is ForEachStatementSyntax ||
                                 current is AnonymousFunctionExpressionSyntax)
                        {
                            return true;
                        }
                        else if (current is BlockSyntax block && child is StatementSyntax statementInBlock)
                        {
                            if (HasEarlierConditionalExit(block, statementInBlock))
                            {
                                return true;
                            }
                        }

                        child = current;
                        current = current.Parent;
                    }

                    if (current == bodyRoot && bodyRoot is BlockSyntax rootBlock && child is StatementSyntax rootStatement)
                    {
                        if (HasEarlierConditionalExit(rootBlock, rootStatement))
                        {
                            return true;
                        }
                    }

                    return false;
                }

                private static bool HasEarlierConditionalExit(BlockSyntax block, StatementSyntax targetStatement)
                {
                    foreach (StatementSyntax statement in block.Statements)
                    {
                        if (statement == targetStatement || statement.SpanStart >= targetStatement.SpanStart)
                        {
                            break;
                        }

                        if (ContainsConditionalExit(statement))
                        {
                            return true;
                        }
                    }

                    return false;
                }

                private static bool ContainsConditionalExit(SyntaxNode statement)
                {
                    foreach (SyntaxNode node in DescendantNodesExcludingNestedFunctions(statement))
                    {
                        if (node is IfStatementSyntax || node is SwitchStatementSyntax)
                        {
                            foreach (SyntaxNode branchNode in DescendantNodesExcludingNestedFunctions(node))
                            {
                                if (branchNode is ReturnStatementSyntax || branchNode is ThrowStatementSyntax)
                                {
                                    return true;
                                }
                            }
                        }
                    }

                    return false;
                }

                private static IEnumerable<SyntaxNode> DescendantNodesExcludingNestedFunctions(SyntaxNode root)
                {
                    Stack<SyntaxNode> stack = new Stack<SyntaxNode>();
                    stack.Push(root);

                    while (stack.Count > 0)
                    {
                        SyntaxNode current = stack.Pop();
                        yield return current;

                        foreach (SyntaxNode child in current.ChildNodes())
                        {
                            if (child is AnonymousFunctionExpressionSyntax || child is LocalFunctionStatementSyntax)
                            {
                                continue;
                            }

                            stack.Push(child);
                        }
                    }
                }
            }
        }
    }
}