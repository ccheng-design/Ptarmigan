using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_a4f0905d : Command
  {
    public Guid CommandId { get; } = new Guid("a4f0905d-c187-4565-97a6-57672e1f7f1a");

    public ProjectCommand_a4f0905d() { Instance = this; }

    public static ProjectCommand_a4f0905d Instance { get; private set; }

    public override string EnglishName => "NametoLayers";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#namestolayers";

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
