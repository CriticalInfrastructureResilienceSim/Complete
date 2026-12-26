using Cirs.Core.DataStructures;

namespace Cirs.Core.Simulation;

// Spreads a failure through the supply connections one wave at a time (breadth first).
// A degraded facility passes on the same share of its supply that it is still receiving.
public class CascadeSimulator
{
    // Facilities that feed each other lose a little more every wave and would never quite
    // reach zero, so under 1% counts as nothing. Changes too tiny to matter are ignored.
    private const double NothingLeft = 0.01;
    private const double Tolerance = 0.000001;

    private readonly DynamicArray<SimFacility> _facilities;
    private readonly SinglyLinkedList<SupplyLink>[] _incoming;
    private readonly SinglyLinkedList<SupplyLink>[] _outgoing;

    public CascadeSimulator(DynamicArray<SimFacility> facilities, DynamicArray<SupplyLink> links)
    {
        _facilities = facilities;
        _incoming = new SinglyLinkedList<SupplyLink>[facilities.Count];
        _outgoing = new SinglyLinkedList<SupplyLink>[facilities.Count];
        for (int i = 0; i < facilities.Count; i++)
        {
            _incoming[i] = new SinglyLinkedList<SupplyLink>();
            _outgoing[i] = new SinglyLinkedList<SupplyLink>();
        }
        foreach (var link in links)
        {
            _incoming[link.Consumer].AddFirst(link);
            _outgoing[link.Supplier].AddFirst(link);
        }
    }

    // Switches off the given facilities and reports everything that follows.
    public SimResult Run(DynamicArray<int> triggers)
    {
        int n = _facilities.Count;
        var levels = new double[n];
        var states = new FacilityState[n];
        var forcedOff = new bool[n];
        for (int i = 0; i < n; i++)
        {
            levels[i] = 1;
            forcedOff[i] = !_facilities[i].IsOnline;
        }

        // First let the network settle, so shortages that already exist are not blamed on the trigger.
        var everything = new DynamicArray<int>();
        for (int i = 0; i < n; i++) everything.Add(i);
        Spread(everything, levels, states, forcedOff, null, null);
        var before = (FacilityState[])states.Clone();

        var events = new DynamicArray<SimEvent>();
        var affected = new DynamicArray<int>();
        var queued = new bool[n];
        foreach (var trigger in triggers)
        {
            if (forcedOff[trigger]) continue;
            forcedOff[trigger] = true;
            levels[trigger] = 0;
            states[trigger] = FacilityState.Failed;
            events.Add(new SimEvent(0, trigger, FacilityState.Failed, 0, "Switched off"));
            QueueConsumers(trigger, affected, queued);
        }
        var queues = new DynamicArray<DynamicArray<int>>();
        queues.Add(affected);
        Spread(affected, levels, states, forcedOff, events, queues);

        return new SimResult(before, states, levels, events, queues);
    }

    // Each pass of the outer loop is one wave. Every facility in the wave is judged from the
    // levels at the start of it, so losses that arrive together are combined.
    private void Spread(DynamicArray<int> first, double[] levels, FacilityState[] states,
        bool[] forcedOff, DynamicArray<SimEvent>? events, DynamicArray<DynamicArray<int>>? queues)
    {
        var queue = new LinkedQueue<int>();
        foreach (var facility in first) queue.Enqueue(facility);

        for (int wave = 1; !queue.IsEmpty; wave++)
        {
            var results = new DynamicArray<(int Facility, FacilityState State, double Level, string Reason)>();
            while (!queue.IsEmpty)
            {
                int facility = queue.Dequeue();
                var (state, level, reason) = Judge(facility, levels, forcedOff);
                results.Add((facility, state, level, reason));
            }

            var next = new DynamicArray<int>();
            var queued = new bool[_facilities.Count];
            foreach (var (facility, state, level, reason) in results)
            {
                bool outputChanged = Math.Abs(level - levels[facility]) >= Tolerance;
                if (!outputChanged && state == states[facility]) continue;

                states[facility] = state;
                levels[facility] = level;
                events?.Add(new SimEvent(wave, facility, state, level, reason));
                if (outputChanged) QueueConsumers(facility, next, queued);
            }
            queues?.Add(next);
            foreach (var facility in next) queue.Enqueue(facility);
        }
    }

    // Works out one facility's state. With several needs, the worst one decides.
    private (FacilityState, double, string) Judge(int facility, double[] levels, bool[] forcedOff)
    {
        if (forcedOff[facility]) return (FacilityState.Failed, 0, "Switched off");

        double level = 1;
        string shortOf = "";
        string onBackup = "";

        foreach (var need in _facilities[facility].Needs)
        {
            double supplied = 0;
            foreach (var link in _incoming[facility])
                if (link.ServiceId == need.ServiceId) supplied += link.Amount * levels[link.Supplier];

            double share = Math.Min(1, (supplied + need.Backup) / need.Demand);
            if (share < level)
            {
                level = share;
                shortOf = need.ServiceName;
            }
            if (supplied < need.Demand && need.Backup > 0) onBackup = need.ServiceName;
        }

        if (level < NothingLeft) return (FacilityState.Failed, 0, $"No {shortOf}");
        if (level < 1 - Tolerance) return (FacilityState.Degraded, level, $"Short of {shortOf}");
        if (onBackup.Length > 0) return (FacilityState.BackupActive, 1, $"Using backup {onBackup}");
        return (FacilityState.Operational, 1, "Fully supplied");
    }

    private void QueueConsumers(int supplier, DynamicArray<int> queue, bool[] queued)
    {
        foreach (var link in _outgoing[supplier])
        {
            if (queued[link.Consumer]) continue;
            queued[link.Consumer] = true;
            queue.Add(link.Consumer);
        }
    }
}
