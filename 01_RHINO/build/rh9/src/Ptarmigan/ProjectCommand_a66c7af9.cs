using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_a66c7af9 : Command
  {
    public Guid CommandId { get; } = new Guid("a66c7af9-8fc9-4116-9ec3-cdea28c7e2b9");

    public ProjectCommand_a66c7af9() { Instance = this; }

    public static ProjectCommand_a66c7af9 Instance { get; private set; }

    public override string EnglishName => "DetailName";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#detailname";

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
