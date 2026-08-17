using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Net;
using System.Text;
using TeacherCompanion.Models;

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

        private static readonly string RedBorderColor = Colors.Red.Medium;

        public TeachingCardPdfDocument(
            TeachingCardModel card,
            string teacherName,
            string schoolName,
            string gradeLevel,
            string sequenceTitle,
            string sectionTitle,
            string sessionTitle)
        {
            Card = card ?? new TeachingCardModel();
            TeacherName = teacherName ?? string.Empty;
            SchoolName = schoolName ?? string.Empty;
            GradeLevel = gradeLevel ?? string.Empty;
            SequenceTitle = sequenceTitle ?? string.Empty;
            SectionTitle = sectionTitle ?? string.Empty;
            SessionTitle = sessionTitle ?? string.Empty;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.2f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontFamily("Arial"));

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
                        table.Cell().Element(ApplyCellBorder).Padding(5).Row(r =>
                        {
                            r.RelativeItem().Text(t => { t.Span("Teacher: ").Bold(); t.Span(TeacherName); });
                            r.RelativeItem().Text(t => { t.Span("School: ").Bold(); t.Span(SchoolName); });
                            r.RelativeItem().AlignRight().Text(t => { t.Span("Level: ").Bold(); t.Span(GradeLevel); });
                        });

                        // Row 2: Sequence & Section
                        table.Cell().Element(ApplyCellBorder).Row(r =>
                        {
                            r.RelativeItem(1).BorderRight(1).BorderColor(RedBorderColor).Padding(5)
                                .Text(t => { t.Span("Sequence: ").Bold(); t.Span(SequenceTitle); });

                            r.RelativeItem(1).Padding(5)
                                .Text(t => { t.Span("Section: ").Bold(); t.Span(SectionTitle); });
                        });

                        // Row 3: Session & Domains
                        table.Cell().Element(ApplyCellBorder).Row(r =>
                        {
                            r.RelativeItem(1).BorderRight(1).BorderColor(RedBorderColor).Padding(5)
                                .Text(t => { t.Span("Session: ").Bold(); t.Span(SessionTitle); });

                            r.RelativeItem(1).Padding(5)
                                .Text(t => { t.Span("Domains: ").Bold(); t.Span(Card.Domains ?? string.Empty); });
                        });

                        // Row 4: Target Competence
                        table.Cell().Element(ApplyCellBorder).Padding(5).Text(t =>
                        {
                            t.Span("Target Competence: ").Bold();
                            t.Span(Card.TargetCompetence ?? string.Empty);
                        });

                        // Row 5: Session Objective
                        table.Cell().Element(ApplyCellBorder).Padding(5).Text(t =>
                        {
                            t.Span("Session Objective: ").Bold();
                            t.Span(Card.SessionObjective ?? string.Empty);
                        });

                        // Row 6: Subsidiary Objective
                        table.Cell().Element(ApplyCellBorder).Padding(5).Text(t =>
                        {
                            t.Span("Subsidiary Objective: ").Bold();
                            t.Span(Card.SubsidiaryObjective ?? string.Empty);
                        });

                        // Row 7: Anticipated Problems
                        table.Cell().Element(ApplyCellBorder).Padding(5).Text(t =>
                        {
                            t.Span("Anticipated Problems: ").Bold();
                            t.Span(Card.AnticipatedProblems ?? string.Empty);
                        });

                        // Row 8: Solutions
                        table.Cell().Element(ApplyCellBorder).Padding(5).Text(t =>
                        {
                            t.Span("Solutions: ").Bold();
                            t.Span(Card.Solutions ?? string.Empty);
                        });

                        // Row 9: Materials
                        table.Cell().Element(ApplyCellBorder).Padding(5).Text(t =>
                        {
                            t.Span("Materials: ").Bold();
                            t.Span(Card.Materials ?? string.Empty);
                        });

                        // Row 10: Cross Curricular Competences
                        table.Cell().Element(ApplyCellBorder).Row(r =>
                        {
                            r.ConstantItem(28)
                                .BorderRight(1)
                                .BorderColor(RedBorderColor)
                                .Padding(2)
                                .AlignCenter()
                                .AlignMiddle()
                                .RotateLeft()
                                .Text("Cross curricular competences")
                                .Bold()
                                .FontSize(8.5f);

                            r.RelativeItem().Padding(5).Column(c =>
                            {
                                c.Spacing(3);
                                c.Item().Text(t => { t.Span("• Intellectual competency: ").Bold(); t.Span(Card.IntellectualCompetency ?? string.Empty); });
                                c.Item().Text(t => { t.Span("• Methodological competency: ").Bold(); t.Span(Card.MethodologicalCompetency ?? string.Empty); });
                                c.Item().Text(t => { t.Span("• Communicative competency: ").Bold(); t.Span(Card.CommunicativeCompetency ?? string.Empty); });
                                c.Item().Text(t => { t.Span("• Personal and social competency: ").Bold(); t.Span(Card.PersonalSocialCompetency ?? string.Empty); });
                            });
                        });
                    });

                    // =========================================================================
                    // TABLE 2: PROCEDURE TIMELINE (45 MINUTES)
                    // =========================================================================
                    col.Item().ShowEntire().Table(procedureTable =>
                    {
                        procedureTable.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(55);  // Timing
                            columns.ConstantColumn(110); // Procedure Phase
                            columns.RelativeColumn();    // Teacher / Learner Activities
                            columns.ConstantColumn(65);  // Interaction
                        });

                        // Table 2 Header
                        procedureTable.Header(header =>
                        {
                            header.Cell().Element(ApplyCellBorder).Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text("Timing").Bold();
                            header.Cell().Element(ApplyCellBorder).Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text("Procedure").Bold();
                            header.Cell().Element(ApplyCellBorder).Background(Colors.Grey.Lighten3).Padding(4).Text("Teacher / Learner Activities").Bold();
                            header.Cell().Element(ApplyCellBorder).Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text("Interaction").Bold();
                        });

                        // Step 1: Warmer
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).AlignCenter().Text(Card.WarmerTiming ?? string.Empty);
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).Text("Warmer").Bold();
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).Text(Card.WarmerActivities ?? string.Empty);
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).AlignCenter().Text(Card.WarmerInteraction ?? string.Empty);

                        // Step 2: Install Resources
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).AlignCenter().Text(Card.InstallTiming ?? string.Empty);
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).Text("Install Resources").Bold();
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).Text(Card.InstallActivities ?? string.Empty);
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).AlignCenter().Text(Card.InstallInteraction ?? string.Empty);

                        // Step 3: Assessment
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).AlignCenter().Text(Card.AssessmentTiming ?? string.Empty);
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).Text("Assessment").Bold();
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).Text(Card.AssessmentActivities ?? string.Empty);
                        procedureTable.Cell().Element(ApplyCellBorder).Padding(4).AlignCenter().Text(Card.AssessmentInteraction ?? string.Empty);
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

        private static IContainer ApplyCellBorder(IContainer container)
        {
            return container
                .Border(1)
                .BorderColor(RedBorderColor);
        }

        // =========================================================================
        // HTML CONVERTER HELPER METHOD FOR TEXT EDITOR
        // =========================================================================
        public static string ConvertCardToHtml(
    TeachingCardModel card,
    string teacherName,
    string schoolName,
    string gradeLevel,
    string sequenceTitle,
    string sectionTitle,
    string sessionTitle)
        {
            var html = new StringBuilder();

            card ??= new TeachingCardModel();

            // Table Styles for Clean Red Border Matching QuestPDF Theme
            string tableStyle = "width: 100%; border-collapse: collapse; border: 1px solid #e53935; font-family: Arial; font-size: 13px; margin-bottom: 15px;";
            string cellStyle = "border: 1px solid #e53935; padding: 6px;";
            string headerCellStyle = "border: 1px solid #e53935; background-color: #f5f5f5; padding: 6px; text-align: center; font-weight: bold;";

            // Metadata & Information Table (Table 1)
            html.Append($"<table style=\"{tableStyle}\">");
            html.Append("<tbody>");

            // Row 1
            html.Append("<tr>");
            html.Append($"<td style=\"{cellStyle}\"><strong>Teacher:</strong> {WebUtility.HtmlEncode(teacherName)}</td>");
            html.Append($"<td style=\"{cellStyle}\"><strong>School:</strong> {WebUtility.HtmlEncode(schoolName)}</td>");
            html.Append($"<td style=\"{cellStyle}; text-align: right;\"><strong>Level:</strong> {WebUtility.HtmlEncode(gradeLevel)}</td>");
            html.Append("</tr>");

            // Row 2
            html.Append("<tr>");
            html.Append($"<td colspan=\"2\" style=\"{cellStyle}\"><strong>Sequence:</strong> {WebUtility.HtmlEncode(sequenceTitle)}</td>");
            html.Append($"<td style=\"{cellStyle}\"><strong>Section:</strong> {WebUtility.HtmlEncode(sectionTitle)}</td>");
            html.Append("</tr>");

            // Row 3
            html.Append("<tr>");
            html.Append($"<td colspan=\"2\" style=\"{cellStyle}\"><strong>Session:</strong> {WebUtility.HtmlEncode(sessionTitle)}</td>");
            html.Append($"<td style=\"{cellStyle}\"><strong>Domains:</strong> {WebUtility.HtmlEncode(card.Domains)}</td>");
            html.Append("</tr>");

            // Row 4-9: Single cell rows for objectives and notes
            string[] objectiveRows = {
        $"<strong>Target Competence:</strong> {WebUtility.HtmlEncode(card.TargetCompetence)}",
        $"<strong>Session Objective:</strong> {WebUtility.HtmlEncode(card.SessionObjective)}",
        $"<strong>Subsidiary Objective:</strong> {WebUtility.HtmlEncode(card.SubsidiaryObjective)}",
        $"<strong>Anticipated Problems:</strong> {WebUtility.HtmlEncode(card.AnticipatedProblems)}",
        $"<strong>Solutions:</strong> {WebUtility.HtmlEncode(card.Solutions)}",
        $"<strong>Materials:</strong> {WebUtility.HtmlEncode(card.Materials)}"
    };

            foreach (var rowText in objectiveRows)
            {
                html.Append($"<tr><td colspan=\"3\" style=\"{cellStyle}\">{rowText}</td></tr>");
            }

            // Row 10: Cross Curricular Competences
            html.Append("<tr>");
            html.Append($"<td style=\"{cellStyle}; text-align: center; font-weight: bold; background-color: #fcfcfc; width: 35px;\">C<br/>r<br/>o<br/>s<br/>s</td>");
            html.Append($"<td colspan=\"2\" style=\"{cellStyle}\">");
            html.Append("<strong>Cross curricular competences:</strong><br/>");
            html.Append($"&bull; <strong>Intellectual competency:</strong> {WebUtility.HtmlEncode(card.IntellectualCompetency)}<br/>");
            html.Append($"&bull; <strong>Methodological competency:</strong> {WebUtility.HtmlEncode(card.MethodologicalCompetency)}<br/>");
            html.Append($"&bull; <strong>Communicative competency:</strong> {WebUtility.HtmlEncode(card.CommunicativeCompetency)}<br/>");
            html.Append($"&bull; <strong>Personal and social competency:</strong> {WebUtility.HtmlEncode(card.PersonalSocialCompetency)}");
            html.Append("</td>");
            html.Append("</tr>");

            html.Append("</tbody>");
            html.Append("</table>");

            html.Append("<br/><h3>Procedure Timeline</h3>");

            // Procedure Timeline Table (Table 2)
            html.Append($"<table style=\"{tableStyle}\">");
            html.Append("<thead>");
            html.Append("<tr>");
            html.Append($"<th style=\"{headerCellStyle}; width: 60px;\">Timing</th>");
            html.Append($"<th style=\"{headerCellStyle}; width: 110px;\">Procedure</th>");
            html.Append($"<th style=\"{headerCellStyle}\">Teacher / Learner Activities</th>");
            html.Append($"<th style=\"{headerCellStyle}; width: 70px;\">Interaction</th>");
            html.Append("</tr>");
            html.Append("</thead>");
            html.Append("<tbody>");

            // Helper Action row builder
            void AddProcedureRow(string timing, string procedure, string activities, string interaction)
            {
                html.Append("<tr>");
                html.Append($"<td style=\"{cellStyle}; text-align: center;\">{WebUtility.HtmlEncode(timing)}</td>");
                html.Append($"<td style=\"{cellStyle}; font-weight: bold;\">{WebUtility.HtmlEncode(procedure)}</td>");
                html.Append($"<td style=\"{cellStyle}\">{WebUtility.HtmlEncode(activities)}</td>");
                html.Append($"<td style=\"{cellStyle}; text-align: center;\">{WebUtility.HtmlEncode(interaction)}</td>");
                html.Append("</tr>");
            }

            AddProcedureRow(card.WarmerTiming, "Warmer", card.WarmerActivities, card.WarmerInteraction);
            AddProcedureRow(card.InstallTiming, "Install Resources", card.InstallActivities, card.InstallInteraction);
            AddProcedureRow(card.AssessmentTiming, "Assessment", card.AssessmentActivities, card.AssessmentInteraction);

            html.Append("</tbody>");
            html.Append("</table>");

            return html.ToString();
        }
    }
}