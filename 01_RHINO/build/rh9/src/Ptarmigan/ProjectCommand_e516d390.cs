using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_e516d390 : Command
  {
    public Guid CommandId { get; } = new Guid("e516d390-dbeb-402e-a95e-bfb1a973d650");

    public ProjectCommand_e516d390() { Instance = this; }

    public static ProjectCommand_e516d390 Instance { get; private set; }

    public override string EnglishName => "DetailNumber";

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
