using HTMLQuestPDF.Extensions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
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
                page.Margin(1.0f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontFamily("Arial").FontColor(Colors.Grey.Darken3));

                // Main Content Body rendering the HTML string via QuestPDF.HTML
                page.Content().PaddingVertical(5).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().HTML(handler =>
                    {
                        string htmlToRender = !string.IsNullOrWhiteSpace(Card.HtmlContent)
                            ? Card.HtmlContent
                            : "<div><b>No HTML content saved yet.</b></div>";

                        handler.SetHtml(htmlToRender);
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