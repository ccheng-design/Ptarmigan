using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_30e3ebe2 : Command
  {
    public Guid CommandId { get; } = new Guid("30e3ebe2-7875-49ec-ac72-6bee88110c3e");

    public ProjectCommand_30e3ebe2() { Instance = this; }

    public static ProjectCommand_30e3ebe2 Instance { get; private set; }

    public override string EnglishName => "ResetPageViews";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#resetpageviews";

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
