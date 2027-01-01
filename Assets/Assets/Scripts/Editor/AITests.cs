using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class AITests
{
    GameObject obj;
    NavGrid grid;
    Pathfinding pathfinding;


    [SetUp]
    public void Setup()
    {
        obj = new GameObject("TestGrid");
        grid = obj.AddComponent<NavGrid>();
        grid.gridWorldSize = new Vector2(10, 10);
        typeof(NavGrid).GetMethod("CreateGrid", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(grid, null);

        pathfinding = obj.AddComponent<Pathfinding>();
        pathfinding.grid = grid;
    }

    [TearDown]
    public void Cleanup() { Object.DestroyImmediate(obj); }

    Vector3 Square(int x, int y) { return new Vector3(x - 4.5f, 0, y - 4.5f); }
    void Block(int x, int y) { grid.NodeFromWorldPoint(Square(x, y)).walkable = false; }

    [Test]
    public void Selector_UsesSecondBranch_WhenFirstFails()
    {
        BTNode tree = new Selector(new Condition(() => false), new ActionNode(() => NodeState.Success));
        Assert.AreEqual(NodeState.Success, tree.Tick());
    }

    [Test]
    public void Sequence_Stops_WhenConditionFails()
    {
        bool actionRan = false;
        BTNode tree = new Sequence(
            new Condition(() => false),
            new ActionNode(() => { actionRan = true; return NodeState.Success; }));

        Assert.AreEqual(NodeState.Failure, tree.Tick());
        Assert.IsFalse(actionRan);
    }

    [Test]
    public void AStar_FindsStraightPath()
    {
        List<Node> path = pathfinding.FindPath(Square(0, 0), Square(9, 0));
        Assert.AreEqual(9, path.Count);
    }

    [Test]
    public void AStar_GoesAroundWall()
    {
        for (int y = 0; y < 9; y++) Block(5, y);
        List<Node> path = pathfinding.FindPath(Square(0, 0), Square(9, 0));

        Assert.IsNotNull(path);
        foreach (Node n in path) Assert.IsTrue(n.walkable);
    }

    [Test]
    public void AStar_ReturnsNull_WhenThereIsNoRoute()
    {
        for (int y = 0; y < 10; y++) Block(5, y);
        Assert.IsNull(pathfinding.FindPath(Square(0, 0), Square(9, 0)));
    }

    [Test]
    public void BFS_FindsNextWalkableSquare()
    {
        Block(4, 4);
        Node result = grid.ClosestWalkableNode(grid.NodeFromWorldPoint(Square(4, 4)));
        Assert.IsTrue(result.walkable);
        Assert.Less(Vector3.Distance(result.worldPosition, Square(4, 4)), 1.5f);
    }
}
