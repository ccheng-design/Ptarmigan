using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_64e83195 : Command
  {
    public Guid CommandId { get; } = new Guid("64e83195-bbca-4afb-b1b5-c8b14ad18b5c");

    public ProjectCommand_64e83195() { Instance = this; }

    public static ProjectCommand_64e83195 Instance { get; private set; }

    public override string EnglishName => "ZoomExtentInDetail";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#zoomextentindetail";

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
