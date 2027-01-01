# Dotburg

A little pixel town that grows by itself while the window is open, from one hamlet house to a city. You watch from
the leader's seat but pull no levers: the townsfolk live, marry, fall ill, quarrel, riot and vote on their own.
Each town has its own landscape and land (groves, ponds, rocks, marsh), a rule that can change hands, sister towns,
and a Messenger where the leader's friends, rivals and the chronicle talk. Families feud, market days come round, storms
flood the low streets, wanderers pass through, and now and then a comet hangs over it all.

![A city in summer, with a marsh and pond joined by a boardwalk](docs/screenshot.png)

## Play in the browser
Open [dontdoubtdusty.com/games/dotburg/play](https://dontdoubtdusty.com/games/dotburg/play/). Nothing to install. The town is kept in
that browser on that device, and waits while the page is closed or its tab is hidden. On a phone you see the town alone.

## Install
There is no release download for the desktop version; it is built on this PC.

1. Install the **.NET 10** runtime if it is not there yet.
2. Double-click **Build Dotburg.bat** in the `dotburg-app` folder and wait for **Done**.
3. Start Dotburg from the **Dotburg** shortcut on the Desktop or in the Start menu.

Updates: close Dotburg, then run **Build Dotburg.bat** again. The town carries on from where it was.

Uninstall: delete the `Dotburg Town` folder next to `dotburg-app`, the two **Dotburg** shortcuts, and
`%APPDATA%\Dotburg` (the saved town and `chronicle.txt`).

## Usage
The town grows only while the window is open and picks up exactly where it was left. Rest the mouse on a building,
a piece of land or any bar for details. The Messenger on the right shows the chronicle, the town crier (every call it has made) and whoever the leader talks
to, in the colour scheme the leader picked; the button at the top right starts a new region (the old town is backed up
first). View > Leaders lists every leader the town has had and how each came in; with File > Work offline on, the
town keeps going for a while after you close it and a Today window sums up what happened while you were away.

| Key | Action |
|---|---|
| H | Hide or show the panels |
| M | Mute or unmute the sounds |
| F | Full screen on or off |
| F1 | Open Dotburg Help |
| Esc | Close the help, a menu or the new-region question |

Help > Dotburg Help in the Messenger (or F1) is the game's wiki: what every part of the town and the window means.
Help > Open the wiki in a browser shows the same pages as a web page, `Dotburg Wiki.html` in the `Dotburg Town` folder.

## Known limits
- The desktop version is Windows only, and built from source on this PC; there is no installer or signed exe.
- The browser town and the desktop town are two separate towns. Clearing the browser's site data deletes the browser one.
- No growth while closed, on purpose: new things happen while you watch.
- Land arrived in 0.82: towns saved before that keep none until a new region starts.
- No levers on purpose. The leader cannot be steered; you only watch and read.
