using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    // Saved world parts own their dates. A due review may offer work, but
    // never grants the worker a turn or advances the clock.
    internal interface IWorldAppointment
    {
        string AppointmentID { get; }
        int Due { get; } // negative when disabled
        void Review(int tick);
    }

    public partial class TurnManager
    {
        readonly List<IWorldAppointment> dueAppointments = new List<IWorldAppointment>();

        int NextWorkTick(int target)
        {
            if (HasScheduledWork) return TickCount + 1;
            if (this != Active || World == null) return target;
            foreach (var part in World.Parts)
                if (part is IWorldAppointment a && a.Due >= 0)
                    target = Math.Min(target, Math.Max(a.Due, TickCount + 1));
            return target;
        }

        void ReviewAppointments()
        {
            var owner = World;
            foreach (var part in owner.Parts)
                if (part is IWorldAppointment a && a.Due >= 0 && a.Due <= TickCount)
                    dueAppointments.Add(a);
            if (dueAppointments.Count == 0) return;
            try
            {
                dueAppointments.Sort((a, b) => string.CompareOrdinal(a.AppointmentID, b.AppointmentID));
                for (int i = 0; i < dueAppointments.Count; i++)
                {
                    var a = dueAppointments[i];
                    if (a is not Part part || part.ParentEntity != owner || a.Due < 0 || a.Due > TickCount
                        || string.IsNullOrEmpty(a.AppointmentID)
                        || i > 0 && dueAppointments[i - 1].AppointmentID == a.AppointmentID
                        || i + 1 < dueAppointments.Count && dueAppointments[i + 1].AppointmentID == a.AppointmentID)
                        continue;
                    a.Review(TickCount);
                }
            }
            finally { dueAppointments.Clear(); }
        }
    }
}
