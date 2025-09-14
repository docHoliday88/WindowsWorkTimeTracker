using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using WindowsWorkTimeTracker.Model;

namespace WindowsWorkTimeTracker
{
    /// <summary>
    /// Interaktionslogik für MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private HowToWindow HowToWindow { get; set; }

        public bool IsClosed { get; protected set; }

        private EventJournal Journal { get; set; }

        private JournalEventTypes? SelectedRegisterJournalEventType { get; set; }
        private DateTime? SelectedRegisterDate { get; set; }
        private TimeSpan? SelectedRegisterTime { get; set; }

        private DateTime? SelectedSumDate { get; set; }

        private TimeSpan TotalTimeOfSelectedDay
        {
            get { return _TotalTimeOfSelectedDay; }
            set
            {
                _TotalTimeOfSelectedDay = value;
                if (_TotalTimeOfSelectedDay != null)
                {
                    SumTime_TextBox.Text = _TotalTimeOfSelectedDay.Hours.ToString("D2") + ":" + _TotalTimeOfSelectedDay.Minutes.ToString("D2") + ":" + _TotalTimeOfSelectedDay.Seconds.ToString("D2");
                    CopyTimeSumToClipboard_Button.IsEnabled = true;
                }
                else
                {
                    CopyTimeSumToClipboard_Button.IsEnabled = false;
                }

            }
        }
        private TimeSpan _TotalTimeOfSelectedDay;

        public MainWindow(EventJournal journal)
        {
            InitializeComponent();

            Journal = journal;
            JournalDataGrid.ItemsSource = Journal.ReadOnlyJournalEvents;
            this.Closed += MainWindow_Closed;

            Initialize();
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            IsClosed = true;

            if (!(Application.Current as App).AppIsShuttingDown)
                (Application.Current as App).TaskbarTrayIcon.ShowBalloonTip("WindowsWorkTimeTracker", "The application is still running in tray", Hardcodet.Wpf.TaskbarNotification.BalloonIcon.Info);
        }

        private void Initialize()
        {
            List<string> comboBoxItemsSource = new List<string>(Enum.GetNames(typeof(ManuallySelectableJournalEventTypes)));
            comboBoxItemsSource.Insert(0, "");
            EventTypeSelector_ComboBox.ItemsSource = comboBoxItemsSource;
            DatePicker_DatePicker.SelectedDate = DateTime.Now;
            EventTypeSelector_ComboBox.SelectionChanged += EventTypeSelector_ComboBox_SelectionChanged;
            DatePicker_DatePicker.SelectedDateChanged += DatePicker_DatePicker_SelectedDateChanged;
            Hours_TextBox.PreviewTextInput += Hours_TextBox_PreviewTextInput;
            Minutes_TextBox.PreviewTextInput += Minutes_TextBox_PreviewTextInput;
            Seconds_TextBox.PreviewTextInput += Seconds_TextBox_PreviewTextInput;
            Hours_TextBox.Text = DateTime.Now.Hour.ToString("D2");
            Minutes_TextBox.Text = DateTime.Now.Minute.ToString("D2");
            Seconds_TextBox.Text = DateTime.Now.Second.ToString("D2");
            Hours_TextBox.TextChanged += TimeInput_TextChanged;
            Minutes_TextBox.TextChanged += TimeInput_TextChanged;
            Seconds_TextBox.TextChanged += TimeInput_TextChanged;
            RegisterEvent_Button.Click += RegisterEvent_Button_Click;
            DeleteEvent_Button.Click += DeleteEvent_Button_Click;
            JournalDataGrid.SelectionChanged += JournalDataGrid_SelectionChanged;
            SumDatePicker_DatePicker.SelectedDateChanged += SumDatePicker_DatePicker_SelectedDateChanged;
            SetTimeNow_Button.Click += SetTimeNow_Button_Click;
            CopyTimeSumToClipboard_Button.Click += CopyTimeSumToClipboard_Button_Click;
            SumDatePicker_DatePicker.SelectedDate = DateTime.Now;
            ResumeWork_Button.Click += ResumeWork_Button_Click;
            PauseWork_Button.Click += PauseWork_Button_Click;

            SelectedRegisterDate = DatePicker_DatePicker.SelectedDate;
            TimeInput_TextChanged(null, null);

            (Journal.ReadOnlyJournalEvents as INotifyCollectionChanged).CollectionChanged += JournalEvents_CollectionChanged;

            UpdateUIAvailability();
        }

        private void PauseWork_Button_Click(object sender, RoutedEventArgs e)
        {
            (Application.Current as App).RegisterWorkPausedEvent();
        }

        private void ResumeWork_Button_Click(object sender, RoutedEventArgs e)
        {
            (Application.Current as App).RegisterWorkResumedEvent();
        }

        private void CopyTimeSumToClipboard_Button_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Clipboard.SetText(SumTime_TextBox.Text);
        }

        private void SetTimeNow_Button_Click(object sender, RoutedEventArgs e)
        {
            Hours_TextBox.Text = DateTime.Now.Hour.ToString("D2");
            Minutes_TextBox.Text = DateTime.Now.Minute.ToString("D2");
            Seconds_TextBox.Text = DateTime.Now.Second.ToString("D2");
        }

        private void JournalEvents_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            RecaclculateTimeSum();
            UpdateUIAvailability();
        }

        private void SumDatePicker_DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            SelectedSumDate = SumDatePicker_DatePicker.SelectedDate;
            RecaclculateTimeSum();
        }

        private void RecaclculateTimeSum()
        {
            if (SelectedSumDate != null)
            {
                DateTime date = (DateTime)SelectedSumDate;
                List<JournalEvent> proxyEventsOfTheDay = Journal.ReadOnlyJournalEvents.Where(e => e.EventTime.Date == date.Date).ToList();
                proxyEventsOfTheDay = proxyEventsOfTheDay.OrderBy(e => e.EventTime).ToList();

                LinkedList<JournalEvent> eventsOfTheDay = new LinkedList<JournalEvent>(proxyEventsOfTheDay);

                List<JournalEvent> implausibleOrderEvents = new List<JournalEvent>();
                TimeSpan totalTime = new TimeSpan(0, 0, 0);

                JournalEvent previousEvent = null;
                if (eventsOfTheDay.Count > 0)
                {
                    previousEvent = eventsOfTheDay.First();
                    eventsOfTheDay.RemoveFirst();
                }

                while (eventsOfTheDay.Count > 0)
                {
                    if (previousEvent.IsBeginningOfWorkOtherwiseEndOfWork())
                    {
                        if (!eventsOfTheDay.First().IsBeginningOfWorkOtherwiseEndOfWork())
                        {
                            totalTime += eventsOfTheDay.First().EventTime - previousEvent.EventTime;
                            eventsOfTheDay.RemoveFirst();

                            if (eventsOfTheDay.Count == 1)
                            {
                                // A single remaining event is always implausible
                                implausibleOrderEvents.Add(eventsOfTheDay.First());
                                eventsOfTheDay.RemoveFirst();
                            }
                            else if (eventsOfTheDay.Count > 1)
                            {
                                previousEvent = eventsOfTheDay.First();
                                eventsOfTheDay.RemoveFirst();
                            }
                        }
                        else
                        {
                            implausibleOrderEvents.Add(eventsOfTheDay.First());
                            eventsOfTheDay.RemoveFirst();
                        }
                    }
                    else
                    {
                        implausibleOrderEvents.Add(previousEvent);
                        previousEvent = eventsOfTheDay.First();
                        eventsOfTheDay.RemoveFirst();
                    }
                }

                TotalTimeOfSelectedDay = totalTime;

                if (implausibleOrderEvents.Count > 0)
                {
                    ImplausibleEvents_ListBox.ItemsSource = implausibleOrderEvents;
                    ImplausibleEvents_Panel.Visibility = Visibility.Visible;
                }
                else
                {
                    ImplausibleEvents_Panel.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void JournalDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (JournalDataGrid.SelectedItem != null)
            {
                DeleteEvent_Button.IsEnabled = true;
                DeleteEvent_Button.Background = Brushes.LightCoral;
            }
            else
            {
                DeleteEvent_Button.IsEnabled = false;
                DeleteEvent_Button.Background = Brushes.LightGray;
            }
        }

        private void DeleteEvent_Button_Click(object sender, RoutedEventArgs e)
        {
            Journal.DeleteEvent((JournalEvent)JournalDataGrid.SelectedItem);
        }

        private void RegisterEvent_Button_Click(object sender, RoutedEventArgs e)
        {
            JournalEvent newEvent = new JournalEvent((JournalEventTypes)SelectedRegisterJournalEventType);
            newEvent.EventTime = (DateTime)SelectedRegisterDate;
            newEvent.EventTime = (DateTime)(newEvent.EventTime + SelectedRegisterTime);
            Journal.AddNewEvent(newEvent);
        }

        private void TimeInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            int hours = -1;
            int minutes = -1;
            int seconds = -1;

            if (Hours_TextBox.Text.Count() > 2)
                Hours_TextBox.Text = Hours_TextBox.Text.Substring(0, 2);

            if (Minutes_TextBox.Text.Count() > 2)
                Minutes_TextBox.Text = Minutes_TextBox.Text.Substring(0, 2);

            if (Seconds_TextBox.Text.Count() > 2)
                Seconds_TextBox.Text = Seconds_TextBox.Text.Substring(0, 2);

            if (!int.TryParse(Hours_TextBox.Text, out hours))
                Hours_TextBox.Foreground = Brushes.Red;
            else
                Hours_TextBox.Foreground = Brushes.Black;

            if (!int.TryParse(Minutes_TextBox.Text, out minutes))
                Minutes_TextBox.Foreground = Brushes.Red;
            else
                Minutes_TextBox.Foreground = Brushes.Black;

            if (!int.TryParse(Seconds_TextBox.Text, out seconds))
                Seconds_TextBox.Foreground = Brushes.Red;
            else
                Seconds_TextBox.Foreground = Brushes.Black;

            if (hours >= 0 && minutes >= 0 && seconds >= 0)
                SelectedRegisterTime = new TimeSpan(hours, minutes, seconds);
            else
                SelectedRegisterTime = null;

            UpdateUIAvailability();
        }

        private void Seconds_TextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (e.Text.Any(c => !Char.IsDigit(c)))
                e.Handled = true;
        }

        private void Minutes_TextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (e.Text.Any(c => !Char.IsDigit(c)))
                e.Handled = true;
        }

        private void Hours_TextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (e.Text.Any(c => !Char.IsDigit(c)))
                e.Handled = true;
        }

        private void DatePicker_DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            SelectedRegisterDate = DatePicker_DatePicker.SelectedDate;
            UpdateUIAvailability();
        }

        private void EventTypeSelector_ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (EventTypeSelector_ComboBox.SelectedItem != null)
            {
                if (EventTypeSelector_ComboBox.SelectedItem.ToString() == "")
                {
                    SelectedRegisterJournalEventType = null;
                }
                else
                {
                    SelectedRegisterJournalEventType = (JournalEventTypes)Enum.Parse(typeof(JournalEventTypes), EventTypeSelector_ComboBox.SelectedItem.ToString());
                }
            }

            UpdateUIAvailability();
        }

        private void UpdateUIAvailability()
        {
            if (SelectedRegisterJournalEventType != null && SelectedRegisterDate != null && SelectedRegisterTime != null)
            {
                RegisterEvent_Button.IsEnabled = true;
            }
            else
            {
                RegisterEvent_Button.IsEnabled = false;
            }

            if ((Application.Current as App).CurrentlyWorking(Journal))
            {
                ResumeWork_Button.IsEnabled = false;
                PauseWork_Button.IsEnabled = true;
            }
            else
            {
                ResumeWork_Button.IsEnabled = true;
                PauseWork_Button.IsEnabled = false;
            }
        }

        private void Options_MenuItem_Click(object sender, RoutedEventArgs e)
        {
            ((App)Application.Current).OpenSettingsWindow();
        }

        private void CloseWindow_MenuItem_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ExitApp_MenuItem_Click(object sender, RoutedEventArgs e)
        {
            ((App)Application.Current).GracefullyShutDown();
        }

        private void HowTo_MenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (HowToWindow != null)
            {
                HowToWindow.WindowState = WindowState.Normal;
                HowToWindow.Focus();
            }
            else
            {
                HowToWindow popUp = new HowToWindow(this);
                popUp.Show();
                HowToWindow = popUp;
                popUp.Closed += PopUp_Closed;
            }
        }

        private void PopUp_Closed(object sender, EventArgs e)
        {
            HowToWindow = null;
            this.Focus();
        }
    }
}
