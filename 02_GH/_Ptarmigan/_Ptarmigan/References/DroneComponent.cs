using System;
using Grasshopper.Kernel;

namespace _Ptarmigan
{
    public abstract class DroneComponent : GH_Component
    {
        protected DroneComponent(string name, string nickname, string description, string category, string section)
            : base(name, nickname, description, category, section) { }

        protected sealed override void SolveInstance(IGH_DataAccess data)
        {
            try
            {
                SolveDrone(data);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException && ex is not AccessViolationException
                && ex is not OperationCanceledException)
            {
                // Preserve the full exception for Debug diagnostics, including nested loader errors.
                System.Diagnostics.Debug.WriteLine(ex);
                var cause = ex.GetBaseException();
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, Name + " — " + cause.GetType().Name + ": " + cause.Message);
            }
        }

        protected abstract void SolveDrone(IGH_DataAccess data);
    }
}
