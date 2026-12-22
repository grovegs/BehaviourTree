using System.Collections.Generic;
using System.Linq;
using GroveGames.BehaviourTree.Nodes;
using UnityEditor;
using UnityEngine;

namespace GroveGames.BehaviourTree.Unity.Editor
{
    public sealed class BehaviourTreeDebuggerWindow : EditorWindow
    {
        private const float MIN_LEFT_PANEL_WIDTH = 150f;
        private const float SPLITTER_WIDTH = 4f;
        private const float NODE_WIDTH = 180f;
        private const float NODE_HEIGHT = 40f;
        private const float HORIZONTAL_SPACING = 60f;
        private const float VERTICAL_SPACING = 20f;

        [SerializeField] private float _leftPanelWidth = 250f;

        private IBehaviourTree? _selectedTree;
        private Vector2 _leftPanelScroll;
        private Vector2 _treePanelScroll;
        private bool _isResizingLeftPanel;

        private GUIStyle _nodeStyleRunning = null!;
        private GUIStyle _nodeStyleSuccess = null!;
        private GUIStyle _nodeStyleFailure = null!;
        private GUIStyle _nodeStyleDefault = null!;
        private GUIStyle _selectedButtonStyle = null!;
        private GUIStyle _treeButtonStyle = null!;
        private GUIStyle _orderStyle = null!;

        private bool _stylesInitialized;

        [MenuItem("Tools/GroveGames/Behaviour Tree Debugger")]
        public static void Open()
        {
            var window = GetWindow<BehaviourTreeDebuggerWindow>("BT Debugger");
            window.minSize = new Vector2(800, 400);
        }

        private void InitStyles()
        {
            if (_stylesInitialized && _nodeStyleDefault != null && _nodeStyleDefault.normal.background != null)
            {
                return;
            }

            _nodeStyleRunning = CreateNodeStyle(new Color(0.9f, 0.75f, 0.2f));
            _nodeStyleSuccess = CreateNodeStyle(new Color(0.3f, 0.8f, 0.3f));
            _nodeStyleFailure = CreateNodeStyle(new Color(0.9f, 0.3f, 0.3f));
            _nodeStyleDefault = CreateNodeStyle(new Color(0.4f, 0.4f, 0.4f));

            _treeButtonStyle = new GUIStyle(EditorStyles.miniButton)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(8, 8, 0, 0)
            };

            _selectedButtonStyle = new GUIStyle(_treeButtonStyle)
            {
                normal =
                {
                    background = CreateColorTexture(new Color(0.3f, 0.5f, 0.8f)),
                    textColor = Color.white
                },
                fontStyle = FontStyle.Bold
            };

            _orderStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white },
                fontStyle = FontStyle.Bold,
                fontSize = 9
            };

            _stylesInitialized = true;
        }

        private GUIStyle CreateNodeStyle(Color bgColor)
        {
            var style = new GUIStyle(EditorStyles.helpBox)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 11,
                normal =
                {
                    background = CreateColorTexture(bgColor),
                    textColor = Color.white
                },
                border = new RectOffset(4, 4, 4, 4),
                padding = new RectOffset(8, 8, 4, 4)
            };
            return style;
        }

        private Texture2D CreateColorTexture(Color color)
        {
            var texture = new Texture2D(1, 1)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private void OnGUI()
        {
            InitStyles();

            if (_selectedTree != null && !UnityBehaviourTreeFactory.Tracer.Trees.Contains(_selectedTree))
            {
                _selectedTree = null;
            }

            EditorGUILayout.BeginHorizontal();

            DrawLeftPanel();
            DrawSplitter();
            DrawTreePanel();

            EditorGUILayout.EndHorizontal();

            if (Application.isPlaying)
            {
                Repaint();
            }
        }

        private void DrawLeftPanel()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(_leftPanelWidth));

            var trees = UnityBehaviourTreeFactory.Tracer.Trees;
            EditorGUILayout.LabelField($"Behaviour Trees ({trees.Count})", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            if (trees.Count == 0)
            {
                DrawNoTrees();
            }
            else
            {
                _leftPanelScroll = EditorGUILayout.BeginScrollView(_leftPanelScroll);

                for (var i = 0; i < trees.Count; i++)
                {
                    var tree = trees[i];
                    var style = _selectedTree == tree ? _selectedButtonStyle : _treeButtonStyle;
                    var label = $"{i + 1}. {tree.Name}";

                    if (GUILayout.Button(new GUIContent(label, label), style, GUILayout.Height(28)))
                    {
                        _selectedTree = tree;
                    }
                }

                EditorGUILayout.EndScrollView();
            }

            EditorGUILayout.EndVertical();
        }

        private static void DrawNoTrees()
        {
            if (UnityBehaviourTreeSettings.GetOrCreate().IsTracingEnabled)
            {
                EditorGUILayout.HelpBox("No behaviour tree is running. Trees are listed while they run in Play Mode.", MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox("Turn on Tracing Enabled in the settings, then enter Play Mode.", MessageType.Info);

            if (GUILayout.Button("Open Settings", GUILayout.Height(25)))
            {
                SettingsService.OpenProjectSettings(BehaviourTreeSettingsProvider.SettingsPath);
            }
        }

        private void DrawSplitter()
        {
            var rect = GUILayoutUtility.GetRect(SPLITTER_WIDTH, 0, GUILayout.Width(SPLITTER_WIDTH), GUILayout.ExpandHeight(true));
            EditorGUI.DrawRect(new Rect(rect.x + (rect.width - 1f) / 2f, rect.y, 1f, rect.height), new Color(0.2f, 0.2f, 0.2f));
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeHorizontal);

            var currentEvent = Event.current;
            switch (currentEvent.type)
            {
                case EventType.MouseDown when rect.Contains(currentEvent.mousePosition):
                    _isResizingLeftPanel = true;
                    currentEvent.Use();
                    break;

                case EventType.MouseDrag when _isResizingLeftPanel:
                    _leftPanelWidth = Mathf.Clamp(currentEvent.mousePosition.x, MIN_LEFT_PANEL_WIDTH, position.width - MIN_LEFT_PANEL_WIDTH);
                    currentEvent.Use();
                    Repaint();
                    break;

                case EventType.MouseUp when _isResizingLeftPanel:
                case EventType.Ignore when _isResizingLeftPanel:
                    _isResizingLeftPanel = false;
                    currentEvent.Use();
                    break;
            }
        }

        private void DrawTreePanel()
        {
            EditorGUILayout.BeginVertical();

            if (_selectedTree == null)
            {
                EditorGUILayout.HelpBox("Select a running behaviour tree from the list.", MessageType.Info);
                EditorGUILayout.EndVertical();
                return;
            }

            var treeData = CreateNodeData(_selectedTree.Root, null);

            DrawTreeHeader(_selectedTree);

            CalculateActivePath(treeData);

            var positions = new Dictionary<NodeData, Vector2>();
            CalculateNodePositions(treeData, positions, 0, 20f);

            float contentWidth = 0f;
            float contentHeight = 0f;
            foreach (var pos in positions.Values)
            {
                contentWidth = Mathf.Max(contentWidth, pos.x + NODE_WIDTH);
                contentHeight = Mathf.Max(contentHeight, pos.y + NODE_HEIGHT);
            }

            contentWidth += 20f;
            contentHeight += 20f;

            var viewRect = GUILayoutUtility.GetRect(0, 0, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            var contentRect = new Rect(0, 0, Mathf.Max(contentWidth, viewRect.width), Mathf.Max(contentHeight, viewRect.height));

            _treePanelScroll = GUI.BeginScrollView(viewRect, _treePanelScroll, contentRect);

            var verticalOffset = Mathf.Max(0f, (contentRect.height - contentHeight) / 2f);
            DrawTreeVisualization(positions, verticalOffset);

            GUI.EndScrollView();

            DrawLegend();

            EditorGUILayout.EndVertical();
        }

        private static void DrawTreeHeader(IBehaviourTree tree)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label(tree.Name, EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawLegend()
        {
            EditorGUILayout.BeginHorizontal(GUILayout.Height(20));
            GUILayout.Space(8);
            DrawLegendItem(new Color(0.9f, 0.75f, 0.2f), "Running");
            DrawLegendItem(new Color(0.3f, 0.8f, 0.3f), "Success");
            DrawLegendItem(new Color(0.9f, 0.3f, 0.3f), "Failure");
            DrawLegendItem(new Color(0.4f, 0.4f, 0.4f), "Idle");
            DrawLegendItem(new Color(0.3f, 0.8f, 1f), "Active Path");
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawLegendItem(Color color, string label)
        {
            var rect = GUILayoutUtility.GetRect(10, 10, GUILayout.Width(10));
            rect.y += 4;
            rect.height = 10;
            EditorGUI.DrawRect(rect, color);
            GUILayout.Label(label, EditorStyles.miniLabel, GUILayout.ExpandWidth(false));
            GUILayout.Space(10);
        }

        private static NodeData CreateNodeData(INode node, NodeData? parent)
        {
            var isReached = parent == null || parent.State != NodeState.None;
            var data = new NodeData(node.Name, isReached ? node.State : NodeState.None, parent);

            for (var i = 0; i < node.ChildCount; i++)
            {
                data.Children.Add(CreateNodeData(node.GetChild(i), data));
            }

            return data;
        }

        private void CalculateActivePath(NodeData root)
        {
            var activeLeaf = FindActiveLeaf(root);
            if (activeLeaf == null)
            {
                return;
            }

            var current = activeLeaf;
            while (current != null)
            {
                current.IsOnActivePath = true;
                current = current.Parent;
            }

            var order = 1;
            CalculateEvaluationOrder(root, ref order);
        }

        private static NodeData? FindActiveLeaf(NodeData root)
        {
            if (root.State != NodeState.Running && root.State != NodeState.Success)
            {
                return null;
            }

            var leaf = root;

            while (FindLastChild(leaf, leaf.State) is { } child)
            {
                leaf = child;
            }

            return leaf;
        }

        private static NodeData? FindLastChild(NodeData node, NodeState state)
        {
            for (var i = node.Children.Count - 1; i >= 0; i--)
            {
                if (node.Children[i].State == state)
                {
                    return node.Children[i];
                }
            }

            return null;
        }

        private void CalculateEvaluationOrder(NodeData node, ref int order)
        {
            if (node.State != NodeState.None)
            {
                node.EvaluationOrder = order++;
            }

            foreach (var child in node.Children)
            {
                CalculateEvaluationOrder(child, ref order);
            }
        }

        private void DrawTreeVisualization(Dictionary<NodeData, Vector2> positions, float verticalOffset)
        {
            var offset = new Vector2(0f, verticalOffset);

            foreach (var kvp in positions)
            {
                var node = kvp.Key;
                var pos = kvp.Value + offset;

                foreach (var child in node.Children)
                {
                    if (positions.TryGetValue(child, out var childPos))
                    {
                        var isActivePath = node.IsOnActivePath && child.IsOnActivePath;
                        if (isActivePath) continue;

                        DrawConnection(pos, childPos + offset, new Color(0.4f, 0.4f, 0.4f), 2f);
                    }
                }
            }

            foreach (var kvp in positions)
            {
                var node = kvp.Key;
                var pos = kvp.Value + offset;

                foreach (var child in node.Children)
                {
                    if (positions.TryGetValue(child, out var childPos))
                    {
                        var isActivePath = node.IsOnActivePath && child.IsOnActivePath;
                        if (!isActivePath) continue;

                        var glowColor = new Color(0.3f, 0.8f, 1f, 0.3f);
                        DrawConnection(pos, childPos + offset, glowColor, 8f);

                        var activeColor = new Color(0.3f, 0.8f, 1f);
                        DrawConnection(pos, childPos + offset, activeColor, 3f);
                    }
                }
            }

            foreach (var kvp in positions)
            {
                var node = kvp.Key;
                var pos = kvp.Value + offset;
                var nodeRect = new Rect(pos.x, pos.y, NODE_WIDTH, NODE_HEIGHT);

                var style = node.State switch
                {
                    NodeState.Running => _nodeStyleRunning,
                    NodeState.Success => _nodeStyleSuccess,
                    NodeState.Failure => _nodeStyleFailure,
                    _ => _nodeStyleDefault
                };

                if (node.IsOnActivePath && node.State != NodeState.None)
                {
                    var glowRect = new Rect(nodeRect.x - 3, nodeRect.y - 3, nodeRect.width + 6, nodeRect.height + 6);
                    EditorGUI.DrawRect(glowRect, new Color(0.3f, 0.8f, 1f, 0.4f));
                }

                if (node.State == NodeState.Running)
                {
                    var pulse = Mathf.Sin((float)EditorApplication.timeSinceStartup * 4f) * 0.5f + 0.5f;
                    var pulseRect = new Rect(nodeRect.x - 2 - pulse * 3, nodeRect.y - 2 - pulse * 3,
                                             nodeRect.width + 4 + pulse * 6, nodeRect.height + 4 + pulse * 6);
                    EditorGUI.DrawRect(pulseRect, new Color(1f, 0.9f, 0.2f, 0.3f * pulse));
                }

                GUI.Box(nodeRect, node.Name, style);

                var indicatorRect = new Rect(nodeRect.x + 5, nodeRect.y + 5, 10, 10);
                var indicatorColor = node.State switch
                {
                    NodeState.Running => new Color(1f, 0.9f, 0.2f),
                    NodeState.Success => new Color(0.2f, 1f, 0.2f),
                    NodeState.Failure => new Color(1f, 0.2f, 0.2f),
                    _ => new Color(0.5f, 0.5f, 0.5f)
                };
                EditorGUI.DrawRect(indicatorRect, indicatorColor);

                if (node.EvaluationOrder > 0)
                {
                    var orderRect = new Rect(nodeRect.xMax - 20, nodeRect.y + 5, 15, 15);
                    EditorGUI.DrawRect(orderRect, new Color(0.2f, 0.2f, 0.2f, 0.8f));
                    GUI.Label(orderRect, node.EvaluationOrder.ToString(), _orderStyle);
                }
            }
        }

        private void DrawConnection(Vector2 startPos, Vector2 endPos, Color color, float width)
        {
            var startPoint = new Vector3(startPos.x + NODE_WIDTH, startPos.y + NODE_HEIGHT / 2, 0);
            var endPoint = new Vector3(endPos.x, endPos.y + NODE_HEIGHT / 2, 0);
            var midX = (startPoint.x + endPoint.x) / 2;

            Handles.BeginGUI();
            Handles.color = color;
            Handles.DrawAAPolyLine(width,
                startPoint,
                new Vector3(midX, startPoint.y, 0),
                new Vector3(midX, endPoint.y, 0),
                endPoint
            );
            Handles.EndGUI();
        }

        private float CalculateNodePositions(NodeData node, Dictionary<NodeData, Vector2> positions, int depth, float yOffset)
        {
            var x = 20 + depth * (NODE_WIDTH + HORIZONTAL_SPACING);

            if (node.Children.Count == 0)
            {
                positions[node] = new Vector2(x, yOffset);
                return yOffset + NODE_HEIGHT + VERTICAL_SPACING;
            }

            var startY = yOffset;
            var currentY = yOffset;

            foreach (var child in node.Children)
            {
                currentY = CalculateNodePositions(child, positions, depth + 1, currentY);
            }

            var firstChildY = positions[node.Children[0]].y;
            var lastChildY = positions[node.Children[^1]].y;
            var centerY = (firstChildY + lastChildY) / 2;

            positions[node] = new Vector2(x, centerY);

            return currentY;
        }

        private sealed class NodeData
        {
            public readonly string Name;
            public readonly NodeState State;
            public readonly NodeData? Parent;
            public readonly List<NodeData> Children;
            public bool IsOnActivePath;
            public int EvaluationOrder;

            public NodeData(string name, NodeState state, NodeData? parent)
            {
                Name = name;
                State = state;
                Parent = parent;
                Children = new List<NodeData>();
            }
        }
    }
}
