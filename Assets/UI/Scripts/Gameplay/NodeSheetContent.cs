using System.Collections.Generic;
using UnityEngine.UIElements;
using NodeWar.Simulation;
using NodeWar.Input;
using NodeWar.Lobby;
using NodeWar.Contracts;

namespace NodeWar.UI
{
    public abstract class NodeSheetContent
    {
        public VisualElement Root { get; private set; }

        private readonly List<VisualElement> actionElements = new List<VisualElement>();
        private SimulationState builtState;
        private int builtLayoutKey;
        private DistrictType boundDistrictType;
        private BankContent bank;

        // Core and Forge share a layout across nodes; Equip depends on the district.
        protected virtual int LayoutKey { get { return 0; } }

        protected SimulationState State { get; private set; }
        protected InputBuffer Input { get; private set; }
        protected NodeWar.Contracts.ITickProvider Ticks { get; private set; }
        protected GameBalanceData Balance { get; private set; }
        protected VisualElement Actions { get; private set; }
        protected int NodeID { get; private set; }
        protected int ControlledPID { get; private set; }
        public virtual bool Tall { get { return false; } }
        public virtual bool Compact { get { return false; } }

        // Which resources this content's sheet is currently about, for the
        // resource chip row's emphasis. None by default; a content overrides
        // this rather than NodeSheet holding a district->resource lookup.
        public virtual ResourceKind InvolvedResources { get { return ResourceKind.None; } }

        protected NodeSheetContent()
        {
            Root = new VisualElement();
            Root.pickingMode = PickingMode.Ignore;
        }

        public void Bind(SimulationState state, InputBuffer input,
                         NodeWar.Contracts.ITickProvider ticks, GameBalanceData balance,
                         int nodeID, int controlledPID, VisualElement actions)
        {
            State = state;
            Input = input;
            Ticks = ticks;
            Balance = balance;
            NodeID = nodeID;
            ControlledPID = controlledPID;
            Actions = actions;
            boundDistrictType = state.nodes[nodeID].districtType;

            OnRebind();

            int layoutKey = LayoutKey;
            if (builtState != state || builtLayoutKey != layoutKey)
            {
                Root.Clear();
                Actions.Clear();
                actionElements.Clear();
                OnBind();
                if (!(this is BankContent) && boundDistrictType == DistrictType.Storehouse)
                {
                    bank=new BankContent();
                    // Separate action host keeps the embedded content's binding from clearing
                    // Forge's allocation controls and participates in cached action restoration.
                    var bankActions=new VisualElement(); Actions.Add(bankActions);
                    bank.Bind(State,Input,Ticks,Balance,NodeID,ControlledPID,bankActions);
                    Root.Add(bank.Root);
                }
                for (int i = 0; i < Actions.childCount; i++)
                    actionElements.Add(Actions[i]);
                builtState = state;
                builtLayoutKey = layoutKey;
            }
            else
            {
                // Switching content detaches controls without discarding their callbacks.
                for (int i = 0; i < actionElements.Count; i++)
                {
                    if (actionElements[i].parent != Actions) Actions.Add(actionElements[i]);
                }
            }
            Refresh();
            RefreshBank();
        }

        protected void RefreshBank()
        {
            if(bank==null) return;
            bank.Bind(State,Input,Ticks,Balance,NodeID,ControlledPID,bank.Actions);
        }
        public void SetViewer(int controlledPID)
        {
            ControlledPID = controlledPID;
        }
        public void Unbind()
        {
            Input = null;
            bank?.Unbind();
        }
        protected virtual void OnBind() { }
        protected virtual void OnRebind() { }
        public abstract void Refresh();

        // Sends a command the only legal way. Every command carries the tick it
        // was issued on, because lockstep needs to agree on when it happened,
        // not just what it was.
        protected void Send(GameCommand command)
        {
            if (Input == null || State == null || NodeID < 0 || NodeID >= State.nodes.Length) return;
            // A district can change between the tick and the next sheet refresh.
            if (State.nodes[NodeID].districtType != boundDistrictType) return;

            command.issuedOnTick = State.tickCount;
            Input.EnqueueCommand(command);
        }

        protected static void Show(VisualElement element, bool visible)
        {
            if (element != null) element.EnableInClassList("sheet__hidden", !visible);
        }

        protected static Label Text(string text, params string[] classes)
        {
            Label label = new Label(text);
            label.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < classes.Length; i++) label.AddToClassList(classes[i]);
            return label;
        }

        protected static Label Caption(string text)
        {
            return Text(text, "sheet__caption");
        }
        protected static Label Heading(string text)
        {
            return Text(text, "sheet__label", "ui-w600");
        }

        protected static VisualElement Box(params string[] classes)
        {
            VisualElement element = new VisualElement();
            element.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < classes.Length; i++) element.AddToClassList(classes[i]);
            return element;
        }
        protected static Button PrimaryButton(System.Action onClick)
        {
            Button button = new Button(onClick);
            button.AddToClassList("ui-button");
            button.AddToClassList("ui-button--gold");
            button.AddToClassList("sheet__primary");
            button.AddToClassList("ui-w600");
            return button;
        }
        // A Label cannot hold a VisualElement mid-text, so a line naming a
        // resource is built as a small wrapping flex row of Labels and
        // LobbyIcons instead. Write the resource inline as {food}, {materials}
        // or {metal} - e.g. "Respawn costs 20 {food}" - and SetResourceText
        // splits the template into text spans and icons. Font size, colour
        // and white-space all inherit from whatever classes the row itself
        // carries, the same way they would on a Label.
        protected static VisualElement ResourceRow(params string[] classes)
        {
            VisualElement row = Box(classes);
            row.AddToClassList("sheet__resource-row");
            return row;
        }
        protected static void SetResourceText(VisualElement row, string template)
        {
            row.Clear();

            int i = 0;
            while (i < template.Length)
            {
                int open = template.IndexOf('{', i);
                if (open < 0)
                {
                    AddSpan(row, template.Substring(i));
                    return;
                }

                if (open > i) AddSpan(row, template.Substring(i, open - i));

                int close = template.IndexOf('}', open);
                if (close < 0)
                {
                    AddSpan(row, template.Substring(open));
                    return;
                }

                LobbyIconKind icon = IconFor(template.Substring(open + 1, close - open - 1));
                if (icon != LobbyIconKind.None)
                {
                    LobbyIcon glyph = new LobbyIcon(icon, LobbyIconContext.InlineText);
                    glyph.AddToClassList("sheet__resource-icon");
                    row.Add(glyph);
                }

                i = close + 1;
            }
        }

        private static void AddSpan(VisualElement row, string text)
        {
            if (text.Length == 0) return;
            row.Add(Text(text));
        }

        private static LobbyIconKind IconFor(string token)
        {
            switch (token)
            {
                case "food": return LobbyIconKind.Food;
                case "materials": return LobbyIconKind.Materials;
                case "metal": return LobbyIconKind.Metal;
                default: return LobbyIconKind.None;
            }
        }
    }
}
