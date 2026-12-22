using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_8c973e5e : Command
  {
    public Guid CommandId { get; } = new Guid("8c973e5e-b9f2-48f3-9ebf-0f176126eaa1");

    public ProjectCommand_8c973e5e() { Instance = this; }

    public static ProjectCommand_8c973e5e Instance { get; private set; }

    public override string EnglishName => "UnhideAll";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#unhideall";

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
