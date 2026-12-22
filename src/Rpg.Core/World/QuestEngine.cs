using Rpg.Core.Common;

namespace Rpg.Core.World;

/// <summary>
/// Server-authoritative, deterministic Quest state machine backed by JSON QuestDefinitions and shared StoryFlags.
/// Evaluates NPC UnlockCondition expressions, quest markers (!/?), tracked HUD text, and save snapshots.
/// </summary>
public sealed class QuestEngine
{
    private readonly IReadOnlyDictionary<string, QuestDefinition> _catalog;
    private readonly HashSet<string> _storyFlags;

    public Dictionary<string, QuestProgressState> States { get; } = new(StringComparer.Ordinal);
    public IReadOnlyDictionary<string, QuestDefinition> Catalog => _catalog;
    public HashSet<string> StoryFlags => _storyFlags;

    public QuestEngine(
        IReadOnlyDictionary<string, QuestDefinition> catalog,
        HashSet<string>? sharedStoryFlags = null)
    {
        _catalog = catalog;
        _storyFlags = sharedStoryFlags ?? new HashSet<string>(StringComparer.Ordinal);
    }

    public void InitializeAndEvaluateAutoAccepts(int playerLevel)
    {
        foreach (var q in _catalog.Values.OrderBy(x => x.Id, StringComparer.Ordinal))
        {
            if (!States.TryGetValue(q.Id, out var state))
            {
                state = new QuestProgressState { QuestId = q.Id, Status = QuestStatus.Locked };
                States[q.Id] = state;
            }
            if (state.Status == QuestStatus.Locked && ArePrerequisitesMet(q, playerLevel))
            {
                state.Status = q.AutoAccept ? QuestStatus.Active : QuestStatus.Available;
            }
        }
    }

    public bool AcceptQuest(string questId, int playerLevel)
    {
        if (!_catalog.TryGetValue(questId, out var def)) return false;
        InitializeAndEvaluateAutoAccepts(playerLevel);
        var state = States[questId];
        if (state.Status != QuestStatus.Available) return false;
        state.Status = QuestStatus.Active;
        state.CurrentStepIndex = 0;
        return true;
    }

    public QuestRewardGrant? TurnInQuest(string questId, string? npcId, int playerLevel = 1)
    {
        if (!_catalog.TryGetValue(questId, out var def)) return null;
        if (!States.TryGetValue(questId, out var state) || state.Status != QuestStatus.ReadyToTurnIn)
            return null;
        if (!string.IsNullOrEmpty(def.TurnInNpcId) && !string.IsNullOrEmpty(npcId) &&
            !string.Equals(def.TurnInNpcId, npcId, StringComparison.OrdinalIgnoreCase))
            return null;

        state.Status = QuestStatus.Completed;
        if (def.Rewards.SetFlags != null)
        {
            foreach (string flag in def.Rewards.SetFlags)
            {
                if (!string.IsNullOrWhiteSpace(flag)) _storyFlags.Add(flag);
            }
        }
        InitializeAndEvaluateAutoAccepts(playerLevel);
        return new QuestRewardGrant(def.Id, Loc.Key(def.TitleKey), def.Rewards);
    }

    public List<QuestRewardGrant> RecordProgress(
        QuestObjectiveKind kind,
        string refId,
        int delta = 1,
        IReadOnlyList<string>? tags = null,
        int playerLevel = 1)
    {
        var autoCompleted = new List<QuestRewardGrant>();
        if (delta <= 0) return autoCompleted;

        foreach (var def in _catalog.Values.OrderBy(x => x.Id, StringComparer.Ordinal))
        {
            if (!States.TryGetValue(def.Id, out var state) || state.Status != QuestStatus.Active)
                continue;
            if (def.Steps.Count == 0 || state.CurrentStepIndex >= def.Steps.Count)
                continue;

            var step = def.Steps[state.CurrentStepIndex];
            bool changed = false;

            foreach (var obj in step.Objectives)
            {
                if (!ObjectiveMatches(obj, kind, refId, tags)) continue;
                int prev = state.ObjectiveCounts.GetValueOrDefault(obj.Id, 0);
                if (prev >= obj.RequiredCount) continue;
                int next = Math.Min(obj.RequiredCount, prev + delta);
                state.ObjectiveCounts[obj.Id] = next;
                changed = true;
                if (next >= obj.RequiredCount && obj.OnCompleteFlags != null)
                {
                    foreach (string flag in obj.OnCompleteFlags)
                    {
                        if (!string.IsNullOrWhiteSpace(flag)) _storyFlags.Add(flag);
                    }
                }
            }

            if (!changed) continue;

            // Advance through completed steps (supports multi-step quests)
            while (state.CurrentStepIndex < def.Steps.Count && IsStepComplete(def.Steps[state.CurrentStepIndex], state))
            {
                state.CurrentStepIndex++;
            }

            if (state.CurrentStepIndex >= def.Steps.Count)
            {
                if (string.IsNullOrEmpty(def.TurnInNpcId))
                {
                    state.Status = QuestStatus.Completed;
                    if (def.Rewards.SetFlags != null)
                    {
                        foreach (string flag in def.Rewards.SetFlags)
                            if (!string.IsNullOrWhiteSpace(flag)) _storyFlags.Add(flag);
                    }
                    autoCompleted.Add(new QuestRewardGrant(def.Id, Loc.Key(def.TitleKey), def.Rewards));
                }
                else
                {
                    state.Status = QuestStatus.ReadyToTurnIn;
                }
            }
        }

        if (autoCompleted.Count > 0)
            InitializeAndEvaluateAutoAccepts(playerLevel);
        return autoCompleted;
    }

    public bool EvaluateCondition(string? expr)
    {
        if (string.IsNullOrWhiteSpace(expr)) return true;
        string trimmed = expr.Trim();
        if (trimmed.StartsWith("!flag:", StringComparison.OrdinalIgnoreCase))
            return !_storyFlags.Contains(trimmed[6..].Trim());
        if (trimmed.StartsWith("flag:", StringComparison.OrdinalIgnoreCase))
            return _storyFlags.Contains(trimmed[5..].Trim());
        if (trimmed.StartsWith("quest:", StringComparison.OrdinalIgnoreCase))
        {
            string body = trimmed[6..];
            int eq = body.IndexOf("==", StringComparison.Ordinal);
            if (eq <= 0) return false;
            string qId = body[..eq].Trim();
            string expected = body[(eq + 2)..].Trim();
            return States.TryGetValue(qId, out var st) &&
                   string.Equals(st.Status.ToString(), expected, StringComparison.OrdinalIgnoreCase);
        }
        return true;
    }

    public string? GetNpcMarker(string npcId)
    {
        bool hasTurnIn = false;
        bool hasAvailable = false;
        bool hasTalk = false;

        foreach (var def in _catalog.Values)
        {
            if (!States.TryGetValue(def.Id, out var st)) continue;
            if (st.Status == QuestStatus.ReadyToTurnIn &&
                string.Equals(def.TurnInNpcId, npcId, StringComparison.OrdinalIgnoreCase))
                hasTurnIn = true;
            else if (st.Status == QuestStatus.Available &&
                     string.Equals(def.GiverNpcId, npcId, StringComparison.OrdinalIgnoreCase))
                hasAvailable = true;
            else if (st.Status == QuestStatus.Active && st.CurrentStepIndex < def.Steps.Count)
            {
                if (def.Steps[st.CurrentStepIndex].Objectives.Any(o =>
                        o.Kind == QuestObjectiveKind.TalkNpc &&
                        string.Equals(o.RefId, npcId, StringComparison.OrdinalIgnoreCase) &&
                        st.ObjectiveCounts.GetValueOrDefault(o.Id, 0) < o.RequiredCount))
                    hasTalk = true;
            }
        }

        if (hasTurnIn) return "TurnIn";
        if (hasAvailable) return "Available";
        if (hasTalk) return "TalkObjective";
        return null;
    }

    public IReadOnlyList<QuestDefinition> GetQuestsForNpc(string npcId)
    {
        var list = new List<QuestDefinition>();
        foreach (var def in _catalog.Values.OrderBy(x => x.Id, StringComparer.Ordinal))
        {
            if (!States.TryGetValue(def.Id, out var st)) continue;
            if ((st.Status == QuestStatus.Available && string.Equals(def.GiverNpcId, npcId, StringComparison.OrdinalIgnoreCase)) ||
                (st.Status == QuestStatus.ReadyToTurnIn && string.Equals(def.TurnInNpcId, npcId, StringComparison.OrdinalIgnoreCase)))
            {
                list.Add(def);
            }
        }
        return list;
    }

    public string GetTrackedObjectiveText(string currentAreaId)
    {
        QuestDefinition? tracked = null;
        QuestProgressState? trackedState = null;

        // Priority: ReadyToTurnIn > Active matching current area > Active Main > first Active > first Available
        foreach (var def in _catalog.Values.OrderBy(q => q.Category == QuestCategory.Main ? 0 : 1).ThenBy(q => q.Id, StringComparer.Ordinal))
        {
            if (!States.TryGetValue(def.Id, out var st)) continue;
            if (st.Status == QuestStatus.ReadyToTurnIn)
            {
                tracked = def;
                trackedState = st;
                break;
            }
            if (st.Status == QuestStatus.Active)
            {
                bool matchesArea = st.CurrentStepIndex < def.Steps.Count &&
                    string.Equals(def.Steps[st.CurrentStepIndex].TargetAreaId, currentAreaId, StringComparison.OrdinalIgnoreCase);
                if (tracked == null || matchesArea)
                {
                    tracked = def;
                    trackedState = st;
                    if (matchesArea) break;
                }
            }
        }

        if (tracked == null || trackedState == null)
            return $"EXPLORE: {currentAreaId}\n• All current objectives complete. Check Resonance Sites or Hearthfall NPCs.";

        string title = Loc.Key(tracked.TitleKey);
        if (trackedState.Status == QuestStatus.ReadyToTurnIn)
        {
            string turnIn = string.IsNullOrEmpty(tracked.TurnInNpcId) ? "Complete" : tracked.TurnInNpcId;
            return $"{title}\n• [Ready] Return to {turnIn} to claim rewards";
        }

        var lines = new List<string> { title };
        if (trackedState.CurrentStepIndex < tracked.Steps.Count)
        {
            var step = tracked.Steps[trackedState.CurrentStepIndex];
            foreach (var obj in step.Objectives)
            {
                int cur = trackedState.ObjectiveCounts.GetValueOrDefault(obj.Id, 0);
                string status = cur >= obj.RequiredCount ? "[Done]" : obj.Optional ? "[Optional]" : "[Active]";
                string desc = !string.IsNullOrEmpty(obj.DescriptionKey) ? Loc.Key(obj.DescriptionKey) : $"{obj.Kind}: {obj.RefId}";
                lines.Add($"• {status} {desc} ({cur}/{obj.RequiredCount})");
            }
        }
        return string.Join("\n", lines);
    }

    public List<(string QuestId, string Status, int StepIndex, Dictionary<string, int> Counts)> CaptureRaw()
        => States.Values
            .OrderBy(s => s.QuestId, StringComparer.Ordinal)
            .Select(s => (s.QuestId, s.Status.ToString(), s.CurrentStepIndex, new Dictionary<string, int>(s.ObjectiveCounts, StringComparer.Ordinal)))
            .ToList();

    public void RestoreRaw(
        IEnumerable<string>? flags,
        IEnumerable<(string QuestId, string Status, int StepIndex, Dictionary<string, int> Counts)>? savedStates,
        int playerLevel)
    {
        if (flags != null)
        {
            foreach (string f in flags)
                if (!string.IsNullOrWhiteSpace(f)) _storyFlags.Add(f);
        }
        if (savedStates != null)
        {
            foreach (var s in savedStates)
            {
                if (!_catalog.ContainsKey(s.QuestId)) continue;
                if (!Enum.TryParse<QuestStatus>(s.Status, ignoreCase: true, out var st))
                    st = QuestStatus.Locked;
                var entry = new QuestProgressState
                {
                    QuestId = s.QuestId,
                    Status = st,
                    CurrentStepIndex = Math.Max(0, s.StepIndex)
                };
                if (s.Counts != null)
                {
                    foreach (var kv in s.Counts)
                        entry.ObjectiveCounts[kv.Key] = Math.Max(0, kv.Value);
                }
                States[s.QuestId] = entry;
            }
        }
        InitializeAndEvaluateAutoAccepts(playerLevel);
    }

    private bool ArePrerequisitesMet(QuestDefinition q, int playerLevel)
    {
        if (playerLevel < q.MinLevel) return false;
        foreach (string reqQuest in q.PrerequisiteQuestIds)
        {
            if (!States.TryGetValue(reqQuest, out var reqState) || reqState.Status != QuestStatus.Completed)
                return false;
        }
        foreach (string reqFlag in q.RequiredFlags)
        {
            if (!_storyFlags.Contains(reqFlag)) return false;
        }
        return true;
    }

    private static bool IsStepComplete(QuestStepDef step, QuestProgressState state)
    {
        foreach (var obj in step.Objectives)
        {
            if (obj.Optional) continue;
            if (state.ObjectiveCounts.GetValueOrDefault(obj.Id, 0) < obj.RequiredCount)
                return false;
        }
        return true;
    }

    private static bool ObjectiveMatches(QuestObjectiveDef obj, QuestObjectiveKind kind, string refId, IReadOnlyList<string>? tags)
    {
        if (obj.Kind != kind) return false;
        if (obj.RefId.Equals("ANY", StringComparison.OrdinalIgnoreCase)) return true;
        if (kind == QuestObjectiveKind.KillByTag)
            return tags != null && tags.Contains(obj.RefId, StringComparer.OrdinalIgnoreCase);
        return string.Equals(obj.RefId, refId, StringComparison.OrdinalIgnoreCase);
    }
}
