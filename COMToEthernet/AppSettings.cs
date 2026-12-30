using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace COMToEthernet
{
    // Content of appsettings.json. A property missing in the file keeps the default value given here,
    // and a new installation starts with these values
    public class AppSettings
    {
        public bool RunWhenStart { get; set; } = true;
        public bool HideApp { get; set; } = true;
        public string SettingsPassword { get; set; } = "123";
        public List<ChannelSettings> Channels { get; set; } = new();

        private static readonly JsonSerializerOptions LoadOptions = new()
        {
            WriteIndented = true,
            RespectNullableAnnotations = true
        };
        // Text typed by the user: a misspelled or repeated name must not be ignored silently
        private static readonly JsonSerializerOptions EditOptions = new(LoadOptions)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            AllowDuplicateProperties = false
        };

        public string ToJson() => JsonSerializer.Serialize(this, LoadOptions);

        public static AppSettings FromFile(string json)
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(json, LoadOptions);
            if (settings == null || settings.Channels.Count == 0 || settings.Channels.Contains(null!))
                throw new FormatException("No channels defined.");
            return settings;
        }

        // Throws a FormatException with a message for the user when the text cannot be used
        public static AppSettings FromEditor(string json)
        {
            AppSettings settings;
            try
            {
                settings = JsonSerializer.Deserialize<AppSettings>(json, EditOptions)
                    ?? throw new FormatException("The configuration is empty.");
            }
            catch (JsonException ex)
            {
                string message = Regex.Replace(ex.Message, @"\s*(Path: |LineNumber: ).*$", "", RegexOptions.Singleline);
                throw new FormatException($"Line {ex.LineNumber + 1}: {message}");
            }

            if (settings.Channels.Count == 0)
                throw new FormatException("Channels: at least one channel is required.");
            for (int i = 0; i < settings.Channels.Count; i++)
            {
                string? error = settings.Channels[i] == null ? "is null" : settings.Channels[i].GetError();
                if (error != null)
                    throw new FormatException($"Channel {i + 1}: {error}");
            }

            var sameCom = settings.Channels.GroupBy(c => c.COMPort, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
            if (sameCom != null)
                throw new FormatException($"{sameCom.Key} is used by more than one channel.");
            var sameTcp = settings.Channels.GroupBy(c => c.TCPPort).FirstOrDefault(g => g.Count() > 1);
            if (sameTcp != null)
                throw new FormatException($"TCPPort {sameTcp.Key} is used by more than one channel.");

            return settings;
        }
    }

    public record ChannelSettings
    {
        public bool Enable { get; init; } = true;
        public string COMPort { get; init; } = "";
        public int BaudRate { get; init; } = 19200;
        public int DataBit { get; init; } = 8;
        public string Parity { get; init; } = "Even";
        public string StopBits { get; init; } = "1";
        public int TCPPort { get; init; } = 1123;
        public int FrameTimeout { get; init; } = 20;
        public int ResponseTimeout { get; init; } = 1000;

        [JsonIgnore]
        public string Name => $"{COMPort}:{TCPPort}";

        public string? GetError()
        {
            if (!Regex.IsMatch(COMPort, @"^COM\d+$", RegexOptions.IgnoreCase)) return $"invalid COMPort '{COMPort}', expected something like COM3.";
            if (BaudRate <= 0) return "BaudRate must be greater than 0.";
            if (DataBit is < 5 or > 8) return "DataBit must be from 5 to 8.";
            if (Parity is not ("None" or "Odd" or "Even" or "Mark" or "Space")) return "Parity must be None, Odd, Even, Mark or Space.";
            if (StopBits is not ("1" or "1.5" or "2")) return "StopBits must be \"1\", \"1.5\" or \"2\".";
            if (TCPPort is < 1 or > 65535) return "TCPPort must be from 1 to 65535.";
            if (FrameTimeout is < 1 or > 10000) return "FrameTimeout must be from 1 to 10000.";
            if (ResponseTimeout is < 1 or > 60000) return "ResponseTimeout must be from 1 to 60000.";
            return null;
        }
    }
}
