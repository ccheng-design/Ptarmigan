using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_bf474591 : Command
  {
    public Guid CommandId { get; } = new Guid("bf474591-456f-48b9-b384-fd186f9134b7");

    public ProjectCommand_bf474591() { Instance = this; }

    public static ProjectCommand_bf474591 Instance { get; private set; }

    public override string EnglishName => "UP3";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#up3";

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
