using Cirs.Core.DataStructures;
using Cirs.Core.Simulation;

namespace Cirs.Tests;

public class SimulationTests
{
    private const int Power = 1;
    private const int Water = 2;

    [Fact]
    public void Chain_FailsOneWaveAtATime()
    {
        var result = Town(pumpBackup: 0);

        Assert.Equal(FacilityState.Failed, result.After[3]);
        Assert.Equal(FacilityState.Operational, result.After[0]);
        Assert.Equal(3, result.Events.Count);
        Assert.Equal(2, result.Events[2].Wave);
        Assert.Equal("No water", result.Events[2].Reason);
        Assert.Equal(new[] { 2 }, result.Queues[0]);   // the pump waits after the trigger
        Assert.Equal(new[] { 3 }, result.Queues[1]);   // then the hospital
    }

    [Fact]
    public void Backup_ProtectsTheHospital()
    {
        var result = Town(pumpBackup: 100);

        Assert.Equal(FacilityState.BackupActive, result.After[2]);
        Assert.Equal(FacilityState.Operational, result.After[3]);
    }

    [Fact]
    public void TwoSuppliers_DegradeThenFail()
    {
        var facilities = List(Source("A"), Source("B"), Site("pump", new Need(Power, "power", 100, 0)));
        var links = List(new SupplyLink(0, 2, Power, 60), new SupplyLink(1, 2, Power, 40));
        var simulator = new CascadeSimulator(facilities, links);

        Assert.Equal(FacilityState.Degraded, simulator.Run(List(1)).After[2]);
        Assert.Equal(FacilityState.Failed, simulator.Run(List(0, 1)).After[2]);
    }

    [Fact]
    public void Degraded_PassesOnTheSameShare()
    {
        var facilities = List(Source("A"), Source("B"),
            Site("pump", new Need(Power, "power", 100, 0)), Site("hospital", new Need(Water, "water", 50, 0)));
        var links = List(new SupplyLink(0, 2, Power, 60), new SupplyLink(1, 2, Power, 40),
            new SupplyLink(2, 3, Water, 50));

        var result = new CascadeSimulator(facilities, links).Run(List(1));

        Assert.True(Math.Abs(result.Levels[3] - 0.6) < 0.001);
    }

    [Fact]
    public void Cycle_StopsOnceBothAreDown()
    {
        var facilities = List(Source("grid"),
            Site("plant", new Need(Water, "water", 100, 0)), Site("pump", new Need(Power, "power", 100, 0)));
        var links = List(new SupplyLink(2, 1, Water, 100),
            new SupplyLink(1, 2, Power, 60), new SupplyLink(0, 2, Power, 40));

        var result = new CascadeSimulator(facilities, links).Run(List(0));

        Assert.Equal(FacilityState.Operational, result.Before[1]);
        Assert.Equal(FacilityState.Failed, result.After[1]);
        Assert.Equal(FacilityState.Failed, result.After[2]);
    }

    [Fact]
    public void MissingSupplier_IsDownBeforeAnyTrigger()
    {
        var facilities = List(Site("pump", new Need(Power, "power", 10, 0)));
        var result = new CascadeSimulator(facilities, new DynamicArray<SupplyLink>()).Run(new DynamicArray<int>());

        Assert.Equal(FacilityState.Failed, result.Before[0]);
        Assert.Equal(0, result.Events.Count);
    }

    // hydro -> substation -> pump -> hospital, with the substation switched off
    private static SimResult Town(int pumpBackup)
    {
        var facilities = List(Source("hydro"),
            Site("substation", new Need(Power, "power", 100, 0)),
            Site("pump", new Need(Power, "power", 100, pumpBackup)),
            Site("hospital", new Need(Water, "water", 50, 0)));
        var links = List(new SupplyLink(0, 1, Power, 100), new SupplyLink(1, 2, Power, 100),
            new SupplyLink(2, 3, Water, 50));
        return new CascadeSimulator(facilities, links).Run(List(1));
    }

    private static SimFacility Source(string name) => new(name, true, new DynamicArray<Need>());

    private static SimFacility Site(string name, params Need[] needs) => new(name, true, List(needs));

    private static DynamicArray<T> List<T>(params T[] items)
    {
        var list = new DynamicArray<T>();
        foreach (var item in items) list.Add(item);
        return list;
    }
}
