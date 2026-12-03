using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using NodeWar.Settings;
namespace NodeWar.Lobby
{
    public sealed class ControlsPanel : VisualElement
    {
        private readonly Func<GameSettingsData> getCurrent;
        private readonly Action<Func<GameSettingsData, GameSettingsData>> edit;
        private readonly LobbySheet sheet;
        private readonly Action<Action> confirmReset;
        private readonly Action<float> holdChanged;
        private readonly Action<Func<GameSettingsData, GameSettingsData>> editSlider;
        private readonly bool mobile;

        public ControlsPanel(Func<GameSettingsData> getCurrent,
            Action<Func<GameSettingsData, GameSettingsData>> edit, Action<float> holdChanged,
            LobbySheet sheet, Action<Action> confirmReset, bool mobile,
            Action<Func<GameSettingsData, GameSettingsData>> editSlider)
        {
            this.getCurrent = getCurrent;
            this.edit = edit;
            this.holdChanged = holdChanged;
            this.sheet = sheet;
            this.confirmReset = confirmReset;
            this.mobile = mobile;
            this.editSlider = editSlider;
            Render();
        }

        public void Render()
        {
            Clear();
            var current = getCurrent();
            var camera = new SettingsSection("Camera");
            camera.Add(new SliderRow("Camera speed", 1, 10, 1, 1 + current.cameraSpeed * 9, "",
                value => editSlider(s =>
                {
                    s.cameraSpeed = (value - 1) / 9;
                    return s;
                })));
            camera.Add(new SwitchRow("Confirm each command", current.confirmEachCommand,
                value => edit(s =>
                {
                    s.confirmEachCommand = value;
                    return s;
                })));
            Add(camera);
            foreach (var group in ControlsViewModel.Groups)
            {
                if (mobile && group.Title == "Mouse") continue;
                var section = new SettingsSection(group.Title);
                foreach (var slot in group.Slots)
                {
                    var row = ControlsViewModel.RowFor(current, slot);
                    if (row.Locked)
                    {
                        section.Add(new NavRow(row.Label, value: row.ActionLabel + " · always"));
                        continue;
                    }
                    var labels = new List<string>(row.OptionLabels);
                    labels.Add("Off");
                    int selected = row.Enabled ? row.SelectedIndex : labels.Count - 1;
                    void Choose(int index)
                    {
                        edit(s =>
                        {
                            if (index == labels.Count - 1)
                                return ControlsViewModel.RowFor(s, slot).Enabled ? ControlsViewModel.ToggleSlot(s, slot) : s;
                            if (!ControlsViewModel.RowFor(s, slot).Enabled) s = ControlsViewModel.ToggleSlot(s, slot);
                            return ControlsViewModel.SetAction(s, slot, row.Options[index]);
                        });
                        Render();
                    }
                    section.Add(Choice(row.Label, labels, selected, Choose));
                }
                Add(section);
            }
            var layout = new SettingsSection("On-screen controls");
            layout.Add(new SwitchRow("Camera button", current.showCameraButton,
                _ =>
                {
                    edit(ControlsViewModel.ToggleCameraButton);
                    Render();
                }));
            foreach (var child in ControlsViewModel.CameraChildRows(current))
            {
                if (child.IsToggle)
                    layout.Add(new SwitchRow(child.Label, child.Checked, _ => edit(ControlsViewModel.ToggleCameraButtonZoom), child.Note, !child.Faded));
                else
                    layout.Add(new SegmentedRow(child.Label, child.Options, child.SelectedIndex,
                        value => edit(s => ControlsViewModel.SetCameraButtonTarget(s, value)), !child.Faded, child.Note));
            }
            layout.Add(new SwitchRow("Selection counter", current.showSelectionBar, _ => edit(ControlsViewModel.ToggleSelectionBar)));
            layout.Add(new SwitchRow("Tooltips", current.tooltips, _ => edit(ControlsViewModel.ToggleTooltips)));
            layout.Add(new SegmentedRow("Controls side", new[] { "Right", "Left" }, current.controlsSide,
                value => edit(s =>
                {
                    s.controlsSide = value;
                    return s;
                })));
            layout.Add(new SliderRow("Hold time", .2f, 1, .1f, current.holdTime, " s", holdChanged));
            Add(layout);
            var warnings = new Label(ControlsViewModel.WarningsText(current));
            warnings.AddToClassList("st-warning");
            Add(warnings);
            var reset = new SettingsSection("Reset");
            reset.Add(new DangerRow("Reset controls to default", () => confirmReset(() =>
            {
                edit(s =>
                {
                    s = ControlsViewModel.ResetControls(s);
                    var defaults = GameSettingsData.CreateDefault();
                    s.cameraSpeed = defaults.cameraSpeed;
                    s.confirmEachCommand = defaults.confirmEachCommand;
                    return s;
                });
                Render();
            }), "Restores camera, gestures and on-screen controls."));
            Add(reset);
        }

        private VisualElement Choice(string label, IReadOnlyList<string> labels, int selected, Action<int> changed)
        {
            bool shortOptions = labels.Count <= 3;
            foreach (string option in labels) if (option.Length > 14) shortOptions = false;
            return shortOptions ? (VisualElement)new SegmentedRow(label, labels, selected, changed)
                : new PickerRow(label, labels, selected, changed, sheet);
        }
    }
}
