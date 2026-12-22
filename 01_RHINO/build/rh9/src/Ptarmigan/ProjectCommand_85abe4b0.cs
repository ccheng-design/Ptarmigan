using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_85abe4b0 : Command
  {
    public Guid CommandId { get; } = new Guid("85abe4b0-276b-47c4-9390-eb5e4b3de3d1");

    public ProjectCommand_85abe4b0() { Instance = this; }

    public static ProjectCommand_85abe4b0 Instance { get; private set; }

    public override string EnglishName => "AutoName";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#autoname";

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
