# Instruction Manual

To install and run the programs, see [Getting Started](README.md).

- [DVD Authoring](#dvd-authoring)
  - [The window](#the-window)
  - [Projects and settings](#projects-and-settings)
  - [Importing files](#importing-files)
  - [Timelines](#timelines)
  - [Angles, alternate cuts and seamless branching](#angles-alternate-cuts-and-seamless-branching)
  - [Audio and subtitles](#audio-and-subtitles)
  - [Menus](#menus)
  - [Photoshop menus](#photoshop-menus)
  - [Slideshows](#slideshows)
  - [Playlists](#playlists)
  - [First play and the flowchart](#first-play-and-the-flowchart)
  - [Checking and previewing](#checking-and-previewing)
  - [Building the disc](#building-the-disc)
  - [Keyboard and mouse](#keyboard-and-mouse)
  - [Limits](#limits)
- [Scene Splitter](#scene-splitter)
- [Command line](#command-line)
- [If something goes wrong](#if-something-goes-wrong)

---

# DVD Authoring

## The window

| Area | What it holds |
| --- | --- |
| File list | Every file in the project, with its type and length |
| Project tree | Timelines, menus, slideshows and playlists |
| Tabs | **Timeline**, **Menu**, **Slideshow**, **Playlist**, **Flowchart**, **Problems** |
| Status bar | Disc type, running time, video bitrate, space used and the first-play item |

Click an item in the project tree to open it on its tab. Right-click it to choose
**Play first when the disc is inserted** or **Delete**.

## Projects and settings

**File > New project** asks for the settings first. Change them later with
**Project > Project settings**.

| Setting | Choices |
| --- | --- |
| Disc name | The name of the disc |
| TV standard | **NTSC** (North America, Japan) or **PAL** (Europe, Australia) |
| Screen shape | **Widescreen 16:9** or **Standard 4:3** |
| Disc size | **DVD-5** (4.7 GB), **DVD-9** (8.5 GB), **BD-25** or **BD-50** |

The disc size decides the kind of disc: the two BD sizes make a Blu-ray.

A project is saved as a `.dvdproj` file. It points to your media files and does not copy them,
so keep those files where they are. **Edit > Undo** and **Redo** work on the whole project.

## Importing files

Use **Import files**, or drag files onto the file list.

| Type | Formats |
| --- | --- |
| Video | MP4, MOV, MKV, AVI, MPG, MPEG, M2V, MXF |
| Audio | WAV, MP3, AC3, M4A |
| Pictures | PNG, JPG, BMP, TIF |
| Subtitles | SRT, ASS |

Each video gets its own timeline, with an audio track for each sound stream in the file. The
first video also becomes the first-play item.

To remove a file, right-click it and choose **Remove from project**. A file that is still in use
cannot be removed; the message says what uses it.

Some pre-encoded files go onto a disc without being encoded again:

- MPEG-2 video that already matches the DVD's size, frame rate and shape, when you have not
  trimmed it. Chapter points then depend on the keyframes already in the file, and the Problems
  tab warns you.
- AC-3 audio at 48 kHz and 448 kbit/s or less.

HDR video is not converted, and its colours look washed out. Export an SDR version first.

## Timelines

The **Timeline** tab shows the picture at the red play line, the audio level of each channel
under it, and the timeline bar. Set **Name**, **When it ends** (where the player goes after the
last frame) and **Menu key** (the menu the remote's Menu button opens).

### Moving around

- Click or drag on the bar to move the play line.
- Left and Right arrows move one frame. Hold Shift to move one second.
- Turn the mouse wheel over the bar or the audio graph to zoom in and out. Hold Shift to scroll.
- **Play sound** (or Space on the bar) plays the audio from the play line. The picture does not
  play as video.
- With **Hear while scrubbing** ticked, moving the line plays a short piece of sound.
- The graph shows the audio track you select in the list.

### Chapters

Move to the spot and press **Add chapter**. The audio graph helps when the sound of a scene
starts before its picture: put the chapter where the sound starts.

Click a chapter in the list to jump to it. Click its name again to rename it.
**Delete chapter** removes it.

### Trimming and joining

These work on the part under the play line. Your source files are not changed.

| Button | What it does |
| --- | --- |
| **Trim start** | Drops everything in this part before the line |
| **Trim end** | Drops everything in this part from the line onward |
| **Reset trim** | Restores the part to the whole file |
| **Add clip** | Adds another video to the end of the timeline |
| **Split here** | Divides the part in two at the line |
| **Remove clip** | Removes the part under the line |

## Angles, alternate cuts and seamless branching

**Camera angles.** Put the play line on a part and press **Add angle**, then pick a video. The
viewer can switch between angles while watching. To give angles to only a short stretch, use
**Split here** at its start and end first. Every angle must be the same length, and at least
half a second long. All angles share the first one's sound. **Remove angle** removes the angle
added last.

**Alternate cuts** (for example a theatrical version and a director's cut):

1. Use **Split here** to divide the timeline where the versions differ.
2. Press **Cuts...**, then **Add cut**. You get **Original** and a new cut.
3. Select each cut, name it, and tick the parts it plays.

Parts that several cuts share are stored on the disc once. A cut plays its parts in timeline
order.

## Audio and subtitles

**Alternate audio.** Sound streams inside a video appear as tracks automatically. To add a
separate file, such as a commentary or another language, put the play line on the video it
belongs to and press **Add audio file...**. The file is timed against that video from its
start.

**Subtitles.** Press **Add subtitles...** and pick an SRT or ASS file timed against the video
under the play line.

Double-click a track to change its name and language code (`en`, `fr` and so on).
**Remove** deletes the selected track.

## Menus

### Generating menus

**Generate menus** builds a main menu, scene selection pages (six thumbnails each), and audio
and subtitle menus when there is something to choose. The first timeline is treated as the main
feature. It also sets every timeline to return to the main menu.

If menus already exist, the program asks before replacing them.

To give a disc an intro, set another timeline as first play before you generate. It plays first
and is left off the main menu.

### Editing a menu

Use **Add button** and **Delete button**, or **Project > New blank menu** to start from nothing.
Drag a button to move it, or drag a corner to resize it. Arrow keys nudge the selected button;
hold Shift for bigger steps. Delete removes it.

Keep buttons and text inside the red line shown by **Show TV safe area**. Buttons must not
overlap.

**Selected button**

| Field | Meaning |
| --- | --- |
| Text | The label |
| Goes to | A menu, timeline, chapter, cut, playlist, slideshow, **Resume playback** or **Stop** |
| Sets audio / Sets subtitles | Selects a track when the button is pressed |
| Left, Top, Width, Height | Position and size |
| Draw the text | Untick when the lettering is already in the background |
| Video thumbnail | Shows a picture from the chapter the button goes to |
| Selected at first | Highlighted when the menu opens (marked with an orange dot) |
| Arrow up / down / left / right | Where the remote's arrows go; **(automatic)** works it out |

**Menu**

| Field | Meaning |
| --- | --- |
| Name, Heading | Name in the project, and the title drawn on screen |
| Background | A picture, a video, or a plain colour |
| Music | An imported audio file |
| Loop (s, 0 = auto) | Length of one pass of a motion menu |
| Back colour, Text colour, Highlight | Colours |
| Timeout (s), Then go to | Leaves the menu by itself after this long |
| Top Menu key opens this | Makes this the disc's top menu |

A menu with a video background or music is a **motion menu**. The editor shows a single frame.
The editor's text also differs slightly from the disc's; **Preview** shows the drawn menu.

## Photoshop menus

**Import PSD menu** reads a layered PSD that uses Adobe Encore's layer names. Save the project
first.

| Layer name | Meaning |
| --- | --- |
| Group starting `(+)`, such as `(+)Play` | A button |
| Layer inside it starting `(=1)`, `(=2)` or `(=3)` | The button's highlight shape |
| Layer inside it starting `(%)` | Where the video thumbnail goes |

A button named after a menu or timeline, or named `Play` or `Play movie`, is linked
automatically. Set the others on the **Menu** tab.

Layer styles and adjustment layers are not drawn, so rasterize them first. Blend modes other
than Normal, Multiply and Screen are drawn as Normal. The import lists any such layers.

## Slideshows

1. Choose **Project > New slideshow**.
2. Press **Add pictures...**. They are added in file name order; use **Move up** and
   **Move down** to reorder them.
3. Set **Seconds** and **Transition** (Cut, Fade or Dissolve) for each slide, or press
   **Use for all**.
4. Choose **Music** and **When it ends**.

## Playlists

A playlist plays several timelines one after another, like a "Play all" button.
**Project > New playlist** starts with every timeline. Use **Add**, **Remove**, **Move up** and
**Move down**, and set **After the last item**. Then link a menu button to the playlist.

## First play and the flowchart

**First play** is what starts when the disc is inserted: a menu, an intro video, a slideshow or
a playlist. Set it by right-clicking an item in the project tree.

The **Flowchart** tab shows how everything links:

- Drag a box to move it. The layout is not saved with the project.
- Drag from the dot on a box's right edge onto another box to link them. From a menu, you then
  choose which button.
- Double-click a box to edit that item.

## Checking and previewing

The **Problems** tab lists errors and warnings as you work. Errors must be fixed before you can
build.

**Preview (F5)** tries the disc with a pretend remote: arrows, **OK**, **Menu**,
**Top menu**, chapter skip, **Skip to end** and **Reinsert disc**. You can also use the
keyboard arrows and Enter, or click a menu button. Preview checks navigation; it shows still
pictures and does not play video or sound.

## Building the disc

Press **Build disc**, choose an **Output folder** and press **Build**. You get:

- the disc folder (`VIDEO_TS`, or `BDMV` and `CERTIFICATE` for Blu-ray)
- an ISO image to burn
- a `streams` folder of encoded files, which a later build reuses. You can delete it to save
  space.

The video bitrate is chosen to fit your disc size, so long programs get a lower bitrate.
**Cancel** stops a build. The program does not burn discs.

## Keyboard and mouse

| Keys | Action |
| --- | --- |
| Ctrl+N, Ctrl+O, Ctrl+S | New, open, save |
| Ctrl+Z, Ctrl+Y | Undo, redo |
| Ctrl+I | Import files |
| F5 | Preview |
| Ctrl+B | Build disc |

## Limits

| Item | Maximum |
| --- | --- |
| Titles (timelines, counting each cut, plus slideshows) | 99 |
| Chapters per timeline, slides per slideshow | 99 |
| Audio tracks per timeline | 8 |
| Subtitle tracks per timeline | 32 |
| Angles | 9 |
| Buttons per menu | 18 on 16:9, 36 on 4:3 |

Generated menus hold up to seven main menu buttons and seven subtitle tracks.

On Blu-ray, the remote's menu key always opens the top menu. On a PAL DVD, 24 fps video
stutters.

---

# Scene Splitter

Cuts a video into one file per scene, and joins the edited scenes back into one video.
It opens MP4, MKV, MPG and AVI.

## 1. Cut a video into scenes

1. **Video:** pick the file. **Scenes folder** is filled in for you; it must not already hold
   scenes.
2. **Sensitivity:** lower finds more cuts. Start at 10.
3. **Shortest scene (seconds):** stops flashes and fast action making tiny scenes.
4. Click **Cut into scenes**.

The folder gets `scene_0001`, `scene_0002` and so on, plus `scenes.json`, which records how to
put them back. Do not delete or rename it.

| Original | Scene files | New video |
| --- | --- | --- |
| MP4 | MP4 | MP4 |
| MKV | MP4 | MKV |
| MPG | MPG | MPG |
| AVI | AVI | AVI |

Scene files carry the first audio track, so you can hear what you are editing.

## 2. Edit the scenes

Open a scene in your video editor, make your changes and save it into the scenes folder under
the same name (`scene_0007`). MOV, M4V, MP4, MKV, MPG, AVI and WMV are accepted. If there are
two files with the same name, such as `scene_0007.mp4` and `scene_0007.mov`, the one saved most
recently is used.

Photoshop exports MP4 and MOV; either is fine.

Every scene must be present. To shorten the video, trim frames inside a scene; do not delete
its file.

## 3. Put the scenes back together

1. **Scenes folder:** the folder with your edited scenes.
2. **New video:** the name to save. The original is never written over.
3. Click **Make new video**.

What happens to the sound:

- **Scene lengths unchanged:** the original sound is copied as it was, with all its tracks.
- **Any length changed:** the sound is rebuilt from the scene files, in stereo.

A scene that comes back one frame longer or shorter, as some editors export it, is corrected.
The log lists any scene whose length differs.

## Saving the sound as WAV files

To re-edit the sound in a program such as Premiere, tick **Save as WAV too** before cutting,
or click **Save sound only**. Pick one of:

| Choice | Files |
| --- | --- |
| One WAV with all channels | A single multichannel file |
| A separate WAV for each channel | For example `L`, `R`, `C`, `LFE`, `Ls`, `Rs` |
| One mono WAV | The first track mixed down |

The files are 24-bit, 48 kHz and go in the scenes folder. They start at the first frame of
picture, so put them at the start of your editing timeline.

## Quality

Cutting and joining re-encode the picture. Keep your original files.

---

# Command line

`src/Authoring.Cli` builds discs without the window. Run it with no arguments to list the
commands.

```powershell
dotnet run --project src/Authoring.Cli -- new demo.dvdproj
```

```powershell
dotnet run --project src/Authoring.Cli -- import demo.dvdproj movie.mp4
```

```powershell
dotnet run --project src/Authoring.Cli -- chapters demo.dvdproj movie.mp4 2:30 5:00
```

```powershell
dotnet run --project src/Authoring.Cli -- menus demo.dvdproj
```

```powershell
dotnet run --project src/Authoring.Cli -- build demo.dvdproj disc
```

---

# If something goes wrong

| Problem | What to do |
| --- | --- |
| "ffmpeg was not found" | Install FFmpeg, add it to your PATH and restart the program |
| Build says to fix errors | Open the **Problems** tab |
| "File is missing" | Put the media file back where it was, or remove it and import it again |
| Picture quality is poor | Use a larger disc size or less video |
| Scene Splitter misses cuts | Lower the sensitivity and cut into a new folder |
| Scene Splitter makes too many scenes | Raise the sensitivity or the shortest scene length |

Discs have been checked in VLC and FFmpeg, not on a hardware DVD or Blu-ray player. Test a
burned disc on your player before relying on it. Scene files and WAV files have not been tested
in Photoshop or Premiere.
