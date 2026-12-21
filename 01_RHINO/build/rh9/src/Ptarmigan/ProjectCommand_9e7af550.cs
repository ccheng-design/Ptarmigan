using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_9e7af550 : Command
  {
    public Guid CommandId { get; } = new Guid("9e7af550-cbe8-411f-9f34-2aaa95149dcc");

    public ProjectCommand_9e7af550() { Instance = this; }

    public static ProjectCommand_9e7af550 Instance { get; private set; }

    public override string EnglishName => "BlockstoLayers";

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
