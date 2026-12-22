using System;
using System.Collections.Generic;
using System.Linq;

using Godot;

namespace GroveGames.BehaviourTree;

[Tool]
public sealed partial class BehaviourTreeGraph : GraphEdit
{
    private const int HorizontalSpacing = 400;
    private const int SubtreeSpacing = 250;
    private const int VerticalSpacing = 200;

    private readonly Dictionary<int, Vector2> _nodePositions;
    private readonly List<BehviourTreeGraphNode> _nodes;

    private Godot.Collections.Dictionary<int, Godot.Collections.Array<int>> _nodeHierarchy;
    private Godot.Collections.Dictionary<int, string> _names;

    private int _currentId;

    public BehaviourTreeGraph()
    {
        _nodePositions = [];
        _nodes = [];
    }

    public void Initialize(Godot.Collections.Dictionary<int, Godot.Collections.Array<int>> nodeHierarchy)
    {
        _nodeHierarchy = nodeHierarchy;

        FocusMode = FocusModeEnum.None;

        ClearGraph();
        CalculateNodePositions(_nodeHierarchy.Keys.Min(), 0f, 0f);
        DrawNode(_nodeHierarchy.Keys.Min());
    }

    public void SetNames(Godot.Collections.Dictionary<int, string> names)
    {
        _names = names;
    }

    public void UpdateStatus(Godot.Collections.Dictionary<int, int> status)
    {
        foreach (var node in _nodes)
        {
            node.SetStatus(status[node.Id]);
        }
    }

    public void ClearGraph()
    {
        ClearConnections();
        ClearNodes();
    }

    private void ClearNodes()
    {
        foreach (var child in GetChildren())
        {
            if (child is GraphNode graphNode)
            {
                child.QueueFree();
            }
        }

        _nodes.Clear();
        _nodePositions.Clear();
    }

    private void CalculateNodePositions(int nodeId, float x, float y)
    {
        if (_nodePositions.ContainsKey(nodeId))
            return;

        _nodePositions[nodeId] = new Vector2(x, y);

        var children = GetChildren(nodeId);

        if (children.Count == 0)
            return;

        List<float> subtreeHeights = [];
        var totalSubtreeHeight = 0f;
        foreach (int childId in children)
        {
            float subtreeHeight = (GetSubtreeHeight(childId) - 1) * VerticalSpacing;
            subtreeHeights.Add(subtreeHeight);
            totalSubtreeHeight += subtreeHeight;
        }

        totalSubtreeHeight += (children.Count - 1) * SubtreeSpacing;
        var subtreeYStart = y - totalSubtreeHeight / 2;

        for (int i = 0; i < children.Count; i++)
        {
            float childY = subtreeYStart + subtreeHeights[i] / 2;

            CalculateNodePositions(children[i], x + HorizontalSpacing, childY);

            subtreeYStart += subtreeHeights[i] + SubtreeSpacing;
        }

        var centerY = (_nodePositions[children[0]].Y + _nodePositions[children[^1]].Y) / 2;
        _nodePositions[nodeId] = new Vector2(x, centerY);
    }

    private Godot.Collections.Array<int> GetChildren(int parentId)
    {
        return _nodeHierarchy.ContainsKey(parentId) ? _nodeHierarchy[parentId] : [];
    }

    private int GetSubtreeHeight(int nodeId)
    {
        if (!_nodeHierarchy.ContainsKey(nodeId))
            return 1;

        var children = GetChildren(nodeId);

        if (children.Count == 0)
            return 1;

        var maxHeight = 0;
        foreach (int childId in children)
        {
            maxHeight = Math.Max(maxHeight, GetSubtreeHeight(childId));
        }

        return 1 + maxHeight;
    }

    private StringName DrawNode(int id)
    {
        var position = _nodePositions[id];
        var graphNode = new BehviourTreeGraphNode
        {
            PositionOffset = position,
        };
        _nodes.Add(graphNode);
        graphNode.Initialize(_names[id], _currentId, id);
        _currentId++;

        var children = GetChildren(id);

        graphNode.SetSlot(1, true, -1, Colors.White, children.Count > 0, -1, Colors.White);
        AddChild(graphNode);

        foreach (var child in children)
        {
            ConnectNode(graphNode.Name, 0, DrawNode(child), 0);
        }

        return graphNode.Name;
    }
}
