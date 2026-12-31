using System.Collections.Generic;
using UnityEngine;

public class SearchBenchmark : MonoBehaviour
{
    enum Algorithm { BFS, UCS, AStar }

    public NavGrid grid;
    public Transform[] points;
    public int repeats = 10;

    int expanded;
    float pathCost;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.B)) RunAll();
    }

    void RunAll()
    {
        foreach (Algorithm a in System.Enum.GetValues(typeof(Algorithm)))
        {
            int routes = 0;
            float totalExpanded = 0, totalCost = 0;
            var watch = new System.Diagnostics.Stopwatch();

            for (int i = 0; i < points.Length; i++)
            {
                for (int j = i + 1; j < points.Length; j++)
                {
                    Node start = grid.ClosestWalkableNode(grid.NodeFromWorldPoint(points[i].position));
                    Node goal = grid.ClosestWalkableNode(grid.NodeFromWorldPoint(points[j].position));

                    watch.Start();
                    for (int r = 0; r < repeats; r++) Search(a, start, goal);
                    watch.Stop();

                    routes++;
                    totalExpanded += expanded;
                    totalCost += pathCost;
                }
            }

            double ms = watch.Elapsed.TotalMilliseconds / (routes * repeats);
            Debug.Log(a + " | routes " + routes + " | nodes expanded " + (totalExpanded / routes).ToString("F0") +
                      " | path cost " + (totalCost / routes).ToString("F2") + " | time " + ms.ToString("F3") + " ms");
        }
    }

    void Search(Algorithm a, Node start, Node goal)
    {
        expanded = 0;
        pathCost = 0;
        List<Node> open = new List<Node>();
        HashSet<Node> closed = new HashSet<Node>();
        start.gCost = 0;
        start.hCost = 0;
        open.Add(start);

        while (open.Count > 0)
        {
            
            Node current = open[0];
            if (a != Algorithm.BFS)
                foreach (Node n in open)
                    if (n.fCost < current.fCost) current = n;

            open.Remove(current);
            closed.Add(current);
            expanded++;

            if (current == goal) { pathCost = goal.gCost; return; }

            foreach (Node next in grid.GetNeighbours(current))
            {
                if (!next.walkable || closed.Contains(next)) continue;

                float newG = current.gCost + Distance(current, next);
                bool inOpen = open.Contains(next);

                
                if (!inOpen || (a != Algorithm.BFS && newG < next.gCost))
                {
                    next.gCost = newG;
                    next.hCost = (a == Algorithm.AStar) ? Distance(next, goal) : 0;
                    if (!inOpen) open.Add(next);
                }
            }
        }
    }

    float Distance(Node a, Node b)
    {
        return Mathf.Sqrt(Mathf.Pow(a.gridX - b.gridX, 2) + Mathf.Pow(a.gridY - b.gridY, 2));
    }
}
