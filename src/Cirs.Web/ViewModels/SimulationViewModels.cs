using Cirs.Web.Models;

namespace Cirs.Web.ViewModels;

public record TriggerOption(int Id, string Name, bool Chosen);

// Where a facility is drawn, and how it looks before anything happens.
public record DiagramNode(string Name, int X, int Y, string State);
public record DiagramLine(int X1, int Y1, int X2, int Y2, string Label);

// The picture at one moment: every facility's state, what changed, and what is waiting.
public record Frame(string Title, List<string> States, List<string> Changes, string Waiting);

public record SimulationPage(
    Workspace Workspace, List<TriggerOption> Options, List<DiagramNode> Nodes, List<DiagramLine> Lines,
    List<Frame> Frames, int Width, int Height);
