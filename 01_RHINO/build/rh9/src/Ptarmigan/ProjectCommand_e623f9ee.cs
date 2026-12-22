using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_e623f9ee : Command
  {
    public Guid CommandId { get; } = new Guid("e623f9ee-6405-44be-a5f4-34afd4226e2e");

    public ProjectCommand_e623f9ee() { Instance = this; }

    public static ProjectCommand_e623f9ee Instance { get; private set; }

    public override string EnglishName => "MovetoNewLayer";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#movetonewlayer";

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
