using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class ScheduleWizardView : UserControl
	{
		public ScheduleWizardView()
		{
			InitializeComponent();
		}

		/// <summary>
		/// Fires when the user left-clicks the "+" button or a scheduled block. 
		/// Dynamically builds and shows a context menu safely scoped with closure variables.
		/// </summary>
		private void OnAddSessionClick(object? sender, RoutedEventArgs e)
		{
			if (sender is Button button && button.DataContext is PlannerRowViewModel rowContext)
			{
				string? dayString = button.Tag as string;
				if (!Enum.TryParse(dayString, out DayOfWeek chosenDay)) return;

				if (this.DataContext is not PlannerViewModel mainVm) return;

				var dynamicMenu = new ContextMenu
				{
					Background = Avalonia.Media.Brush.Parse("#0F172A"),
					BorderBrush = Avalonia.Media.Brush.Parse("#334155"),
					BorderThickness = new Avalonia.Thickness(1)
				};

				// --- OPTION A: CLEAR ACTION ---
				if (rowContext.HasSlotOnDay(chosenDay))
				{
					var clearItem = new MenuItem
					{
						Header = "✕ Clear This Slot",
						Foreground = Avalonia.Media.Brush.Parse("#EF4444")
					};

					// Directly scope variables using a closure lambda, bypassing visual tree lookups
					clearItem.Click += (s, ev) =>
					{
						var slotToRemove = rowContext.GetSlotForDay(chosenDay);
						if (slotToRemove != null)
						{
							mainVm.RemoveSessionCommand.Execute(slotToRemove);
						}
					};

					dynamicMenu.Items.Add(clearItem);
				}
				// --- OPTION B: SELECTION LIST ---
				else
				{
					bool addedMorning = false;
					double durationMinutes = rowContext.SessionDuration.TotalMinutes;

					if (durationMinutes >= 60)
					{
						if (mainVm.IsTimeSlotAvailable(chosenDay, TimeSpan.Parse("08:00:00"), rowContext.SessionDuration))
						{ AddScopedMenuItem(dynamicMenu, "08:00 AM", "08:00:00", mainVm, rowContext, chosenDay, button); addedMorning = true; }

						if (mainVm.IsTimeSlotAvailable(chosenDay, TimeSpan.Parse("09:45:00"), rowContext.SessionDuration))
						{ AddScopedMenuItem(dynamicMenu, "09:45 AM", "09:45:00", mainVm, rowContext, chosenDay, button); addedMorning = true; }

						if (addedMorning) AddMenuSeparator(dynamicMenu);

						if (mainVm.IsTimeSlotAvailable(chosenDay, TimeSpan.Parse("13:00:00"), rowContext.SessionDuration))
						{ AddScopedMenuItem(dynamicMenu, "01:00 PM", "13:00:00", mainVm, rowContext, chosenDay, button); }

						if (mainVm.IsTimeSlotAvailable(chosenDay, TimeSpan.Parse("14:00:00"), rowContext.SessionDuration))
						{ AddScopedMenuItem(dynamicMenu, "02:00 PM", "14:00:00", mainVm, rowContext, chosenDay, button); }
					}
					else
					{
						if (mainVm.IsTimeSlotAvailable(chosenDay, TimeSpan.Parse("08:00:00"), rowContext.SessionDuration))
						{ AddScopedMenuItem(dynamicMenu, "08:00 AM", "08:00:00", mainVm, rowContext, chosenDay, button); addedMorning = true; }

						if (mainVm.IsTimeSlotAvailable(chosenDay, TimeSpan.Parse("08:45:00"), rowContext.SessionDuration))
						{ AddScopedMenuItem(dynamicMenu, "08:45 AM", "08:45:00", mainVm, rowContext, chosenDay, button); addedMorning = true; }

						if (mainVm.IsTimeSlotAvailable(chosenDay, TimeSpan.Parse("09:45:00"), rowContext.SessionDuration))
						{ AddScopedMenuItem(dynamicMenu, "09:45 AM", "09:45:00", mainVm, rowContext, chosenDay, button); addedMorning = true; }

						if (mainVm.IsTimeSlotAvailable(chosenDay, TimeSpan.Parse("10:30:00"), rowContext.SessionDuration))
						{ AddScopedMenuItem(dynamicMenu, "10:30 AM", "10:30:00", mainVm, rowContext, chosenDay, button); addedMorning = true; }

						if (addedMorning) AddMenuSeparator(dynamicMenu);

						if (mainVm.IsTimeSlotAvailable(chosenDay, TimeSpan.Parse("13:00:00"), rowContext.SessionDuration))
						{ AddScopedMenuItem(dynamicMenu, "01:00 PM", "13:00:00", mainVm, rowContext, chosenDay, button); }

						if (mainVm.IsTimeSlotAvailable(chosenDay, TimeSpan.Parse("14:15:00"), rowContext.SessionDuration))
						{ AddScopedMenuItem(dynamicMenu, "02:15 PM", "14:15:00", mainVm, rowContext, chosenDay, button); }
					}
				}

				if (dynamicMenu.Items.Count == 0)
				{
					var warningItem = new MenuItem { Header = "No Available Slots (Conflict)", IsEnabled = false };
					dynamicMenu.Items.Add(warningItem);
				}

				button.ContextMenu = dynamicMenu;
				button.ContextMenu.Open(button);
			}
		}

		// --- SCOPED WORKER INJECTOR ---

		private void AddScopedMenuItem(ContextMenu menu, string header, string timeTag, PlannerViewModel mainVm, PlannerRowViewModel rowContext, DayOfWeek chosenDay, Button sourceButton)
		{
			var item = new MenuItem { Header = header };

			// By wrapping the click handler directly inside an explicit lambda callback, 
			// all required contextual variables remain perfectly preserved and accessible.
			item.Click += (sender, e) =>
			{
				if (TimeSpan.TryParse(timeTag, out TimeSpan selectedStartTime))
				{
					bool success = mainVm.TryAddSession(rowContext, chosenDay, selectedStartTime);

					if (!success)
					{
						sourceButton.BorderBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#EF4444"));
					}
				}
			};

			menu.Items.Add(item);
		}

		private void AddMenuSeparator(ContextMenu menu)
		{
			if (menu.Items.Count > 0)
			{
				menu.Items.Add(new Separator { Background = Avalonia.Media.Brush.Parse("#1E293B"), Margin = new Avalonia.Thickness(0, 4) });
			}
		}
	}
}