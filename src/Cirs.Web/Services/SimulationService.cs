using Cirs.Core.DataStructures;
using Cirs.Core.Graphs;
using Cirs.Core.Simulation;
using Cirs.Web.Data;
using Cirs.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Cirs.Web.Services;

// Loads a workspace, runs the simulator and prepares what the page draws.
// Nothing is saved, so running a test never changes the workspace.
public class SimulationService
{
    private const int NodeWidth = 160, NodeHeight = 56, ColumnGap = 70, RowGap = 24;

    private readonly AppDbContext _db;

    public SimulationService(AppDbContext db) => _db = db;

    public async Task<SimulationPage> RunAsync(int workspaceId, int[] triggerIds)
    {
        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == workspaceId);
        var rows = await _db.Facilities.Where(f => f.WorkspaceId == workspaceId).OrderBy(f => f.Name).ToListAsync();
        var ids = rows.Select(f => f.Id).ToList();
        var amounts = await _db.FacilityServices.Where(a => ids.Contains(a.FacilityId)).ToListAsync();
        var dependencies = await _db.Dependencies.Where(d => ids.Contains(d.SupplierId) && d.IsActive).ToListAsync();
        var services = await _db.Services
            .Where(s => s.WorkspaceId == null || s.WorkspaceId == workspaceId).ToListAsync();

        // The simulator numbers facilities 0, 1, 2... so remember which id got which number.
        var indexOf = new HashTable<int>();
        var facilities = new DynamicArray<SimFacility>();
        foreach (var row in rows)
        {
            indexOf.Add(row.Id, facilities.Count);
            var needs = new DynamicArray<Need>();
            foreach (var amount in amounts.Where(a => a.FacilityId == row.Id && a.Demand > 0))
                needs.Add(new Need(amount.ServiceId, services.First(s => s.Id == amount.ServiceId).Name.ToLower(),
                    amount.Demand, amount.Backup));
            facilities.Add(new SimFacility(row.Name, row.IsOnline, needs));
        }

        var links = new DynamicArray<SupplyLink>();
        foreach (var d in dependencies)
        {
            if (indexOf.TryGet(d.SupplierId, out var from) && indexOf.TryGet(d.ConsumerId, out var to))
                links.Add(new SupplyLink(from, to, d.ServiceId, d.Amount));
        }

        var triggers = new DynamicArray<int>();
        foreach (var id in triggerIds)
            if (indexOf.TryGet(id, out var index)) triggers.Add(index);

        var result = new CascadeSimulator(facilities, links).Run(triggers);
        var (nodes, lines, width, height) = Draw(facilities, links, result.Before, services, dependencies, indexOf);
        var options = rows.Select(f => new TriggerOption(f.Id, f.Name, triggerIds.Contains(f.Id))).ToList();

        return new SimulationPage(workspace, options, nodes, lines,
            triggers.Count == 0 ? new List<Frame>() : BuildFrames(facilities, result), width, height);
    }

    // One frame for the starting point, then one for each wave.
    private static List<Frame> BuildFrames(DynamicArray<SimFacility> facilities, SimResult result)
    {
        var states = result.Before.Select(s => s.ToString()).ToList();
        var alreadyDown = facilities.Select((f, i) => (f.Name, State: result.Before[i]))
            .Where(x => x.State != FacilityState.Operational)
            .Select(x => $"{x.Name}: already {x.State} before the trigger").ToList();
        var frames = new List<Frame> { new("Before", states.ToList(), alreadyDown, "Nothing yet") };

        for (int wave = 0; wave < result.Queues.Count; wave++)
        {
            var changes = new List<string>();
            foreach (var e in result.Events)
            {
                if (e.Wave != wave) continue;
                states[e.Facility] = e.State.ToString();
                changes.Add($"{facilities[e.Facility].Name}: {e.State} ({e.Level:P0}). {e.Reason}.");
            }
            var waiting = string.Join(", ", result.Queues[wave].Select(i => facilities[i].Name));
            frames.Add(new Frame($"Wave {wave}", states.ToList(), changes, waiting.Length == 0 ? "Empty" : waiting));
        }
        return frames;
    }

    // Suppliers are drawn to the left of the facilities that use them.
    private static (List<DiagramNode>, List<DiagramLine>, int, int) Draw(
        DynamicArray<SimFacility> facilities, DynamicArray<SupplyLink> links, FacilityState[] states,
        List<Models.Service> services, List<Models.Dependency> dependencies, HashTable<int> indexOf)
    {
        var graph = new Graph(facilities.Count);
        foreach (var link in links) graph.AddEdge(link.Supplier, link.Consumer);

        // Groups arrive suppliers first, so one pass is enough to give each its column.
        // Facilities that feed each other share a column.
        var groups = DependencyAnalysis.RecoveryOrder(graph);
        var column = new int[facilities.Count];
        foreach (var group in groups)
        {
            int own = 0;
            foreach (var v in group.Members) own = Math.Max(own, column[v]);
            foreach (var v in group.Members) column[v] = own;
            foreach (var v in group.Members)
                foreach (var edge in graph.From(v))
                    if (!group.Members.Contains(edge.To)) column[edge.To] = Math.Max(column[edge.To], own + 1);
        }

        var used = new int[facilities.Count + 1];
        var nodes = new List<DiagramNode>();
        for (int i = 0; i < facilities.Count; i++)
        {
            int x = 10 + column[i] * (NodeWidth + ColumnGap);
            int y = 10 + used[column[i]]++ * (NodeHeight + RowGap);
            nodes.Add(new DiagramNode(facilities[i].Name, x, y, states[i].ToString()));
        }

        var lines = new List<DiagramLine>();
        foreach (var d in dependencies)
        {
            if (!indexOf.TryGet(d.SupplierId, out var from) || !indexOf.TryGet(d.ConsumerId, out var to)) continue;
            lines.Add(new DiagramLine(
                nodes[from].X + NodeWidth, nodes[from].Y + NodeHeight / 2,
                nodes[to].X, nodes[to].Y + NodeHeight / 2,
                $"{services.First(s => s.Id == d.ServiceId).Name}: {d.Amount}"));
        }

        int width = nodes.Count == 0 ? 300 : nodes.Max(n => n.X) + NodeWidth + 10;
        int height = nodes.Count == 0 ? 80 : nodes.Max(n => n.Y) + NodeHeight + 10;
        return (nodes, lines, width, height);
    }
}
