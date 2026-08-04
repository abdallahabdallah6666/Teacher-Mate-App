using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using Teacher_companion.Models;

namespace Teacher_companion.Services.Pdf
{
	public class TeachingCardPdfDocument : IDocument
	{
		public TeachingCardModel Card { get; }
		public string TeacherName { get; }
		public string SchoolName { get; }
		public string GradeLevel { get; }
		public string SequenceTitle { get; }
		public string SectionTitle { get; }
		public string SessionTitle { get; }

		public TeachingCardPdfDocument(
			TeachingCardModel card,
			string teacherName,
			string schoolName,
			string gradeLevel,
			string sequenceTitle,
			string sectionTitle,
			string sessionTitle)
		{
			Card = card;
			TeacherName = teacherName;
			SchoolName = schoolName;
			GradeLevel = gradeLevel;
			SequenceTitle = sequenceTitle;
			SectionTitle = sectionTitle;
			SessionTitle = sessionTitle;
		}

		public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

		public void Compose(IDocumentContainer container)
		{
			container.Page(page =>
			{
				page.Size(PageSizes.A4);
				page.Margin(1.2f,Unit.Centimetre);
				page.PageColor(Colors.White);
				page.DefaultTextStyle(x => x.FontSize(9.5f).FontFamily("Arial"));

				var redBorder = Colors.Red.Medium;

				page.Content().Column(col =>
				{
					col.Spacing(10);

					// =========================================================================
					// TABLE 1: METADATA, OBJECTIVES & COMPETENCIES
					// =========================================================================
					col.Item().Table(table =>
					{
						table.ColumnsDefinition(columns =>
						{
							columns.RelativeColumn();
						});

						// Row 1: Teacher, School, Level
						table.Cell().Border(1).BorderColor(redBorder).Padding(5).Row(r =>
						{
							r.RelativeItem().Text(t => { t.Span("Teacher: ").Bold(); t.Span(TeacherName); });
							r.RelativeItem().Text(t => { t.Span("School: ").Bold(); t.Span(SchoolName); });
							r.RelativeItem().AlignRight().Text(t => { t.Span("Level: ").Bold(); t.Span(GradeLevel); });
						});

						// Row 2: Sequence & Section (50% / 50% Column Split)
						table.Cell().Border(1).BorderColor(redBorder).Padding(0).Row(r =>
						{
							r.RelativeItem(1).BorderRight(1).BorderColor(redBorder).Padding(5)
								.Text(t => { t.Span("Sequence One: ").Bold(); t.Span(SequenceTitle); });

							r.RelativeItem(1).Padding(5)
								.Text(t => { t.Span("Section 01: ").Bold(); t.Span(SectionTitle); });
						});

						// Row 3: Session & Domains (50% / 50% Column Split)
						table.Cell().Border(1).BorderColor(redBorder).Padding(0).Row(r =>
						{
							r.RelativeItem(1).BorderRight(1).BorderColor(redBorder).Padding(5)
								.Text(t => { t.Span("Session 01: ").Bold(); t.Span(SessionTitle); });

							r.RelativeItem(1).Padding(5)
								.Text(t => { t.Span("Domains: ").Bold(); t.Span(Card.Domains); });
						});

						// Row 4: Target Competence
						table.Cell().Border(1).BorderColor(redBorder).Padding(5).Text(t =>
						{
							t.Span("Target Competence: ").Bold();
							t.Span(Card.TargetCompetence);
						});

						// Row 5: Session Objective
						table.Cell().Border(1).BorderColor(redBorder).Padding(5).Text(t =>
						{
							t.Span("Session Objective: ").Bold();
							t.Span(Card.SessionObjective);
						});

						// Row 6: Subsidiary Objective
						table.Cell().Border(1).BorderColor(redBorder).Padding(5).Text(t =>
						{
							t.Span("Subsidiary Objective: ").Bold();
							t.Span(Card.SubsidiaryObjective);
						});

						// Row 7: Anticipated Problems (Dedicated Row)
						table.Cell().Border(1).BorderColor(redBorder).Padding(5).Text(t =>
						{
							t.Span("Anticipated Problems: ").Bold();
							t.Span(Card.AnticipatedProblems);
						});

						// Row 8: Solutions (Dedicated Row)
						table.Cell().Border(1).BorderColor(redBorder).Padding(5).Text(t =>
						{
							t.Span("Solutions: ").Bold();
							t.Span(Card.Solutions);
						});

						// Row 9: Materials
						table.Cell().Border(1).BorderColor(redBorder).Padding(5).Text(t =>
						{
							t.Span("Materials: ").Bold();
							t.Span(Card.Materials);
						});

						// Row 10: Cross Curricular Competences (Vertical Left Header Cell + 4 Content Lines)
						table.Cell().Border(1).BorderColor(redBorder).Padding(0).Row(r =>
						{
							// Vertical Narrow Header Cell
							r.ConstantItem(28)
								.BorderRight(1)
								.BorderColor(redBorder)
								.Padding(2)
								.AlignCenter()
								.AlignMiddle()
								.RotateLeft()
								.Text("Cross curricular competences")
								.Bold()
								.FontSize(8.5f);

							// Content Cell with the 4 Competency Lines
							r.RelativeItem().Padding(5).Column(c =>
							{
								c.Spacing(3);
								c.Item().Text(t => { t.Span("• Intellectual competency: ").Bold(); t.Span(Card.IntellectualCompetency); });
								c.Item().Text(t => { t.Span("• Methodological competency: ").Bold(); t.Span(Card.MethodologicalCompetency); });
								c.Item().Text(t => { t.Span("• Communicative competency: ").Bold(); t.Span(Card.CommunicativeCompetency); });
								c.Item().Text(t => { t.Span("• Personal and social competency: ").Bold(); t.Span(Card.PersonalSocialCompetency); });
							});
						});
					});

					// =========================================================================
					// TABLE 2: PROCEDURE TIMELINE (45 MINUTES)
					// =========================================================================
					col.Item().Table(procedureTable =>
					{
						procedureTable.ColumnsDefinition(columns =>
						{
							columns.ConstantColumn(50);  // Timing
							columns.ConstantColumn(100); // Procedure Phase
							columns.RelativeColumn();    // Teacher / Learner Activities
							columns.ConstantColumn(65);  // Interaction
						});

						// Table 2 Header
						procedureTable.Header(header =>
						{
							header.Cell().Border(1).BorderColor(redBorder).Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text("Timing").Bold();
							header.Cell().Border(1).BorderColor(redBorder).Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text("Procedure").Bold();
							header.Cell().Border(1).BorderColor(redBorder).Background(Colors.Grey.Lighten3).Padding(4).Text("Teacher / Learner Activities").Bold();
							header.Cell().Border(1).BorderColor(redBorder).Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text("Interaction").Bold();
						});

						// Step 1: Warmer
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).AlignCenter().Text(Card.WarmerTiming);
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).Text("Warmer").Bold();
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).Text(Card.WarmerActivities);
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).AlignCenter().Text(Card.WarmerInteraction);

						// Step 2: Install Resources
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).AlignCenter().Text(Card.InstallTiming);
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).Text("Install Resources").Bold();
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).Text(Card.InstallActivities);
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).AlignCenter().Text(Card.InstallInteraction);

						// Step 3: Assessment
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).AlignCenter().Text(Card.AssessmentTiming);
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).Text("Assessment").Bold();
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).Text(Card.AssessmentActivities);
						procedureTable.Cell().Border(1).BorderColor(redBorder).Padding(4).AlignCenter().Text(Card.AssessmentInteraction);
					});
				});

				// Footer Page Number
				page.Footer().AlignRight().Text(x =>
				{
					x.Span("Page ");
					x.CurrentPageNumber();
					x.Span(" of ");
					x.TotalPages();
				});
			});
		}
	}
}