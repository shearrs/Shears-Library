using System;
using System.Collections.Generic;
using Shears.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.StateMachineGraphs.Editor
{
    [CustomEditor(typeof(StateMachine))]
    public class StateMachineEditor : UnityEditor.Editor
    {
        private SerializedProperty useGraphDataProp;
        private SerializedProperty graphDataProp;
        private SerializedProperty injectedReferencesProp;
        private SerializedProperty stateTreeProp;
        private SerializedProperty parameterDisplayProp;
        private SerializedProperty externalParametersProp;
        private SerializedProperty referencesExpandedProp;
        private SerializedProperty runtimeInfoExpandedProp;
        private VisualElement root;
        private Foldout injectedEntryContainer;
        private Foldout runtimeContainer;
        private VisualElement graphDataField;
        private Texture2D warningTexture;
        private VisualElement warningIcon;

        public override VisualElement CreateInspectorGUI()
        {
            root = new VisualElement() { name = "State Machine Editor" };

            root.AddStyleSheet(ShearsStyles.InspectorStyles);
            warningTexture = ShearsSymbols.WarningIcon;

            serializedObject.Update();

            GetProperties();

            var scriptField = new PropertyField(serializedObject.FindProperty("m_Script"));
            var logField = new PropertyField(serializedObject.FindProperty("logLevels"));
            var useGraphDataField = new PropertyField(useGraphDataProp);
            var pollField = new PropertyField(serializedObject.FindProperty("pollTransitions"));
            var manualUpdateField = new PropertyField(
                serializedObject.FindProperty("manualUpdate")
            );
            CreateInjectionContainer();
            CreateRuntimeContainer();

            graphDataField = CreateGraphDataField();
            UpdateGraphFields();

            scriptField.enabledSelf = false;
            useGraphDataField.enabledSelf = !Application.isPlaying;
            useGraphDataField.RegisterValueChangeCallback(OnUseGraphDataChanged);

            root.TrackPropertyValue(graphDataProp, (prop) => UpdateGraphFields());
            root.AddAll(
                logField,
                useGraphDataField,
                pollField,
                manualUpdateField,
                graphDataField,
                injectedEntryContainer,
                runtimeContainer
            );

            return root;
        }

        private void GetProperties()
        {
            useGraphDataProp = serializedObject.FindProperty("useGraphData");
            graphDataProp = serializedObject.FindProperty("graphData");
            injectedReferencesProp = serializedObject.FindProperty("injectedReferences");
            stateTreeProp = serializedObject.FindProperty("stateTree");
            parameterDisplayProp = serializedObject.FindProperty("parameterDisplay");
            externalParametersProp = serializedObject.FindProperty("externalParameters");
            referencesExpandedProp = serializedObject.FindProperty("referencesExpanded");
            runtimeInfoExpandedProp = serializedObject.FindProperty("runtimeInfoExpanded");
        }

        private void CreateInjectionContainer()
        {
            injectedEntryContainer = new Foldout()
            {
                text = "Injected References",
                name = "Injected Entry Container",
                value = referencesExpandedProp.boolValue,
            };

            injectedEntryContainer.AddToClassList(ShearsStyles.DarkFoldoutClass);

            CreateWarningIcon();
        }

        private void CreateRuntimeContainer()
        {
            runtimeContainer = new Foldout()
            {
                text = "Runtime Info",
                name = "Runtime Container",
                value = runtimeInfoExpandedProp.boolValue,
            };

            runtimeContainer.AddToClassList(ShearsStyles.DarkFoldoutClass);
            runtimeContainer.RegisterValueChangedCallback((evt) => toggle(evt.newValue));

            void toggle(bool value)
            {
                runtimeInfoExpandedProp.boolValue = value;

                serializedObject.Update();
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private void CreateWarningIcon()
        {
            warningIcon = new Image()
            {
                image = warningTexture,
                tooltip =
                    "Some injected references are missing. Please ensure all required references are assigned.",
            };

            warningIcon.style.width = 24;
            warningIcon.style.height = 24;
            warningIcon.style.marginLeft = 8;
            warningIcon.style.marginRight = StyleKeyword.Auto;
        }

        private VisualElement CreateGraphDataField()
        {
            var graphDataField = new PropertyField(graphDataProp);

            graphDataField.AddToClassList(ShearsStyles.DarkContainerClass);
            graphDataField.style.marginTop = 4;

            return graphDataField;
        }

        private void UpdateGraphFields()
        {
            if (!useGraphDataProp.boolValue)
                graphDataField.style.display = DisplayStyle.None;
            else
                graphDataField.style.display = DisplayStyle.Flex;

            RefreshInjectReferences();
            UpdateRuntimeFields();
        }

        private void UpdateRuntimeFields()
        {
            runtimeContainer.Clear();

            if (graphDataProp.objectReferenceValue == null && useGraphDataProp.boolValue)
            {
                runtimeContainer.style.display = DisplayStyle.None;
                return;
            }
            else
                runtimeContainer.style.display = DisplayStyle.Flex;

            var stateTreeField = new PropertyField(stateTreeProp);
            var parameterDisplayField = new PropertyField(parameterDisplayProp);
            var externalParametersField = new PropertyField(externalParametersProp);

            stateTreeField.Bind(serializedObject);
            parameterDisplayField.Bind(serializedObject);
            externalParametersField.Bind(serializedObject);

            runtimeContainer.AddAll(stateTreeField, parameterDisplayField, externalParametersField);
        }

        private void RefreshInjectReferences()
        {
            injectedEntryContainer.Clear();

            if (graphDataProp.objectReferenceValue == null)
            {
                injectedEntryContainer.style.display = DisplayStyle.None;
                injectedEntryContainer.Unbind();
                return;
            }
            else
            {
                injectedEntryContainer.style.display = DisplayStyle.Flex;
                injectedEntryContainer.TrackPropertyValue(
                    injectedReferencesProp,
                    (prop) => WarnIfMissingReferences()
                );
                injectedEntryContainer.RegisterValueChangedCallback((evt) => toggle(evt.newValue));

                void toggle(bool value)
                {
                    referencesExpandedProp.boolValue = value;
                    serializedObject.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var graph = graphDataProp.objectReferenceValue as StateMachineGraph;

            UpdateInjectReferences(graph);
            CreateInjectReferenceFields();
        }

        private void UpdateInjectReferences(StateMachineGraph graph)
        {
            var stateNodes = graph.GetStateNodes();

            ClearOldReferences(graph);
            CreateNewReferences(graph.ID, graph.ID, stateNodes);

            serializedObject.ApplyModifiedProperties();
            serializedObject.Update();
        }

        /* Two kinds of coverage:
         *      - global
         *      - specific list of states (stored by ID, but UI for selection shows their path in the graph)
         */

        private void CreateNewReferences(
            string parentGraphID,
            string graphID,
            IReadOnlyList<IStateNodeData> stateNodes
        )
        {
            foreach (var stateNode in stateNodes)
            {
                if (stateNode is ExternalStateMachineNodeData externalNode)
                {
                    CreateNewReferences(
                        parentGraphID,
                        externalNode.ExternalGraphData.ID,
                        externalNode.ExternalGraphData.GetStateNodes()
                    );
                    continue;
                }

                if (stateNode.StateType is null || !stateNode.StateType.IsValid())
                    continue;

                if (!typeof(IStateInjectable).IsAssignableFrom(stateNode.StateType))
                    continue;

                var stateInstance =
                    Activator.CreateInstance(stateNode.StateType) as IStateInjectable;
                var injectableTypes = stateInstance.GetInjectableTypes();

                foreach (var type in injectableTypes)
                {
                    bool added = false;

                    for (int i = 0; i < injectedReferencesProp.arraySize; i++)
                    {
                        var element = injectedReferencesProp.GetArrayElementAtIndex(i);
                        var knownType =
                            element.FindPropertyRelative("key").boxedValue as SerializableType;
                        var reference =
                            element.FindPropertyRelative("value").boxedValue
                            as StateInjectReference;

                        if (knownType == type)
                        {
                            reference.AddTarget(stateNode.ID);
                            added = true;
                            break;
                        }
                    }

                    if (added)
                        continue;

                    var newReference = new StateInjectReference(
                        parentGraphID,
                        new SerializableType(type)
                    )
                    {
                        GraphID = graphID,
                    };
                    newReference.AddTarget(stateNode.ID);

                    injectedReferencesProp.InsertArrayElementAtIndex(
                        injectedReferencesProp.arraySize
                    );
                    var newElement = injectedReferencesProp.GetArrayElementAtIndex(
                        injectedReferencesProp.arraySize - 1
                    );
                    var newKey = newElement.FindPropertyRelative("key");
                    var newValue = newElement.FindPropertyRelative("value");

                    newKey.boxedValue = new SerializableType(type);
                    newValue.boxedValue = newReference;
                }
            }
        }

        private void CreateInjectReferenceFields()
        {
            injectedEntryContainer.Clear();

            var graph = graphDataProp.objectReferenceValue as StateMachineGraph;

            for (int i = 0; i < injectedReferencesProp.arraySize; i++)
            {
                var entryProp = injectedReferencesProp.GetArrayElementAtIndex(i);
                var valueProp = entryProp.FindPropertyRelative("value");
                var reference = valueProp.boxedValue as StateInjectReference;

                if (reference.ParentGraphID != graph.ID)
                    continue;

                var valueField = new PropertyField(valueProp);
                valueField.Bind(serializedObject);

                injectedEntryContainer.Add(valueField);
            }

            WarnIfMissingReferences();
        }

        private void WarnIfMissingReferences()
        {
            bool hasMissingReference = false;
            var graph = graphDataProp.objectReferenceValue as StateMachineGraph;

            for (int i = 0; i < injectedReferencesProp.arraySize; i++)
            {
                var entryProp = injectedReferencesProp.GetArrayElementAtIndex(i);
                var valueProp = entryProp.FindPropertyRelative("value");

                if (!hasMissingReference)
                {
                    var reference = valueProp.boxedValue as StateInjectReference;

                    if (reference.ParentGraphID != graph.ID)
                        continue;

                    if (reference.Value == null)
                        hasMissingReference = true;
                }
            }

            if (hasMissingReference)
            {
                var labelContainer = injectedEntryContainer.hierarchy[0].hierarchy[0];

                labelContainer.hierarchy[1].style.flexGrow = 0;
                labelContainer.Add(warningIcon);
            }
            else if (warningIcon.parent != null)
                warningIcon.RemoveFromHierarchy();
        }

        private void ClearOldReferences(StateMachineGraph parentGraph)
        {
            for (int i = 0; i < injectedReferencesProp.arraySize; i++)
            {
                var element = injectedReferencesProp.GetArrayElementAtIndex(i);
                var type = element.FindPropertyRelative("key").boxedValue as SerializableType;
                var reference =
                    element.FindPropertyRelative("value").boxedValue as StateInjectReference;

                if (
                    reference.TargetIDs.Count == 0
                    || reference.ParentGraphID != parentGraph.ID
                    || !type.IsValid()
                )
                {
                    injectedReferencesProp.DeleteArrayElementAtIndex(i);
                    i--;
                }
            }
        }

        private void OnUseGraphDataChanged(SerializedPropertyChangeEvent evt)
        {
            UpdateGraphFields();
            UpdateRuntimeFields();
        }
    }
}
