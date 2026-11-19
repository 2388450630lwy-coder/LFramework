using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Game.Tools
{
    internal static class ValidateBasicTables
    {
        public static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("用法：dotnet run --file ValidateBasicTables.cs -- <JSON输出目录>");
                return 2;
            }

            var items = ReadTable(args[0], "tbitem");
            var rewards = ReadTable(args[0], "tbreward");
            var tasks = ReadTable(args[0], "tbtask");
            var objectives = ReadTable(args[0], "tbtaskobjective");
            var activities = ReadTable(args[0], "tbactivity");
            var bindings = ReadTable(args[0], "tbactivitytask");
            var errors = new List<string>();
            CheckRewards(rewards, errors);
            CheckPlayerData(args[0], items, rewards, errors);
            CheckSegments(tasks, "Task", "TaskType", new[] { 1, 2, 3, 4, 5 }, errors);
            CheckSegments(objectives, "TaskObjective", "ObjectiveType", new[] { 1, 2, 3, 4 }, errors);
            CheckSegments(activities, "Activity", null, new[] { 1 }, errors);
            CheckSegments(bindings, "ActivityTask", null, new[] { 1 }, errors);
            CheckSegments(rewards, "Reward", null, new[] { 1 }, errors);
            CheckObjectives(items, tasks, objectives, errors);
            CheckTaskCycles(tasks, errors);
            CheckActivities(activities, bindings, errors);
            foreach (string error in errors)
                Console.Error.WriteLine(error);

            if (errors.Count > 0)
                return 1;

            Console.WriteLine($"基础配表校验通过：物品 {items.Count}，奖励 {rewards.Count}，任务 {tasks.Count}，"
                + $"目标 {objectives.Count}，活动 {activities.Count}，绑定 {bindings.Count}。");
            return 0;
        }

        private static Dictionary<int, JsonElement> ReadTable(string directory, string name)
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, name + ".json")));
            return document.RootElement.EnumerateArray().ToDictionary(row => row.GetProperty("Id").GetInt32(),
                row => row.Clone());
        }

        private static void CheckSegments(Dictionary<int, JsonElement> rows, string table, string? typeField,
            int[] segments, List<string> errors)
        {
            foreach (var (id, row) in rows)
            {
                int type = typeField == null ? 1 : row.GetProperty(typeField).GetInt32();
                if (type < 1 || type > segments.Length || id % 1000 == 0 || id / 1000 != segments[type - 1])
                    errors.Add($"{table}.xlsx Id={id}：类型与 ID 分段不匹配。");
            }
        }

        private static void CheckPlayerData(string directory, Dictionary<int, JsonElement> items,
            Dictionary<int, JsonElement> rewards, List<string> errors)
        {
            var avatars = ReadTable(directory, "tbavatar");
            var frames = ReadTable(directory, "tbavatarframe");
            CheckSegments(avatars, "Avatar", null, new[] { 1 }, errors);
            CheckSegments(frames, "AvatarFrame", null, new[] { 1 }, errors);
            CheckSegments(items, "Item", "ItemType", new[] { 1, 3, 4, 5, 2, 2 }, errors);
            foreach (var (id, item) in items)
            {
                int type = item.GetProperty("ItemType").GetInt32();
                int relationId = item.GetProperty("RelationId").GetInt32();
                bool isValid = type switch
                {
                    5 => avatars.ContainsKey(relationId),
                    6 => frames.ContainsKey(relationId),
                    _ => relationId == 0,
                };
                if (!isValid)
                    errors.Add($"Item.xlsx Id={id}：外观引用或类型不匹配。");
                if (type is not (5 or 6) && item.GetProperty("DurationSeconds").GetInt32() != 0)
                    errors.Add($"Item.xlsx Id={id}：只有头像和头像框可以配置有效期。");
            }

            using JsonDocument global = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "tbglobaldata.json")));
            var values = new Dictionary<string, int>();
            string[] keys = { "DefaultPlayerRewardId", "DefaultPlayerAvatarId", "DefaultPlayerAvatarFrameId",
                "CoinItemId", "DiamondItemId" };
            foreach (string key in keys)
            {
                JsonElement row = global.RootElement.EnumerateArray().FirstOrDefault(row =>
                    row.GetProperty("Key").GetString() == key);
                if (row.ValueKind == JsonValueKind.Undefined || row.GetProperty("Type").GetString() != "int"
                    || !int.TryParse(row.GetProperty("Value").GetString(), out int value))
                    errors.Add($"GlobalData.xlsx Key={key}：必须配置有效 int 值。");
                else
                    values.Add(key, value);
            }
            if (values.Count != keys.Length)
                return;

            foreach (string key in new[] { "CoinItemId", "DiamondItemId" })
            {
                if (!items.TryGetValue(values[key], out JsonElement item) || item.GetProperty("ItemType").GetInt32() != 1)
                    errors.Add($"GlobalData.xlsx Key={key}：必须引用货币物品。");
            }
            if (values["CoinItemId"] == values["DiamondItemId"])
                errors.Add("GlobalData.xlsx：金币与钻石必须使用不同物品。");
            if (!rewards.TryGetValue(values["DefaultPlayerRewardId"], out JsonElement reward))
            {
                errors.Add("GlobalData.xlsx Key=DefaultPlayerRewardId：奖励组不存在。");
                return;
            }
            var rewardItems = reward.GetProperty("Items").EnumerateArray().ToArray();
            foreach (var definition in new[] { ("DefaultPlayerAvatarId", 5, avatars),
                ("DefaultPlayerAvatarFrameId", 6, frames) })
            {
                int id = values[definition.Item1];
                bool hasOwnedAppearance = definition.Item3.ContainsKey(id) && rewardItems.Any(entry =>
                    entry.GetProperty("Count").GetInt64() == 1
                    && items.TryGetValue(entry.GetProperty("ItemId").GetInt32(), out JsonElement item)
                    && item.GetProperty("ItemType").GetInt32() == definition.Item2
                    && item.GetProperty("RelationId").GetInt32() == id
                    && item.GetProperty("DurationSeconds").GetInt32() == 0);
                if (!hasOwnedAppearance)
                    errors.Add($"GlobalData.xlsx Key={definition.Item1}：默认奖励必须包含对应的永久外观物品且数量为1。");
            }
            foreach (string key in new[] { "CoinItemId", "DiamondItemId" })
            {
                if (!rewardItems.Any(entry => entry.GetProperty("ItemId").GetInt32() == values[key]
                    && entry.GetProperty("Count").GetInt64() > 0))
                    errors.Add($"Reward.xlsx：默认奖励必须包含 {key} 货币。");
            }
        }

        private static void CheckRewards(Dictionary<int, JsonElement> rewards, List<string> errors)
        {
            foreach (var (id, reward) in rewards)
            {
                if (reward.GetProperty("Items").GetArrayLength() == 0)
                    errors.Add($"Reward.xlsx Id={id}：奖励列表不能为空。");
            }
        }

        private static void CheckObjectives(Dictionary<int, JsonElement> items, Dictionary<int, JsonElement> tasks,
            Dictionary<int, JsonElement> objectives, List<string> errors)
        {
            var tasksWithObjectives = new HashSet<int>();
            foreach (var (id, objective) in objectives)
            {
                int taskId = objective.GetProperty("TaskId").GetInt32();
                int targetId = objective.GetProperty("TargetId").GetInt32();
                var type = (ObjectiveType)objective.GetProperty("ObjectiveType").GetInt32();
                tasksWithObjectives.Add(taskId);
                bool isValid = type switch
                {
                    ObjectiveType.Login => targetId == 0,
                    ObjectiveType.GainItem or ObjectiveType.ConsumeItem => items.ContainsKey(targetId),
                    ObjectiveType.CompleteTask => tasks.ContainsKey(targetId) && targetId != taskId,
                    _ => false,
                };
                if (!isValid)
                    errors.Add($"TaskObjective.xlsx Id={id}：目标类型 {type} 与 TargetId={targetId} 不匹配。");
            }

            foreach (int taskId in tasks.Keys)
            {
                if (!tasksWithObjectives.Contains(taskId))
                    errors.Add($"Task.xlsx Id={taskId}：至少需要一个任务目标。");
            }
        }

        private static void CheckTaskCycles(Dictionary<int, JsonElement> tasks, List<string> errors)
        {
            var states = new Dictionary<int, VisitState>();
            foreach (int id in tasks.Keys)
                VisitTask(id, tasks, states, errors);
        }

        private static void VisitTask(int id, Dictionary<int, JsonElement> tasks,
            Dictionary<int, VisitState> states, List<string> errors)
        {
            if (states.TryGetValue(id, out VisitState state))
            {
                if (state == VisitState.Visiting)
                    errors.Add($"Task.xlsx Id={id}：前置任务存在循环依赖。");
                return;
            }

            states[id] = VisitState.Visiting;
            foreach (JsonElement prerequisite in tasks[id].GetProperty("PreTaskIds").EnumerateArray())
                VisitTask(prerequisite.GetInt32(), tasks, states, errors);

            states[id] = VisitState.Complete;
        }

        private static void CheckActivities(Dictionary<int, JsonElement> activities,
            Dictionary<int, JsonElement> bindings, List<string> errors)
        {
            foreach (var (id, activity) in activities)
            {
                if (activity.GetProperty("StartTime").GetInt64() >= activity.GetProperty("EndTime").GetInt64())
                    errors.Add($"Activity.xlsx Id={id}：结束时间必须晚于开始时间。");
            }

            var pairs = new HashSet<(int ActivityId, int TaskId)>();
            foreach (var (id, binding) in bindings)
            {
                int activityId = binding.GetProperty("ActivityId").GetInt32();
                int taskId = binding.GetProperty("TaskId").GetInt32();
                if (!pairs.Add((activityId, taskId)))
                    errors.Add($"ActivityTask.xlsx Id={id}：活动 {activityId} 重复绑定任务 {taskId}。");
            }
        }

        // 数值是 __enums__.xlsx 中目标类型的稳定配置协议。
        private enum ObjectiveType
        {
            Login = 1,
            GainItem = 2,
            ConsumeItem = 3,
            CompleteTask = 4,
        }

        private enum VisitState
        {
            Visiting,
            Complete,
        }
    }
}
