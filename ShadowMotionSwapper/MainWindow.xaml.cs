using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using MTPLib;

namespace ShadowMotionSwapper {

    public partial class MainWindow : Window {

        MotionPackage targetPackage, donorPackage;
        ICollectionView displayTargetPackage, displayDonorPackage;
        Window swapLog;
        string log;
        string targetFileName, donorFileName;

        public MainWindow() {
            InitializeComponent();
            DarkTitleBar.Apply(this);
        }

        private void buttonMap_Click(object sender, RoutedEventArgs e) {
            if (listBoxTarget.SelectedIndex == -1 || listBoxDonor.SelectedIndex == -1)
                return;
            var targetEntry = targetPackage.Entries[listBoxTarget.SelectedIndex];
            var donorEntry = donorPackage.Entries[listBoxDonor.SelectedIndex];

            if (checkboxCopyProps.IsChecked == true) {
                log += "REPLACED " + targetEntry.FileName + "\nWITH " + donorEntry.FileName + "\nAND used props from " + donorEntry.FileName + "\n\n";
                targetPackage.Entries[listBoxTarget.SelectedIndex] = new ManagedAnimationEntry(targetEntry.FileName, donorEntry.FileData, donorEntry.Tuples);
            } else {
                log += "REPLACED " + targetEntry.FileName + "\nWITH " + donorEntry.FileName + "\nAND kept props from " + targetEntry.FileName + "\n\n";
                targetPackage.Entries[listBoxTarget.SelectedIndex] = new ManagedAnimationEntry(targetEntry.FileName, donorEntry.FileData, targetEntry.Tuples);
            }
            if (swapLog != null)
            {
                TextBox tB = (TextBox)swapLog.FindName("TextBox_SwapLog");
                tB.Text = log;
            }
            displayTargetPackage.Refresh();
        }

        private void buttonExport_Click(object sender, RoutedEventArgs e) {
            if (targetPackage == null)
                return;
            var dialog = new Ookii.Dialogs.Wpf.VistaSaveFileDialog()
            {
                DefaultExt = ".MTP"
            };
            if (dialog.ShowDialog() == false) {
                return;
            }
            if (dialog.FileName != "") {
                File.WriteAllBytes(dialog.FileName, targetPackage.ToMtp());
                if (checkboxSaveLogs.IsChecked == true)
                {
                    SaveLog();
                }
            }
        }

        private void SaveLog() {
            if (string.IsNullOrEmpty(log))
                return;
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss", CultureInfo.InvariantCulture);
            var logName = $"{timestamp}-{donorFileName ?? ""}-to-{targetFileName}.txt";
            try {
                File.WriteAllText(Path.Combine(AppContext.BaseDirectory, logName), log);
            } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                MessageBox.Show("log failed:\n" + ex.Message, "Error");
            }
        }

        private void buttonSwapLog_Click(object sender, RoutedEventArgs e)
        {
            if (swapLog == null)
                swapLog = new SwapLog(log);
            swapLog.Show();
        }

        private void buttonResetLog_Click(object sender, RoutedEventArgs e)
        {
            if (swapLog != null)
            {
                TextBox tB = (TextBox)swapLog.FindName("TextBox_SwapLog");
                tB.Text = "";
            }
            log = "";
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void buttonReplaceWithFileImport_Click(object sender, RoutedEventArgs e)
        {
            if (listBoxTarget.SelectedIndex == -1)
                return;
            var dialog = new Ookii.Dialogs.Wpf.VistaOpenFileDialog
            {
                Filter = "Motion file (*.MTN)|*.MTN|All files (*.*)|*.*"
            };
            if (dialog.ShowDialog() == false)
            {
                return;
            }
            if (!dialog.FileName.ToLower().EndsWith(".mtn"))
            {
                MessageBox.Show("Pick a 'MTN' file", "Try Again");
                return;
            }
            var donorData = File.ReadAllBytes(dialog.FileName);
            
            var targetEntry = targetPackage.Entries[listBoxTarget.SelectedIndex];
            log += "REPLACED " + targetEntry.FileName + "\nWITH " + dialog.FileName + "\nAND kept props from " + targetEntry.FileName + "\n\n";
            targetPackage.Entries[listBoxTarget.SelectedIndex] = new ManagedAnimationEntry(targetEntry.FileName, donorData, targetEntry.Tuples);
            if (swapLog != null)
            {
                TextBox tB = (TextBox)swapLog.FindName("TextBox_SwapLog");
                tB.Text = log;
            }
            displayTargetPackage.Refresh();
        }

        private void buttonExtract_Click(object sender, RoutedEventArgs e)
        {
            if (listBoxTarget.SelectedIndex == -1)
                return;
            var targetEntry = targetPackage.Entries[listBoxTarget.SelectedIndex];
            var dialog = new Ookii.Dialogs.Wpf.VistaSaveFileDialog
            {
                DefaultExt = ".MTN",
                Filter = "Motion file (*.MTN)|*.MTN|All files (*.*)|*.*",
                FileName = targetEntry.FileName
            };
            if (dialog.ShowDialog() == false)
            {
                return;
            }
            File.WriteAllBytes(dialog.FileName, targetEntry.FileData);
        }

        private void buttonOpenTarget_Click(object sender, RoutedEventArgs e) {
            var dialog = new Ookii.Dialogs.Wpf.VistaOpenFileDialog {
                Filter = "MotionPack files (*.MTP)|*.MTP|All files (*.*)|*.*"
            };
            if (dialog.ShowDialog() == false) {
                return;
            }
            if (!dialog.FileName.ToLower().EndsWith(".mtp")) {
                MessageBox.Show("Pick a 'MTP' file", "Try Again");
                return;
            }
            var data = File.ReadAllBytes(dialog.FileName);
            targetPackage = MotionPackage.FromMtp(data);
            targetFileName = Path.GetFileNameWithoutExtension(dialog.FileName);
            displayTargetPackage = CollectionViewSource.GetDefaultView(targetPackage.Entries);
            listBoxTarget.ItemsSource = displayTargetPackage;
        }

        private void buttonOpenDonor_Click(object sender, RoutedEventArgs e) {
            var dialog = new Ookii.Dialogs.Wpf.VistaOpenFileDialog {
                Filter = "MotionPack files (*.MTP)|*.MTP|All files (*.*)|*.*"
            };
            if (dialog.ShowDialog() == false) {
                return;
            }
            if (!dialog.FileName.ToLower().EndsWith(".mtp")) {
                MessageBox.Show("Pick a 'MTP' file", "Try Again");
                return;
            }
            var data = File.ReadAllBytes(dialog.FileName);
            donorPackage = MotionPackage.FromMtp(data);
            donorFileName = Path.GetFileNameWithoutExtension(dialog.FileName);
            displayDonorPackage = CollectionViewSource.GetDefaultView(donorPackage.Entries);
            listBoxDonor.ItemsSource = displayDonorPackage;
        }
    }
}
