using System.ComponentModel;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using gdo_file_organizer_app.Models;
using gdo_file_organizer_app.Services;
using Microsoft.Win32;

namespace gdo_file_organizer_app;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly IFileService _fileService;
    private readonly BackgroundWorker _backgroundWorker;

    private int _count;
    private readonly List<string> _missingFiles = [];
    private readonly List<string> _presentFiles = [];
    private OperationStage _currentStage = OperationStage.Clear;
    private string _sourceFilePath = string.Empty;
    private string _destinationFilePath = string.Empty;
    private FileType _fileType = FileType.All;
    private bool _isDeleteSelected;

    public MainWindow() : this(new FileService())
    {
    }

    // Constructor for dependency injection (useful for testing)
    public MainWindow(IFileService fileService)
    {
        InitializeComponent();
        VersionLabel.Text = $"v{typeof(MainWindow).Assembly.GetName().Version!.ToString(2)}";

        _fileService = fileService;
        DataContext = new FileOrganizerModel();

        InitializeUI();

        _backgroundWorker = new BackgroundWorker { WorkerReportsProgress = true };
        _backgroundWorker.DoWork += BackgroundWorker_DoWork;
        _backgroundWorker.ProgressChanged += BackgroundWorker_ProgressChanged;
        _backgroundWorker.RunWorkerCompleted += BackgroundWorker_RunWorkerCompleted;
    }

    private void InitializeUI()
    {
        Common_Progress_Bar.Value = 0;
        Percentage_lbl.Text = "0%";
        EmptyState.Visibility = Visibility.Visible;
        Console_Save_btn.IsEnabled = false;
        Status.Text = "Ready";
    }

    #region Button Click Handlers

    private void Source_open_btn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select the path of your source files",
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            Source_txt.Text = dialog.FolderName;
            _sourceFilePath = dialog.FolderName;
        }
    }

    private void Destination_open_btn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select the path of your destination files",
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            Destination_txt.Text = dialog.FolderName;
            _destinationFilePath = dialog.FolderName;
        }
    }

    private void Copy_btn_Click(object sender, RoutedEventArgs e)
    {
        _isDeleteSelected = false;

        if (!ValidateInputs(out var selection))
            return;

        var result = MessageBox.Show($"Copy {selection} to the destination folder?", "File organizer confirmation window",
            MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            StartOperation(OperationStage.Copy);
        }
    }

    private void Verify_btn_Click(object sender, RoutedEventArgs e)
    {
        _isDeleteSelected = false;

        if (!ValidateInputs(out var selection))
            return;

        var result = MessageBox.Show($"Check {selection} for matching filenames in the destination folder?", "File organizer confirmation window",
            MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            _missingFiles.Clear();
            _presentFiles.Clear();
            StartOperation(OperationStage.Verify);
        }
    }

    private void delete_btn_Click(object sender, RoutedEventArgs e)
    {
        _isDeleteSelected = true;

        if (!ValidateInputs(out var selection))
            return;

        var result = MessageBox.Show($"Scan {selection} for matching filenames before deleting source files?", "File organizer confirmation window",
            MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            _missingFiles.Clear();
            _presentFiles.Clear();
            StartOperation(OperationStage.Verify);
        }
    }

    private void Clear_btn_Click(object sender, RoutedEventArgs e)
    {
        _isDeleteSelected = false;
        _sourceFilePath = string.Empty;
        Source_txt.Text = string.Empty;
        _destinationFilePath = string.Empty;
        Destination_txt.Text = string.Empty;
        rb_photo.IsChecked = false;
        rb_video.IsChecked = false;
        rb_all.IsChecked = false;
        _count = 0;
        _missingFiles.Clear();
        _presentFiles.Clear();
        Output_Window.Document.Blocks.Clear();
        _fileType = FileType.All;
        InitializeUI();
    }

    private void Console_Save_btn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save the Console log to File",
            Filter = "Log files (*.log)|*.log"
        };

        if (dialog.ShowDialog() == true)
        {
            var text = new TextRange(Output_Window.Document.ContentStart, Output_Window.Document.ContentEnd).Text;
            _fileService.SaveTextToFile(text, dialog.FileName);
        }
    }

    #endregion

    #region Helper Methods

    private bool ValidateInputs(out string selection)
    {
        selection = string.Empty;

        if (rb_photo.IsChecked != true && rb_video.IsChecked != true && rb_all.IsChecked != true)
        {
            MessageBox.Show("Choose Photos, Videos, or All files to continue.", "Validation Error",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (!_fileService.ValidatePaths(Source_txt.Text, Destination_txt.Text, out var errorMessage))
        {
            MessageBox.Show(errorMessage, "Validation Error",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (rb_photo.IsChecked == true)
        {
            selection = "photos";
            _fileType = FileType.Photo;
        }
        else if (rb_video.IsChecked == true)
        {
            selection = "videos";
            _fileType = FileType.Video;
        }
        else
        {
            selection = "all files";
            _fileType = FileType.All;
        }

        return true;
    }

    private void Log(string message)
    {
        Output_Window.Document.Blocks.Add(new Paragraph(new Run(message))
        {
            Margin = new Thickness(0, 0, 0, 9)
        });
    }

    private void StartOperation(OperationStage stage)
    {
        _count = 0;
        SetButtonsEnabled(false);

        _sourceFilePath = Source_txt.Text;
        _destinationFilePath = Destination_txt.Text;

        Output_Window.Document.Blocks.Clear();
        EmptyState.Visibility = Visibility.Collapsed;
        Console_Save_btn.IsEnabled = true;
        Common_Progress_Bar.Value = 0;
        Percentage_lbl.Text = "0%";
        Status.Text = stage switch
        {
            OperationStage.Verify => "Checking filenames…",
            OperationStage.DeletePresent => "Deleting…",
            _ => "Copying…"
        };
        Log($"Source: {_sourceFilePath}");
        Log($"Destination: {_destinationFilePath}");
        Output_Window.ScrollToEnd();

        _currentStage = stage;
        _backgroundWorker.RunWorkerAsync();
    }

    private void SetButtonsEnabled(bool enabled)
    {
        Inputs.IsEnabled = enabled;
        verify_btn.IsEnabled = enabled;
        copy_btn.IsEnabled = enabled;
        clear_btn.IsEnabled = enabled;
        delete_btn.IsEnabled = enabled;
    }

    #endregion

    #region Background Worker

    private void BackgroundWorker_DoWork(object? sender, DoWorkEventArgs e)
    {
        Thread.Sleep(500);

        switch (_currentStage)
        {
            case OperationStage.Verify:
                ProcessVerify();
                break;
            case OperationStage.Copy:
                ProcessCopy();
                break;
            case OperationStage.CopyMissing:
                ProcessCopyMissing();
                break;
            case OperationStage.DeletePresent:
                ProcessDeletePresent();
                break;
        }
    }

    private void ProcessVerify()
    {
        var sourceFiles = _fileService.GetFilteredFiles(_sourceFilePath, _fileType);

        for (int i = 0; i < sourceFiles.Length; i++)
        {
            var fileName = Path.GetFileName(sourceFiles[i]);
            var percentage = (i + 1) * 100 / sourceFiles.Length;

            if (!_fileService.FileExistsInDirectory(fileName, _destinationFilePath))
            {
                _missingFiles.Add(sourceFiles[i]);
                _backgroundWorker.ReportProgress(percentage, $"Missing: {fileName}");
            }
            else
            {
                _presentFiles.Add(sourceFiles[i]);
                _backgroundWorker.ReportProgress(percentage, $"Found: {fileName}");
            }
            _count++;
            Thread.Sleep(50);
        }
    }

    private void ProcessCopy()
    {
        var sourceFiles = _fileService.GetFilteredFiles(_sourceFilePath, _fileType);

        for (int i = 0; i < sourceFiles.Length; i++)
        {
            var fileName = Path.GetFileName(sourceFiles[i]);
            var fileDate = _fileService.GetDateTimeFromFileName(sourceFiles[i]);
            var folderName = fileDate.ToString("yyyy-MM-dd");
            var percentage = (i + 1) * 100 / sourceFiles.Length;

            if (!_fileService.FileExistsInDirectory(fileName, _destinationFilePath))
            {
                _fileService.CopyFile(sourceFiles[i], _destinationFilePath, folderName);
                _count++;
                _backgroundWorker.ReportProgress(percentage, $"Copied: {fileName}");
            }
            _backgroundWorker.ReportProgress(percentage);
            Thread.Sleep(50);
        }
    }

    private void ProcessCopyMissing()
    {
        for (int i = 0; i < _missingFiles.Count; i++)
        {
            var fileName = Path.GetFileName(_missingFiles[i]);
            var fileDate = _fileService.GetDateTimeFromFileName(_missingFiles[i]);
            var folderName = fileDate.ToString("yyyy-MM-dd");
            var percentage = (i + 1) * 100 / _missingFiles.Count;

            if (!_fileService.FileExistsInDirectory(fileName, _destinationFilePath))
            {
                _fileService.CopyFile(_missingFiles[i], _destinationFilePath, folderName);
                _count++;
                _backgroundWorker.ReportProgress(percentage, $"Copied: {fileName}");
            }
            _backgroundWorker.ReportProgress(percentage);
            Thread.Sleep(50);
        }
    }

    private void ProcessDeletePresent()
    {
        for (int i = 0; i < _presentFiles.Count; i++)
        {
            var fileName = Path.GetFileName(_presentFiles[i]);
            var percentage = (i + 1) * 100 / _presentFiles.Count;

            if (_fileService.FileExistsInDirectory(fileName, _destinationFilePath))
            {
                _fileService.DeleteFile(_presentFiles[i]);
                _count++;
                _backgroundWorker.ReportProgress(percentage, $"Deleted: {fileName}");
            }
            _backgroundWorker.ReportProgress(percentage);
            Thread.Sleep(50);
        }
    }

    private void BackgroundWorker_ProgressChanged(object? sender, ProgressChangedEventArgs e)
    {
        Common_Progress_Bar.Value = e.ProgressPercentage;
        Percentage_lbl.Text = $"{e.ProgressPercentage}%";

        if (e.UserState is string message && !string.IsNullOrEmpty(message))
        {
            Log(message);
            Output_Window.ScrollToEnd();
        }
    }

    private void BackgroundWorker_RunWorkerCompleted(object? sender, RunWorkerCompletedEventArgs e)
    {
        if (e.Error is not null)
        {
            Status.Text = "Failed";
            Log($"Operation failed: {e.Error.Message}");
            Output_Window.ScrollToEnd();
            SetButtonsEnabled(true);
            return;
        }

        Status.Text = "Completed";
        Common_Progress_Bar.Value = 100;
        Percentage_lbl.Text = "100%";
        if (_currentStage == OperationStage.Verify)
        {
            HandleVerifyCompleted();
        }
        else
        {
            Log($"Files processed: {_count}");
            Output_Window.ScrollToEnd();
            SetButtonsEnabled(true);
        }
    }

    private void HandleVerifyCompleted()
    {
        Log($"Missing files: {_missingFiles.Count}");
        Output_Window.ScrollToEnd();
        SetButtonsEnabled(true);

        if (!_isDeleteSelected && _missingFiles.Count > 0)
        {
            var result = MessageBox.Show("Do you want to copy the Missing Files?", "Copy File Window",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                StartOperation(OperationStage.CopyMissing);
            }
        }
        else if (_isDeleteSelected && _presentFiles.Count > 0)
        {
            var result = MessageBox.Show($"Permanently delete {_presentFiles.Count} source file(s)?\n\nOnly filenames were matched. Destination files may have different contents.", "Delete File Window",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

            if (result == MessageBoxResult.Yes)
            {
                StartOperation(OperationStage.DeletePresent);
            }
        }
    }

    #endregion
}
