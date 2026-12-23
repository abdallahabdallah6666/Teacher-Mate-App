using System.Collections.Generic;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
	public class SequenceViewModel
	{
		public IErrorOverlayService ErrorOverlayService { get; }
		public SequenceModel Model { get; set; }
		public List<SectionViewModel> Sections { get; set; } = new();

		public SequenceViewModel(
			SequenceModel model,
			IErrorOverlayService? errorOverlayService = null)
		{
			ErrorOverlayService = errorOverlayService ?? Services.ErrorOverlayService.Instance;
			Model = model;
			foreach (var sec in model.Sections)
			{
				Sections.Add(new SectionViewModel(sec, ErrorOverlayService));
			}
		}
	}

	public class SectionViewModel
	{
		public IErrorOverlayService ErrorOverlayService { get; }
		public SectionModel Model { get; set; }
		public List<SessionViewModel> Sessions { get; set; } = new();

		public SectionViewModel(
			SectionModel model,
			IErrorOverlayService? errorOverlayService = null)
		{
			ErrorOverlayService = errorOverlayService ?? Services.ErrorOverlayService.Instance;
			Model = model;
			foreach (var sess in model.Sessions)
			{
				Sessions.Add(new SessionViewModel(sess, ErrorOverlayService));
			}
		}
	}

	public class SessionViewModel
	{
		public IErrorOverlayService ErrorOverlayService { get; }
		public SessionModel Model { get; set; }

		// UI-exclusive properties safely isolated here away from the DB project!
		public PlanningCellCard SundayCard { get; set; } = new();
		public PlanningCellCard MondayCard { get; set; } = new();
		public PlanningCellCard TuesdayCard { get; set; } = new();
		public PlanningCellCard WednesdayCard { get; set; } = new();
		public PlanningCellCard ThursdayCard { get; set; } = new();

		public SessionViewModel(
			SessionModel model,
			IErrorOverlayService? errorOverlayService = null)
		{
			ErrorOverlayService = errorOverlayService ?? Services.ErrorOverlayService.Instance;
			Model = model;
		}
	}
}