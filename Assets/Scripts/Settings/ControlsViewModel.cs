using System.Collections.Generic;
using NodeWar.Settings;

namespace NodeWar.Lobby
{
    public readonly struct ControlsRow
    {
        public readonly InputSlot Slot;
        public readonly string Label;
        public readonly bool Enabled;

        public readonly bool Locked;

        public readonly string StateText;

        public readonly string ActionLabel;

        public readonly bool ActionCycles;

        public readonly InputAction Action;

        public readonly IReadOnlyList<InputAction> Options;

        public readonly IReadOnlyList<string> OptionLabels;

        public readonly int SelectedIndex;

        public ControlsRow(InputSlot slot, string label, bool enabled, bool locked,
            string stateText, string actionLabel, bool actionCycles, InputAction action,
            IReadOnlyList<InputAction> options, IReadOnlyList<string> optionLabels, int selectedIndex)
        {
            Slot = slot;
            Label = label;
            Enabled = enabled;
            Locked = locked;
            StateText = stateText;
            ActionLabel = actionLabel;
            ActionCycles = actionCycles;
            Action = action;
            Options = options;
            OptionLabels = optionLabels;
            SelectedIndex = selectedIndex;
        }

        public bool HasDropdown { get { return ActionCycles; } }

        public bool Dimmed { get { return !Enabled; } }
    }

    public readonly struct ControlsChildRow
    {
        public readonly string Label;
        public readonly bool IsToggle;
        public readonly bool Checked;
        public readonly IReadOnlyList<string> Options;
        public readonly int SelectedIndex;

        public readonly bool Faded;
        public readonly string Note;

        public ControlsChildRow(string label, bool isToggle, bool isChecked, IReadOnlyList<string> options,
            int selectedIndex, bool faded, string note)
        {
            Label = label;
            IsToggle = isToggle;
            Checked = isChecked;
            Options = options;
            SelectedIndex = selectedIndex;
            Faded = faded;
            Note = note;
        }

        public bool HasDropdown { get { return Options != null && Options.Count > 1; } }
    }

    // A settings copy aliases inputBindings; clone it before editing or Differ cannot see the change.
    public static class ControlsViewModel
    {
        public readonly struct ControlsGroup
        {
            public readonly string Title;
            public readonly IReadOnlyList<InputSlot> Slots;
            public ControlsGroup(string title, params InputSlot[] slots)
            {
                Title = title;
                Slots = slots;
            }
        }

        public static readonly IReadOnlyList<ControlsGroup> Groups = new[]
        {
            new ControlsGroup("Tap", InputSlot.TapVillager, InputSlot.DoubleTapGround, InputSlot.DoubleTapVillager,
                InputSlot.DoubleTapNode, InputSlot.TripleTapNode),
            new ControlsGroup("Drag", InputSlot.Drag, InputSlot.HoldDrag, InputSlot.DragFromVillager,
                InputSlot.DoubleTapDrag),
            new ControlsGroup("Hold", InputSlot.Hold),
            new ControlsGroup("Two fingers", InputSlot.TwoFingerDrag, InputSlot.Pinch, InputSlot.TwoFingerTap),
            new ControlsGroup("Mouse", InputSlot.MiddleDrag, InputSlot.ScrollWheel)
        };

        public const string CameraChildNote = "Needs Camera button";

        public const string CameraAndLayoutTitle = "Camera, layout & hints";

        private static readonly InputSlot[] RowOrder = FlattenGroups();

        private static InputSlot[] FlattenGroups()
        {
            var order = new List<InputSlot>();
            foreach (ControlsGroup group in Groups) order.AddRange(group.Slots);
            return order.ToArray();
        }

        public static IReadOnlyList<InputSlot> Slots { get { return RowOrder; } }

        public static string SlotLabel(InputSlot slot)
        {
            switch (slot)
            {
                case InputSlot.TapVillager: return "Tap a villager";
                case InputSlot.HoldDrag: return "Hold + drag";
                case InputSlot.Drag: return "Drag";
                case InputSlot.DragFromVillager: return "Drag from a villager";
                case InputSlot.TwoFingerDrag: return "Two-finger drag";
                case InputSlot.Pinch: return "Pinch";
                case InputSlot.DoubleTapGround: return "Double-tap ground";
                case InputSlot.DoubleTapVillager: return "Double-tap a villager";
                case InputSlot.DoubleTapNode: return "Double-tap a node";
                case InputSlot.TripleTapNode: return "Triple-tap a node";
                case InputSlot.TwoFingerTap: return "Two-finger tap";
                case InputSlot.DoubleTapDrag: return "Double-tap + drag";
                case InputSlot.Hold: return "Hold (no drag)";
                case InputSlot.MiddleDrag: return "Middle-drag (mouse)";
                case InputSlot.ScrollWheel: return "Scroll wheel (mouse)";
                default: return slot.ToString();
            }
        }

        public static string ActionLabel(InputAction action)
        {
            switch (action)
            {
                case InputAction.AddRemove: return "Add / remove";
                case InputAction.Replace: return "Replace";
                case InputAction.LassoSelect: return "Paint select";
                case InputAction.Pan: return "Pan camera";
                case InputAction.Order: return "Order";
                case InputAction.Zoom: return "Zoom";
                case InputAction.ReturnToCore: return "Return to core";
                case InputAction.SelectAllIdle: return "Select all idle";
                case InputAction.ToggleFitDefaultZoom: return "Fit / default zoom";
                case InputAction.SelectAllOnNode: return "Select all on node";
                case InputAction.ClearSelection: return "Clear selection";
                case InputAction.OpenInfo: return "Open info";
                default: return action.ToString();
            }
        }

        public static string WarningText(InputBindingWarning warning)
        {
            switch (warning)
            {
                case InputBindingWarning.NoPan:
                    return "Nothing pans the camera. The camera button still recentres.";
                case InputBindingWarning.NoZoom:
                    return "Nothing zooms the camera.";
                case InputBindingWarning.DragAndHoldDrag:
                    return "Drag and Hold + drag are told apart by timing: a slow drag can read as a hold.";
                case InputBindingWarning.RedundantAction:
                    return "Two inputs do the same thing.";
                default:
                    return warning.ToString();
            }
        }

        public static string WarningsText(GameSettingsData settings)
        {
            List<InputBindingWarning> warnings = InputBindings.CheckWarnings(settings);
            if (warnings.Count == 0) return string.Empty;

            var lines = new string[warnings.Count];
            for (int i = 0; i < lines.Length; i++) lines[i] = "⚠ " + WarningText(warnings[i]);
            return string.Join("\n", lines);
        }

        public static ControlsRow RowFor(GameSettingsData settings, InputSlot slot)
        {
            InputBinding[] bindings = GameSettingsData.Normalized(settings).inputBindings;
            InputBinding binding = bindings[(int)slot];
            InputSlotDefinition definition = InputBindings.DefinitionFor(slot);
            bool enabled = definition.Locked || binding.enabled;
            var labels = new string[definition.AllowedActions.Count];
            int selected = -1;
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i] = ActionLabel(definition.AllowedActions[i]);
                if ((int)definition.AllowedActions[i] == binding.action) selected = i;
            }
            return new ControlsRow(slot, SlotLabel(slot), enabled, definition.Locked,
                definition.Locked ? "always" : (enabled ? "On" : "Off"),
                ActionLabel((InputAction)binding.action),
                definition.AllowedActions.Count > 1, (InputAction)binding.action,
                definition.AllowedActions, labels, selected);
        }

        public static ControlsRow[] Rows(GameSettingsData settings)
        {
            var rows = new ControlsRow[RowOrder.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = RowFor(settings, RowOrder[i]);
            return rows;
        }

        public static InputAction NextAction(InputSlot slot, InputAction current)
        {
            InputSlotDefinition definition = InputBindings.DefinitionFor(slot);
            IReadOnlyList<InputAction> allowed = definition.AllowedActions;
            for (int i = 0; i < allowed.Count; i++)
                if (allowed[i] == current) return allowed[(i + 1) % allowed.Count];
            return definition.DefaultAction;
        }

        public static GameSettingsData ToggleSlot(GameSettingsData settings, InputSlot slot)
        {
            settings = Editable(settings);
            if (InputBindings.DefinitionFor(slot).Locked) return settings;
            settings.inputBindings[(int)slot].enabled = !settings.inputBindings[(int)slot].enabled;
            return settings;
        }

        public static GameSettingsData CycleAction(GameSettingsData settings, InputSlot slot)
        {
            settings = Editable(settings);
            InputBinding binding = settings.inputBindings[(int)slot];
            binding.action = (int)NextAction(slot, (InputAction)binding.action);
            settings.inputBindings[(int)slot] = binding;
            return settings;
        }

        public static GameSettingsData ToggleCameraButton(GameSettingsData settings)
        {
            settings = Editable(settings);
            settings.showCameraButton = !settings.showCameraButton;
            return settings;
        }

        public static bool CameraChildFaded(GameSettingsData settings)
        {
            return !GameSettingsData.Normalized(settings).showCameraButton;
        }

        public static readonly IReadOnlyList<string> CameraTargetLabels = new[] { "Core", "Board" };

        public static string CameraTargetLabel(int target)
        {
            return CameraTargetLabels[target == 1 ? 1 : 0];
        }

        public static GameSettingsData SetCameraButtonTarget(GameSettingsData settings, int target)
        {
            settings = Editable(settings);
            settings.cameraButtonTarget = target == 1 ? 1 : 0;
            return settings;
        }

        public static GameSettingsData CycleCameraButtonTarget(GameSettingsData settings)
        {
            settings = Editable(settings);
            settings.cameraButtonTarget = settings.cameraButtonTarget == 1 ? 0 : 1;
            return settings;
        }

        public static ControlsChildRow[] CameraChildRows(GameSettingsData settings)
        {
            settings = GameSettingsData.Normalized(settings);
            bool faded = CameraChildFaded(settings);
            string note = faded ? CameraChildNote : string.Empty;
            return new[]
            {
                new ControlsChildRow("Drag to zoom", true, settings.cameraButtonZoom, null, -1, faded, note),
                new ControlsChildRow("Camera button target", false, false, CameraTargetLabels,
                    settings.cameraButtonTarget, faded, note)
            };
        }

        public static bool CameraZoomDimmed(GameSettingsData settings)
        {
            return CameraChildFaded(settings);
        }

        public static GameSettingsData SetAction(GameSettingsData settings, InputSlot slot, InputAction action)
        {
            settings = Editable(settings);
            if (!InputBindings.IsAllowed(slot, action)) return settings;
            InputBinding binding = settings.inputBindings[(int)slot];
            binding.action = (int)action;
            settings.inputBindings[(int)slot] = binding;
            return settings;
        }

        public static GameSettingsData ToggleCameraButtonZoom(GameSettingsData settings)
        {
            settings = Editable(settings);
            if (!settings.showCameraButton) return settings;
            settings.cameraButtonZoom = !settings.cameraButtonZoom;
            return settings;
        }

        public static GameSettingsData ToggleSelectionBar(GameSettingsData settings)
        {
            settings = Editable(settings);
            settings.showSelectionBar = !settings.showSelectionBar;
            return settings;
        }

        public static GameSettingsData ToggleTooltips(GameSettingsData settings)
        {
            settings = Editable(settings);
            settings.tooltips = !settings.tooltips;
            return settings;
        }

        public static GameSettingsData CycleControlsSide(GameSettingsData settings)
        {
            settings = Editable(settings);
            settings.controlsSide = settings.controlsSide == 1 ? 0 : 1;
            return settings;
        }

        public static GameSettingsData SetHoldTime(GameSettingsData settings, float seconds)
        {
            settings = Editable(settings);
            settings.holdTime = seconds;
            return GameSettingsData.Normalized(settings);
        }

        public static GameSettingsData ResetControls(GameSettingsData settings)
        {
            settings = GameSettingsData.Normalized(settings);
            GameSettingsData defaults = GameSettingsData.CreateDefault();
            settings.inputBindings = defaults.inputBindings;
            settings.holdTime = defaults.holdTime;
            settings.showCameraButton = defaults.showCameraButton;
            settings.cameraButtonZoom = defaults.cameraButtonZoom;
            settings.controlsSide = defaults.controlsSide;
            settings.showSelectionBar = defaults.showSelectionBar;
            settings.tooltips = defaults.tooltips;
            settings.cameraButtonTarget = defaults.cameraButtonTarget;
            return settings;
        }

        public static string SideLabel(int controlsSide)
        {
            return controlsSide == 1 ? "Left" : "Right";
        }

        public static string HoldTimeLabel(float seconds)
        {
            return seconds.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s";
        }

        // Normalised, with a private copy of the array so the caller's value is untouched.
        private static GameSettingsData Editable(GameSettingsData settings)
        {
            settings = GameSettingsData.Normalized(settings);
            settings.inputBindings = (InputBinding[])settings.inputBindings.Clone();
            return settings;
        }
    }
}
