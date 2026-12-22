using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_e16c3454 : Command
  {
    public Guid CommandId { get; } = new Guid("e16c3454-0500-48d2-8e19-3ce3dc3ff386");

    public ProjectCommand_e16c3454() { Instance = this; }

    public static ProjectCommand_e16c3454 Instance { get; private set; }

    public override string EnglishName => "UP2";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#up2";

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
