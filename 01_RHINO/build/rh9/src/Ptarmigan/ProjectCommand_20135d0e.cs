using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_20135d0e : Command
  {
    public Guid CommandId { get; } = new Guid("20135d0e-a7fd-432e-b550-091b0c96034a");

    public ProjectCommand_20135d0e() { Instance = this; }

    public static ProjectCommand_20135d0e Instance { get; private set; }

    public override string EnglishName => "LayoutNames";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#layoutnames";

    protected override Rhino.Commands.Result RunCommand(RhinoDoc doc, RunMode mode)
    {
      // NOTE:
      // Initialize() attempts to loads the core rhinocode plugin
      // and prepare the scripting platform. This call can not be in any static
      // ctors of Command or Plugin classes since plugins can not be loaded while
      // rhino is loading this plugin. The call has an initialized check and is
      // very fast after the first run.
      ProjectPlugin.Initialize();

      return ProjectPlugin.RunCode(this, CommandId, doc, mode);
    }
  }
}
