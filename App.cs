// Starlit Jump List Order - the window.
// Core.cs reads and changes the pins, Finder.cs finds the apps, Window.xaml is the layout.

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// What Windows shows on the program's Properties page
[assembly: AssemblyTitle("Starlit Jump List Order")]
[assembly: AssemblyDescription("Reorders and unpins the items pinned in an app's jump list")]
[assembly: AssemblyProduct("Starlit Jump List Order")]
[assembly: AssemblyCompany("Kronir")]
[assembly: AssemblyCopyright("(c) 2026 Kronir. MIT licence.")]
[assembly: AssemblyVersion(StarlitJump.Core.Version + ".0.0")]
[assembly: AssemblyFileVersion(StarlitJump.Core.Version + ".0.0")]
[assembly: AssemblyInformationalVersion(StarlitJump.Core.Version)]
// 4.6.2 is the first .NET Framework that rescales windows per display
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.6.2", FrameworkDisplayName = ".NET Framework 4.6.2")]

namespace StarlitJump
{
    internal static class Program
    {
        private const string AppTitle = "Starlit Jump List Order";
        private static MainUi _ui;

        [STAThread]
        private static int Main()
        {
            Core.InitLog(AppDomain.CurrentDomain.BaseDirectory);
            try
            {
                Core.Log("---- start: version " + Core.Version + " (exe), " + Core.Describe());
                Core.Log(Core.Probe());
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                app.DispatcherUnhandledException += OnUnhandled;
                _ui = new MainUi();
                app.SessionEnding += delegate { _ui.SessionEnding = true; };
                app.Run(_ui.Window);
                Core.Log("---- closed");
                return 0;
            }
            catch (Exception ex)
            {
                Core.Log("START FAILED: " + ex);
                MessageBox.Show(ex.ToString(), AppTitle, MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }

        // A mistake in one button or mouse handler is logged and shown; the window stays open.
        private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Core.Log("ERROR: " + e.Exception);
            e.Handled = true;
            try
            {
                if (_ui != null) _ui.ShowProblem("Something went wrong: " + e.Exception.Message);
            }
            catch { }
        }
    }

    internal sealed class MainUi
    {
        public readonly Window Window;

        private readonly ListBox _appList;
        private readonly TextBlock _appEmpty;
        private readonly TextBox _searchBox;
        private readonly TextBlock _searchHint;
        private readonly Button _refreshButton;
        private readonly Button _addButton;
        private readonly ListBox _pinList;
        private readonly TextBlock _pinEmpty;
        private readonly TextBlock _pinHeading;
        private readonly TextBlock _pinTotal;
        private readonly Button _topButton;
        private readonly Button _upButton;
        private readonly Button _downButton;
        private readonly Button _bottomButton;
        private readonly Button _sortButton;
        private readonly Button _undoButton;
        private readonly Button _resetButton;
        private readonly Button _applyButton;
        private readonly TextBlock _statusText;

        private readonly RadioButton[] _themeButtons;    // in the order of ThemeChoice
        private ThemeChoice _theme;
        private Palette _palette;
        private bool _glassOn;                  // Windows is drawing its glass behind the window

        private List<AppEntry> _allApps;        // every app found
        private List<AppEntry> _shownApps;      // the ones matching the search box
        private AppEntry _current;              // the app whose pins are shown
        private PinList _pins;
        private string _loadedStamp = "";
        private bool _scanned;
        private bool _asking;                   // the unsaved-changes question is open
        public bool SessionEnding;              // Windows is signing out or shutting down: don't hold it up

        private bool _dragArmed;
        private bool _dragActive;
        private int _dragIndex = -1;
        private Point _dragStart;
        private ScrollViewer _scroller;

        private enum Tone { Info, Todo, Good, Bad, Note }

        public MainUi()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            using (Stream layout = assembly.GetManifestResourceStream("Window.xaml"))
            {
                if (layout == null) throw new InvalidOperationException("The window layout is missing from the program file.");
                Window = (Window)XamlReader.Load(layout);
            }
            Window.Title = "Starlit Jump List Order " + Core.Version;
            Panel sky = (Panel)Window.FindName("HeaderSky");
            sky.Children.Add(new Horizon());
            sky.Children.Add(new FaintStars());
            _theme = Themes.LoadChoice();
            ApplyTheme();
            try
            {
                using (Stream icon = assembly.GetManifestResourceStream("App.ico"))
                {
                    if (icon != null) Window.Icon = BitmapFrame.Create(icon, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                }
            }
            catch (Exception ex) { Core.Log("ERROR in icon: " + ex.Message); }

            _appList = (ListBox)Window.FindName("AppList");
            _appEmpty = (TextBlock)Window.FindName("AppEmpty");
            _searchBox = (TextBox)Window.FindName("SearchBox");
            _searchHint = (TextBlock)Window.FindName("SearchHint");
            _refreshButton = (Button)Window.FindName("RefreshButton");
            _addButton = (Button)Window.FindName("AddButton");
            _pinList = (ListBox)Window.FindName("PinList");
            _pinEmpty = (TextBlock)Window.FindName("PinEmpty");
            _pinHeading = (TextBlock)Window.FindName("PinHeading");
            _pinTotal = (TextBlock)Window.FindName("PinTotal");
            _topButton = (Button)Window.FindName("TopButton");
            _upButton = (Button)Window.FindName("UpButton");
            _downButton = (Button)Window.FindName("DownButton");
            _bottomButton = (Button)Window.FindName("BottomButton");
            _sortButton = (Button)Window.FindName("SortButton");
            _undoButton = (Button)Window.FindName("UndoButton");
            _resetButton = (Button)Window.FindName("ResetButton");
            _applyButton = (Button)Window.FindName("ApplyButton");
            _statusText = (TextBlock)Window.FindName("StatusText");
            _themeButtons = new RadioButton[]
            {
                (RadioButton)Window.FindName("ThemeSystem"),
                (RadioButton)Window.FindName("ThemeLight"),
                (RadioButton)Window.FindName("ThemeDark"),
                (RadioButton)Window.FindName("ThemeNebula"),
                (RadioButton)Window.FindName("ThemeGlass"),
                (RadioButton)Window.FindName("ThemeVoid")
            };
            _themeButtons[(int)_theme].IsChecked = true;
            for (int i = 0; i < _themeButtons.Length; i++)
            {
                ThemeChoice choice = (ThemeChoice)i;
                _themeButtons[i].Checked += delegate { ChooseTheme(choice); };
            }

            Window.SourceInitialized += delegate
            {
                IntPtr handle = new WindowInteropHelper(Window).Handle;
                Core.SetTitleBar(handle, _palette.IsDark, _palette.Caption, _palette.CaptionText);
                ApplyGlass();
                HwndSource source = HwndSource.FromHwnd(handle);
                if (source != null) source.AddHook(OnWindowMessage);
            };
            Window.ContentRendered += delegate
            {
                if (_scanned) return;
                _scanned = true;
                Refresh();
            };
            Window.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                if (!SessionEnding && !MayLeave()) e.Cancel = true;
            };
            Window.Activated += delegate { ApplyBackground(); };
            Window.Deactivated += delegate { ApplyBackground(); };
            Window.PreviewKeyDown += OnWindowKey;

            _refreshButton.Click += delegate { AskAndRefresh(); };
            _addButton.Click += delegate { AddApp(); };
            _searchBox.TextChanged += delegate
            {
                _searchHint.Visibility = (_searchBox.Text.Length > 0) ? Visibility.Collapsed : Visibility.Visible;
                if (_scanned) ShowAppList();
            };
            _appList.SelectionChanged += delegate { OnAppSelected(); };
            _pinList.SelectionChanged += delegate { UpdateState(); };

            _topButton.Click += delegate { MoveSelected(0); };
            _upButton.Click += delegate { MoveSelected(_pinList.SelectedIndex - 1); };
            _downButton.Click += delegate { MoveSelected(_pinList.SelectedIndex + 1); };
            _bottomButton.Click += delegate { MoveSelected(int.MaxValue); };
            _sortButton.Click += delegate { SortPins(); };
            _resetButton.Click += delegate
            {
                ShowApp(_current);
                SetStatus("Back to what Windows has now.", Tone.Info);
            };
            _applyButton.Click += delegate { Apply(); };
            _undoButton.Click += delegate { Undo(); };

            _pinList.PreviewKeyDown += OnPinKey;
            _pinList.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnRowButton));
            _pinList.PreviewMouseLeftButtonDown += OnPinMouseDown;
            _pinList.PreviewMouseMove += OnPinMouseMove;
            _pinList.PreviewMouseLeftButtonUp += delegate { StopDrag(); };
            _pinList.LostMouseCapture += delegate
            {
                if (!_dragActive) return;
                _dragActive = false;
                _dragArmed = false;
                _pinList.Cursor = null;
                UpdateState();
            };

            UpdateState();
            SetStatus("Looking for apps with pinned items...", Tone.Info);
        }

        // ------------------------------------------------------------ theme

        private void ChooseTheme(ThemeChoice choice)
        {
            if (choice == _theme) return;
            _theme = choice;
            Themes.SaveChoice(choice);
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            Palette palette = Themes.Resolve(_theme, Themes.WindowsUsesDark());
            if (ReferenceEquals(palette, _palette)) return;
            _palette = palette;
            // on the application, not the window, so that tooltips find the colours too
            Themes.Apply(palette, Application.Current.Resources);
            Core.SetTitleBar(new WindowInteropHelper(Window).Handle, palette.IsDark, palette.Caption, palette.CaptionText);
            ApplyGlass();
        }

        // The Glass theme has Windows' own blur behind the window. The other themes have none.
        private void ApplyGlass()
        {
            IntPtr window = new WindowInteropHelper(Window).Handle;
            HwndSource source = (window == IntPtr.Zero) ? null : HwndSource.FromHwnd(window);
            bool wanted = _theme == ThemeChoice.Glass && Themes.WindowsUsesGlass();
            if (source != null && (wanted || _glassOn))
            {
                _glassOn = Core.SetGlass(source.Handle, wanted);
                source.CompositionTarget.BackgroundColor = _glassOn ? Colors.Transparent : Colors.Black;
                if (_glassOn && Window.IsActive)
                {
                    Window.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(delegate
                    {
                        if (_glassOn && Window.IsActive) Core.WakeGlass(window);
                    }));
                }
            }
            ApplyBackground();
        }

        // Glass is see-through only while the window is in use; see Themes.GlassAtRest.
        private void ApplyBackground()
        {
            if (_theme != ThemeChoice.Glass) { Window.Resources.Remove("Bg"); return; }
            bool clear = _glassOn && Window.IsActive;
            Window.Resources["Bg"] = Themes.MakeBrush(clear ? Themes.Glass.Colors[0, 1] : Themes.GlassAtRest);
        }

        // Windows sends this to every window when its own light, dark or transparency setting changes.
        private IntPtr OnWindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_SETTINGCHANGE = 0x001A;
            if (message == WM_SETTINGCHANGE && _theme == ThemeChoice.System) ApplyTheme();
            else if (message == WM_SETTINGCHANGE && _theme == ThemeChoice.Glass && Themes.WindowsUsesGlass() != _glassOn) ApplyGlass();
            return IntPtr.Zero;
        }

        // ------------------------------------------------------------ small helpers

        public void ShowProblem(string text)
        {
            SetStatus(text, Tone.Bad);
        }

        private void SetStatus(string text, Tone tone)
        {
            _statusText.Text = text;
            string key = "TextDim";
            if (tone == Tone.Todo) key = "Text";
            else if (tone == Tone.Good) key = "Good";
            else if (tone == Tone.Bad) key = "Bad";
            else if (tone == Tone.Note) key = "Note";
            _statusText.SetResourceReference(TextBlock.ForegroundProperty, key);    // follows a theme change
        }

        private static ImageSource ToImage(IconData icon)
        {
            if (icon == null || icon.Pixels == null) return null;
            try
            {
                BitmapSource image = BitmapSource.Create(icon.Width, icon.Height, 96, 96, PixelFormats.Pbgra32, null, icon.Pixels, icon.Width * 4);
                image.Freeze();
                return image;
            }
            catch { return null; }
        }

        private bool Changed()
        {
            return _pins != null && _pins.OrderStamp() != _loadedStamp;
        }

        private void UpdateState()
        {
            int count = (_pins == null) ? 0 : _pins.Count;
            int index = _pinList.SelectedIndex;
            bool changed = Changed();

            _topButton.IsEnabled = index > 0;
            _upButton.IsEnabled = index > 0;
            _downButton.IsEnabled = index >= 0 && index < count - 1;
            _bottomButton.IsEnabled = index >= 0 && index < count - 1;
            _sortButton.IsEnabled = count > 1;
            _applyButton.IsEnabled = changed;
            _resetButton.IsEnabled = changed;
            _undoButton.IsEnabled = !changed && _current != null && Core.HasBackup(_current);

            _pinTotal.Text = (_current == null) ? "" : count + (count == 1 ? " item" : " items");
            if (_current == null)
            {
                _pinHeading.Text = "Pinned items";
                _pinEmpty.Text = "Choose an app on the left.";
                _pinEmpty.Visibility = Visibility.Visible;
            }
            else
            {
                _pinHeading.Text = "Pinned in " + (_current.Name ?? "this app");
                if (count == 0)
                {
                    _pinEmpty.Text = changed
                        ? "Every item is removed. Click Apply changes to unpin them all, or Reset to keep them."
                        : "This app has no pinned items now.";
                    _pinEmpty.Visibility = Visibility.Visible;
                }
                else
                {
                    _pinEmpty.Visibility = Visibility.Collapsed;
                }
            }
        }

        // ------------------------------------------------------------ apps

        private void ShowApp(AppEntry app)
        {
            _current = app;
            _pins = null;
            _loadedStamp = "";
            if (app == null)
            {
                _pinList.ItemsSource = null;
                UpdateState();
                return;
            }
            _pins = Core.LoadPins(app.AppId);
            for (int i = 0; i < _pins.Count; i++) _pins[i].Icon = ToImage(_pins[i].RawIcon);
            _loadedStamp = _pins.OrderStamp();
            _pinList.ItemsSource = _pins;
            app.PinCount = _pins.Count;
            UpdateState();
        }

        private void ShowAppList()
        {
            _shownApps = Core.Filter(_allApps, _searchBox.Text);
            _appList.ItemsSource = _shownApps;
            if (_shownApps.Count > 0)
            {
                _appEmpty.Visibility = Visibility.Collapsed;
            }
            else
            {
                _appEmpty.Text = (_allApps == null || _allApps.Count == 0)
                    ? "No apps with pinned jump list items were found."
                    : "No app matches that search.";
                _appEmpty.Visibility = Visibility.Visible;
            }
        }

        private void Refresh()
        {
            string keep = (_current == null) ? null : _current.Hash;
            Window.Cursor = Cursors.Wait;
            try
            {
                Finder.FindAll();
                _allApps = Core.Scan();
                for (int i = 0; i < _allApps.Count; i++) _allApps[i].Icon = ToImage(Core.GetIcon(_allApps[i].IconSource));
                ShowAppList();
                int again = Core.IndexOfHash(_shownApps, keep);
                ShowApp(null);
                if (again >= 0) _appList.SelectedIndex = again;

                int unknown = Core.UnknownPinnedLists;
                if (_allApps.Count > 0)
                {
                    string text = "Found " + _allApps.Count + " app(s) with pinned items.";
                    if (unknown > 0)
                    {
                        SetStatus(text + " " + unknown + " more jump list(s) have pins but belong to apps this tool could not identify. "
                            + "If one of yours is missing, use Add app to pick its program or shortcut.", Tone.Note);
                    }
                    else
                    {
                        SetStatus(text + " Choose one, drag its items into order, then Apply changes.", Tone.Info);
                    }
                }
                else
                {
                    SetStatus("No pinned jump list items were found. If an app is missing, use Add app. Details are in " + Core.LogPath, Tone.Note);
                }
            }
            catch (Exception ex)
            {
                Core.Log("ERROR in refresh: " + ex);
                SetStatus("Could not read the jump lists: " + ex.Message, Tone.Bad);
            }
            finally
            {
                Window.Cursor = null;
            }
        }

        private void OnAppSelected()
        {
            AppEntry app = _appList.SelectedItem as AppEntry;
            if (app == null) return;
            if (_current != null && app.Hash == _current.Hash && _pins != null) return;
            if (Changed())
            {
                // ask once the click that got here has finished
                if (!_asking) Window.Dispatcher.BeginInvoke(new Action(delegate { AskAndShow(app); }));
                return;
            }
            OpenApp(app);
        }

        private void OpenApp(AppEntry app)
        {
            try
            {
                ShowApp(app);
                if (_pins.Count > 1)
                    SetStatus("Drag an item up or down, or select it and use the buttons. The X on a row unpins it. Nothing changes until you click Apply changes.", Tone.Info);
                else if (_pins.Count == 1)
                    SetStatus("This app has one pinned item, so there is nothing to reorder.", Tone.Info);
                else
                    SetStatus("This app has no pinned items now.", Tone.Info);
            }
            catch (Exception ex)
            {
                Core.Log("ERROR in select app: " + ex);
                SetStatus("Could not read that app's pinned items: " + ex.Message, Tone.Bad);
            }
        }

        // ------------------------------------------------------------ unsaved changes

        // Before anything that would drop changes not applied yet. True when it is fine to go on.
        private bool MayLeave()
        {
            if (!Changed()) return true;
            if (_asking) return false;
            _asking = true;
            try
            {
                Answer answer = AskAboutChanges();
                if (answer == Answer.Cancel) return false;
                if (answer == Answer.Apply) return Apply();     // stay here if Windows did not take them
                ShowApp(_current);
                return true;
            }
            finally { _asking = false; }
        }

        private void AskAndShow(AppEntry app)
        {
            if (MayLeave()) OpenApp(app);
            // the list on the left goes back to the app whose pins are shown
            int at = (_current == null) ? -1 : Core.IndexOfHash(_shownApps, _current.Hash);
            _appList.SelectedIndex = at;
        }

        private void AskAndRefresh()
        {
            if (MayLeave()) Refresh();
        }

        private enum Answer { Cancel, Discard, Apply }

        private Answer AskAboutChanges()
        {
            Answer answer = Answer.Cancel;
            Window dialog = new Window();
            dialog.Resources = Window.Resources;        // same button styles
            dialog.Title = "Unsaved changes";
            dialog.Owner = Window;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            dialog.ResizeMode = ResizeMode.NoResize;
            dialog.SizeToContent = SizeToContent.WidthAndHeight;
            dialog.ShowInTaskbar = false;
            dialog.UseLayoutRounding = true;
            dialog.FontSize = 14;
            dialog.SetResourceReference(Control.BackgroundProperty, "DialogBg");
            dialog.SetResourceReference(Control.ForegroundProperty, "Text");
            dialog.SetResourceReference(Control.FontFamilyProperty, "UiFont");

            TextBlock question = new TextBlock();
            question.Text = "Apply your changes to " + (_current.Name ?? "this app") + "?";
            question.FontSize = 18;
            question.FontWeight = FontWeights.SemiBold;
            question.TextWrapping = TextWrapping.Wrap;
            TextBlock detail = new TextBlock();
            detail.Text = "You changed its pinned items, but Windows doesn't have the changes yet.";
            detail.TextWrapping = TextWrapping.Wrap;
            detail.Margin = new Thickness(0, 6, 0, 20);
            detail.SetResourceReference(TextBlock.ForegroundProperty, "TextDim");

            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            Button cancel = DialogButton("Cancel", "Btn");
            cancel.IsCancel = true;
            Button discard = DialogButton("Discard", "Btn");
            discard.Click += delegate { answer = Answer.Discard; dialog.Close(); };
            Button apply = DialogButton("Apply changes", "BtnPrimary");
            apply.IsDefault = true;
            apply.Click += delegate { answer = Answer.Apply; dialog.Close(); };
            buttons.Children.Add(cancel);
            buttons.Children.Add(discard);
            buttons.Children.Add(apply);

            StackPanel content = new StackPanel();
            content.Margin = new Thickness(22, 18, 22, 18);
            content.Width = 400;
            content.Children.Add(question);
            content.Children.Add(detail);
            content.Children.Add(buttons);
            dialog.Content = content;

            dialog.SourceInitialized += delegate
            {
                Core.SetTitleBar(new WindowInteropHelper(dialog).Handle, _palette.IsDark, _palette.Caption, _palette.CaptionText);
            };
            dialog.Loaded += delegate { apply.Focus(); };
            dialog.ShowDialog();
            return answer;
        }

        private static Button DialogButton(string text, string style)
        {
            Button button = new Button();
            button.Content = text;
            button.Margin = new Thickness(8, 0, 0, 0);
            button.SetResourceReference(FrameworkElement.StyleProperty, style);
            return button;
        }

        // an app that was not found automatically: the user points at its program or shortcut
        private void AddApp()
        {
            try
            {
                Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog();
                dialog.Title = "Choose the program, or its shortcut";
                dialog.Filter = "Programs and shortcuts (*.exe;*.lnk)|*.exe;*.lnk";
                dialog.DereferenceLinks = false;
                if (dialog.ShowDialog(Window) != true) return;
                AddResult result = Core.AddFromFile(dialog.FileName);
                if (result.App == null)
                {
                    SetStatus(result.Message, Tone.Note);
                    return;
                }
                AppEntry app = result.App;
                if (_allApps == null) _allApps = new List<AppEntry>();
                if (Core.IndexOfHash(_allApps, app.Hash) < 0)
                {
                    app.Icon = ToImage(Core.GetIcon(app.IconSource));
                    _allApps.Add(app);
                    Core.SortApps(_allApps);
                }
                _searchBox.Text = "";
                ShowAppList();
                int at = Core.IndexOfHash(_shownApps, app.Hash);
                if (at >= 0) _appList.SelectedIndex = at;
                SetStatus(result.Message, Tone.Good);
            }
            catch (Exception ex)
            {
                Core.Log("ERROR in add app: " + ex);
                SetStatus("Could not add that app: " + ex.Message, Tone.Bad);
            }
        }

        // ------------------------------------------------------------ changing the list in the window

        private void MoveSelected(int to)
        {
            if (_pins == null) return;
            int from = _pinList.SelectedIndex;
            if (from < 0) return;
            if (to < 0) to = 0;
            if (to > _pins.Count - 1) to = _pins.Count - 1;
            if (_pins.MoveTo(from, to))
            {
                _pinList.SelectedIndex = to;
                _pinList.ScrollIntoView(_pins[to]);
                SetStatus("Order changed. Click Apply changes to save it.", Tone.Todo);
            }
            UpdateState();
        }

        private void SortPins()
        {
            if (_pins == null) return;
            PinEntry selected = _pinList.SelectedItem as PinEntry;
            _pins.SortByTitle();
            if (selected != null) _pinList.SelectedIndex = _pins.IndexOf(selected);
            if (Changed()) SetStatus("Sorted by name. Click Apply changes to save it.", Tone.Todo);
            UpdateState();
        }

        // Takes an item off the list in the window. Windows is not told until Apply changes.
        private void RemovePin(PinEntry entry)
        {
            if (_pins == null || entry == null) return;
            int at = _pins.RemoveEntry(entry);
            if (at < 0) return;
            if (_pins.Count > 0)
            {
                if (at > _pins.Count - 1) at = _pins.Count - 1;
                _pinList.SelectedIndex = at;
            }
            SetStatus("Removed from the list. Click Apply changes to unpin it in Windows, or Reset to keep it.", Tone.Todo);
            UpdateState();
        }

        // True when Windows has the changes.
        private bool Apply()
        {
            if (_current == null || _pins == null) return false;
            Window.Cursor = Cursors.Wait;
            try
            {
                AppEntry app = _current;
                ApplyResult result = Core.Apply(app, _pins.Keys());
                ShowApp(app);
                _appList.Items.Refresh();
                if (result.Ok) SetStatus(result.Message + " Open the app's jump list to see it.", Tone.Good);
                else if (result.NeedsReload) SetStatus(result.Message, Tone.Note);
                else SetStatus(result.Message + " Details are in " + Core.LogPath, Tone.Bad);
                return result.Ok;
            }
            catch (Exception ex)
            {
                Core.Log("ERROR in apply: " + ex);
                SetStatus("Something went wrong: " + ex.Message, Tone.Bad);
                return false;
            }
            finally
            {
                Window.Cursor = null;
            }
        }

        private void Undo()
        {
            if (_current == null) return;
            try
            {
                AppEntry app = _current;
                ApplyResult result = Core.RestoreBackup(app);
                ShowApp(app);
                _appList.Items.Refresh();
                SetStatus(result.Message, result.Ok ? Tone.Good : Tone.Bad);
            }
            catch (Exception ex)
            {
                Core.Log("ERROR in undo: " + ex);
                SetStatus("Something went wrong: " + ex.Message, Tone.Bad);
            }
        }

        // ------------------------------------------------------------ keyboard

        private void OnWindowKey(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.F5) return;
            e.Handled = true;
            AskAndRefresh();
        }

        private void OnPinKey(object sender, KeyEventArgs e)
        {
            Key key = (e.Key == Key.System) ? e.SystemKey : e.Key;
            ModifierKeys held = Keyboard.Modifiers;
            if (key == Key.Delete && held == ModifierKeys.None)
            {
                e.Handled = true;
                RemovePin(_pinList.SelectedItem as PinEntry);
                return;
            }
            if ((held & (ModifierKeys.Alt | ModifierKeys.Control)) == ModifierKeys.None) return;
            if (key == Key.Up) { e.Handled = true; MoveSelected(_pinList.SelectedIndex - 1); }
            else if (key == Key.Down) { e.Handled = true; MoveSelected(_pinList.SelectedIndex + 1); }
            else if (key == Key.Home) { e.Handled = true; MoveSelected(0); }
            else if (key == Key.End) { e.Handled = true; MoveSelected(int.MaxValue); }
        }

        // ------------------------------------------------------------ mouse

        // the X on a row: every click on a button inside the list arrives here
        private void OnRowButton(object sender, RoutedEventArgs e)
        {
            Button button = e.OriginalSource as Button;
            if (button == null) return;
            PinEntry entry = button.DataContext as PinEntry;
            if (entry == null) return;
            e.Handled = true;
            RemovePin(entry);
        }

        // Which row is under a point of the pinned list, or -1.
        private int RowIndexAt(Point point)
        {
            DependencyObject element = _pinList.InputHitTest(point) as DependencyObject;
            while (element != null)
            {
                ListBoxItem row = element as ListBoxItem;
                if (row != null) return _pinList.ItemContainerGenerator.IndexFromContainer(row);
                if (element is ScrollBar) return -1;
                if (!(element is Visual)) return -1;
                element = VisualTreeHelper.GetParent(element);
            }
            return -1;
        }

        private static bool IsOnButton(object source)
        {
            DependencyObject element = source as DependencyObject;
            while (element != null)
            {
                if (element is ButtonBase) return true;
                if (element is ListBoxItem) return false;
                if (!(element is Visual)) return false;
                element = VisualTreeHelper.GetParent(element);
            }
            return false;
        }

        private static ScrollViewer FindScroller(DependencyObject parent)
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                ScrollViewer viewer = child as ScrollViewer;
                if (viewer != null) return viewer;
                ScrollViewer inner = FindScroller(child);
                if (inner != null) return inner;
            }
            return null;
        }

        private void StopDrag()
        {
            if (_dragActive)
            {
                _dragActive = false;
                _pinList.Cursor = null;
                _pinList.ReleaseMouseCapture();
                UpdateState();
            }
            _dragArmed = false;
            _dragIndex = -1;
        }

        // drag to reorder: the row follows the mouse and the others make room
        private void OnPinMouseDown(object sender, MouseButtonEventArgs e)
        {
            _dragActive = false;
            _dragStart = e.GetPosition(_pinList);
            _dragIndex = RowIndexAt(_dragStart);
            if (IsOnButton(e.OriginalSource))
            {
                _dragArmed = false;
                return;
            }
            _dragArmed = _dragIndex >= 0 && _pins != null && _pins.Count > 1;
        }

        private void OnPinMouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragArmed) return;
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                StopDrag();
                return;
            }
            Point point = e.GetPosition(_pinList);
            if (!_dragActive)
            {
                if (Math.Abs(point.Y - _dragStart.Y) < 5) return;
                _dragActive = true;
                _pinList.Cursor = Cursors.SizeNS;
                // the list normally holds the mouse already, from the click that selected the row
                if (!ReferenceEquals(Mouse.Captured, _pinList)) _pinList.CaptureMouse();
            }
            e.Handled = true;

            if (_scroller == null) _scroller = FindScroller(_pinList);
            if (_scroller != null)
            {
                if (point.Y < 18) _scroller.LineUp();
                else if (point.Y > _pinList.ActualHeight - 18) _scroller.LineDown();
            }

            int over = RowIndexAt(point);
            if (over >= 0 && over != _dragIndex && _pins.MoveTo(_dragIndex, over))
            {
                _dragIndex = over;
                _pinList.SelectedIndex = over;
                SetStatus("Order changed. Click Apply changes to save it.", Tone.Todo);
            }
        }
    }
}
