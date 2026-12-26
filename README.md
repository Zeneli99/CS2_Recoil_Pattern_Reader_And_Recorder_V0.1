# RecoilLabs 0.3.10

RecoilLabs reads weapon parameters in a local CS2 practice session, records sprays and converts saved files on Windows x64. This release targets **CS2 build 14202** and includes an English interface.

Extract the full ZIP to a writable folder and open `Launch.cmd` beside the executable. The bundled `QuickStart.txt` covers the first run.

## Version 0.3.10

This display update fixes overlapping labels and icons after tab switches or pointer movement. Each button repaints its background, including the corners. The status message and output path appear as hints only over their respective areas. The extraction, recording and conversion calculations are unchanged from 0.3.9.

Close the previous instance before launching the new one. Only one application can register the F8 shortcut at a time.

## Choose a tool

| Tool | Action | Result |
| --- | --- | --- |
| Extractor | Equip a supported full-auto weapon, reload fully and press F8 without firing. | A weapon snapshot and an export in the selected format. |
| Recorder | Press F8 to arm, wait with the left button up, then fire one stationary spray and release. | A paired CSV and JSON in `Recordings`, with optional export. |
| Converter | Open a snapshot, AMC file or recording. Check the original sensitivity and choose a target when available. | A new file using the selected format. CS2 can stay closed. |
| Report | Open the latest error after a failed read, even before pressing F8. | A local `CS2_Diagnostics.txt` to review after a game update. |

## Session checks

Start CS2 with `-insecure` and load an offline practice map hosted by the same game process. The reader checks the build, local server module (`server.dll`), session rules and player state. It refuses Valve server sessions. Wait until the player is alive, leave zoom and burst off, and let recoil and weapon animations settle.

A build value of **0** means the reader could not establish the running version. When available, `steam.inf` provides a second version check. It cannot override a missing engine build. If the two versions disagree, let Steam finish updating and restart CS2. RecoilLabs saves the diagnostic report locally and never uploads it automatically.

## Files and limitations

- **AMC** and **XML Razer** use separate `AMC` and `XML` folders. Each successful export has a `.report.json`. Extract also saves a `.recoil.json` snapshot for reuse in Converter. Matching snapshots from the previous release still open offline. The M4A1-S filename distinguishes `SILENCER_ON` from `SILENCER_OFF`. Test AMC also recognizes the previous Italian suffixes and checks the silencer state.
- Direct AMC to Razer Synapse 4 XML conversion preserves movement and locks sensitivity. The XML timeline adds 1 ms per MoveR to the raw delays. For recordings, keep the matching CSV and JSON together or place one pair in a ZIP.
- Extract estimates recoil from weapon parameters. Recorder captures client-side state during a spray. Neither measures the server's bullet paths. Timing, random spread and the experimental model can affect results. RecoilLabs does not execute the exported files.

## Build and checks

Run `./build.ps1` in Windows PowerShell from the source directory with the x64 .NET Framework compiler installed. Use a fresh output directory for each run. The script builds the EXE, runs UI and regression checks, and creates the full ZIP under `dist`. The archive includes source, sample exports, screenshots, `VERIFY.txt`, `BUILD_INFO.txt` and the EXE checksum in `SHA256.txt`.

Automated checks use local test memory and saved or synthetic fixtures. Live CS2 compatibility, hardware playback and shot accuracy remain unverified.

The pinned layout is `spotted-wtf/CS2-OFFSETS` revision `bcbbb184af18846dff8b29abe73db60d27d34038`. See `a2x-LICENSE.txt` for the MIT notice covering historical a2x-derived fields.
