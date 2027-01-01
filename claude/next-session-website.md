# Dotburg on the website: it works, page A is picked

Tried 2027-01-01. **Yes: the real game, ImGui panels included, runs in Edge and Firefox.** Nothing in `birb-engine`, `dddsite` or this project's code was changed.
Separate from `next-session.md` (big moments). Delete this file when the page is built or dropped.

## See it
`GitHub\Dotburg Web Trial\Try Dotburg Web.bat`: three page layouts with the real game, and a slider between desktop and browser. Why these three: `research/2027-01-01-game-web-page.md`.

## Waiting for the owner
1. Layout picked 2027-01-01: **A, with a clock in the corner** (added and checked). Still open: C on phones, where A does not fit.
2. Whether a 5 MB game in a folder of its own is fine on `dddsite` ("no heavy assets"). It is 10 MB in the repo, and much of that again in git's history with each new version. itch.io, where Scoundrel is, is the other way.
3. Whether ImGui for the browser goes into Birb Engine (a version bump; the desktop games don't change).
4. Whether it waits until the big moments rework is done.

## How it works
Page A is `mockups/2027-01-01-website/page-a.html` with `shared.js`; the loading page inside the frame is `game-index.html`. In the trial folder they are `a.html`, `shared.js` and `game/index.html`, with `dotburg.png` and `PixelifySans.ttf` in `img`.
Everything is in `mockups/2027-01-01-website/website-trial.patch`, made against Birb Engine 0.35.0 and Dotburg 0.100.2. Apply from the GitHub folder with `git apply` on a copy first. It is a trial: the desktop build needs `InBrowser` and `ToggleFull` too, and a `Compile Remove="web\**"` in `DotburgApp.csproj`, before it goes in. In its scripts, `SCRATCH_FOLDER` and `GITHUB_FOLDER` stand for real paths.
- ImGui: cimgui 1.91.6dock compiled with the compiler in `D:\Dev\dotnet-web` (`native/build-cimgui.sh`; get the source from github.com/cimgui/cimgui with its submodule). Two changes were needed: functions with `...` lose it (C# calls them without, and a browser refuses a call of another shape), and `ImTextureID` is pointer sized, as ImGui.NET expects.
- `RlImGui.cs` stands in for the rlImGui package, and the drawing is one call in C++ (`rlimgui_draw.cpp`).
- Letters: Windows draws them, so `web/bake` saves them beforehand in `resources/xp-text.bin` (51 KB).

## Checked
- Edge and Firefox: starts, the town moves, saved on leaving, same town after a reload, menus and pictures looked at by eye. Download 4.8 MB.
- Speed, grown test town (60 dot-men, 45 buildings), 20 s: Edge 59.8 frames a second, Firefox without the graphics card 59.5; 99% of frames under 23 and 25 ms, worst 113 and 116 ms. Later runs were slower because the PC was 99% busy with other work, so what the strolling dot-men on page A cost is not known: time it on a quiet PC.

## Not done
- Hidden tabs are paused by the browser, so the town stops. Work offline can play it back (not tried).
- Phones: only layout C fits. Tapping, real phones, Safari and 150% screens not tried.
- The hitch of about 0.1 s per 20 s: cause not looked for.
- Sounds: they load, but nobody listened.
- Desktop leftovers: File > Exit, "Open the wiki in a browser", "Also saved to chronicle.txt", window fitting code.
- Save size of an old town against the browser's 5 MB, `chronicle.txt` included: not measured.
- Firefox logs one error when a page with the game in a frame is left (the town is still saved). It did not happen with the game directly in the page, so build it that way.
- Address: `dddsite/dotburg/` is the wiki; the game needs another folder.
