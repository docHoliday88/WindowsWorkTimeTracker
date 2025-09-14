using Hardcodet.Wpf.TaskbarNotification;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Management;
using System.Diagnostics.Eventing.Reader;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using WindowsWorkTimeTracker.Model;
using System.Collections.Specialized;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Newtonsoft.Json;
using System.IO;

namespace WindowsWorkTimeTracker
{
    /// <summary>
    /// The WindowsWorkTimeTracker should be added to Windows startup, so it can track all relevant events from the start of the Windows session without the user having to bother.
    /// </summary>
    public partial class App : Application
    {
        #region App variables
        public TaskbarIcon TaskbarTrayIcon { get; private set; }

        public new MainWindow MainWindow { get; private set; }

        public SettingsConfig Settings { get; protected set; }

        public string ExecutingAssemblyDirectory { get; protected set; }

        public string SettingsRelativeFilePath = "WWTTSettings.json";

        public string DefaultJournalRelativeXMLFilePath = "EventJournal.json";

        public bool AppIsShuttingDown { get; private set; } = false;

        public static JsonSerializerSettings CommonJsonSettings = new JsonSerializerSettings()
        {
            Formatting = Formatting.Indented,
        };

        #endregion

        #region Model variables

        public EventJournal Journal { get; protected set; }

        #endregion

        #region Dynamic tray menu

        public void OpenDynamicTrayMenu()
        {
            ContextMenu trayMenu = new ContextMenu();

            MenuItem resumeWorkMenuItem = new MenuItem() { Header = "Resume work session" };
            resumeWorkMenuItem.Icon = new Image() { Source = new BitmapImage(new Uri("pack://application:,,,/WindowsWorkTimeTracker;component/ImageResources/MinimalisticPlayIcon.png")) };
            resumeWorkMenuItem.Click += ResumeWorkMenuItem_Click;
            trayMenu.Items.Add(resumeWorkMenuItem);

            MenuItem pauseWorkMenuItem = new MenuItem() { Header = "Pause work session" };
            pauseWorkMenuItem.Icon = new Image() { Source = new BitmapImage(new Uri("pack://application:,,,/WindowsWorkTimeTracker;component/ImageResources/MinimalisticPauseIcon.png")) };
            pauseWorkMenuItem.Click += PauseWorkMenuItem_Click;
            trayMenu.Items.Add(pauseWorkMenuItem);

            if (CurrentlyWorking(Journal))
            {
                resumeWorkMenuItem.IsEnabled = false;
                pauseWorkMenuItem.IsEnabled = true;
            }
            else
            {
                resumeWorkMenuItem.IsEnabled = true;
                pauseWorkMenuItem.IsEnabled = false;
            }

            trayMenu.IsOpen = true;
        }

        private void PauseWorkMenuItem_Click(object sender, RoutedEventArgs e)
        {
            RegisterWorkPausedEvent();
        }

        private void ResumeWorkMenuItem_Click(object sender, RoutedEventArgs e)
        {
            RegisterWorkResumedEvent();
        }

        #endregion

        public bool CurrentlyWorking(EventJournal journal)
        {
            if (journal.ReadOnlyJournalEvents.Count == 0)
                return false;

            JournalEvent lastEvent = journal.ReadOnlyJournalEvents.First(); // Events are sorted in order of descending DateTime

            switch (lastEvent.EventType)
            {
                case JournalEventTypes.TrackerStarted:
                    return true;
                case JournalEventTypes.WorkSessionResumed:
                    return true;
                case JournalEventTypes.WorkSessionStarted:
                    return true;
                case JournalEventTypes.SystemResumed:
                    return true;
                case JournalEventTypes.SystemBooted:
                    return true;
                default:
                    return false;
            }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            ExecutingAssemblyDirectory = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);

            TaskbarTrayIcon = (TaskbarIcon)FindResource("TaskbarTrayIcon");

            if (!InitializeSettings())
            {
                return;
            }

            if (!InitializeModel())
            {
                return;
            }

            InitializeSystemEventsListening();
        }

        private void InitializeSystemEventsListening()
        {
            SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
            SystemEvents.SessionEnded += SystemEvents_SessionEnded;
            SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;
        }

        private void TerminateSystemEventsListening()
        {
            SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
            SystemEvents.SessionEnded -= SystemEvents_SessionEnded;
            SystemEvents.SessionSwitch -= SystemEvents_SessionSwitch;
        }

        private void SystemEvents_SessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            switch (e.Reason)
            {
                case SessionSwitchReason.SessionLock:
                    Journal.AddNewEvent(new JournalEvent(JournalEventTypes.SystemLocked));
                    break;
                case SessionSwitchReason.SessionUnlock:
                    Journal.AddNewEvent(new JournalEvent(JournalEventTypes.SystemResumed));
                    break;
                default:
                    break;
            }
        }

        private void SystemEvents_SessionEnded(object sender, SessionEndedEventArgs e)
        {
            switch (e.Reason)
            {
                default:
                    Journal.AddNewEvent(new JournalEvent(JournalEventTypes.SystemOrSessionShutDown));
                    break;
            }
        }

        private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            switch (e.Mode)
            {
                case PowerModes.Suspend:
                    Journal.AddNewEvent(new JournalEvent(JournalEventTypes.SystemSuspended));
                    break;
                case PowerModes.Resume:
                    Journal.AddNewEvent(new JournalEvent(JournalEventTypes.SystemResumed));
                    break;
                default:
                    break;
            }
        }

        private bool InitializeSettings()
        {
            try
            {
                Settings = LoadSettingsFromFile(ExecutingAssemblyDirectory + "\\" + SettingsRelativeFilePath);
                if (Settings == null)
                {
                    Settings = new SettingsConfig();
                    Settings.JournalFilePath = ExecutingAssemblyDirectory + "\\" + DefaultJournalRelativeXMLFilePath;
                    Settings.RunOnStartUp = DetermineRunOnWindowsStartupRegistryKey;
                    UpdateAndPersistSettings(Settings);
                }

                Settings.RunOnStartUp = DetermineRunOnWindowsStartupRegistryKey;

                return true;
            }
            catch (Exception ex)
            {
                string message = "WindowsWorkTimeTracker failed to initialize app settings and will close due to the following error:" + Environment.NewLine + Environment.NewLine;
                message += ex.Message;
                MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);

                return false;
            }
        }

        /// <summary>
        /// Returns null if the file does not exist.
        /// </summary>
        /// <param name="filePath"></param>
        /// <returns></returns>
        private SettingsConfig LoadSettingsFromFile(string filePath)
        {
            List<object> loadedData;
            try
            {
                return (SettingsConfig)JsonConvert.DeserializeObject(File.ReadAllText(filePath), CommonJsonSettings);
            }
            catch
            {
                return null;
            }
        }

        public void UpdateAndPersistSettings(SettingsConfig newSettings)
        {
            Settings = newSettings;

            SetRunOnWindowsStartup(Settings.RunOnStartUp);

            try
            {
                File.WriteAllText(ExecutingAssemblyDirectory + "\\" + SettingsRelativeFilePath, JsonConvert.SerializeObject(Settings, CommonJsonSettings));
                //Serialization.GenericSerialization.ExportObjectsToXml(ExecutingAssemblyDirectory + "\\" + SettingsRelativeFilePath, new List<SettingsConfig>() { Settings });
            }
            catch (Exception ex)
            {
                string message = "WindowsWorkTimeTracker failed to update the settings file at " + ExecutingAssemblyDirectory + "\\" + SettingsRelativeFilePath + " due to the following error:" + Environment.NewLine + Environment.NewLine;
                message += ex.Message;
                message += Environment.NewLine + Environment.NewLine + "WindowsWorkTimeTracker will now try to gracefully shutdown.";
                MessageBox.Show(message, "Critical error", MessageBoxButton.OK, MessageBoxImage.Error);
                GracefullyShutDown();
            }
        }

        private bool InitializeModel()
        {
            if (!string.IsNullOrEmpty(Settings.JournalFilePath) && File.Exists(Settings.JournalFilePath))
            {
                try
                {
                    var events = JsonConvert.DeserializeObject<IEnumerable<JournalEvent>>(File.ReadAllText(Settings.JournalFilePath), CommonJsonSettings);
                    Journal = new EventJournal(events);
                    //Journal = Serialization.EventJournalFromXML.LoadEventJournalFromXMLFile(Settings.JournalFilePath);
                }
                catch (Exception ex)
                {
                    string message = "WindowsWorkTimeTracker failed to load the Journal file at " + Settings.JournalFilePath + " due to the following error:" + Environment.NewLine + Environment.NewLine;
                    message += ex.Message;
                    message += Environment.NewLine + Environment.NewLine + "Clicking ok will try to generate a fresh Journal file. Cancel with close the application.";
                    if (MessageBox.Show(message, "Error", MessageBoxButton.OKCancel, MessageBoxImage.Warning) == MessageBoxResult.Cancel)
                    {
                        DirectShutDown();
                        return false;
                    }
                }
            }

            if (Journal == null)
            {
                Journal = new EventJournal();
                UpdateJournalFile();
            }

            (Journal.ReadOnlyJournalEvents as INotifyCollectionChanged).CollectionChanged += JournalEvents_CollectionChanged;

            Journal.AddNewEvent(new JournalEvent(new JournalEvent(JournalEventTypes.TrackerStarted)));

            return true;
        }

        private void JournalEvents_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            UpdateJournalFile();
        }

        private void UpdateJournalFile()
        {
            try
            {
                File.WriteAllText(Settings.JournalFilePath, JsonConvert.SerializeObject(Journal.ReadOnlyJournalEvents.ToArray(), CommonJsonSettings));
                //Serialization.GenericSerialization.ExportObjectsToXml(Settings.JournalXMLFilePath, Journal.ReadOnlyJournalEvents);
            }
            catch (Exception ex)
            {
                string message = "WindowsWorkTimeTracker failed to update the Journal file at " + Settings.JournalFilePath + " due to the following error:" + Environment.NewLine + Environment.NewLine;
                message += ex.Message;
                message += Environment.NewLine + Environment.NewLine + "WindowsWorkTimeTracker will now try to gracefully shutdown.";
                MessageBox.Show(message, "Critical error", MessageBoxButton.OK, MessageBoxImage.Error);
                DirectShutDown();
            }
        }

        /// <summary>
        /// Sets the flag for windows startup in the registry
        /// </summary>
        /// <param name="runOnStartUp"></param>
        public void SetRunOnWindowsStartup(bool runOnStartUp)
        {
            try
            {
                RegistryKey rk = Registry.CurrentUser.OpenSubKey
                                ("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);

                if (runOnStartUp)
                    rk.SetValue("WindowsWorkTimeTracker", System.Reflection.Assembly.GetExecutingAssembly().Location);
                else
                    rk.DeleteValue("WindowsWorkTimeTracker", false);
            }
            catch (Exception ex)
            {
                string message = "WindowsWorkTimeTracker encountered an error while trying to set the windows startup flag in the registry: " + Environment.NewLine + Environment.NewLine;
                message += ex.Message;
                MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Settings.RunOnStartUp = false;
            }
        }

        public bool DetermineRunOnWindowsStartupRegistryKey
        {
            get
            {
                return RegistryValueExists("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", "WindowsWorkTimeTracker");
            }
        }

        public void OpenSettingsWindow()
        {
            SettingsWindow popUp = new SettingsWindow(Settings);
            popUp.ShowDialog();
        }

        public static bool RegistryValueExists(string registryRoot, string valueName)
        {
            RegistryKey root = Registry.CurrentUser.OpenSubKey(registryRoot);
            return root.GetValue(valueName) != null;
        }


        public void GracefullyShutDown()
        {
            Journal.AddNewEvent(new JournalEvent(new JournalEvent(JournalEventTypes.TrackerStopped)));
            this.Shutdown();
        }

        public void DirectShutDown()
        {
            this.Shutdown();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            AppIsShuttingDown = true;
            TerminateSystemEventsListening();
            TaskbarTrayIcon.Dispose(); //the icon would clean up automatically, but this is cleaner
            base.OnExit(e);
        }

        /// <summary>
        /// Restores and/or refocuses the MainWindow if an instance already exists, otherwise creates and shows a new instance.
        /// </summary>
        public void OpenMainWindow()
        {
            if (MainWindow != null && !MainWindow.IsClosed)
            {
                MainWindow.WindowState = WindowState.Normal;
                MainWindow.Focus();
            }
            else
            {
                MainWindow = new MainWindow(Journal);
                MainWindow.Show();
            }
        }

        #region Work session events registration

        public void RegisterWorkPausedEvent()
        {
            JournalEvent newEvent = new JournalEvent(JournalEventTypes.WorkSessionPaused);
            RegisterEvent(newEvent);
        }

        public void RegisterWorkResumedEvent()
        {
            JournalEvent newEvent = new JournalEvent(JournalEventTypes.WorkSessionResumed);
            RegisterEvent(newEvent);
        }

        public void RegisterWorkFinishedEvent()
        {
            JournalEvent newEvent = new JournalEvent(JournalEventTypes.WorkSessionFinished);
            RegisterEvent(newEvent);
        }

        public void RegisterEvent(JournalEvent newEvent)
        {
            Journal.AddNewEvent(newEvent);
        }

        public void DeleteEvent(JournalEvent eventToDelete)
        {
            Journal.DeleteEvent(eventToDelete);
        }

        #endregion
    }
}
