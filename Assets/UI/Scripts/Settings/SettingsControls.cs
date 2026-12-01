using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
namespace NodeWar.Lobby
{
    public sealed class SettingsSection : VisualElement
    {

        public VisualElement Card { get; } = new VisualElement();

        public override VisualElement contentContainer => Card;

        public SettingsSection(string title)
        {
            AddToClassList("st-section");
            var heading = new Label(title);
            heading.AddToClassList("st-section__heading");
            hierarchy.Add(heading);
            Card.AddToClassList("st-section__card");
            hierarchy.Add(Card);
        }
    }
    public class NavRow : PaperButton
    {

        public Label Value { get; } = new Label();

        public Label Note { get; } = new Label();

        public NavRow(string label, Action action = null, string value = "", bool external = false,
            LobbyIconKind icon = LobbyIconKind.None, bool disclosure = true) : base(action)
        {
            AddToClassList("ui-reset-button");
            AddToClassList("st-row");
            if (icon != LobbyIconKind.None) Add(new LobbyIcon(icon, LobbyIconContext.InlineText));
            var words = new VisualElement();
            words.AddToClassList("st-row__words");
            var text = new Label(label)
            {
                pickingMode = PickingMode.Ignore
            };
            text.AddToClassList("st-row__label");
            words.Add(text);
            Note.AddToClassList("st-row__note");
            Note.AddToClassList("st-hidden");
            words.Add(Note);
            Add(words);
            Value.text = value;
            Value.AddToClassList("st-row__value");
            Add(Value);
            var arrow = new LobbyIcon(external ? LobbyIconKind.External : LobbyIconKind.ChevronRight, LobbyIconContext.InlineText);
            if (disclosure) Add(arrow);
        }

        public void SetAvailable(bool available, string note = "")
        {
            SetEnabled(available);
            EnableInClassList("st-row--disabled", !available);
            Note.text = note;
            Note.EnableInClassList("st-hidden", string.IsNullOrEmpty(note));
        }
    }
    public sealed class NavCard : NavRow
    {

        public NavCard(string title, Action action, LobbyIconKind icon) : base(title, action, icon: icon)
        {
            AddToClassList("st-nav-card");
            AddToClassList("mk-btn");
        }
    }
    public sealed class SwitchRow : PaperButton
    {
        private readonly LobbyToggle toggle;
        private readonly Label state;

        public SwitchRow(string label, bool value, Action<bool> changed, string helper = "", bool available = true)
        {
            AddToClassList("ui-reset-button");
            AddToClassList("st-row");
            var words = new VisualElement();
            words.AddToClassList("st-row__words");
            var text = new Label(label);
            text.AddToClassList("st-row__label");
            words.Add(text);
            if (!string.IsNullOrEmpty(helper))
            {
                var note = new Label(helper);
                note.AddToClassList("st-row__note");
                words.Add(note);
            }
            Add(words);
            state = new Label();
            state.AddToClassList("st-row__value");
            Add(state);
            toggle = new LobbyToggle
            {
                pickingMode = PickingMode.Ignore
            };
            Add(toggle);
            SetValue(value);
            clicked += () =>
            {
                SetValue(!toggle.Value);
                changed(toggle.Value);
            };
            SetEnabled(available);
            EnableInClassList("st-row--disabled", !available);
        }

        public void SetValue(bool value)
        {
            toggle.Value = value;
            state.text = value ? "On" : "Off";
            EnableInClassList("st-switch--on", value);
        }
    }
    public sealed class SegmentedRow : VisualElement
    {

        public SegmentedRow(string label, IReadOnlyList<string> options, int selected, Action<int> changed,
            bool available = true, string note = "")
        {
            AddToClassList("st-row");
            AddToClassList("st-row--stack");
            var title = new Label(label);
            title.AddToClassList("st-row__label");
            Add(title);
            var group = new VisualElement();
            group.AddToClassList("st-segmented");
            Add(group);
            for (int i = 0; i < options.Count; i++)
            {
                int index = i;
                var button = new PaperButton
                {
                    text = options[i]
                };
                button.AddToClassList("ui-reset-button");
                button.AddToClassList("st-segmented__option");
                button.EnableInClassList("st-segmented__option--selected", i == selected);
                button.clicked += () =>
                {
                    for (int j = 0; j < group.childCount; j++) group[j].EnableInClassList("st-segmented__option--selected", j == index);
                    changed(index);
                };
                group.Add(button);
            }
            if (!string.IsNullOrEmpty(note))
            {
                var helper = new Label(note);
                helper.AddToClassList("st-row__note");
                Add(helper);
            }
            SetEnabled(available);
            EnableInClassList("st-row--disabled", !available);
        }
    }
    public sealed class PickerRow : NavRow
    {

        public PickerRow(string label, IReadOnlyList<string> options, int selected, Action<int> changed, LobbySheet sheet)
            : base(label, value: selected >= 0 && selected < options.Count ? options[selected] : "")
        {
            clicked += () =>
            {
                var content = new VisualElement();
                var title = new Label(label);
                title.AddToClassList("mk-h2");
                content.Add(title);
                for (int i = 0; i < options.Count; i++)
                {
                    int index = i;
                    var radio = new RadioButton(options[i])
                    {
                        value = i == selected
                    };
                    radio.AddToClassList("st-choice");
                    radio.EnableInClassList("st-choice--selected", i == selected);
                    radio.RegisterValueChangedCallback(evt =>
                    {
                        if (!evt.newValue) return;
                        selected = index;
                        Value.text = options[index];
                        sheet.Close();
                        changed(index);
                        Focus();
                    });
                    content.Add(radio);
                }
                var cancel = new PaperButton(sheet.Close)
                {
                    text = "Cancel"
                };
                cancel.AddToClassList("mk-btn");
                content.Add(cancel);
                Action<VisualElement> onClosed = null;
                onClosed = closed =>
                {
                    if (closed != content) return;
                    sheet.Closed -= onClosed;
                    Focus();
                };
                sheet.Closed += onClosed;
                sheet.Open(content);
                cancel.Focus();
            };
        }
    }
    public sealed class SliderRow : VisualElement
    {

        public SliderRow(string label, float min, float max, float step, float value, string unit, Action<float> changed)
        {
            AddToClassList("st-row");
            AddToClassList("st-row--stack");
            var heading = new VisualElement();
            heading.AddToClassList("st-slider__heading");
            var title = new Label(label);
            title.AddToClassList("st-row__label");
            heading.Add(title);
            var output = new Label();
            output.AddToClassList("st-row__value");
            heading.Add(output);
            Add(heading);
            string Format(float number) => number.ToString(step < 1 ? "0.0" : "0", CultureInfo.InvariantCulture) + unit;
            var slider = new Slider(min, max)
            {
                value = value
            };
            slider.AddToClassList("st-slider");
            output.text = Format(value);
            slider.RegisterValueChangedCallback(evt =>
            {
                float snapped = Mathf.Clamp(Mathf.Round(evt.newValue / step) * step, min, max);
                slider.SetValueWithoutNotify(snapped);
                output.text = Format(snapped);
                changed(snapped);
            });
            Add(slider);
            if (min != 0 || max != 100)
            {
                var ends = new Label(Format(min) + " to " + Format(max));
                ends.AddToClassList("st-row__note");
                Add(ends);
            }
        }
    }
    public sealed class ChecklistAccordion : VisualElement
    {
        private readonly Label disabledNote = new Label();

        public ChecklistAccordion(string title, IReadOnlyList<string> labels, IReadOnlyList<string> shortLabels,
            int mask, Action<int> changed, bool available, string note)
        {
            AddToClassList("st-accordion");
            var header = new NavRow(title);
            header.Value.text = SettingsSummary.Summarize(shortLabels, mask);
            Add(header);
            var body = new VisualElement();
            body.AddToClassList("st-accordion__body");
            body.AddToClassList("st-hidden");
            Add(body);
            header.clicked += () =>
            {
                bool open = !ClassListContains("st-accordion--open");
                EnableInClassList("st-accordion--open", open);
                body.EnableInClassList("st-hidden", !open);
            };
            for (int i = 0; i < labels.Count; i++)
            {
                int bit = 1 << i;
                var check = new Toggle(labels[i])
                {
                    value = (mask & bit) != 0
                };
                check.AddToClassList("st-choice");
                check.RegisterValueChangedCallback(evt =>
                {
                    mask = evt.newValue ? mask | bit : mask & ~bit;
                    header.Value.text = SettingsSummary.Summarize(shortLabels, mask);
                    changed(mask);
                });
                body.Add(check);
            }
            disabledNote.text = note;
            disabledNote.AddToClassList("st-row__note");
            Add(disabledNote);
            SetAvailable(available);
        }

        public void SetAvailable(bool available)
        {
            SetEnabled(available);
            EnableInClassList("st-row--disabled", !available);
            disabledNote.EnableInClassList("st-hidden", available);
        }
    }
    public sealed class DangerRow : NavRow
    {

        public DangerRow(string label, Action confirm, string helper = "") : base(label, confirm)
        {
            AddToClassList("st-row--danger");
            Note.text = helper;
            Note.EnableInClassList("st-hidden", string.IsNullOrEmpty(helper));
        }
    }
}
