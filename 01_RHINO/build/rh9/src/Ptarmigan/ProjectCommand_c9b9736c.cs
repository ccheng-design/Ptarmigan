using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_c9b9736c : Command
  {
    public Guid CommandId { get; } = new Guid("c9b9736c-9f9d-4d68-b128-25e750fc17f4");

    public ProjectCommand_c9b9736c() { Instance = this; }

    public static ProjectCommand_c9b9736c Instance { get; private set; }

    public override string EnglishName => "DetailLock";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#detaillock";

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
