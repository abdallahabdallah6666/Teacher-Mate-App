using System.Text;
using Teacher_companion.ViewModels;

namespace Teacher_companion.Services
{
    public class TeachingCardHtmlBuilderService
    {
        public string BuildHtml(TeachingCardsViewModel vm)
        {
            var sb = new StringBuilder();

            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html>");
            sb.AppendLine("<head>");
            sb.AppendLine("<meta charset='utf-8'>");
            sb.AppendLine("<style>");

            // Remove browser/PDF default page spacing
            sb.AppendLine("@page { size: A4; margin: 0; }");
            sb.AppendLine("html, body { margin: 0; padding: 0; }");

            // Body
            sb.AppendLine("body { font-family: Arial, sans-serif; font-size: 12px; color: #333; }");

            // Main title
            sb.AppendLine("h2 { text-align: center; color: #1a365d; margin: 0 0 5px 0; padding: 0; }");

            // Subtitle
            sb.AppendLine(".subtitle { text-align: center; font-size: 11px; color: #555; margin: 0 0 20px 0; padding: 0; }");

            // Tables
            sb.AppendLine("table { width: 100%; border-collapse: collapse; margin-bottom: 15px; }");
            sb.AppendLine("th, td { border: 1px solid #b0c4de; padding: 8px; vertical-align: top; }");
            sb.AppendLine("th { background-color: #f0f4f8; color: #1a365d; text-align: left; }");
            sb.AppendLine(".header-table td { background-color: #fafbfc; font-weight: bold; }");

            sb.AppendLine("</style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");

            // ============================================================
            // HEADER SECTION
            // ============================================================

            sb.AppendLine("<h2>TEACHING PREPARATION CARD</h2>");

            sb.AppendLine(
                $"<div class='subtitle'>" +
                $"<b>Teacher:</b> {vm.TeacherName} | " +
                $"<b>School:</b> {vm.SchoolName} | " +
                $"<b>Grade:</b> {vm.SelectedGrade}" +
                $"</div>");

            sb.AppendLine("<table class='header-table'>");

            sb.AppendLine(
                $"<tr>" +
                $"<td><b>Sequence:</b> {vm.ActiveSequenceTitle}</td>" +
                $"<td><b>Section:</b> {vm.ActiveSectionTitle}</td>" +
                $"</tr>");

            sb.AppendLine(
                $"<tr>" +
                $"<td colspan='2'><b>Session:</b> {vm.ActiveSessionTitle}</td>" +
                $"</tr>");

            sb.AppendLine("</table>");

            // ============================================================
            // FRAMEWORK & OBJECTIVES TABLE
            // ============================================================

            sb.AppendLine("<table>");

            sb.AppendLine(
                "<tr>" +
                "<th colspan='2'>LESSON FRAMEWORK & OBJECTIVES</th>" +
                "</tr>");

            sb.AppendLine(
                $"<tr>" +
                $"<td width='30%'><b>Domains</b></td>" +
                $"<td>{vm.Domains}</td>" +
                $"</tr>");

            sb.AppendLine(
                $"<tr>" +
                $"<td><b>Target Competence</b></td>" +
                $"<td>{vm.TargetCompetence}</td>" +
                $"</tr>");

            sb.AppendLine(
                $"<tr>" +
                $"<td><b>Session Objective</b></td>" +
                $"<td>{vm.SessionObjective}</td>" +
                $"</tr>");

            sb.AppendLine(
                $"<tr>" +
                $"<td><b>Subsidiary Objective</b></td>" +
                $"<td>{vm.SubsidiaryObjective}</td>" +
                $"</tr>");

            sb.AppendLine(
                $"<tr>" +
                $"<td><b>Materials</b></td>" +
                $"<td>{vm.Materials}</td>" +
                $"</tr>");

            sb.AppendLine(
                $"<tr>" +
                $"<td><b>Anticipated Problems & Solutions</b></td>" +
                $"<td>" +
                $"<b>Problems:</b> {vm.AnticipatedProblems}<br>" +
                $"<b>Solutions:</b> {vm.Solutions}" +
                $"</td>" +
                $"</tr>");

            sb.AppendLine("</table>");

            // ============================================================
            // CROSS-CURRICULAR COMPETENCIES
            // ============================================================

            sb.AppendLine("<table>");

            sb.AppendLine(
                "<tr>" +
                "<th colspan='2'>CROSS-CURRICULAR COMPETENCIES</th>" +
                "</tr>");

            sb.AppendLine(
                $"<tr>" +
                $"<td width='30%'><b>Intellectual</b></td>" +
                $"<td>{vm.IntellectualCompetency}</td>" +
                $"</tr>");

            sb.AppendLine(
                $"<tr>" +
                $"<td><b>Methodological</b></td>" +
                $"<td>{vm.MethodologicalCompetency}</td>" +
                $"</tr>");

            sb.AppendLine(
                $"<tr>" +
                $"<td><b>Communicative</b></td>" +
                $"<td>{vm.CommunicativeCompetency}</td>" +
                $"</tr>");

            sb.AppendLine(
                $"<tr>" +
                $"<td><b>Personal & Social</b></td>" +
                $"<td>{vm.PersonalSocialCompetency}</td>" +
                $"</tr>");

            sb.AppendLine("</table>");

            // ============================================================
            // PROCEDURE TIMELINE TABLE
            // ============================================================

            sb.AppendLine("<table>");

            sb.AppendLine(
                "<tr>" +
                "<th>Stage & Timing</th>" +
                "<th>Procedure / Activities</th>" +
                "<th>Interaction</th>" +
                "</tr>");

            // Warmer
            sb.AppendLine("<tr>");

            sb.AppendLine(
                $"<td>" +
                $"<b>Warmer</b><br>" +
                $"{vm.WarmerTiming}" +
                $"</td>");

            sb.AppendLine(
                $"<td>{vm.WarmerActivities}</td>");

            sb.AppendLine(
                $"<td>{vm.WarmerInteraction}</td>");

            sb.AppendLine("</tr>");

            // Install / Practice
            sb.AppendLine("<tr>");

            sb.AppendLine(
                $"<td>" +
                $"<b>Install / Practice</b><br>" +
                $"{vm.InstallTiming}" +
                $"</td>");

            sb.AppendLine(
                $"<td>{vm.InstallActivities}</td>");

            sb.AppendLine(
                $"<td>{vm.InstallInteraction}</td>");

            sb.AppendLine("</tr>");

            // Assessment
            sb.AppendLine("<tr>");

            sb.AppendLine(
                $"<td>" +
                $"<b>Assessment</b><br>" +
                $"{vm.AssessmentTiming}" +
                $"</td>");

            sb.AppendLine(
                $"<td>{vm.AssessmentActivities}</td>");

            sb.AppendLine(
                $"<td>{vm.AssessmentInteraction}</td>");

            sb.AppendLine("</tr>");

            sb.AppendLine("</table>");

            // ============================================================
            // END DOCUMENT
            // ============================================================

            sb.AppendLine("</body>");
            sb.AppendLine("</html>");

            return sb.ToString();
        }
    }
}