using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ECDA.VRTutorialKit
{
    // Records what the participant does in the scene to the session log: grabs, sockets, activations, respawns, conditions, button presses, triggers, locomotion, recenters and UI presses. Works in any scene with a SessionLogger.
    public class InteractionSessionLog : MonoBehaviour
    {
        // How long after a UI Toolkit hover ends its interactor can still be credited with a click: a poke can leave the panel in the frame it releases.
        private const double UIHoverGraceSeconds = 0.5;

        // How long after a UI Toolkit click a value change on that control is still credited to it.
        private const double UIChangeAfterPressSeconds = 0.5;

        [Tooltip("Grabs, releases, socket placements and removals, activations.")]
        [SerializeField] private bool logInteractions = true;

        [Tooltip("Teleports, snap and continuous turns, continuous moves, other locomotion providers, recenters.")]
        [SerializeField] private bool logLocomotion = true;

        [Tooltip("Conditions met or lost, button presses, trigger entries.")]
        [SerializeField] private bool logConditions = true;

        [Tooltip("Respawns, with what caused them.")]
        [SerializeField] private bool logRespawns = true;

        [Tooltip("UI presses and value changes, on UI Toolkit panels and uGUI canvases, with the hand that made them.")]
        [SerializeField] private bool logUI = true;

        private readonly List<XRInteractionManager> managers = new List<XRInteractionManager>();
        private readonly HashSet<IXRSelectInteractor> hookedInteractors = new HashSet<IXRSelectInteractor>();
        private readonly HashSet<IUIHoverInteractor> hookedUIInteractors = new HashSet<IUIHoverInteractor>();
        private readonly Dictionary<IUIInteractor, (VisualElement element, bool hovering, double time)> uiHovers =
            new Dictionary<IUIInteractor, (VisualElement, bool, double)>();
        private readonly Dictionary<UIDocument, VisualElement> hookedDocuments = new Dictionary<UIDocument, VisualElement>();
        private readonly List<XRUIInputModule> uiModules = new List<XRUIInputModule>();
        private (VisualElement control, double time) lastUIPress;
        private readonly HashSet<IXRActivateInteractable> hookedActivatables = new HashSet<IXRActivateInteractable>();
        private readonly Dictionary<(IXRSelectInteractor, IXRSelectInteractable), (double time, string via)> selections =
            new Dictionary<(IXRSelectInteractor, IXRSelectInteractable), (double, string)>();
        private readonly List<LocomotionProvider> providers = new List<LocomotionProvider>();
        private readonly Dictionary<LocomotionProvider, (Vector3 position, float yaw, double time)> locomotionStarts =
            new Dictionary<LocomotionProvider, (Vector3, float, double)>();
        private XROrigin xrOrigin;

        private static double Now => Time.realtimeSinceStartupAsDouble;

        private void OnEnable()
        {
            RespawnableObject.AnyRespawned += OnRespawned;
            ConditionSourceBase.AnyConditionStateChanged += OnConditionStateChanged;
            ActionOnButtonPress.AnyButtonPressed += OnButtonPressed;
            OnTriggerEnterEventBase.AnyTriggered += OnTriggered;
            RecenterDetector.AnyRecenterDetected += OnRecenterDetected;
        }

        private void OnDisable()
        {
            RespawnableObject.AnyRespawned -= OnRespawned;
            ConditionSourceBase.AnyConditionStateChanged -= OnConditionStateChanged;
            ActionOnButtonPress.AnyButtonPressed -= OnButtonPressed;
            OnTriggerEnterEventBase.AnyTriggered -= OnTriggered;
            RecenterDetector.AnyRecenterDetected -= OnRecenterDetected;
        }

        // Scene discovery waits for Start so every manager, interactor and provider has woken up.
        private void Start()
        {
            var interactors = new List<IXRInteractor>();
            var interactables = new List<IXRInteractable>();
            foreach (var manager in FindObjectsByType<XRInteractionManager>(FindObjectsSortMode.None))
            {
                managers.Add(manager);
                manager.interactorRegistered += OnInteractorRegistered;
                manager.interactorUnregistered += OnInteractorUnregistered;
                manager.interactableRegistered += OnInteractableRegistered;
                manager.interactableUnregistered += OnInteractableUnregistered;

                manager.GetRegisteredInteractors(interactors);
                foreach (var interactor in interactors) Hook(interactor);
                manager.GetRegisteredInteractables(interactables);
                foreach (var interactable in interactables) Hook(interactable);
            }

            // uGUI presses arrive through the input module. UI Toolkit panels are hooked as interactors first hover them (OnUIHoverEntered).
            foreach (var module in FindObjectsByType<XRUIInputModule>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                uiModules.Add(module);
                module.pointerClick += OnUGUIClicked;
            }

            xrOrigin = FindFirstObjectByType<XROrigin>();
            providers.AddRange(FindObjectsByType<LocomotionProvider>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            foreach (var provider in providers)
            {
                provider.locomotionStarted += OnLocomotionStarted;
                provider.locomotionEnded += OnLocomotionEnded;
            }
        }

        private void OnDestroy()
        {
            foreach (var manager in managers)
            {
                if (manager == null) continue;
                manager.interactorRegistered -= OnInteractorRegistered;
                manager.interactorUnregistered -= OnInteractorUnregistered;
                manager.interactableRegistered -= OnInteractableRegistered;
                manager.interactableUnregistered -= OnInteractableUnregistered;
            }

            foreach (var interactor in hookedInteractors)
            {
                interactor.selectEntered.RemoveListener(OnSelectEntered);
                interactor.selectExited.RemoveListener(OnSelectExited);
            }

            foreach (var interactor in hookedUIInteractors)
            {
                interactor.uiHoverEntered.RemoveListener(OnUIHoverEntered);
                interactor.uiHoverExited.RemoveListener(OnUIHoverExited);
            }

            foreach (var root in hookedDocuments.Values) UnhookUIRoot(root);

            foreach (var module in uiModules)
            {
                if (module != null) module.pointerClick -= OnUGUIClicked;
            }

            foreach (var activatable in hookedActivatables)
            {
                activatable.activated.RemoveListener(OnActivated);
                activatable.deactivated.RemoveListener(OnDeactivated);
            }

            foreach (var provider in providers)
            {
                if (provider == null) continue;
                provider.locomotionStarted -= OnLocomotionStarted;
                provider.locomotionEnded -= OnLocomotionEnded;
            }
        }

        private void OnInteractorRegistered(InteractorRegisteredEventArgs args) => Hook(args.interactorObject);

        private void OnInteractableRegistered(InteractableRegisteredEventArgs args) => Hook(args.interactableObject);

        private void OnInteractorUnregistered(InteractorUnregisteredEventArgs args)
        {
            if (args.interactorObject is IXRSelectInteractor interactor && hookedInteractors.Remove(interactor))
            {
                interactor.selectEntered.RemoveListener(OnSelectEntered);
                interactor.selectExited.RemoveListener(OnSelectExited);
            }

            if (args.interactorObject is IUIHoverInteractor uiInteractor && hookedUIInteractors.Remove(uiInteractor))
            {
                uiInteractor.uiHoverEntered.RemoveListener(OnUIHoverEntered);
                uiInteractor.uiHoverExited.RemoveListener(OnUIHoverExited);
                uiHovers.Remove(uiInteractor);
            }
        }

        private void OnInteractableUnregistered(InteractableUnregisteredEventArgs args)
        {
            if (args.interactableObject is IXRActivateInteractable activatable && hookedActivatables.Remove(activatable))
            {
                activatable.activated.RemoveListener(OnActivated);
                activatable.deactivated.RemoveListener(OnDeactivated);
            }
        }

        private void Hook(IXRInteractor interactor)
        {
            if (interactor is IXRSelectInteractor selector && hookedInteractors.Add(selector))
            {
                selector.selectEntered.AddListener(OnSelectEntered);
                selector.selectExited.AddListener(OnSelectExited);
            }

            if (interactor is IUIHoverInteractor uiInteractor && hookedUIInteractors.Add(uiInteractor))
            {
                uiInteractor.uiHoverEntered.AddListener(OnUIHoverEntered);
                uiInteractor.uiHoverExited.AddListener(OnUIHoverExited);
            }
        }

        private void Hook(IXRInteractable interactable)
        {
            if (interactable is BaseTeleportationInteractable) return;
            if (interactable is IXRActivateInteractable activatable && hookedActivatables.Add(activatable))
            {
                activatable.activated.AddListener(OnActivated);
                activatable.deactivated.AddListener(OnDeactivated);
            }
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (!logInteractions) return;
            // Teleporting selects the floor or anchor; the teleport itself is logged as locomotion.
            if (args.interactableObject is BaseTeleportationInteractable) return;

            var via = Via(args.interactorObject);
            selections[(args.interactorObject, args.interactableObject)] = (Now, via);

            if (args.interactorObject is XRSocketInteractor)
            {
                Log("socket_placed", new SocketInfo { target = NameOf(args.interactableObject), socket = NameOf(args.interactorObject) });
            }
            else
            {
                Log("grab", new GrabInfo { target = NameOf(args.interactableObject), hand = Hand(args.interactorObject), via = via });
            }
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            if (!logInteractions) return;
            if (args.interactableObject is BaseTeleportationInteractable) return;

            var key = (args.interactorObject, args.interactableObject);
            float seconds = -1f;
            var via = Via(args.interactorObject);
            if (selections.TryGetValue(key, out var selection))
            {
                seconds = (float)(Now - selection.time);
                via = selection.via;
                selections.Remove(key);
            }

            if (args.interactorObject is XRSocketInteractor)
            {
                Log("socket_removed", new SocketExitInfo
                {
                    target = NameOf(args.interactableObject),
                    socket = NameOf(args.interactorObject),
                    seconds = seconds,
                    canceled = args.isCanceled,
                });
            }
            else
            {
                Log("release", new ReleaseInfo
                {
                    target = NameOf(args.interactableObject),
                    hand = Hand(args.interactorObject),
                    via = via,
                    seconds = seconds,
                    canceled = args.isCanceled,
                });
            }
        }

        private void OnActivated(ActivateEventArgs args)
        {
            if (!logInteractions) return;
            Log("activate", new HandInfo { target = NameOf(args.interactableObject), hand = Hand(args.interactorObject) });
        }

        private void OnDeactivated(DeactivateEventArgs args)
        {
            if (!logInteractions) return;
            Log("deactivate", new HandInfo { target = NameOf(args.interactableObject), hand = Hand(args.interactorObject) });
        }

        private void OnRespawned(RespawnableObject respawnable, RespawnableObject.Cause cause)
        {
            if (!logRespawns) return;
            Log("respawn", new RespawnInfo { target = respawnable.name, cause = CauseName(cause) });
        }

        private void OnConditionStateChanged(ConditionSourceBase source, bool met)
        {
            if (!logConditions) return;
            Log(met ? "condition_met" : "condition_lost", new SourceInfo { source = source.name, type = source.GetType().Name });
        }

        private void OnButtonPressed(ActionOnButtonPress source, string action)
        {
            if (!logConditions) return;
            Log("button_pressed", new ButtonInfo { source = source.name, action = action });
        }

        private void OnTriggered(OnTriggerEnterEventBase trigger, GameObject matched)
        {
            if (!logConditions) return;
            Log("trigger_entered", new TriggerInfo { trigger = trigger.name, matched = matched != null ? matched.name : string.Empty });
        }

        private void OnRecenterDetected(RecenterDetector detector, float distance)
        {
            if (!logLocomotion) return;
            Log("recenter", new RecenterInfo { distance = distance });
        }

        // XRI sends UI Toolkit input straight to the panels, past the EventSystem, so a click carries no interactor.
        // Remembering what each interactor hovers lets a click be credited to the hand pointing at it.
        private void OnUIHoverEntered(UIHoverEventArgs args)
        {
            if (args.uiSystem != UIHoverEventArgs.UISystem.UIToolkit || args.visualElement == null) return;
            uiHovers[args.interactorObject] = (args.visualElement, true, Now);
            if (args.uiDocument != null) HookUIDocument(args.uiDocument);
        }

        private void OnUIHoverExited(UIHoverEventArgs args)
        {
            if (args.uiSystem != UIHoverEventArgs.UISystem.UIToolkit) return;
            if (uiHovers.TryGetValue(args.interactorObject, out var hover) && hover.element == args.visualElement)
                uiHovers[args.interactorObject] = (hover.element, false, Now);
        }

        // A panel is hooked the first time it is hovered, which always comes before a press. Its root is checked
        // again on every hover, since a UIDocument can rebuild its tree when it is re-enabled.
        private void HookUIDocument(UIDocument document)
        {
            var root = document.rootVisualElement;
            if (root == null) return;
            if (hookedDocuments.TryGetValue(document, out var hooked))
            {
                if (hooked == root) return;
                UnhookUIRoot(hooked);
            }

            hookedDocuments[document] = root;
            root.RegisterCallback<PointerDownEvent, UIDocument>(OnUIPointerDown, document, TrickleDown.TrickleDown);
            root.RegisterCallback<ClickEvent>(OnUIClicked, TrickleDown.TrickleDown);
            root.RegisterCallback<ChangeEvent<bool>, UIDocument>(OnUIChanged, document, TrickleDown.TrickleDown);
            root.RegisterCallback<ChangeEvent<int>, UIDocument>(OnUIChanged, document, TrickleDown.TrickleDown);
            root.RegisterCallback<ChangeEvent<float>, UIDocument>(OnUIChanged, document, TrickleDown.TrickleDown);
            root.RegisterCallback<ChangeEvent<string>, UIDocument>(OnUIChanged, document, TrickleDown.TrickleDown);
        }

        private void UnhookUIRoot(VisualElement root)
        {
            if (root == null) return;
            root.UnregisterCallback<PointerDownEvent, UIDocument>(OnUIPointerDown, TrickleDown.TrickleDown);
            root.UnregisterCallback<ClickEvent>(OnUIClicked, TrickleDown.TrickleDown);
            root.UnregisterCallback<ChangeEvent<bool>, UIDocument>(OnUIChanged, TrickleDown.TrickleDown);
            root.UnregisterCallback<ChangeEvent<int>, UIDocument>(OnUIChanged, TrickleDown.TrickleDown);
            root.UnregisterCallback<ChangeEvent<float>, UIDocument>(OnUIChanged, TrickleDown.TrickleDown);
            root.UnregisterCallback<ChangeEvent<string>, UIDocument>(OnUIChanged, TrickleDown.TrickleDown);
        }

        // A press is logged when the pointer goes down on a control, before the control acts on its release, so the
        // line comes ahead of its effects and enabled is the state the participant saw. ClickEvent arrives a frame or so
        // after the control has acted, and an enabled control captures the pointer, so its release never reaches this root.
        private void OnUIPointerDown(PointerDownEvent evt, UIDocument document)
        {
            var control = UIControlOf(evt.target as VisualElement);
            if (control == null) return;

            lastUIPress = (control, Now);
            if (!logUI) return;

            var interactor = UIInteractorFor(control);
            Log("ui_pressed", new UIPressInfo
            {
                element = UIElementName(control),
                type = control.GetType().Name,
                text = UIText(control),
                panel = UIPanelName(document),
                hand = interactor != null ? Hand(interactor) : "none",
                via = interactor != null ? UIVia(interactor) : string.Empty,
                system = "uitk",
                enabled = control.enabledInHierarchy,
            });
        }

        // A completed click restarts the window for value changes, which follow it rather than the press-down.
        private void OnUIClicked(ClickEvent evt)
        {
            var control = UIControlOf(evt.target as VisualElement);
            if (control != null) lastUIPress = (control, Now);
        }

        // Only changes to the control just pressed, or the group around it, are logged, so values set by code
        // (a radio group's starting choice, a reset) stay out. The change can arrive a frame or more after the release.
        private void OnUIChanged<T>(ChangeEvent<T> evt, UIDocument document)
        {
            if (!logUI) return;
            // A radio group's buttons each report their own bool as well; the group's index says it once.
            if (!(evt.target is VisualElement field) || !IsUIValueField(field) || field is RadioButton) return;
            var pressed = lastUIPress.control;
            if (pressed == null || Now - lastUIPress.time > UIChangeAfterPressSeconds) return;
            if (!IsWithin(pressed, field) && !IsWithin(field, pressed)) return;

            Log("ui_changed", new UIChangeInfo
            {
                element = UIElementName(field),
                type = field.GetType().Name,
                text = field is RadioButtonGroup group && evt.newValue is int index
                    ? group.choices?.ElementAtOrDefault(index) ?? string.Empty
                    : UIText(field),
                panel = UIPanelName(document),
                value = FormatUIValue(evt.newValue),
            });
        }

        private static bool IsWithin(VisualElement element, VisualElement container) =>
            element != null && container != null && (element == container || container.Contains(element));

        // Panels in a scene often share a GameObject name ("XRI UIDocument"); the UXML they show tells them apart.
        private static string UIPanelName(UIDocument document)
        {
            if (document == null) return string.Empty;
            return document.visualTreeAsset != null ? document.visualTreeAsset.name : document.name;
        }

        private void OnUGUIClicked(GameObject target, PointerEventData eventData)
        {
            if (!logUI || target == null) return;

            var interactor = (eventData as TrackedDeviceEventData)?.interactor as IXRInteractor;
            var selectable = target.GetComponent<UnityEngine.UI.Selectable>();
            var handler = selectable != null ? selectable : target.GetComponent<IPointerClickHandler>() as Component;
            var canvas = target.GetComponentInParent<Canvas>();

            // Raised before the click reaches the target, and for non-interactable buttons too: enabled tells them apart.
            Log("ui_pressed", new UIPressInfo
            {
                element = target.name,
                type = handler != null ? handler.GetType().Name : string.Empty,
                text = UGUIText(target),
                panel = canvas != null ? canvas.rootCanvas.name : string.Empty,
                hand = interactor != null ? Hand(interactor) : "none",
                via = interactor != null ? UIVia(interactor) : string.Empty,
                system = "ugui",
                enabled = selectable == null || selectable.IsInteractable(),
            });
        }

        // Prefers an interactor still hovering the control, then the one that left it most recently.
        private IXRInteractor UIInteractorFor(VisualElement control)
        {
            IUIInteractor best = null;
            (VisualElement element, bool hovering, double time) bestHover = default;
            foreach (var pair in uiHovers)
            {
                var hover = pair.Value;
                if (hover.element == null || (hover.element != control && !control.Contains(hover.element))) continue;
                if (!hover.hovering && Now - hover.time > UIHoverGraceSeconds) continue;

                if (best == null || (hover.hovering && !bestHover.hovering) ||
                    (hover.hovering == bestHover.hovering && hover.time > bestHover.time))
                {
                    best = pair.Key;
                    bestHover = hover;
                }
            }
            return best as IXRInteractor;
        }

        // The pressed element is often a child, such as a Button's label; the press belongs to the nearest control around it.
        private static VisualElement UIControlOf(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                if (e is Button || IsUIValueField(e)) return e;
            }
            return null;
        }

        private static bool IsUIValueField(VisualElement element) =>
            element is BaseField<bool> || element is BaseField<int> || element is BaseField<float> ||
            element is BaseField<string> || element is BaseField<double> || element is BaseField<long> ||
            element is BaseField<Enum>;

        // UXML names don't change with the language; unnamed controls, like a radio group's generated buttons, fall back to their text.
        private static string UIElementName(VisualElement control)
        {
            if (!string.IsNullOrEmpty(control.name)) return control.name;
            var text = UIText(control);
            return string.IsNullOrEmpty(text) ? control.GetType().Name : text;
        }

        private static string UIText(VisualElement control)
        {
            switch (control)
            {
                case TextElement textElement: return textElement.text ?? string.Empty;
                case BaseBoolField boolField when !string.IsNullOrEmpty(boolField.text): return boolField.text;
                default:
                    var label = control.Q<Label>(className: BaseField<bool>.labelUssClassName);
                    return label != null ? label.text ?? string.Empty : string.Empty;
            }
        }

        private static string UGUIText(GameObject target)
        {
            var tmp = target.GetComponentInChildren<TMPro.TMP_Text>();
            if (tmp != null) return tmp.text;
            var text = target.GetComponentInChildren<UnityEngine.UI.Text>();
            return text != null ? text.text : string.Empty;
        }

        private static string FormatUIValue<T>(T value)
        {
            switch (value)
            {
                case null: return string.Empty;
                case bool b: return b ? "true" : "false";
                case float f: return f.ToString("R", CultureInfo.InvariantCulture);
                case double d: return d.ToString("R", CultureInfo.InvariantCulture);
                case IFormattable formattable: return formattable.ToString(null, CultureInfo.InvariantCulture);
                default: return value.ToString();
            }
        }

        // A NearFarInteractor reaches UI only through its far caster, whatever its selection region says.
        private static string UIVia(IXRInteractor interactor) => interactor is NearFarInteractor ? "far" : Via(interactor);

        private void OnLocomotionStarted(LocomotionProvider provider)
        {
            if (!logLocomotion) return;
            locomotionStarts[provider] = (OriginPosition, OriginYaw, Now);

            if (provider is ContinuousMoveProvider || provider is ContinuousTurnProvider)
            {
                Log(provider is ContinuousMoveProvider ? "move_started" : "turn_started",
                    new LocomotionStartInfo { provider = provider.GetType().Name, position = OriginPosition });
            }
        }

        // XRI raises locomotionEnded after the queued body transformations are applied, so the origin is already at its destination.
        private void OnLocomotionEnded(LocomotionProvider provider)
        {
            if (!logLocomotion) return;
            var info = new LocomotionInfo { provider = provider.GetType().Name, position = OriginPosition };
            if (locomotionStarts.TryGetValue(provider, out var start))
            {
                info.distance = Vector3.Distance(start.position, info.position);
                info.angle = Mathf.DeltaAngle(start.yaw, OriginYaw);
                info.seconds = (float)(Now - start.time);
                locomotionStarts.Remove(provider);
            }

            Log(LocomotionEventName(provider), info);
        }

        private Vector3 OriginPosition => xrOrigin != null ? xrOrigin.Origin.transform.position : Vector3.zero;

        private float OriginYaw => xrOrigin != null ? xrOrigin.Origin.transform.eulerAngles.y : 0f;

        private static string LocomotionEventName(LocomotionProvider provider)
        {
            switch (provider)
            {
                case TeleportationProvider _: return "teleport";
                case SnapTurnProvider _: return "snap_turn";
                case ContinuousMoveProvider _: return "move_ended";
                case ContinuousTurnProvider _: return "turn_ended";
                default: return "locomotion";
            }
        }

        private static string Via(IXRInteractor interactor)
        {
            switch (interactor)
            {
                case NearFarInteractor nearFar: return nearFar.selectionRegion.Value == NearFarInteractor.Region.Far ? "far" : "near";
                case XRSocketInteractor _: return "socket";
                case XRPokeInteractor _: return "poke";
                case XRGazeInteractor _: return "gaze";
                case XRRayInteractor _: return "far";
                case XRDirectInteractor _: return "near";
                default: return interactor.GetType().Name;
            }
        }

        private static string Hand(IXRInteractor interactor)
        {
            switch (interactor.handedness)
            {
                case InteractorHandedness.Left: return "left";
                case InteractorHandedness.Right: return "right";
                default: return "none";
            }
        }

        private static string CauseName(RespawnableObject.Cause cause)
        {
            switch (cause)
            {
                case RespawnableObject.Cause.LeftVolume: return "left_volume";
                case RespawnableObject.Cause.Idle: return "idle";
                default: return "direct";
            }
        }

        private static string NameOf(IXRInteractor interactor) => interactor.transform != null ? interactor.transform.name : string.Empty;

        private static string NameOf(IXRInteractable interactable) => interactable.transform != null ? interactable.transform.name : string.Empty;

        // The XRI and locomotion hooks live from Start to OnDestroy, so disabling the component is checked here.
        private void Log(string eventName, object data)
        {
            if (!isActiveAndEnabled) return;
            var logger = SessionLogger.Instance;
            if (logger != null) logger.Log(eventName, data);
        }

        [Serializable]
        private struct GrabInfo
        {
            public string target, hand, via;
        }

        [Serializable]
        private struct ReleaseInfo
        {
            public string target, hand, via;
            public float seconds;
            public bool canceled;
        }

        [Serializable]
        private struct SocketInfo
        {
            public string target, socket;
        }

        [Serializable]
        private struct SocketExitInfo
        {
            public string target, socket;
            public float seconds;
            public bool canceled;
        }

        [Serializable]
        private struct HandInfo
        {
            public string target, hand;
        }

        [Serializable]
        private struct RespawnInfo
        {
            public string target, cause;
        }

        [Serializable]
        private struct SourceInfo
        {
            public string source, type;
        }

        [Serializable]
        private struct ButtonInfo
        {
            public string source, action;
        }

        [Serializable]
        private struct TriggerInfo
        {
            public string trigger, matched;
        }

        [Serializable]
        private struct UIPressInfo
        {
            public string element, type, text, panel, hand, via, system;
            public bool enabled;
        }

        [Serializable]
        private struct UIChangeInfo
        {
            public string element, type, text, panel, value;
        }

        [Serializable]
        private struct RecenterInfo
        {
            public float distance;
        }

        [Serializable]
        private struct LocomotionStartInfo
        {
            public string provider;
            public Vector3 position;
        }

        [Serializable]
        private struct LocomotionInfo
        {
            public string provider;
            public Vector3 position;
            public float distance, angle, seconds;
        }
    }
}
