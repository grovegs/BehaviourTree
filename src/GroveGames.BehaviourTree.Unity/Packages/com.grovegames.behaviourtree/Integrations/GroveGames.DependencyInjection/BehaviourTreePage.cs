#if GROVEGAMES_DEVELOPERTOOLS
using System.Collections.Generic;
using GroveGames.BehaviourTree.Nodes;
using GroveGames.DeveloperTools;
using GroveGames.DeveloperTools.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace GroveGames.BehaviourTree.Unity
{
    public sealed class BehaviourTreePage : IDeveloperToolsPage<VisualElement>
    {
        private const string TracingDisabledText = "Turn on Tracing Enabled in the Behaviour Tree settings to see the running trees.";
        private const string NoTreesText = "No behaviour tree is running.";

        private static readonly Color s_runningColor = new(1f, 0.8f, 0.3f, 1f);
        private static readonly Color s_successColor = new(0.4f, 0.85f, 0.45f, 1f);
        private static readonly Color s_failureColor = new(1f, 0.42f, 0.38f, 1f);

        private readonly IBehaviourTreeSettings _settings;
        private readonly List<NodeRow> _rows;
        private readonly VisualElement _root;
        private readonly VisualElement _toolbar;
        private readonly Label _title;
        private readonly Label _message;
        private readonly ListView _list;
        private IBehaviourTree? _selectedTree;

        public string Title => "Behaviour Trees";
        public VisualElement Root => _root;

        public BehaviourTreePage(IBehaviourTreeSettings settings)
        {
            _settings = settings;
            _rows = new List<NodeRow>();

            _root = new VisualElement();
            _root.style.flexGrow = 1f;
            _root.style.flexShrink = 1f;
            _root.style.minHeight = 0f;

            _message = CreateLabel();
            _message.style.whiteSpace = WhiteSpace.Normal;
            _message.style.color = DeveloperToolsStyle.MutedTextColor;
            _root.Add(_message);

            _title = CreateLabel();
            _title.style.flexGrow = 1f;
            _title.style.flexShrink = 1f;
            _title.style.overflow = Overflow.Hidden;
            _title.style.textOverflow = TextOverflow.Ellipsis;
            _title.style.unityTextAlign = TextAnchor.MiddleCenter;
            _title.style.color = DeveloperToolsStyle.TextColor;

            _toolbar = DeveloperToolsStyle.CreateRow();
            _toolbar.Add(DeveloperToolsStyle.CreateButton("Previous", () => SelectTree(-1)));
            _toolbar.Add(_title);
            _toolbar.Add(DeveloperToolsStyle.CreateButton("Next", () => SelectTree(1)));
            _root.Add(_toolbar);

            _list = new ListView(_rows, DeveloperToolsStyle.RowHeight, CreateLabel, BindRow)
            {
                selectionType = SelectionType.None,
                virtualizationMethod = CollectionVirtualizationMethod.FixedHeight,
            };
            _list.style.flexGrow = 1f;
            _list.style.flexShrink = 1f;
            _list.style.flexBasis = 0f;
            _list.style.backgroundColor = DeveloperToolsStyle.SurfaceColor;
            DeveloperToolsStyle.SetBorderRadius(_list.style, DeveloperToolsStyle.CornerRadius);
            _root.Add(_list);
        }

        public void Refresh(bool force)
        {
            var trees = UnityBehaviourTreeFactory.Tracer.Trees;
            var index = FindSelectedIndex(trees);
            _selectedTree = trees.Count > 0 ? trees[index] : null;
            _rows.Clear();

            if (_selectedTree != null)
            {
                AddRows(_selectedTree.Root, 0, true);
                _title.text = $"{_selectedTree.Name}  {index + 1}/{trees.Count}";
            }

            _message.text = _settings.IsTracingEnabled ? NoTreesText : TracingDisabledText;
            SetVisible(_message, _selectedTree == null);
            SetVisible(_toolbar, _selectedTree != null);
            SetVisible(_list, _selectedTree != null);
            _list.RefreshItems();
        }

        private void SelectTree(int step)
        {
            var trees = UnityBehaviourTreeFactory.Tracer.Trees;

            if (trees.Count > 0)
            {
                _selectedTree = trees[(FindSelectedIndex(trees) + step + trees.Count) % trees.Count];
            }

            Refresh(true);
        }

        private int FindSelectedIndex(IReadOnlyList<IBehaviourTree> trees)
        {
            for (var i = 0; i < trees.Count; i++)
            {
                if (trees[i] == _selectedTree)
                {
                    return i;
                }
            }

            return 0;
        }

        private void AddRows(INode node, int depth, bool isReached)
        {
            var state = isReached ? node.State : NodeState.None;
            _rows.Add(new NodeRow(node.Name, depth, state));

            for (var i = 0; i < node.ChildCount; i++)
            {
                AddRows(node.GetChild(i), depth + 1, state != NodeState.None);
            }
        }

        private void BindRow(VisualElement element, int index)
        {
            var row = _rows[index];
            var label = (Label)element;
            label.text = row.State == NodeState.None ? row.Name : $"{row.Name}  {row.State}";
            label.style.paddingLeft = DeveloperToolsStyle.LargeSpacing * (row.Depth + 1);
            label.style.color = GetColor(row.State);
        }

        private static Label CreateLabel()
        {
            var label = new Label();
            label.style.fontSize = DeveloperToolsStyle.FontSize;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            return label;
        }

        private static void SetVisible(VisualElement element, bool isVisible)
        {
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static Color GetColor(NodeState state)
        {
            return state switch
            {
                NodeState.Running => s_runningColor,
                NodeState.Success => s_successColor,
                NodeState.Failure => s_failureColor,
                _ => DeveloperToolsStyle.MutedTextColor,
            };
        }

        private readonly struct NodeRow
        {
            private readonly string _name;
            private readonly int _depth;
            private readonly NodeState _state;

            public string Name => _name;
            public int Depth => _depth;
            public NodeState State => _state;

            public NodeRow(string name, int depth, NodeState state)
            {
                _name = name;
                _depth = depth;
                _state = state;
            }
        }
    }
}
#endif
