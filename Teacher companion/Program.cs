using Avalonia;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;

namespace Teacher_companion
{
	internal sealed class Program
	{
		[STAThread]
		public static void Main(string[] args)
		{
			// 1. Build the configuration
			var configuration = new ConfigurationBuilder()
				.SetBasePath(Directory.GetCurrentDirectory())
				.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
				.Build();

			// 2. Start the App, passing the configuration
			BuildAvaloniaApp()
				.StartWithClassicDesktopLifetime(args);
		}

		public static AppBuilder BuildAvaloniaApp()
			=> AppBuilder.Configure<App>()
				.UsePlatformDetect()
				.WithInterFont()
				.LogToTrace();
	}
}