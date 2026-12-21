using System;

using Rhino;
using Rhino.Commands;

namespace RhinoCodePlatform.Rhino3D.Projects.Plugin
{
  [CommandStyle(Rhino.Commands.Style.ScriptRunner)]
  public class ProjectCommand_2395f5f9 : Command
  {
    public Guid CommandId { get; } = new Guid("2395f5f9-dc9f-4248-b681-b12006b383e7");

    public ProjectCommand_2395f5f9() { Instance = this; }

    public static ProjectCommand_2395f5f9 Instance { get; private set; }

    public override string EnglishName => "CopyViewFromDetail";

    protected override string CommandContextHelpUrl => "https://clarkchengdesign.gitbook.io/documentation#copyviewfromdetail";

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
