using System;

namespace SolitaireSummit.Core
{
    public enum LevelMapNodeState
    {
        Locked,
        Current,
        Completed
    }

    public static class LevelMapNodeProgress
    {
        public const float NodeWorldSize = 1.18f;
        public const string CurrentResource = "Solivere/ui/level_map/nodes/level_node_current";
        public const string CompletedResource = "Solivere/ui/level_map/nodes/level_node_completed";
        public const string LockedResource = "Solivere/ui/level_map/nodes/level_node_locked";

        public static LevelMapNodeState GetState(int levelId, int highestUnlockedLevelId)
        {
            if (levelId > highestUnlockedLevelId)
            {
                return LevelMapNodeState.Locked;
            }

            if (levelId < highestUnlockedLevelId)
            {
                return LevelMapNodeState.Completed;
            }

            return LevelMapNodeState.Current;
        }

        public static string GetResource(LevelMapNodeState state)
        {
            switch (state)
            {
                case LevelMapNodeState.Completed:
                    return CompletedResource;
                case LevelMapNodeState.Locked:
                    return LockedResource;
                default:
                    return CurrentResource;
            }
        }

        public static bool ShowsLevelNumber(LevelMapNodeState state)
        {
            return state != LevelMapNodeState.Locked;
        }

        public static bool IsPlayable(LevelMapNodeState state)
        {
            return state == LevelMapNodeState.Current;
        }

        public static float ContainedScale(float spriteWidth, float spriteHeight, float worldSize)
        {
            var max = Math.Max(Math.Max(spriteWidth, spriteHeight), 0.001f);
            return worldSize / max;
        }
    }
}
