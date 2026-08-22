using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using TeacherCompanion.Models;

namespace Teacher_companion.Services.Pdf
{
    public class PlanningPdfDocument : IDocument
    {
        public string Title { get; }
        public string TeacherName { get; }
        public string SchoolName { get; }
        public string AcademicYear { get; }
        public List<FinalScheduleSlot> ScheduleSlots { get; }

        private record PeriodInfo(
            string Name,
            string TimeRange,
            TimeSpan Start,
            TimeSpan End,
            float Height);

        private record SessionRenderInfo(
            FinalScheduleSlot Slot,
            TimeSpan Start,
            TimeSpan End,
            double Duration);

        private readonly List<PeriodInfo> _periods = new()
        {
            new(
                "Period 1",
                "08:00 - 09:30",
                new TimeSpan(8, 0, 0),
                new TimeSpan(9, 30, 0),
                105f),

            new(
                "Period 2",
                "09:45 - 11:15",
                new TimeSpan(9, 45, 0),
                new TimeSpan(11, 15, 0),
                105f),

            new(
                "Period 3",
                "13:00 - 15:00",
                new TimeSpan(13, 0, 0),
                new TimeSpan(15, 0, 0),
                125f)
        };

        private readonly DayOfWeek[] _days =
        {
            DayOfWeek.Sunday,
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday
        };

        public PlanningPdfDocument(
            string title,
            string teacherName,
            string schoolName,
            string academicYear,
            IEnumerable<FinalScheduleSlot> scheduleSlots)
        {
            Title = string.IsNullOrWhiteSpace(title)
                ? "Weekly Schedule"
                : title;

            TeacherName = teacherName ?? string.Empty;
            SchoolName = schoolName ?? string.Empty;
            AcademicYear = academicYear ?? string.Empty;

            ScheduleSlots = scheduleSlots?
                .Where(x => x != null)
                .ToList()
                ?? new List<FinalScheduleSlot>();
        }

        public DocumentMetadata GetMetadata()
        {
            return DocumentMetadata.Default;
        }

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());

                page.Margin(0.8f, Unit.Centimetre);

                page.PageColor(Colors.White);

                page.DefaultTextStyle(style => style
                    .FontFamily("Arial")
                    .FontSize(8.5f)
                    .FontColor("#0F172A"));

                ComposeHeader(page);

                page.Content()
                    .PaddingTop(4)
                    .Element(ComposeScheduleGrid);

                ComposeFooter(page);
            });
        }

        // ============================================================
        // HEADER
        // ============================================================

        private void ComposeHeader(PageDescriptor page)
        {
            page.Header()
                .PaddingBottom(8)
                .Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem()
                            .Column(left =>
                            {
                                if (!string.IsNullOrWhiteSpace(SchoolName))
                                {
                                    left.Item()
                                        .Text(SchoolName)
                                        .FontSize(11)
                                        .Bold()
                                        .FontColor("#475569");
                                }

                                left.Item()
                                    .PaddingTop(1)
                                    .Text(Title)
                                    .FontSize(17)
                                    .Bold()
                                    .FontColor("#0F172A");
                            });

                        row.ConstantItem(210)
                            .AlignRight()
                            .Column(right =>
                            {
                                if (!string.IsNullOrWhiteSpace(TeacherName))
                                {
                                    right.Item()
                                        .Text($"Teacher: {TeacherName}")
                                        .FontSize(9)
                                        .Bold()
                                        .FontColor("#334155");
                                }

                                if (!string.IsNullOrWhiteSpace(AcademicYear))
                                {
                                    right.Item()
                                        .PaddingTop(2)
                                        .Text($"Academic Year: {AcademicYear}")
                                        .FontSize(8.5f)
                                        .FontColor("#64748B");
                                }
                            });
                    });

                    header.Item()
                        .PaddingTop(6)
                        .LineHorizontal(1)
                        .LineColor("#CBD5E1");
                });
        }

        // ============================================================
        // MAIN SCHEDULE GRID
        // ============================================================

        private void ComposeScheduleGrid(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(105);

                    foreach (var _ in _days)
                    {
                        columns.RelativeColumn();
                    }
                });

                ComposeTableHeader(table);

                for (int i = 0; i < _periods.Count; i++)
                {
                    var period = _periods[i];

                    ComposePeriodRow(
                        table,
                        period);

                    if (i < _periods.Count - 1)
                    {
                        var nextPeriod = _periods[i + 1];

                        ComposeBreakRow(
                            table,
                            period.End,
                            nextPeriod.Start);
                    }
                }
            });
        }

        // ============================================================
        // TABLE HEADER
        // ============================================================

        private void ComposeTableHeader(
            TableDescriptor table)
        {
            table.Header(header =>
            {
                AddHeaderCell(
                    header.Cell(),
                    "PERIOD / DAY");

                foreach (var day in _days)
                {
                    AddHeaderCell(
                        header.Cell(),
                        GetDayName(day));
                }
            });
        }

        // ============================================================
        // PERIOD ROW
        // ============================================================

        private void ComposePeriodRow(
            TableDescriptor table,
            PeriodInfo period)
        {
            // --------------------------------------------------------
            // Period information
            // --------------------------------------------------------

            table.Cell()
                .Background("#F8FAFC")
                .Border(1)
                .BorderColor("#CBD5E1")
                .Height(period.Height)
                .Padding(6)
                .AlignCenter()
                .AlignMiddle()
                .Column(column =>
                {
                    column.Item()
                        .Text(period.Name)
                        .FontSize(9.5f)
                        .Bold()
                        .FontColor("#0F172A")
                        .AlignCenter();

                    column.Item()
                        .PaddingTop(3)
                        .Text(period.TimeRange)
                        .FontSize(8)
                        .FontColor("#64748B")
                        .AlignCenter();
                });

            // --------------------------------------------------------
            // Day columns
            // --------------------------------------------------------

            foreach (var day in _days)
            {
                var slots = GetSlotsForPeriod(
                    day,
                    period);

                ComposeDayCell(
                    table.Cell(),
                    slots,
                    period);
            }
        }

        // ============================================================
        // BREAK ROW
        // ============================================================

        private void ComposeBreakRow(
            TableDescriptor table,
            TimeSpan breakStart,
            TimeSpan breakEnd)
        {
            string breakText =
                $"BREAK\n{FormatTime(breakStart)} – {FormatTime(breakEnd)}";

            // --------------------------------------------------------
            // First column
            // --------------------------------------------------------

            table.Cell()
                .Background("#F8FAFC")
                .BorderLeft(1)
                .BorderRight(1)
                .BorderColor("#CBD5E1")
                .Height(20)
                .PaddingVertical(2)
                .AlignCenter()
                .AlignMiddle()
                .Text(breakText)
                .FontSize(6.5f)
                .Bold()
                .FontColor("#64748B")
                .AlignCenter();

            // --------------------------------------------------------
            // Five day columns combined
            // --------------------------------------------------------

            table.Cell()
                .ColumnSpan(5)
                .Background("#F8FAFC")
                .BorderLeft(1)
                .BorderRight(1)
                .BorderColor("#CBD5E1")
                .Height(20)
                .PaddingHorizontal(5)
                .AlignMiddle()
                .Row(row =>
                {
                    // Left strike line
                    row.RelativeItem()
                        .AlignMiddle()
                        .LineHorizontal(1)
                        .LineColor("#CBD5E1");

                    // Center label
                    row.ConstantItem(82)
                        .PaddingHorizontal(7)
                        .AlignCenter()
                        .AlignMiddle()
                        .Text("— BREAK —")
                        .FontSize(6.5f)
                        .Bold()
                        .FontColor("#94A3B8")
                        .AlignCenter();

                    // Right strike line
                    row.RelativeItem()
                        .AlignMiddle()
                        .LineHorizontal(1)
                        .LineColor("#CBD5E1");
                });
        }

        // ============================================================
        // DAY CELL
        // ============================================================

        private void ComposeDayCell(
            IContainer cell,
            List<FinalScheduleSlot> slots,
            PeriodInfo period)
        {
            const float cellPadding = 2f;
            const float cardPadding = 1f;
            const float gap = 2f;

            float usableHeight =
                period.Height -
                (cellPadding * 2);

            var cellContainer = cell
                .Background(Colors.White)
                .Border(1)
                .BorderColor("#CBD5E1")
                .Height(period.Height)
                .Padding(cellPadding);

            // --------------------------------------------------------
            // No session
            // --------------------------------------------------------

            if (slots.Count == 0)
            {
                cellContainer
                    .AlignCenter()
                    .AlignMiddle()
                    .Text("—")
                    .FontSize(8)
                    .FontColor("#CBD5E1");

                return;
            }

            // --------------------------------------------------------
            // Clamp sessions to period
            // --------------------------------------------------------

            var sessions = slots
                .Select(slot =>
                {
                    var start =
                        slot.StartTime < period.Start
                            ? period.Start
                            : slot.StartTime;

                    var end =
                        slot.EndTime > period.End
                            ? period.End
                            : slot.EndTime;

                    var duration =
                        (end - start).TotalMinutes;

                    return new SessionRenderInfo(
                        slot,
                        start,
                        end,
                        duration);
                })
                .Where(x => x.Duration > 0)
                .OrderBy(x => x.Start)
                .ToList();

            if (sessions.Count == 0)
                return;

            // --------------------------------------------------------
            // Full period duration
            //
            // This is intentionally NOT based on the number of
            // sessions.
            //
            // 60-minute session inside 90-minute period:
            //
            // 60 / 90 = 66.67%
            // --------------------------------------------------------

            double periodDuration =
                (period.End - period.Start).TotalMinutes;

            if (periodDuration <= 0)
                return;

            float totalGaps =
                sessions.Count > 1
                    ? gap * (sessions.Count - 1)
                    : 0;

            float availableHeight =
                Math.Max(
                    1,
                    usableHeight - totalGaps);

            cellContainer.Column(column =>
            {
                double consumedDuration = 0;

                for (int i = 0;
                     i < sessions.Count;
                     i++)
                {
                    var session =
                        sessions[i];

                    // ------------------------------------------------
                    // Proportional height
                    // ------------------------------------------------

                    float cardHeight =
                        (float)(
                            session.Duration /
                            periodDuration *
                            availableHeight);

                    cardHeight =
                        Math.Max(
                            1,
                            cardHeight);

                    // ------------------------------------------------
                    // Classroom information
                    // ------------------------------------------------

                    string classroomName =
                        GetClassroomDisplayName(
                            session.Slot);

                    int grade =
                        session.Slot.Classroom?.Grade
                        ?? session.Slot.ClassroomId;

                    var colors =
                        GetCardColors(grade);

                    // ------------------------------------------------
                    // Session card
                    // ------------------------------------------------

                    column.Item()
                        .Height(cardHeight)
                        .Padding(cardPadding)
                        .Element(card =>
                            RenderScheduleCard(
                                card,
                                classroomName,
                                session.Start,
                                session.End,
                                colors.BgColor,
                                colors.TextColor));

                    consumedDuration +=
                        session.Duration;

                    // ------------------------------------------------
                    // Small separator between sessions
                    // ------------------------------------------------

                    if (i < sessions.Count - 1)
                    {
                        column.Item()
                            .Height(gap)
                            .Background("#E2E8F0");
                    }
                }

                // ----------------------------------------------------
                // Remaining period time
                //
                // This is intentionally left empty.
                // ----------------------------------------------------

                double remainingDuration =
                    periodDuration -
                    consumedDuration;

                if (remainingDuration > 0)
                {
                    float remainingHeight =
                        (float)(
                            remainingDuration /
                            periodDuration *
                            availableHeight);

                    if (remainingHeight > 1)
                    {
                        column.Item()
                            .Height(remainingHeight);
                    }
                }
            });
        }

        // ============================================================
        // GET SESSIONS FOR PERIOD
        // ============================================================

        private List<FinalScheduleSlot> GetSlotsForPeriod(
            DayOfWeek day,
            PeriodInfo period)
        {
            return ScheduleSlots
                .Where(slot =>
                    slot.Day == day &&
                    slot.StartTime < period.End &&
                    slot.EndTime > period.Start)
                .OrderBy(slot => slot.StartTime)
                .ThenBy(slot => slot.EndTime)
                .ToList();
        }

        // ============================================================
        // SESSION CARD
        // ============================================================

        private void RenderScheduleCard(
            IContainer container,
            string classroomName,
            TimeSpan start,
            TimeSpan end,
            string backgroundColor,
            string textColor)
        {
            container
                .Background(backgroundColor)
                .Border(1)
                .BorderColor(textColor)
                .CornerRadius(4)
                .Padding(4)
                .AlignCenter()
                .AlignMiddle()
                .Column(column =>
                {
                    column.Item()
                        .AlignCenter()
                        .Text(classroomName)
                        .Bold()
                        .FontSize(8.5f)
                        .FontColor(textColor)
                        .AlignCenter();

                    column.Item()
                        .PaddingTop(2)
                        .AlignCenter()
                        .Text(
                            $"{FormatTime(start)} - {FormatTime(end)}")
                        .FontSize(7.2f)
                        .FontColor(textColor)
                        .AlignCenter();
                });
        }

        // ============================================================
        // CLASSROOM DISPLAY NAME
        // ============================================================

        private static string GetClassroomDisplayName(
            FinalScheduleSlot slot)
        {
            if (slot.Classroom == null)
            {
                return $"Grade {slot.ClassroomId}";
            }

            int grade =
                slot.Classroom.Grade;

            string className =
                slot.Classroom.Name?.Trim()
                ?? string.Empty;

            if (string.IsNullOrWhiteSpace(className))
            {
                return $"Grade {grade}";
            }

            return $"Grade {grade} Class {className}";
        }

        // ============================================================
        // HEADER CELL
        // ============================================================

        private static void AddHeaderCell(
            IContainer cell,
            string text)
        {
            cell
                .Background("#F1F5F9")
                .Border(1)
                .BorderColor("#CBD5E1")
                .PaddingVertical(6)
                .PaddingHorizontal(4)
                .AlignCenter()
                .AlignMiddle()
                .Text(text)
                .Bold()
                .FontSize(8.5f)
                .FontColor("#334155")
                .AlignCenter();
        }

        // ============================================================
        // DAY NAME
        // ============================================================

        private static string GetDayName(
            DayOfWeek day)
        {
            return day switch
            {
                DayOfWeek.Sunday =>
                    "SUNDAY",

                DayOfWeek.Monday =>
                    "MONDAY",

                DayOfWeek.Tuesday =>
                    "TUESDAY",

                DayOfWeek.Wednesday =>
                    "WEDNESDAY",

                DayOfWeek.Thursday =>
                    "THURSDAY",

                _ =>
                    day.ToString()
                        .ToUpperInvariant()
            };
        }

        // ============================================================
        // TIME FORMAT
        // ============================================================

        private static string FormatTime(
            TimeSpan time)
        {
            return $"{time.Hours:00}:{time.Minutes:00}";
        }

        // ============================================================
        // GRADE COLORS
        // ============================================================

        private static (
            string BgColor,
            string TextColor)
            GetCardColors(int grade)
        {
            return grade switch
            {
                3 => (
                    "#FFEDD5",
                    "#9A3412"),

                4 => (
                    "#F3E8FF",
                    "#6B21A8"),

                5 => (
                    "#FFE4E6",
                    "#9F1239"),

                _ => (
                    "#F1F5F9",
                    "#334155")
            };
        }

        // ============================================================
        // FOOTER
        // ============================================================

        private void ComposeFooter(
            PageDescriptor page)
        {
            page.Footer()
                .PaddingTop(5)
                .Row(row =>
                {
                    row.RelativeItem()
                        .Text("Weekly Schedule")
                        .FontSize(7)
                        .FontColor("#94A3B8");

                    row.ConstantItem(100)
                        .AlignRight()
                        .Text(text =>
                        {
                            text.Span("Page ")
                                .FontSize(7)
                                .FontColor("#64748B");

                            text.CurrentPageNumber()
                                .FontSize(7)
                                .FontColor("#64748B");

                            text.Span(" of ")
                                .FontSize(7)
                                .FontColor("#64748B");

                            text.TotalPages()
                                .FontSize(7)
                                .FontColor("#64748B");
                        });
                });
        }
    }
}