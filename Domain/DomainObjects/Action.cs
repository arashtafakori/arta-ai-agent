using System;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class Action
    {
        public string Id { get; }
        public string Title { get; private set; }
        public string? Description { get; private set; }
        public string ActionType { get; private set; }
        public int MaxAttemptsPerCycle { get; private set; }
        public bool ContinueOnSuccess { get; private set; }
        public bool IsInfinite { get; private set; }
        public int TargetCycleCount { get; private set; }
        public string Profile { get; private set; }
        public string? Parameters { get; private set; } // JSON string

        public Action(
            string id, 
            string title, 
            string? description, 
            string actionType, 
            int maxAttemptsPerCycle, 
            bool continueOnSuccess, 
            bool isInfinite, 
            int targetCycleCount, 
            string profile, 
            string? parameters)
        {
            Id = id;
            Title = title;
            Description = description;
            ActionType = actionType;
            MaxAttemptsPerCycle = maxAttemptsPerCycle;
            ContinueOnSuccess = continueOnSuccess;
            IsInfinite = isInfinite;
            TargetCycleCount = targetCycleCount;
            Profile = profile;
            Parameters = parameters;
        }

        public static Action Create(
            string title, 
            string? description, 
            string actionType, 
            int maxAttemptsPerCycle, 
            bool continueOnSuccess, 
            bool isInfinite, 
            int targetCycleCount, 
            string profile, 
            string? parameters)
        {
            return new Action(
                id: NanoId.NewNanoId(),
                title: title,
                description: description,
                actionType: actionType,
                maxAttemptsPerCycle: maxAttemptsPerCycle,
                continueOnSuccess: continueOnSuccess,
                isInfinite: isInfinite,
                targetCycleCount: targetCycleCount,
                profile: profile,
                parameters: parameters
            );
        }
    }
}

