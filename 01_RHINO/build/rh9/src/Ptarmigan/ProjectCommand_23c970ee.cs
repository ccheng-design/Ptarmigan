using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_23c970ee : Command
  {
    public Guid CommandId { get; } = new Guid("23c970ee-0f46-4055-a507-60e0af115e9e");

    public ProjectCommand_23c970ee() { Instance = this; }

    public static ProjectCommand_23c970ee Instance { get; private set; }

    public override string EnglishName => "Ptarmigan";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#ptarmigan";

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
