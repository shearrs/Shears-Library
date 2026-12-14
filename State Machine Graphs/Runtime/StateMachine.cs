using System;
using System.Collections.Generic;
using Shears.Logging;
using UnityEngine;

namespace Shears.StateMachineGraphs
{
    [DefaultExecutionOrder(-100)]
    public class StateMachine : ShearsBehaviour, IParameterProvider
    {
        [Header("State Machine")]
        [SerializeField]
        private bool useGraphData = true;

        [SerializeField]
        private StateMachineGraph graphData;

        [SerializeField]
        private bool pollTransitions = true;

        [SerializeField]
        private bool manualUpdate = false;

        [SerializeReference]
        private List<State> stateTree = new();

        [SerializeField]
        private Dictionary<SerializableType, StateInjectReference> injectedReferences = new();

#if UNITY_EDITOR
#pragma warning disable 0414
        [SerializeField]
        private bool runtimeInfoExpanded = false;

        [SerializeField]
        private bool referencesExpanded = false;

        [SerializeReference]
        private List<Parameter> parameterDisplay = new();

        [SerializeField]
        private List<LocalParameterProvider> externalParameters = new();
#pragma warning restore 0414
#endif

        private State defaultState;
        private readonly List<State> swapStateTree = new();
        private readonly Dictionary<Type, State> stateTypeCache = new();
        private readonly Dictionary<SMID, State> states = new();
        private readonly Dictionary<string, SMID> parameterNameCache = new();
        private readonly Dictionary<SMID, Parameter> parameters = new();
        private int stateSwapID = 0;

        public bool UseGraphData
        {
            get => useGraphData;
            set => useGraphData = value;
        }
        public bool PollTransitions
        {
            get => pollTransitions;
            set => pollTransitions = value;
        }
        public bool UseManualUpdate
        {
            get => manualUpdate;
            set => manualUpdate = value;
        }
        public IReadOnlyCollection<State> States => states.Values;
        public IReadOnlyCollection<Parameter> Parameters => parameters.Values;
        public string DataID => graphData.ID;

        public event Action<State> EnteredState;
        public event Action<State> ExitedState;

        private void Awake()
        {
            if (!useGraphData)
                return;
            else if (graphData == null)
            {
                LogWarning("No graph data assigned to the state machine.");
                return;
            }

            CompileGraph();
            InjectStateReferences();
        }

        private void OnValidate()
        {
            foreach (var state in states.Values)
                state.LogLevels = LogLevels;
        }

        private void OnDisable()
        {
            EnterState(null);
        }

        private void Start()
        {
            if (graphData == null)
                return;

            EnterState(defaultState);
        }

        private void Update()
        {
            if (manualUpdate)
                return;

            UpdateStates();
        }

        public void ManualUpdate() => UpdateStates();

        private void UpdateStates()
        {
            if (stateTree.Count == 0)
                return;

            if (pollTransitions)
                EvaluateState();

            UpdateState();
        }

        #region Graph Compilation
        private void CompileGraph()
        {
            var compiledData = graphData.GetData();

            foreach (var state in compiledData.StateIDs.Values)
                states.Add(state.ID, state);

            foreach (var state in states.Values)
            {
                var type = state.GetType();

                if (!stateTypeCache.ContainsKey(type))
                    stateTypeCache[type] = state;

                state.ParameterProvider ??= this;
            }

            defaultState = compiledData.DefaultState;

            foreach (var (parameterName, parameter) in compiledData.ParameterNames)
            {
                parameterNameCache.Add(parameterName, parameter.ID);
                parameters.Add(parameter.ID, parameter);
            }

#if UNITY_EDITOR
            parameterDisplay.AddRange(parameters.Values);
            externalParameters = compiledData.ParameterProviders;
#endif
        }

        private void InjectStateReferences()
        {
            foreach (var state in states.Values)
            {
                if (state is not IStateInjectable injectable)
                    continue;

                foreach (var reference in injectedReferences.Values)
                {
                    if (injectable.CanInjectType(reference.FieldType))
                        injectable.InjectType(reference.Value);
                }
            }
        }
        #endregion

        #region States
        /// <summary>
        /// Evaluates state transitions from the bottom to the top of the stack.
        /// </summary>
        private void EvaluateState()
        {
            foreach (var state in stateTree)
            {
                if (state.EvaluateTransitions(out var newState))
                {
                    EnterState(newState);
                    return;
                }
            }
        }

        /// <summary>
        /// Updates states from the bottom to the top of the stack.
        /// </summary>
        private void UpdateState()
        {
            int startID = stateSwapID;

            foreach (var state in stateTree)
            {
                state.Update();

                if (stateSwapID != startID)
                    break;
            }
        }

        public State EnterStateOfType<T>()
        {
            if (!stateTypeCache.TryGetValue(typeof(T), out var state))
            {
                LogError(
                    $"StateMachine on {gameObject.name} does not have state of type '{typeof(T).Name}'!"
                );
                return null;
            }

            EnterState(state);

            return state;
        }

        public void AddState(State state)
        {
            if (state == null)
            {
                LogError("State cannot be null!");
                return;
            }

            SMID id = SMID.Create();
            state.ID = id;
            states.Add(id, state);
            state.LogLevels = LogLevels;

            var type = state.GetType();

            if (!stateTypeCache.ContainsKey(type))
                stateTypeCache[type] = state;

            state.ParameterProvider ??= this;
        }

        public void AddStates(params State[] states)
        {
            if (states == null)
                return;

            foreach (var state in states)
                AddState(state);
        }

        public void EnterState(State newState)
        {
            if (newState != null)
                LogVerbose("Enter state: " + newState.Name);
            else
                LogVerbose("Enter null");

            swapStateTree.Clear();
            State currentState = newState;

            while (currentState != null)
            {
                swapStateTree.Add(currentState);
                currentState = currentState.ParentState;
            }

            swapStateTree.Reverse();
            stateSwapID++;

            if (stateSwapID > 255)
                stateSwapID = 0;

            ExitStateTree(swapStateTree);
            EnterStateTree(swapStateTree);
        }

        public bool IsInStateOfType<T>()
            where T : State
        {
            foreach (var state in stateTree)
            {
                if (state is T)
                    return true;
            }

            return false;
        }

        public bool IsInState(State state)
        {
            foreach (var currentState in stateTree)
            {
                if (state == currentState)
                    return true;
            }

            return false;
        }

        private void ExitStateTree(List<State> newStateTree)
        {
            if (stateTree.Count == 0)
                return;

            State currentState = stateTree[^1];

            while (currentState != null && !newStateTree.Contains(currentState))
            {
                currentState.Exit();
                stateTree.RemoveAt(stateTree.Count - 1);

                ExitedState?.Invoke(currentState);

                currentState = currentState.ParentState;
            }
        }

        private void EnterStateTree(List<State> newStateTree)
        {
            if (newStateTree.Count == 0)
                return;

            int currentID = stateSwapID;

            for (int i = 0; i < newStateTree.Count; i++)
            {
                State currentState = newStateTree[i];

                if (!stateTree.Contains(currentState))
                {
                    stateTree.Add(currentState);
                    currentState.Enter();

                    EnteredState?.Invoke(currentState);

                    if (i > 0)
                        newStateTree[i - 1].SetSubState(currentState);

                    if (stateSwapID != currentID)
                        return;
                }
            }

            State currentSubState = newStateTree[^1].DefaultSubState;

            while (currentSubState != null && !stateTree.Contains(currentSubState))
            {
                if (currentSubState.ID == null || !states.ContainsKey(currentSubState.ID))
                    LogWarning(
                        $"StateMachine does not contain state {currentSubState}, did you forget to add it?"
                    );

                stateTree.Add(currentSubState);
                currentSubState.Enter();

                currentSubState.ParentState.SetSubState(currentSubState);
                currentSubState = currentSubState.DefaultSubState;
            }
        }
        #endregion

        #region Parameters
        public SMID GetParameterID(string name)
        {
            if (parameterNameCache.TryGetValue(name, out var id))
                return id;
            else
            {
                LogError($"Could not find parameter with name '{name}'.");
                return SMID.Empty;
            }
        }

        public Parameter GetParameter(string name) => GetParameter(GetParameterID(name));

        public Parameter GetParameter(SMID id)
        {
            if (parameters.TryGetValue(id, out var parameter))
                return parameter;
            else
                LogError($"Could not find parameter with id '{id}' in the state machine.");

            return default;
        }

        public T GetParameter<T>(string name) => GetParameter<T>(GetParameterID(name));

        public T GetParameter<T>(SMID id)
        {
            if (id == SMID.Empty)
            {
                LogError($"Could not get parameter for ID: ID is empty!");
                return default;
            }

            if (parameters.TryGetValue(id, out var parameter))
            {
                if (parameter is Parameter<T> typedParameter)
                    return typedParameter.Value;
                else
                    LogError($"Parameter '{parameter.Name}' is not of type {typeof(T)}.");
            }
            else
                LogError($"Could not find parameter with id '{id}' in the state machine.");

            return default;
        }

        public void SetParameter<T>(string name, T value) =>
            SetParameter(GetParameterID(name), value);

        public void SetParameter<T>(SMID id, T value)
        {
            if (parameters.TryGetValue(id, out var parameter))
            {
                if (parameter is Parameter<T> typedParameter)
                    typedParameter.Value = value;
                else
                    LogError($"Parameter '{parameter.Name}' is not of type {typeof(T)}.");
            }
            else
                LogError($"Could not find parameter with id '{id}' in the state machine.");
        }
        #endregion

        private void OnDrawGizmosSelected()
        {
            foreach (var state in stateTree)
                state.DrawGizmos();
        }
    }
}
