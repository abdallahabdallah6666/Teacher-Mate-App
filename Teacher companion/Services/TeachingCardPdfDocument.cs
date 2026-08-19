using HTMLQuestPDF.Extensions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Text.RegularExpressions;
using TeacherCompanion.Models;

namespace Teacher_companion.Services.Pdf
{
    public class TeachingCardPdfDocument : IDocument
    {
        private static readonly Regex HtmlTagRegex = new(@"<.*?>", RegexOptions.Compiled);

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

                // Header metadata summary block
                page.Header().ShowOnce().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text($"{SchoolName} - {GradeLevel}").Bold().FontSize(10);
                        col.Item().Text($"{SequenceTitle} > {SectionTitle} > {SessionTitle}").Italic().FontSize(9);
                    });
                    row.ConstantItem(150).AlignRight().Text($"Teacher: {TeacherName}").FontSize(9);
                });

                // Main Content Body
                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(10);

                    string rawHtml = !string.IsNullOrWhiteSpace(Card.HtmlContent)
                        ? Card.HtmlContent
                        : "<div><b>No content saved yet.</b></div>";

                    // Render HTML Content
                    col.Item().HTML(handler =>
                    {
                        handler.SetHtml(rawHtml);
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

        /// <summary>
        /// Helper utility to safely convert HTML string to plain text fallback if needed externally.
        /// </summary>
        public static string ConvertHtmlToPlainText(string html)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;

            // Replace line-break HTML elements with newline characters
            string text = Regex.Replace(html, @"(?i)<(br|p|div|tr|li)\b[^>]*>", "\n");
            text = HtmlTagRegex.Replace(text, string.Empty);
            return System.Net.WebUtility.HtmlDecode(text).Trim();
        }
    }
}