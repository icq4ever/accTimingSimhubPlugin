using AccTimingPlugin.Models;
using AccTimingPlugin.Services;
using GameReaderCommon;
using SimHub.Plugins;
using System;
using System.Windows.Media;

namespace AccTimingPlugin
{
    [PluginDescription("ACC Timing Plugin - Upload lap times to external server")]
    [PluginAuthor("Studio42")]
    [PluginName("ACC Timing Plugin")]
    public class AccTimingPlugin : IPlugin, IDataPlugin, IWPFSettingsV2
    {
        public PluginManager PluginManager { get; set; }
        public ImageSource PictureIcon => null;
        public string LeftMenuTitle => "ACC Timing";

        public AccTimingPluginSettings Settings;
        private LapDataService _lapDataService;

        private int _lastCompletedLaps = -1;
        private bool _isAccRunning = false;
        private string _currentTrack = "";
        private string _currentCar = "";
        private string _currentSessionType = "";

        public void Init(PluginManager pluginManager)
        {
            SimHub.Logging.Current.Info("ACC Timing Plugin: Initializing...");

            Settings = this.ReadCommonSettings<AccTimingPluginSettings>("AccTimingPluginSettings", () => new AccTimingPluginSettings());

            _lapDataService = new LapDataService();
            _lapDataService.Configure(Settings.ServerUrl, Settings.ApiKey);
            _lapDataService.LapUploaded += OnLapUploaded;
            _lapDataService.LapUploadFailed += OnLapUploadFailed;

            // Register properties using AttachDelegate
            this.AttachDelegate("AccTiming.LastUploadStatus", () => _lastUploadStatus);
            this.AttachDelegate("AccTiming.LastUploadTime", () => _lastUploadTime);
            this.AttachDelegate("AccTiming.TotalUploads", () => _totalUploads);
            this.AttachDelegate("AccTiming.IsConfigured", () => !string.IsNullOrEmpty(Settings.ApiKey));

            SimHub.Logging.Current.Info("ACC Timing Plugin: Initialized successfully");
        }

        private string _lastUploadStatus = "";
        private string _lastUploadTime = "";
        private int _totalUploads = 0;

        public void DataUpdate(PluginManager pluginManager, ref GameData data)
        {
            if (data.GameRunning && data.GameName == "AssettoCorsaCompetizione")
            {
                if (!_isAccRunning)
                {
                    _isAccRunning = true;
                    _lastCompletedLaps = -1;
                    SimHub.Logging.Current.Info("ACC Timing Plugin: ACC session started");
                }

                ProcessGameData(pluginManager, data);
            }
            else
            {
                if (_isAccRunning)
                {
                    _isAccRunning = false;
                    SimHub.Logging.Current.Info("ACC Timing Plugin: ACC session ended");
                }
            }
        }

        private void ProcessGameData(PluginManager pluginManager, GameData data)
        {
            if (data.NewData == null) return;

            // Update track and car info
            _currentTrack = data.NewData.TrackName ?? "";
            _currentCar = data.NewData.CarModel ?? "";
            _currentSessionType = data.NewData.SessionTypeName ?? "Practice";

            // Check for lap completion
            int completedLaps = data.NewData.CompletedLaps;

            if (_lastCompletedLaps == -1)
            {
                _lastCompletedLaps = completedLaps;
                return;
            }

            if (completedLaps > _lastCompletedLaps)
            {
                // New lap completed!
                OnLapCompleted(pluginManager, data);
                _lastCompletedLaps = completedLaps;
            }
        }

        private void OnLapCompleted(PluginManager pluginManager, GameData data)
        {
            if (!Settings.EnableAutoUpload)
            {
                SimHub.Logging.Current.Info("ACC Timing Plugin: Auto upload disabled, skipping lap");
                return;
            }

            if (string.IsNullOrWhiteSpace(Settings.ApiKey))
            {
                SimHub.Logging.Current.Warn("ACC Timing Plugin: API Key not configured");
                return;
            }

            var isValidLap = data.NewData.IsLapValid;

            if (!isValidLap && !Settings.UploadInvalidLaps)
            {
                SimHub.Logging.Current.Info("ACC Timing Plugin: Invalid lap, skipping upload");
                return;
            }

            var lastLapTime = data.NewData.LastLapTime;
            if (lastLapTime == null || lastLapTime == TimeSpan.Zero)
            {
                SimHub.Logging.Current.Warn("ACC Timing Plugin: Invalid lap time, skipping");
                return;
            }

            var lapTimeMs = (int)lastLapTime.TotalMilliseconds;

            if (lapTimeMs <= 0)
            {
                SimHub.Logging.Current.Warn("ACC Timing Plugin: Invalid lap time (<=0), skipping");
                return;
            }

            // Get sector times using PluginManager properties
            int? sector1Ms = null, sector2Ms = null, sector3Ms = null;
            try
            {
                var s1 = pluginManager.GetPropertyValue("DataCorePlugin.GameData.Sector1LastLapTime");
                var s2 = pluginManager.GetPropertyValue("DataCorePlugin.GameData.Sector2LastLapTime");
                var s3 = pluginManager.GetPropertyValue("DataCorePlugin.GameData.Sector3LastLapTime");

                if (s1 is TimeSpan ts1 && ts1.TotalMilliseconds > 0)
                    sector1Ms = (int)ts1.TotalMilliseconds;
                if (s2 is TimeSpan ts2 && ts2.TotalMilliseconds > 0)
                    sector2Ms = (int)ts2.TotalMilliseconds;
                if (s3 is TimeSpan ts3 && ts3.TotalMilliseconds > 0)
                    sector3Ms = (int)ts3.TotalMilliseconds;
            }
            catch (Exception ex)
            {
                SimHub.Logging.Current.Warn($"ACC Timing Plugin: Could not get sector times - {ex.Message}");
            }

            // Detect wet conditions
            bool isWet = false;
            try
            {
                var rainIntensity = pluginManager.GetPropertyValue("DataCorePlugin.GameRawData.Graphics.RainIntensity");
                if (rainIntensity != null && Convert.ToDouble(rainIntensity) > 0)
                    isWet = true;
            }
            catch { }

            var lapData = new LapData
            {
                TrackName = _currentTrack,
                CarModel = _currentCar,
                SessionType = _currentSessionType,
                DriverName = data.NewData.PlayerName ?? "",
                Lap = new LapInfo
                {
                    LapNumber = data.NewData.CompletedLaps,
                    LaptimeMs = lapTimeMs,
                    Sector1Ms = sector1Ms,
                    Sector2Ms = sector2Ms,
                    Sector3Ms = sector3Ms,
                    IsValid = isValidLap
                },
                Conditions = new ConditionsData
                {
                    AirTemp = data.NewData.AirTemperature,
                    TrackTemp = data.NewData.RoadTemperature,
                    IsWet = isWet
                },
                Timestamp = DateTime.UtcNow.ToString("o")
            };

            SimHub.Logging.Current.Info($"ACC Timing Plugin: Uploading lap {lapData.Lap.LapNumber} - Track: {lapData.TrackName}, Car: {lapData.CarModel}, Time: {lapData.Lap.LaptimeMs}ms");

            // Fire and forget - upload in background
            _lapDataService.UploadLapDataAsync(lapData);
        }

        private void OnLapUploaded(object sender, LapUploadEventArgs e)
        {
            SimHub.Logging.Current.Info($"ACC Timing Plugin: {e.Message}");
            _lastUploadStatus = "Success";
            _lastUploadTime = DateTime.Now.ToString("HH:mm:ss");
            _totalUploads++;
        }

        private void OnLapUploadFailed(object sender, LapUploadEventArgs e)
        {
            SimHub.Logging.Current.Error($"ACC Timing Plugin: Upload failed - {e.Message}");
            _lastUploadStatus = $"Failed: {e.Message}";
            _lastUploadTime = DateTime.Now.ToString("HH:mm:ss");
        }

        public void End(PluginManager pluginManager)
        {
            this.SaveCommonSettings("AccTimingPluginSettings", Settings);
            _lapDataService?.Dispose();
            SimHub.Logging.Current.Info("ACC Timing Plugin: Shutdown complete");
        }

        public System.Windows.Controls.Control GetWPFSettingsControl(PluginManager pluginManager)
        {
            return new SettingsControl(this);
        }

        public void UpdateSettings()
        {
            _lapDataService.Configure(Settings.ServerUrl, Settings.ApiKey);
            this.SaveCommonSettings("AccTimingPluginSettings", Settings);
        }
    }
}
