using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.Auth.Microsoft;
using CmlLib.Core.ProcessBuilder;
using DoomsLauncher.Models;
using DoomsLauncher.Services;

namespace DoomsLauncher
{
    public partial class MainWindow : Window
    {
        private readonly LauncherStorage _storage;
        private readonly ObservableCollection<LauncherProfile> _profiles;
        private readonly FabricMetaClient _fabricMeta;
        private readonly HttpClientHolder _httpHolder;
        private LauncherSettings _settings;
        private MSession _session;
        private bool _loadingMeta;
        private bool _busy;

        public MainWindow()
        {
            InitializeComponent();
            _storage = new LauncherStorage();
            _profiles = new ObservableCollection<LauncherProfile>();
            ProfilesList.ItemsSource = _profiles;
            _httpHolder = new HttpClientHolder();
            _fabricMeta = new FabricMetaClient(_httpHolder.Client);
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _settings = _storage.LoadSettings();
            JavaPathBox.Text = _settings.JavaPath;
            RamSlider.Value = Math.Max(1024, Math.Min(16384, _settings.RamMb));
            DataDirectoryText.Text = _settings.DataRoot;

            foreach (LauncherProfile profile in _storage.LoadProfiles())
                _profiles.Add(profile);

            if (_profiles.Count > 0)
                ProfilesList.SelectedIndex = 0;
            else
                UpdateSelectedProfile(null);

            string detectedJava = JavaLocator.FindJava();
            if (string.IsNullOrWhiteSpace(JavaPathBox.Text) && File.Exists(detectedJava))
                JavaPathBox.Text = detectedJava;

            UpdateJavaStatus();
            SetStatus("Загружаем список версий Fabric…");
            _loadingMeta = true;
            try
            {
                var versions = await _fabricMeta.GetGameVersionsAsync();
                MinecraftVersionCombo.ItemsSource = versions;
                FabricGameVersion latest = versions.FirstOrDefault(v => v.Stable) ?? versions.FirstOrDefault();
                if (latest != null) MinecraftVersionCombo.SelectedItem = latest;
                await LoadLoaderVersionsAsync();
                InstallStatusText.Text = "Выбери версию Minecraft и Fabric Loader.";
                SetStatus("Готово");
            }
            catch (Exception ex)
            {
                InstallStatusText.Text = "Не удалось получить список версий. Проверь подключение к интернету.";
                SetStatus("Нет соединения с Fabric Meta");
                JavaCheckText.Text = "Fabric Meta недоступен: " + ex.Message;
            }
            finally
            {
                _loadingMeta = false;
            }
        }

        private void HomeNav_Click(object sender, RoutedEventArgs e) { ShowPage(HomePage); }
        private void ProfilesNav_Click(object sender, RoutedEventArgs e) { ShowPage(ProfilesPage); }
        private void SettingsNav_Click(object sender, RoutedEventArgs e) { ShowPage(SettingsPage); }

        private void ShowPage(Grid page)
        {
            Grid[] pages = { HomePage, ProfilesPage, SettingsPage };
            foreach (Grid item in pages)
            {
                if (item == page)
                {
                    item.Visibility = Visibility.Visible;
                    item.Opacity = 0;
                    TranslateTransform transform = item.RenderTransform as TranslateTransform;
                    if (transform == null)
                    {
                        transform = new TranslateTransform();
                        item.RenderTransform = transform;
                    }
                    transform.Y = 10;
                    item.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
                    transform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(260)));
                }
                else
                {
                    item.Visibility = Visibility.Collapsed;
                    item.BeginAnimation(OpacityProperty, null);
                }
            }
        }

        private async void MinecraftVersionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loadingMeta || MinecraftVersionCombo.SelectedItem == null) return;
            await LoadLoaderVersionsAsync();
        }

        private async Task LoadLoaderVersionsAsync()
        {
            FabricGameVersion gameVersion = MinecraftVersionCombo.SelectedItem as FabricGameVersion;
            if (gameVersion == null) return;
            try
            {
                LoaderVersionCombo.IsEnabled = false;
                var loaders = await _fabricMeta.GetLoaderVersionsAsync(gameVersion.Version);
                LoaderVersionCombo.ItemsSource = loaders;
                FabricLoaderVersion stable = loaders.FirstOrDefault(v => v.Loader != null && v.Loader.Stable) ?? loaders.FirstOrDefault();
                if (stable != null) LoaderVersionCombo.SelectedItem = stable;
            }
            catch (Exception ex)
            {
                InstallStatusText.Text = "Не удалось получить версии Fabric Loader: " + ex.Message;
            }
            finally
            {
                LoaderVersionCombo.IsEnabled = true;
            }
        }

        private async void CreateProfile_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;
            string name = (ProfileNameBox.Text ?? string.Empty).Trim();
            FabricGameVersion game = MinecraftVersionCombo.SelectedItem as FabricGameVersion;
            FabricLoaderVersion loader = LoaderVersionCombo.SelectedItem as FabricLoaderVersion;

            if (name.Length == 0)
            {
                MessageBox.Show("Введи название профиля.", "Dooms Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (game == null || loader == null || loader.Loader == null)
            {
                MessageBox.Show("Сначала выбери версию Minecraft и Fabric Loader.", "Dooms Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string java = GetJavaPath();
            LauncherProfile profile = new LauncherProfile
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = name,
                MinecraftVersion = game.Version,
                LoaderVersion = loader.Loader.Version,
                FabricVersionId = "fabric-loader-" + loader.Loader.Version + "-" + game.Version,
                GameDirectory = Path.Combine(_settings.DataRoot, "instances", Guid.NewGuid().ToString("N")),
                JavaPath = java,
                RamMb = _settings.RamMb,
                IsFabric = true
            };

            SetBusy(true);
            InstallProgress.Visibility = Visibility.Visible;
            InstallStatusText.Text = "Скачиваем Fabric Installer и устанавливаем игру…";
            SetStatus("Установка Fabric");
            try
            {
                FabricInstallerService installer = new FabricInstallerService(_fabricMeta, _settings.DataRoot);
                FabricInstallResult result = await installer.InstallAsync(java, profile.GameDirectory, game.Version, loader.Loader.Version);
                if (result.ExitCode != 0)
                {
                    string details = string.IsNullOrWhiteSpace(result.Output) ? "Код завершения: " + result.ExitCode : result.Output;
                    throw new InvalidOperationException("Fabric Installer завершился с ошибкой.\n\n" + details);
                }

                if (!string.IsNullOrWhiteSpace(result.VersionId))
                    profile.FabricVersionId = result.VersionId;

                string versionJson = Path.Combine(profile.GameDirectory, "versions", profile.FabricVersionId, profile.FabricVersionId + ".json");
                if (!File.Exists(versionJson))
                {
                    string versionsFolder = Path.Combine(profile.GameDirectory, "versions");
                    string found = Directory.Exists(versionsFolder)
                        ? Directory.GetDirectories(versionsFolder, "fabric-loader-*-" + game.Version).Select(Path.GetFileName).FirstOrDefault()
                        : null;
                    if (string.IsNullOrWhiteSpace(found))
                        throw new InvalidOperationException("Установщик завершился, но профиль Fabric не найден.\n\n" + result.Output);
                    profile.FabricVersionId = found;
                }

                _profiles.Add(profile);
                _storage.SaveProfiles(_profiles);
                ProfilesList.SelectedItem = profile;
                UpdateSelectedProfile(profile);
                InstallStatusText.Text = "Профиль " + profile.Name + " успешно создан.";
                ProfileNameBox.Text = "";
                SetStatus("Fabric установлен");
                ShowPage(HomePage);
            }
            catch (Exception ex)
            {
                InstallStatusText.Text = "Ошибка установки. Подробности в сообщении.";
                SetStatus("Ошибка установки Fabric");
                MessageBox.Show(ex.Message, "Не удалось установить Fabric", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                InstallProgress.Visibility = Visibility.Collapsed;
                SetBusy(false);
            }
        }

        private async void LaunchButton_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;
            LauncherProfile profile = ProfilesList.SelectedItem as LauncherProfile;
            if (profile == null)
            {
                MessageBox.Show("Сначала создай или выбери профиль.", "Dooms Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
                ShowPage(ProfilesPage);
                return;
            }

            if (_session == null)
            {
                await LoginMicrosoftAsync();
                if (_session == null) return;
            }

            SetBusy(true);
            SetStatus("Подготовка Minecraft…");
            HomeStatusText.Text = "● ПОДГОТОВКА ФАЙЛОВ";
            try
            {
                string java = !string.IsNullOrWhiteSpace(profile.JavaPath) ? profile.JavaPath : GetJavaPath();
                if (string.IsNullOrWhiteSpace(java)) java = "java.exe";

                MinecraftPath path = new MinecraftPath(profile.GameDirectory);
                MinecraftLauncher launcher = new MinecraftLauncher(path);
                MLaunchOption options = new MLaunchOption
                {
                    Session = _session,
                    JavaPath = java,
                    MaximumRamMb = profile.RamMb > 0 ? profile.RamMb : _settings.RamMb
                };

                await launcher.InstallAsync(profile.FabricVersionId);
                Process gameProcess = await launcher.BuildProcessAsync(profile.FabricVersionId, options);
                if (gameProcess == null) throw new InvalidOperationException("Лаунчер не смог собрать команду запуска Minecraft.");
                gameProcess.Start();
                HomeStatusText.Text = "● ИГРА ЗАПУЩЕНА";
                SetStatus("Minecraft запущен");
            }
            catch (Exception ex)
            {
                HomeStatusText.Text = "● ОШИБКА ЗАПУСКА";
                SetStatus("Ошибка запуска");
                MessageBox.Show("Не удалось запустить Minecraft.\n\n" + ex.Message, "Ошибка запуска", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void AccountButton_Click(object sender, RoutedEventArgs e)
        {
            if (_session != null) return;
            await LoginMicrosoftAsync();
        }

        private async Task LoginMicrosoftAsync()
        {
            SetStatus("Открываем авторизацию Microsoft…");
            AccountButton.IsEnabled = false;
            try
            {
                var handler = JELoginHandlerBuilder.BuildDefault();
                _session = await handler.Authenticate();
                if (_session == null) throw new InvalidOperationException("Microsoft не вернул игровую сессию.");
                AccountButton.Content = "✓  " + _session.Username;
                SetStatus("Вошли как " + _session.Username);
            }
            catch (Exception ex)
            {
                SetStatus("Вход не выполнен");
                MessageBox.Show("Не удалось войти через Microsoft.\n\n" + ex.Message, "Авторизация", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                AccountButton.IsEnabled = true;
            }
        }

        private void ProfilesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateSelectedProfile(ProfilesList.SelectedItem as LauncherProfile);
        }

        private void UpdateSelectedProfile(LauncherProfile profile)
        {
            if (profile == null)
            {
                SelectedProfileName.Text = "Профиль не выбран";
                SelectedProfileDetails.Text = "Создай профиль Fabric, чтобы начать.";
                LaunchInfoText.Text = "Minecraft · Fabric";
                LaunchButton.IsEnabled = false;
                HomeStatusText.Text = "● НЕТ ПРОФИЛЯ";
                return;
            }

            SelectedProfileName.Text = profile.Name;
            SelectedProfileDetails.Text = "Minecraft " + profile.MinecraftVersion + "  ·  Fabric Loader " + profile.LoaderVersion;
            LaunchInfoText.Text = profile.FabricVersionId;
            LaunchButton.IsEnabled = true;
            HomeStatusText.Text = "● ГОТОВ К ЗАПУСКУ";
        }

        private void DeleteProfile_Click(object sender, RoutedEventArgs e)
        {
            LauncherProfile profile = ProfilesList.SelectedItem as LauncherProfile;
            if (profile == null) return;
            MessageBoxResult answer = MessageBox.Show(
                "Удалить профиль «" + profile.Name + "» вместе с его файлами игры? Это действие нельзя отменить.",
                "Удаление профиля", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes) return;

            try
            {
                if (Directory.Exists(profile.GameDirectory)) Directory.Delete(profile.GameDirectory, true);
                _profiles.Remove(profile);
                _storage.SaveProfiles(_profiles);
                ProfilesList.SelectedIndex = _profiles.Count > 0 ? 0 : -1;
                UpdateSelectedProfile(ProfilesList.SelectedItem as LauncherProfile);
                SetStatus("Профиль удалён");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить папку профиля.\n\n" + ex.Message, "Удаление профиля", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BrowseJava_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Выбери java.exe",
                Filter = "Java executable (java.exe)|java.exe|Все файлы (*.*)|*.*",
                CheckFileExists = true
            };
            if (dialog.ShowDialog(this) == true)
                JavaPathBox.Text = dialog.FileName;
        }

        private async void CheckJava_Click(object sender, RoutedEventArgs e)
        {
            string java = GetJavaPath();
            JavaCheckText.Text = "Проверяем Java…";
            try
            {
                string output = await Task.Run(delegate
                {
                    ProcessStartInfo info = new ProcessStartInfo
                    {
                        FileName = java,
                        Arguments = "-version",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    using (Process process = Process.Start(info))
                    {
                        string stdout = process.StandardOutput.ReadToEnd();
                        string stderr = process.StandardError.ReadToEnd();
                        process.WaitForExit();
                        if (process.ExitCode != 0) throw new InvalidOperationException(stderr + stdout);
                        return string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
                    }
                });
                string firstLine = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Java обнаружена";
                JavaCheckText.Text = firstLine;
                JavaStatusText.Text = firstLine;
                SetStatus("Java найдена");
            }
            catch (Exception ex)
            {
                JavaCheckText.Text = "Java не найдена: " + ex.Message;
                JavaStatusText.Text = "Java не найдена";
                SetStatus("Проверь путь к Java");
            }
        }

        private void SaveSettings_Click(object sender, RoutedEventArgs e)
        {
            _settings.JavaPath = (JavaPathBox.Text ?? string.Empty).Trim();
            _settings.RamMb = (int)RamSlider.Value;
            try
            {
                _storage.SaveSettings(_settings);
                foreach (LauncherProfile profile in _profiles)
                {
                    profile.JavaPath = _settings.JavaPath;
                    profile.RamMb = _settings.RamMb;
                }
                _storage.SaveProfiles(_profiles);
                UpdateJavaStatus();
                SetStatus("Настройки сохранены");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить настройки.\n\n" + ex.Message, "Настройки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RamSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (RamValueText != null) RamValueText.Text = ((int)RamSlider.Value).ToString("N0") + " МБ";
        }

        private void OpenDataDirectory_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Directory.CreateDirectory(_settings.DataRoot);
                Process.Start(new ProcessStartInfo { FileName = _settings.DataRoot, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось открыть папку.\n\n" + ex.Message, "Dooms Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private string GetJavaPath()
        {
            string configured = (JavaPathBox.Text ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(configured)) return configured;
            return JavaLocator.FindJava();
        }

        private void UpdateJavaStatus()
        {
            string path = GetJavaPath();
            bool exists = File.Exists(path) || string.Equals(path, "java.exe", StringComparison.OrdinalIgnoreCase);
            JavaStatusText.Text = exists ? "Java готова к проверке" : "Укажи путь к Java";
        }

        private void SetBusy(bool value)
        {
            _busy = value;
            CreateProfileButton.IsEnabled = !value;
            LaunchButton.IsEnabled = !value && ProfilesList.SelectedItem != null;
            ProfilesList.IsEnabled = !value;
            MinecraftVersionCombo.IsEnabled = !value;
            LoaderVersionCombo.IsEnabled = !value;
            FooterStatusText.Opacity = value ? 0.65 : 1;
        }

        private void SetStatus(string status)
        {
            FooterStatusText.Text = status;
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                return;
            }
            try { DragMove(); } catch { }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e) { WindowState = WindowState.Minimized; }
        private void Close_Click(object sender, RoutedEventArgs e) { Close(); }

        private sealed class HttpClientHolder : IDisposable
        {
            public readonly System.Net.Http.HttpClient Client = new System.Net.Http.HttpClient();
            public void Dispose() { Client.Dispose(); }
        }
    }
}
