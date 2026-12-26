using Cirs.Core.DataStructures;
using Cirs.Core.Graphs;
using Cirs.Core.Sorting;

namespace Cirs.Tests;

public class GraphTests
{
    [Fact]
    public void BreadthFirst_GoesWaveByWave()
    {
        var graph = new Graph(4);
        graph.AddEdge(0, 1);
        graph.AddEdge(1, 2);
        graph.AddEdge(2, 3);

        Assert.Equal(new[] { 1, 2, 3 }, Traversal.BreadthFirst(graph, 1));
    }

    [Fact]
    public void RecoveryOrder_GroupsTheCycleBeforeItsDependant()
    {
        var graph = new Graph(3);   // 0 plant, 1 pump, 2 hospital
        graph.AddEdge(0, 1);
        graph.AddEdge(1, 0);
        graph.AddEdge(1, 2);

        var groups = DependencyAnalysis.RecoveryOrder(graph);

        Assert.Equal(2, groups.Count);
        Assert.True(groups[0].IsCycle);
        Assert.Equal(2, groups[0].Members.Count);
        Assert.False(groups[1].IsCycle);
        Assert.Equal(new[] { 2 }, groups[1].Members);
    }

    [Fact]
    public void Dijkstra_PrefersTheCheaperRoute()
    {
        var graph = Triangle();
        var result = ShortestPaths.Dijkstra(graph, 0);

        Assert.Equal(new[] { 0, 1, 2 }, result.PathTo(2));
        Assert.True(result.Distance[2] == 5);

        var closed = new Graph(3);   // the B-C road is shut
        closed.AddUndirectedEdge(0, 1, 2);
        closed.AddUndirectedEdge(0, 2, 9);
        Assert.True(ShortestPaths.Dijkstra(closed, 0).Distance[2] == 9);
    }

    [Fact]
    public void BellmanFord_HandlesIncentivesAndNegativeCycles()
    {
        var graph = new Graph(3);
        graph.AddEdge(0, 1, 4);
        graph.AddEdge(1, 2, -2);
        graph.AddEdge(0, 2, 5);
        Assert.True(ShortestPaths.BellmanFord(graph, 0).Distance[2] == 2);

        graph.AddEdge(2, 1, 1);
        Assert.True(ShortestPaths.BellmanFord(graph, 0).HasNegativeCycle);
    }

    [Fact]
    public void PrimAndKruskal_AgreeAndReportIsolatedSites()
    {
        var graph = Triangle(extraSites: 1);
        var prim = SpanningTrees.Prim(graph);
        var kruskal = SpanningTrees.Kruskal(graph);

        Assert.True(prim.TotalCost == 5);
        Assert.True(kruskal.TotalCost == 5);
        Assert.Equal(2, prim.Pieces);
        Assert.Equal(2, kruskal.Pieces);
    }

    [Fact]
    public void WeakPoints_FindsTheMiddleOfAChainButNotOfALoop()
    {
        var chain = new Graph(3);
        chain.AddUndirectedEdge(0, 1);
        chain.AddUndirectedEdge(1, 2);

        Assert.Equal(new[] { 1 }, WeakPoints.Find(chain));
        Assert.Equal(0, WeakPoints.Find(Triangle()).Count);
        Assert.Equal(new[] { 0, 0, 1 }, Traversal.Components(TwoPieces()));
    }

    [Fact]
    public void MergeSort_KeepsTiesInOrder()
    {
        var items = new DynamicArray<(int Score, string Name)>();
        items.Add((1, "a"));
        items.Add((3, "b"));
        items.Add((1, "c"));
        items.Add((3, "d"));

        MergeSort.Sort(items, (x, y) => y.Score.CompareTo(x.Score));

        Assert.Equal("bdac", items[0].Name + items[1].Name + items[2].Name + items[3].Name);
    }

    private static Graph Triangle(int extraSites = 0)
    {
        var graph = new Graph(3 + extraSites);
        graph.AddUndirectedEdge(0, 1, 2);
        graph.AddUndirectedEdge(1, 2, 3);
        graph.AddUndirectedEdge(0, 2, 9);
        return graph;
    }

    private static Graph TwoPieces()
    {
        var graph = new Graph(3);
        graph.AddUndirectedEdge(0, 1);
        return graph;
    }
}
