# Getting Started

This repository holds two Windows programs:

- **DVD Authoring**: builds DVDs and Blu-rays with menus, scene selection, first-play video,
  alternate cuts, multiple angles, audio and subtitle tracks, slideshows and playlists.
- **Scene Splitter**: cuts an old video into one file per scene so you can clean each one up,
  then joins them back together.

The [Instruction Manual](MANUAL.md) covers every feature of both programs.

## What you need

- Windows 10 or 11
- [Visual Studio 2026](https://visualstudio.microsoft.com/) with the **.NET desktop development**
  workload, or just the [.NET 11 SDK](https://dotnet.microsoft.com/download)
- [FFmpeg](https://ffmpeg.org/), with `ffmpeg` and `ffprobe` on your PATH. Use a full build,
  such as:

  ```powershell
  winget install Gyan.FFmpeg
  ```

  Open a new terminal afterwards and check that `ffmpeg -version` answers.

## Build and run

In Visual Studio, open `DvdAuthoring.slnx`, right-click **Authoring.App** or **SceneSplitter**,
choose **Set as Startup Project**, and press F5.

From a terminal in the repository folder:

```powershell
dotnet run --project src/Authoring.App
```

```powershell
dotnet run --project src/SceneSplitter
```

To run the tests (they need FFmpeg):

```powershell
dotnet test
```

## Make your first disc

1. Start DVD Authoring and choose **File > New project**.
2. Choose **Project > Project settings** to set the disc name, TV standard, screen shape and
   disc size. A BD-25 or BD-50 size makes a Blu-ray.
3. Click **Import files** and pick your videos. Each video gets its own timeline.
4. On the **Timeline** tab, click where you want a chapter and press **Add chapter**. The audio
   graph under the picture shows where sound starts, and the mouse wheel zooms in.
5. Click **Generate menus**, then adjust them on the **Menu** tab. **Import PSD menu** brings in
   a Photoshop design instead.
6. Check the **Problems** tab, then try the disc with **Preview (F5)**.
7. Click **Build disc** and choose an output folder. You get the disc folder and an ISO image.

The program does not burn discs. Burn the ISO with Windows or another burning program.

## Clean up an old video

1. Start Scene Splitter, pick an MP4, MKV, MPG or AVI file, and click **Cut into scenes**.
   Lower the sensitivity number if it misses cuts. Tick **Save as WAV too** if you also want
   the sound as separate files.
2. Edit the scene files, for example in Photoshop. Save each one back to the scenes folder
   under the same name; MP4 and MOV exports are both fine.
3. Click **Make new video**. The result is the same type as the original, and keeps the original
   sound if the scene lengths are unchanged.

MKV videos are cut into MP4 scenes and joined back into an MKV. Cutting and joining re-encode
the picture, so keep your originals.

## Command line

`src/Authoring.Cli` can build discs without the window. Run it with no arguments to list the
commands:

```powershell
dotnet run --project src/Authoring.Cli
```

## Not yet tested

Discs have been checked in VLC and FFmpeg, not on a hardware DVD or Blu-ray player. Test a
burned disc on your target player before relying on it.
