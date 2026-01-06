namespace AccTimingPlugin
{
    public class AccTimingPluginSettings
    {
        public string ServerUrl { get; set; } = "https://acctiming.studio42.kr";
        public string ApiKey { get; set; } = "";
        public bool EnableAutoUpload { get; set; } = true;
        public bool UploadInvalidLaps { get; set; } = false;
    }
}
