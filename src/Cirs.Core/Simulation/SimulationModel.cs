using Cirs.Core.DataStructures;

namespace Cirs.Core.Simulation;

public enum FacilityState { Operational, BackupActive, Degraded, Failed }

// One service a facility cannot work without.
public record Need(int ServiceId, string ServiceName, int Demand, int Backup);

// Facilities are numbered by their position in the list given to the simulator.
public record SimFacility(string Name, bool IsOnline, DynamicArray<Need> Needs);

public record SupplyLink(int Supplier, int Consumer, int ServiceId, int Amount);

// One change of state. Wave 0 is the trigger itself.
public record SimEvent(int Wave, int Facility, FacilityState State, double Level, string Reason);

// Queues[w] lists the facilities waiting to be checked after wave w.
// Before is how things stood without the trigger. Levels run from 0 (nothing) to 1 (full service).
public record SimResult(
    FacilityState[] Before, FacilityState[] After, double[] Levels, DynamicArray<SimEvent> Events,
    DynamicArray<DynamicArray<int>> Queues);
