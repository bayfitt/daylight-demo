# Daylight

Daylight is an offline planner with a task list, a 25-minute focus timer and a space for notes. The browser and Windows versions each save their own data on your device.

## Run in your browser

Open `index.html` locally, or double-click `Open Daylight.bat` on Windows. Your browser stores the list, notes and timer. Clearing site data can erase them.

## Run on Windows

Download the Windows x64 ZIP from [Releases](https://github.com/bayfitt/daylight-demo/releases). Extract the whole folder and open `Daylight.exe`. Keep the DLLs beside the executable. The unsigned app stores data under `%LOCALAPPDATA%\DaylightDemo`.

To build from source, install the .NET 10 SDK and run `./windows/Build-Windows.ps1` in PowerShell. It publishes the app to `windows/publish`.

## License

The original Daylight code is available under [0BSD](LICENSE). The Windows runtime and its dependencies retain their own licenses. See the notices bundled with the Windows release.
