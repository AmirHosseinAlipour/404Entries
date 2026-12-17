using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Coordinates a flexible pool of special Easter Egg clue characters grouped by <see cref="chainId"/>.
/// Works both automatically (via static chain registration) and optionally as a scene component for
/// shared defaults, explicit character lists, events, and runtime debugging.
/// </summary>
[DefaultExecutionOrder(-600)]
public class SecretHintChainManager : MonoBehaviour
{
    public const string DefaultChainId = "EasterEgg";
    public const string FallbackHintFormat = "راستی نفر بعدی را می‌تونی در {location} پیدا کنی.";
    public const string FallbackEnglishHintFormat = "By the way, you can find the next character at {location}.";
    public const string FallbackAllVisitedText = "همه کاراکترهای راهنما را پیدا کردی!";
    public const string FallbackEnglishAllVisitedText = "You have found every clue character!";

    private sealed class ChainState
    {
        public readonly List<SecretHintCharacter> Characters = new List<SecretHintCharacter>();
        public readonly HashSet<SecretHintCharacter> Visited = new HashSet<SecretHintCharacter>();

        public void PruneNulls()
        {
            Characters.RemoveAll(c => c == null);
            Visited.RemoveWhere(c => c == null);
        }
    }

    private static readonly Dictionary<string, ChainState> Chains =
        new Dictionary<string, ChainState>(StringComparer.Ordinal);

    private static readonly Dictionary<string, SecretHintChainManager> ManagersByChain =
        new Dictionary<string, SecretHintChainManager>(StringComparer.Ordinal);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        Chains.Clear();
        ManagersByChain.Clear();
        OnAnyCharacterVisited = null;
        OnAnyChainCompleted = null;
    }

    public static event Action<SecretHintCharacter> OnAnyCharacterVisited;
    public static event Action<string> OnAnyChainCompleted;

    [Header("Chain Configuration")]
    [Tooltip("Characters with the same Chain ID form one independent clue network.")]
    public string chainId = DefaultChainId;

    [Tooltip("Optional explicit list. Even if left empty, all SecretHintCharacter components with matching Chain ID auto-register.")]
    public List<SecretHintCharacter> characters = new List<SecretHintCharacter>();

    [Header("Shared Default Texts (Used when character fields are empty)")]
    [TextArea(2, 4)]
    public string defaultHintFormat = FallbackHintFormat;

    [TextArea(2, 4)]
    public string defaultEnglishHintFormat = FallbackEnglishHintFormat;

    [TextArea(2, 4)]
    public string defaultAllVisitedText = FallbackAllVisitedText;

    [TextArea(2, 4)]
    public string defaultEnglishAllVisitedText = FallbackEnglishAllVisitedText;

    [Header("Events (Optional)")]
    public UnityEvent<SecretHintCharacter> onCharacterVisited;
    public UnityEvent onAllCharactersVisited;

    [Header("Runtime Status")]
    [SerializeField] private int registeredCount;
    [SerializeField] private int visitedCount;

    public string NormalizedChainId => NormalizeChainId(chainId);

    private void Awake()
    {
        string id = NormalizedChainId;
        ManagersByChain[id] = this;

        if (characters != null)
        {
            for (int i = 0; i < characters.Count; i++)
            {
                if (characters[i] != null)
                {
                    if (string.IsNullOrWhiteSpace(characters[i].chainId))
                    {
                        characters[i].chainId = id;
                    }
                    Register(characters[i]);
                }
            }
        }

        RefreshDebugCounters();
    }

    private void OnDestroy()
    {
        string id = NormalizedChainId;
        if (ManagersByChain.TryGetValue(id, out var current) && current == this)
        {
            ManagersByChain.Remove(id);
        }
    }

    public static string NormalizeChainId(string rawChainId)
    {
        return string.IsNullOrWhiteSpace(rawChainId) ? DefaultChainId : rawChainId.Trim();
    }

    public static SecretHintChainManager GetManager(string chainId)
    {
        string id = NormalizeChainId(chainId);
        return ManagersByChain.TryGetValue(id, out var manager) ? manager : null;
    }

    public static void Register(SecretHintCharacter character)
    {
        if (character == null) return;

        string id = NormalizeChainId(character.chainId);
        ChainState state = GetOrCreateChain(id);
        state.PruneNulls();

        if (!state.Characters.Contains(character))
        {
            state.Characters.Add(character);
        }

        if (character.startAsVisited)
        {
            state.Visited.Add(character);
        }

        GetManager(id)?.RefreshDebugCounters();
    }

    public static void Unregister(SecretHintCharacter character)
    {
        if (character == null) return;

        string id = NormalizeChainId(character.chainId);
        if (!Chains.TryGetValue(id, out ChainState state)) return;

        state.Characters.Remove(character);
        state.Visited.Remove(character);
        state.PruneNulls();

        if (state.Characters.Count == 0 && state.Visited.Count == 0)
        {
            Chains.Remove(id);
        }

        GetManager(id)?.RefreshDebugCounters();
    }

    public static bool IsVisited(SecretHintCharacter character)
    {
        if (character == null) return false;

        string id = NormalizeChainId(character.chainId);
        return Chains.TryGetValue(id, out ChainState state) && state.Visited.Contains(character);
    }

    public static void MarkVisited(SecretHintCharacter character)
    {
        if (character == null) return;

        string id = NormalizeChainId(character.chainId);
        ChainState state = GetOrCreateChain(id);
        state.PruneNulls();

        if (!state.Characters.Contains(character))
        {
            state.Characters.Add(character);
        }

        bool newlyVisited = state.Visited.Add(character);
        SecretHintChainManager manager = GetManager(id);
        manager?.RefreshDebugCounters();

        if (!newlyVisited) return;

        manager?.onCharacterVisited?.Invoke(character);
        OnAnyCharacterVisited?.Invoke(character);

        if (AreAllCharactersVisited(id, activeOnly: character.onlyIncludeActiveTargets))
        {
            manager?.onAllCharactersVisited?.Invoke();
            OnAnyChainCompleted?.Invoke(id);
        }
    }

    public static List<SecretHintCharacter> GetUnvisitedCharacters(
        string chainId,
        SecretHintCharacter exclude = null,
        bool activeOnly = true)
    {
        string id = NormalizeChainId(chainId);
        List<SecretHintCharacter> result = new List<SecretHintCharacter>();

        if (!Chains.TryGetValue(id, out ChainState state))
            return result;

        state.PruneNulls();
        for (int i = 0; i < state.Characters.Count; i++)
        {
            SecretHintCharacter candidate = state.Characters[i];
            if (candidate == null || candidate == exclude) continue;
            if (activeOnly && !candidate.gameObject.activeInHierarchy) continue;
            if (state.Visited.Contains(candidate)) continue;

            result.Add(candidate);
        }

        return result;
    }

    public static bool AreAllCharactersVisited(string chainId, bool activeOnly = true)
    {
        string id = NormalizeChainId(chainId);
        if (!Chains.TryGetValue(id, out ChainState state))
            return false;

        state.PruneNulls();
        int trackedCount = 0;
        for (int i = 0; i < state.Characters.Count; i++)
        {
            SecretHintCharacter c = state.Characters[i];
            if (c == null) continue;
            if (activeOnly && !c.gameObject.activeInHierarchy) continue;

            trackedCount++;
            if (!state.Visited.Contains(c))
                return false;
        }

        return trackedCount > 0;
    }

    /// <summary>
    /// Resolves which unvisited character <paramref name="currentCharacter"/> should point to.
    /// Keeps the previously selected target while it remains unvisited (if locked), or randomly picks
    /// a still-unvisited character from the chain.
    /// </summary>
    public static SecretHintCharacter ResolveNextTarget(
        SecretHintCharacter currentCharacter,
        SecretHintCharacter previousTarget,
        bool lockOnceChosen,
        bool retargetIfTargetVisited,
        bool activeOnly)
    {
        if (currentCharacter == null) return null;

        string id = NormalizeChainId(currentCharacter.chainId);
        if (lockOnceChosen && previousTarget != null && previousTarget != currentCharacter)
        {
            bool targetInSameChain = NormalizeChainId(previousTarget.chainId) == id;
            bool targetActive = !activeOnly || previousTarget.gameObject.activeInHierarchy;

            if (targetInSameChain && targetActive && (!retargetIfTargetVisited || !IsVisited(previousTarget)))
            {
                return previousTarget;
            }
        }

        List<SecretHintCharacter> candidates = GetUnvisitedCharacters(id, currentCharacter, activeOnly);
        if (candidates.Count == 0)
            return null;

        int randomIndex = UnityEngine.Random.Range(0, candidates.Count);
        return candidates[randomIndex];
    }

    /// <summary>
    /// Resets visited state and assigned hints for every character in this chain.
    /// </summary>
    [ContextMenu("Reset Chain Progress")]
    public void ResetProgress()
    {
        ResetChain(NormalizedChainId);
    }

    public static void ResetChain(string chainId)
    {
        string id = NormalizeChainId(chainId);
        if (!Chains.TryGetValue(id, out ChainState state)) return;

        state.PruneNulls();
        state.Visited.Clear();

        for (int i = 0; i < state.Characters.Count; i++)
        {
            SecretHintCharacter c = state.Characters[i];
            if (c == null) continue;

            c.ResetRuntimeState();
            if (c.startAsVisited)
            {
                state.Visited.Add(c);
            }
        }

        GetManager(id)?.RefreshDebugCounters();
    }

    public int GetRegisteredCount(bool activeOnly = false)
    {
        string id = NormalizedChainId;
        if (!Chains.TryGetValue(id, out ChainState state)) return 0;

        state.PruneNulls();
        if (!activeOnly) return state.Characters.Count;

        int count = 0;
        for (int i = 0; i < state.Characters.Count; i++)
        {
            if (state.Characters[i] != null && state.Characters[i].gameObject.activeInHierarchy)
                count++;
        }
        return count;
    }

    public int GetVisitedCount()
    {
        string id = NormalizedChainId;
        if (!Chains.TryGetValue(id, out ChainState state)) return 0;

        state.PruneNulls();
        return state.Visited.Count;
    }

    private void RefreshDebugCounters()
    {
        registeredCount = GetRegisteredCount();
        visitedCount = GetVisitedCount();
    }

    private static ChainState GetOrCreateChain(string normalizedChainId)
    {
        if (!Chains.TryGetValue(normalizedChainId, out ChainState state))
        {
            state = new ChainState();
            Chains[normalizedChainId] = state;
        }
        return state;
    }
}
