using AccTimingPlugin.Models;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace AccTimingPlugin.Services
{
    public class LapDataService : IDisposable
    {
        private readonly HttpClient _httpClient;
        private string _baseUrl;
        private string _apiKey;

        public event EventHandler<LapUploadEventArgs> LapUploaded;
        public event EventHandler<LapUploadEventArgs> LapUploadFailed;

        public LapDataService()
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        public void Configure(string baseUrl, string apiKey)
        {
            _baseUrl = baseUrl?.TrimEnd('/');
            _apiKey = apiKey;
        }

        public async Task<bool> TestConnectionAsync()
        {
            if (string.IsNullOrWhiteSpace(_baseUrl) || string.IsNullOrWhiteSpace(_apiKey))
            {
                return false;
            }

            try
            {
                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");

                var response = await _httpClient.GetAsync($"{_baseUrl}/api/v1/test");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UploadLapDataAsync(LapData lapData)
        {
            if (string.IsNullOrWhiteSpace(_baseUrl) || string.IsNullOrWhiteSpace(_apiKey))
            {
                OnLapUploadFailed(lapData, "Server URL or API Key is not configured");
                return false;
            }

            try
            {
                var json = JsonConvert.SerializeObject(lapData, new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore
                });

                var content = new StringContent(json, Encoding.UTF8, "application/json");

                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");

                var response = await _httpClient.PostAsync($"{_baseUrl}/api/v1/laps", content);

                if (response.IsSuccessStatusCode)
                {
                    OnLapUploaded(lapData, "Lap data uploaded successfully");
                    return true;
                }
                else
                {
                    var errorMessage = await response.Content.ReadAsStringAsync();
                    OnLapUploadFailed(lapData, $"HTTP {(int)response.StatusCode}: {errorMessage}");
                    return false;
                }
            }
            catch (TaskCanceledException)
            {
                OnLapUploadFailed(lapData, "Request timed out");
                return false;
            }
            catch (HttpRequestException ex)
            {
                OnLapUploadFailed(lapData, $"Network error: {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                OnLapUploadFailed(lapData, $"Unexpected error: {ex.Message}");
                return false;
            }
        }

        private void OnLapUploaded(LapData lapData, string message)
        {
            LapUploaded?.Invoke(this, new LapUploadEventArgs(lapData, message, true));
        }

        private void OnLapUploadFailed(LapData lapData, string message)
        {
            LapUploadFailed?.Invoke(this, new LapUploadEventArgs(lapData, message, false));
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }

    public class LapUploadEventArgs : EventArgs
    {
        public LapData LapData { get; }
        public string Message { get; }
        public bool Success { get; }

        public LapUploadEventArgs(LapData lapData, string message, bool success)
        {
            LapData = lapData;
            Message = message;
            Success = success;
        }
    }
}
