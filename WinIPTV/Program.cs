// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Globalization;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace WinIPTV
{
    internal static class Program
    {
        private const string SingleInstanceMutexName =
            @"Local\BusinesswareArchitects.WinIPTV.SingleInstance";

        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        private static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            var appCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.DefaultThreadCurrentCulture = appCulture;
            CultureInfo.DefaultThreadCurrentUICulture = appCulture;

            ApplicationConfiguration.Initialize();

            using var singleInstanceMutex =
                new Mutex(initiallyOwned: true, SingleInstanceMutexName, out var createdNew);

            if (!createdNew)
            {
                _ = MessageBox.Show(
                    "WinIPTV is already running.",
                    "WinIPTV",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            // Load config ONLY for logging toggle
            IConfiguration config = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("WinIPTV.json", optional: false)
                .Build();

            bool enableLogging =
                config.GetValue("Logging:Enable", true);

            string minLevel =
                config.GetValue("Logging:MinimumLevel", "Information");

            var logfilePath = ConfigureSerilog(enableLogging, minLevel);

            try
            {
                Log.Information("WinIPTV starting");
                Application.Run(new MainForm(logfilePath));
                Log.Information("WinIPTV exited normally");
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Unhandled exception");
                throw;
            }
            finally
            {
                singleInstanceMutex.ReleaseMutex();
                Log.CloseAndFlush();
            }
        }

        private static string? ConfigureSerilog(bool enabled, string minLevel)
        {
            if (!enabled)
            {
                // Fully silent logger
                Log.Logger = new LoggerConfiguration()
                    .MinimumLevel.ControlledBy(
                        new LoggingLevelSwitch(LogEventLevel.Fatal))
                    .CreateLogger();
                return null;
            }

            var logDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WinIPTV",
                "Logs");

            Directory.CreateDirectory(logDir);

            // One file per session (local time)
            var timestamp = DateTimeOffset.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            var logFile = Path.Combine(logDir, $"WinIPTV_{timestamp}.log");

            var level = Enum.TryParse(minLevel, out LogEventLevel parsed)
                ? parsed
                : LogEventLevel.Information;

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Is(level)
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .WriteTo.File(
                    path: logFile,
                    shared: true,
                    flushToDiskInterval: TimeSpan.FromSeconds(1),
                    outputTemplate:
                        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();

            return logFile;
        }
    }
}
