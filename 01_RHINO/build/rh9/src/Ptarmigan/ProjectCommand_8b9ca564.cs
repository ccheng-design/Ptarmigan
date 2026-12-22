using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_8b9ca564 : Command
  {
    public Guid CommandId { get; } = new Guid("8b9ca564-ade5-4230-9700-290ea3c71566");

    public ProjectCommand_8b9ca564() { Instance = this; }

    public static ProjectCommand_8b9ca564 Instance { get; private set; }

    public override string EnglishName => "RandomColors";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#random-colors";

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
