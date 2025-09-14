using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using WindowsWorkTimeTracker.Util;

namespace WindowsWorkTimeTracker.ViewModel
{
    public class TaskbarTrayIconVM
    {
        /// <summary>
        /// Shuts down the application.
        /// </summary>
        public ICommand ExitApplicationCommand
        {
            get
            {
                return new DelegateCommand { CommandAction = () => (Application.Current as App).GracefullyShutDown() };
            }
        }

        public ICommand OpenMainWindowCommand
        {
            get
            {
                return new DelegateCommand { CommandAction = () => (Application.Current as App).OpenMainWindow() };
            }
        }

        public ICommand OpenSettingsWindowCommand
        {
            get
            {
                return new DelegateCommand { CommandAction = () => (Application.Current as App).OpenSettingsWindow() };
            }
        }

        public ICommand OpenTrayMenuCommand
        {
            get
            {
                return new DelegateCommand { CommandAction = () => (Application.Current as App).OpenDynamicTrayMenu() };
            }
        }
    }
}
