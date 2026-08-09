using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Metadata;
using Teacher_companion.Data; // Adjust namespace to match your Activity model location

namespace Teacher_companion.Services
{
    public class ModalTemplateSelector : IDataTemplate
    {
        /// <summary>
        /// Dictionary mapping string keys (e.g. "FlashcardModal") to DataTemplates/UserControls in XAML.
        /// </summary>
        [Content]
        public Dictionary<string, IDataTemplate> Templates { get; } = new();

        public Control? Build(object? param)
        {
            if (param is Activity activity)
            {
                // Look up the template using ModalType key from DB
                if (!string.IsNullOrEmpty(activity.ModalType) && Templates.TryGetValue(activity.ModalType, out var template))
                {
                    return template.Build(param);
                }
            }

            // Fallback to "Default" template if ModalType is null, empty, or not found in dictionary
            return Templates.TryGetValue("Default", out var defaultTemplate)
                ? defaultTemplate?.Build(param)
                : null;
        }

        public bool Match(object? data)
        {
            return data is Activity;
        }
    }
}