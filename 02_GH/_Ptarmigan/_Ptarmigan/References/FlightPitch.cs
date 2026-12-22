using System;
using System.Collections.Generic;


namespace _Ptarmigan
{
    internal static class FlightPitch
    {
        internal static double[] Manual(IReadOnlyList<double> values, int count)
        {
            if (values.Count > 1 && values.Count != count)
                throw new ArgumentException("Supply one pitch or one per waypoint.");
            var angles = new double[count];
            for (int i = 0; i < count; i++)
            {
                double value = values.Count == 0 ? -20 : values[values.Count == 1 ? 0 : i];
                if (!double.IsFinite(value) || Math.Abs(value) > 180)
                    throw new ArgumentException($"Invalid pitch at waypoint {i + 1}.");
                angles[i] = value;
            }
            return angles;
        }
    }
}
