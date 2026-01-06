# ACC Timing Plugin

SimHub plugin for Assetto Corsa Competizione that automatically uploads lap timing data to an external server.

## Features

- Automatic lap data upload on lap completion
- Configurable server URL and API key
- Supports valid/invalid lap filtering
- Collects sector times, weather conditions, and temperature data

## Installation

1. Download `AccTimingPlugin.dll` and `Newtonsoft.Json.dll`
2. Copy both files to your SimHub installation folder (usually `C:\Program Files (x86)\SimHub\`)
3. Restart SimHub
4. Enable the plugin in SimHub settings

## Configuration

1. Open SimHub
2. Go to **Additional Plugins** > **ACC Timing**
3. Enter your **Server URL** and **API Key**
4. Click **Test Connection** to verify
5. Enable/disable auto upload and invalid lap options as needed

## API Specification

### Endpoint

```
POST /api/v1/laps
```

### Headers

```
Authorization: Bearer {API_KEY}
Content-Type: application/json
```

### Request Body

```json
{
  "track_name": "monza",
  "car_model": "porsche_991ii_gt3_r",
  "session_type": "Practice",
  "driver_name": "Driver Name",
  "lap": {
    "lap_number": 5,
    "laptime_ms": 108234,
    "sector1_ms": 28456,
    "sector2_ms": 37891,
    "sector3_ms": 41887,
    "is_valid": true
  },
  "conditions": {
    "air_temp": 24.5,
    "track_temp": 32.1,
    "is_wet": false
  },
  "timestamp": "2026-01-06T04:11:00.0000000Z"
}
```

### Field Descriptions

| Field | Type | Description |
|-------|------|-------------|
| `track_name` | string | ACC internal track ID (e.g., `monza`, `spa`, `oulton_park`) |
| `car_model` | string | ACC internal car ID (e.g., `porsche_991ii_gt3_r`) |
| `session_type` | string | Session type: `Practice`, `Qualifying`, `Race`, `Hotlap`, `Hotstint` |
| `driver_name` | string | Player name from ACC |
| `lap.lap_number` | int | Completed lap count |
| `lap.laptime_ms` | int | Total lap time in milliseconds |
| `lap.sector1_ms` | int? | Sector 1 time in ms (nullable) |
| `lap.sector2_ms` | int? | Sector 2 time in ms (nullable) |
| `lap.sector3_ms` | int? | Sector 3 time in ms (nullable) |
| `lap.is_valid` | bool | Whether the lap is valid (no track limits) |
| `conditions.air_temp` | double | Air temperature in Celsius |
| `conditions.track_temp` | double | Track temperature in Celsius |
| `conditions.is_wet` | bool | Whether rain is detected |
| `timestamp` | string | ISO 8601 UTC timestamp |

### Notes

- Sector times may be `null` if not available from the game
- `laptime_ms` is always present and > 0 for uploaded laps
- Invalid laps are only uploaded if "Upload Invalid Laps" option is enabled

## Building from Source

### Requirements

- Visual Studio 2019+ or .NET SDK
- .NET Framework 4.8
- SimHub installed at `C:\Program Files (x86)\SimHub\`

### Build

```bash
dotnet build -c Release
```

Output: `bin/Release/AccTimingPlugin.dll`

## License

GPL-3.0 - See [LICENSE](LICENSE) for details.
