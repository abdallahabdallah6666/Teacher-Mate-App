#if WINDOWS
using System;
using System.Threading.Tasks;
using DesktopNotifications;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace Teacher_companion.Services
{
    public class CustomWindowsNotificationManager : INotificationManager
    {
        public string? LaunchActionId { get; set; }

        // FIX: Return 0 (None). We handle everything natively anyway!
        public NotificationManagerCapabilities Capabilities => 0;

        public event EventHandler<NotificationActivatedEventArgs>? NotificationActivated;
        public event EventHandler<NotificationDismissedEventArgs>? NotificationDismissed;

        public Task Initialize()
        {
            return Task.CompletedTask;
        }

        public Task ShowNotification(DesktopNotifications.Notification notification, DateTimeOffset? expiration = null)
        {
            try
            {
                string xml = $@"
                    <toast>
                        <visual>
                            <binding template='ToastGeneric'>
                                <text>{EscapeXml(notification.Title)}</text>
                                <text>{EscapeXml(notification.Body)}</text>
                            </binding>
                        </visual>
                        <audio silent='true'/>
                    </toast>";

                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);

                var toast = new ToastNotification(doc);

                if (expiration.HasValue)
                {
                    toast.ExpirationTime = expiration.Value.UtcDateTime;
                }

                string appId = LaunchActionId ?? System.Diagnostics.Process.GetCurrentProcess().ProcessName + ".exe";
                ToastNotificationManager.CreateToastNotifier(appId).Show(toast);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[WindowsNotification] Error: {ex.Message}");
            }

            return Task.CompletedTask;
        }

        public Task ScheduleNotification(DesktopNotifications.Notification notification, DateTimeOffset deliveryTime, DateTimeOffset? expiration = null)
        {
            return Task.CompletedTask;
        }

        public Task HideNotification(DesktopNotifications.Notification notification)
        {
            return Task.CompletedTask;
        }

        private static string EscapeXml(string input) =>
            string.IsNullOrEmpty(input) ? "" : System.Security.SecurityElement.Escape(input);

        public void Dispose() { }
    }
}
#endif