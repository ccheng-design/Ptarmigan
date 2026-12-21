using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_f58b12ea : Command
  {
    public Guid CommandId { get; } = new Guid("f58b12ea-61db-4ce6-81bc-bd293a6b0f9d");

    public ProjectCommand_f58b12ea() { Instance = this; }

    public static ProjectCommand_f58b12ea Instance { get; private set; }

    public override string EnglishName => "SelSameLength";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#selsamelength";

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
