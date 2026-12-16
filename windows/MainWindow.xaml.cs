using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Daylight;

public partial class MainWindow : Window
{
    private const int FocusLengthSeconds = 25 * 60;
    private readonly string _statePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DaylightDemo", "state.json");
    private readonly DispatcherTimer _focusTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private int _focusRemaining = FocusLengthSeconds;
    private DateTime? _focusEndUtc;
    private bool _isLoading;

    public ObservableCollection<TaskItem> Tasks { get; } = [];

    public MainWindow()
    {
        InitializeComponent();
        _isLoading = true;
        TaskItems.ItemsSource = Tasks;
        SetHeader();
        LoadState();
        Tasks.CollectionChanged += (_, _) => { UpdateTaskSummary(); SaveState(); };
        foreach (var task in Tasks) task.PropertyChanged += Task_PropertyChanged;
        _focusTimer.Tick += (_, _) => UpdateFocusTimer();
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); SaveState(); };
        _isLoading = false;
        UpdateTaskSummary();
        UpdateFocusDisplay();
        if (_focusEndUtc is not null && _focusEndUtc > DateTime.UtcNow)
        {
            TimerToggle.Content = "Pause";
            TimerStatus.Text = "Stay with this one thing.";
            _focusTimer.Start();
        }
        else if (_focusEndUtc is not null)
        {
            _focusRemaining = 0;
            _focusEndUtc = null;
            TimerStatus.Text = "Session complete. Take a breath.";
            SaveState();
            UpdateFocusDisplay();
        }
        Closed += (_, _) => { _saveTimer.Stop(); SaveState(); };
    }

    private void SetHeader()
    {
        var now = DateTime.Now;
        DateText.Text = now.ToString("dddd, MMMM d").ToUpperInvariant();
        GreetingText.Text = now.Hour < 12 ? "Good morning.\nMake room for what matters."
            : now.Hour < 18 ? "Good afternoon.\nMake room for what matters."
            : "Good evening.\nMake room for what matters.";
    }

    private void LoadState()
    {
        try
        {
            if (!File.Exists(_statePath))
            {
                Tasks.Add(new TaskItem("Pick one thing to focus on"));
                Tasks.Add(new TaskItem("Take a proper break"));
                Tasks.Add(new TaskItem("Make a little progress", true));
                return;
            }

            var state = JsonSerializer.Deserialize<DaylightState>(File.ReadAllText(_statePath));
            if (state is null) return;
            foreach (var task in state.Tasks ?? [])
            {
                Tasks.Add(task);
            }
            NotesInput.Text = state.Notes ?? string.Empty;
            _focusRemaining = Math.Clamp(state.FocusRemainingSeconds, 0, FocusLengthSeconds);
            _focusEndUtc = state.FocusEndUtc;
        }
        catch
        {
            // A damaged or unavailable save file should not prevent opening the app.
            Tasks.Clear();
            Tasks.Add(new TaskItem("Pick one thing to focus on"));
            Tasks.Add(new TaskItem("Take a proper break"));
        }
    }

    private void SaveState()
    {
        if (_isLoading) return;
        try
        {
            var folder = Path.GetDirectoryName(_statePath)!;
            Directory.CreateDirectory(folder);
            var state = new DaylightState
            {
                Tasks = Tasks.ToList(),
                Notes = NotesInput.Text,
                FocusRemainingSeconds = _focusRemaining,
                FocusEndUtc = _focusEndUtc
            };
            File.WriteAllText(_statePath, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
            SaveStatus.Text = "Saved on this device";
        }
        catch
        {
            SaveStatus.Text = "Could not save right now";
        }
    }

    private void UpdateTaskSummary()
    {
        var remaining = Tasks.Count(task => !task.IsDone);
        TaskCount.Text = $"{remaining} left";
        TaskHint.Text = Tasks.Count > 0 && remaining == 0
            ? "Everything on your list is done. Nice work."
            : "Small steps count.";
    }

    private void Task_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TaskItem.IsDone))
        {
            UpdateTaskSummary();
            SaveState();
        }
    }

    private void AddTask_Click(object sender, RoutedEventArgs e) => AddTask();

    private void NewTaskInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AddTask();
            e.Handled = true;
        }
    }

    private void AddTask()
    {
        var text = NewTaskInput.Text.Trim();
        if (text.Length == 0) return;
        var task = new TaskItem(text);
        task.PropertyChanged += Task_PropertyChanged;
        Tasks.Add(task);
        NewTaskInput.Clear();
        NewTaskInput.Focus();
    }

    private void RemoveTask_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is TaskItem task)
        {
            task.PropertyChanged -= Task_PropertyChanged;
            Tasks.Remove(task);
        }
    }

    private void TimerToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_focusTimer.IsEnabled)
        {
            UpdateFocusTimer();
            _focusTimer.Stop();
            _focusEndUtc = null;
            TimerToggle.Content = "Start focus";
            TimerStatus.Text = "One thing at a time.";
            SaveState();
            return;
        }

        if (_focusRemaining <= 0) _focusRemaining = FocusLengthSeconds;
        _focusEndUtc = DateTime.UtcNow.AddSeconds(_focusRemaining);
        TimerToggle.Content = "Pause";
        TimerStatus.Text = "Stay with this one thing.";
        SaveState();
        _focusTimer.Start();
        UpdateFocusDisplay();
    }

    private void TimerReset_Click(object sender, RoutedEventArgs e)
    {
        _focusTimer.Stop();
        _focusEndUtc = null;
        _focusRemaining = FocusLengthSeconds;
        TimerToggle.Content = "Start focus";
        TimerStatus.Text = "One thing at a time.";
        UpdateFocusDisplay();
        SaveState();
    }

    private void UpdateFocusTimer()
    {
        if (_focusEndUtc is null) return;
        _focusRemaining = Math.Max(0, (int)Math.Ceiling((_focusEndUtc.Value - DateTime.UtcNow).TotalSeconds));
        UpdateFocusDisplay();
        if (_focusRemaining == 0)
        {
            _focusTimer.Stop();
            _focusEndUtc = null;
            TimerToggle.Content = "Start focus";
            TimerStatus.Text = "Session complete. Take a breath.";
            SaveState();
        }
    }

    private void UpdateFocusDisplay()
    {
        var minutes = _focusRemaining / 60;
        var seconds = _focusRemaining % 60;
        TimerValue.Text = $"{minutes:00}:{seconds:00}";
        var progress = 1 - (double)_focusRemaining / FocusLengthSeconds;
        TimerProgress.StrokeDashArray = new DoubleCollection
        {
            Math.Max(0.01, progress * 71.5), Math.Max(0.01, (1 - progress) * 71.5)
        };
    }

    private void NotesInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isLoading) return;
        SaveStatus.Text = "Saving…";
        _saveTimer.Stop();
        _saveTimer.Start();
    }
}

public sealed class TaskItem : INotifyPropertyChanged
{
    private bool _isDone;

    public string Text { get; set; } = string.Empty;
    public bool IsDone
    {
        get => _isDone;
        set
        {
            if (_isDone == value) return;
            _isDone = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDone)));
        }
    }

    public TaskItem() { }
    public TaskItem(string text, bool isDone = false) { Text = text; _isDone = isDone; }
    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class DaylightState
{
    public List<TaskItem>? Tasks { get; set; }
    public string? Notes { get; set; }
    public int FocusRemainingSeconds { get; set; } = 25 * 60;
    public DateTime? FocusEndUtc { get; set; }
}
