using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_01a9e62b : Command
  {
    public Guid CommandId { get; } = new Guid("01a9e62b-0b40-4ec4-8a66-11ca24c77bf9");

    public ProjectCommand_01a9e62b() { Instance = this; }

    public static ProjectCommand_01a9e62b Instance { get; private set; }

    public override string EnglishName => "SelDetailsInDoc";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#seldetailsindoc";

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
