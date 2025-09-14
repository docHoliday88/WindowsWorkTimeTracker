using Microsoft.WindowsAPICodePack.Dialogs;
using System;
using System.Collections.Generic;
using System.ComponentModel;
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
using System.Windows.Shapes;

namespace WindowsWorkTimeTracker
{
    /// <summary>
    /// Interaktionslogik für Settings.xaml
    /// </summary>
    public partial class SettingsWindow : Window
    {
        private SettingsConfig Settings { get; set; }

        public SettingsWindow(SettingsConfig currentSettings)
        {
            Settings = currentSettings;

            InitializeComponent();

            RunOnStartupCheckBox.IsChecked = Settings.RunOnStartUp;

            RunOnStartupCheckBox.Checked += RunOnStartupCheckBox_CheckChanged;
            RunOnStartupCheckBox.Unchecked += RunOnStartupCheckBox_CheckChanged;

            SelectJournalFileButton.Click += SelectJournalFileButton_Click;
            JournalFileTextBox.Text = Settings.JournalFilePath;

            OkayButton.Click += OkayButton_Click;
            OkayButton.IsDefault = true;
        }

        private void SelectJournalFileButton_Click(object sender, RoutedEventArgs e)
        {
            CommonSaveFileDialog dialog = new CommonSaveFileDialog();
            dialog.Filters.Add(new CommonFileDialogFilter("XML", "*.xml; *.XML"));
            if (dialog.ShowDialog() == CommonFileDialogResult.Ok)
            {
                string selectedFile = dialog.FileName;
                if (!selectedFile.ToLowerInvariant().EndsWith(".xml"))
                    selectedFile += ".xml";

                Settings.JournalFilePath = selectedFile;
                JournalFileTextBox.Text = Settings.JournalFilePath;
            }
        }

        private void OkayButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            (Application.Current as App).UpdateAndPersistSettings(Settings);
        }

        private void RunOnStartupCheckBox_CheckChanged(object sender, RoutedEventArgs e)
        {
            if (RunOnStartupCheckBox.IsChecked == true)
                Settings.RunOnStartUp = true;
            else
            {
                Settings.RunOnStartUp = false;
            }
        }
    }
}
