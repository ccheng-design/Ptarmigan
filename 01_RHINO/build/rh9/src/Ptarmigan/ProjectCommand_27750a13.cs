using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_27750a13 : Command
  {
    public Guid CommandId { get; } = new Guid("27750a13-01bb-4038-9766-4ef6086e3109");

    public ProjectCommand_27750a13() { Instance = this; }

    public static ProjectCommand_27750a13 Instance { get; private set; }

    public override string EnglishName => "Scale1DIncrement";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#scale1dincrement";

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
