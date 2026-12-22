using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_cd3ea525 : Command
  {
    public Guid CommandId { get; } = new Guid("cd3ea525-4701-436a-a335-9ebc338e3925");

    public ProjectCommand_cd3ea525() { Instance = this; }

    public static ProjectCommand_cd3ea525 Instance { get; private set; }

    public override string EnglishName => "DetailScaleFactor";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#detailscalefactor";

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
