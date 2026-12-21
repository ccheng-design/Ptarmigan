using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_927d0136 : Command
  {
    public Guid CommandId { get; } = new Guid("927d0136-3d6f-4e5e-8ed5-84786ae5696d");

    public ProjectCommand_927d0136() { Instance = this; }

    public static ProjectCommand_927d0136 Instance { get; private set; }

    public override string EnglishName => "BOM";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation";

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
