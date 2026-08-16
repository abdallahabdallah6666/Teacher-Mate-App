using System.Collections.Generic;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public class SequenceViewModel
    {
        public SequenceModel Model { get; set; }
        public List<SectionViewModel> Sections { get; set; } = new();

        public SequenceViewModel(SequenceModel model)
        {
            Model = model;
            foreach (var sec in model.Sections)
            {
                Sections.Add(new SectionViewModel(sec));
            }
        }
    }

    public class SectionViewModel
    {
        public SectionModel Model { get; set; }
        public List<SessionViewModel> Sessions { get; set; } = new();

        public SectionViewModel(SectionModel model)
        {
            Model = model;
            foreach (var sess in model.Sessions)
            {
                Sessions.Add(new SessionViewModel(sess));
            }
        }
    }

    public class SessionViewModel
    {
        public SessionModel Model { get; set; }

        // UI-exclusive properties safely isolated here away from the DB project!
        public PlanningCellCard SundayCard { get; set; } = new();
        public PlanningCellCard MondayCard { get; set; } = new();
        public PlanningCellCard TuesdayCard { get; set; } = new();
        public PlanningCellCard WednesdayCard { get; set; } = new();
        public PlanningCellCard ThursdayCard { get; set; } = new();

        public SessionViewModel(SessionModel model)
        {
            Model = model;
        }
    }
}