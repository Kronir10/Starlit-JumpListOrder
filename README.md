# Starlit Jump List Order

Reorder and unpin the items pinned in an app's jump list on Windows 11 and 10.

A jump list is the menu you get when you right-click an app on the taskbar. Windows 7 and 8 let you drag pinned items into order. Windows 10 and 11 don't: the only built-in way is to unpin everything and pin it again in the order you want. This tool gives you the drag back.

![Starlit Jump List Order in the Nebula theme: a game launcher's pinned games, joined by a line, with a star on the selected one](screenshot-nebula.png)

| Light | Dark |
|---|---|
| ![Light theme](screenshot-light.png) | ![Dark theme](screenshot-dark.png) |

| Glass | Void |
|---|---|
| ![Glass theme](screenshot-glass.png) | ![Void theme](screenshot-void.png) |

## What it does

- Lists the apps that have pinned jump list items, including File Explorer (its list is the same as Quick access).
- Drag items into order, or use Top / Up / Down / Bottom and A to Z.
- Unpin items with the X on a row or the Delete key.
- Nothing changes in Windows until you click **Apply changes**.
- Themes: System (follows Windows), Light, Dark, Nebula, Glass and Void. They match [Starlit Observatory](https://github.com/Kronir10/Starlit-Observatory).
- Backs up the jump list before every change, checks the result afterwards, and has an **Undo last change** button.

## Requirements

- Windows 10 or 11.
- Nothing to install. It uses the .NET Framework 4, which is part of Windows.
- No administrator rights.

So far it has been run on Windows 11 25H2 (build 26200) only. Reports from other versions are welcome.

## Install and start

1. Download the zip from the [Releases page](https://github.com/Kronir10/Starlit-JumpListOrder/releases).
2. Right-click the zip, choose **Properties**, tick **Unblock** if the box is there, and click OK. Windows marks downloaded files, and may otherwise warn when you start the tool.
3. Extract the folder anywhere you can write to, such as Documents.
4. Double-click **Starlit Jump List Order.exe**.

The program is not code-signed, so Windows may show a "Windows protected your PC" box the first time. Choose **More info**, then **Run anyway**. If you'd rather not run a downloaded program, build it yourself from the source (below).

To remove it, delete the folder. Backups, the theme choice and the list of apps you added by hand are in `%LOCALAPPDATA%\StarlitJumpListOrder`; delete that folder too if you want nothing left behind.

## Use

1. Pick an app on the left. Only apps with at least one pinned item are listed.
2. Drag the items into the order you want. You can also select one and use the buttons, or Alt+Up and Alt+Down.
3. To unpin an item, click the X on its row, or select it and press Delete.
4. Click **Apply changes**.

The buttons at the top right choose the theme: **System** (follows the Windows light or dark setting, also while the tool is open), **Light**, **Dark**, **Nebula** (black, blue and purple), **Glass** (see-through, with Windows' own blur) or **Void** (black and gray, for OLED screens). Glass needs Windows 11 22H2 or later with **Transparency effects** switched on. Without them it is plain dark blue, and so it is while another window is in use. The choice is remembered.

If you go to another app, refresh or close the window with changes you haven't applied, the tool asks whether to apply or discard them.

**Reset** discards what you've done and shows what Windows has now. **Refresh** (F5) looks for apps again.

If an app with pinned items isn't listed, click **Add app...** and choose its program or its shortcut. The status line tells you when there are pinned lists the tool couldn't match to an app.

## Safety

- Before every change, the app's jump list file is copied to `%LOCALAPPDATA%\StarlitJumpListOrder\Backups`. The newest 10 per app are kept.
- After every change, the tool reads the list back from Windows. If the result isn't what you asked for, it copies the backup back and tells you.
- **Undo last change** copies the newest backup back.
- To undo by hand:
  1. In the `Backups` folder, find the app's own folder. Its name is a code such as `f01b4d95cf55d32a`, and `app.txt` inside says which app it is.
  2. Copy the newest backup in it (they're named by date and time) to `%APPDATA%\Microsoft\Windows\Recent\AutomaticDestinations`.
  3. Rename the copy to the folder's code plus `.automaticDestinations-ms`, replacing the file already there, then restart File Explorer.

## How it works, and its limits

The tool asks Windows to move each pinned item, through the same shell object File Explorer uses for "Pin to this list". That object accepts a position, which is what Windows 7's own drag-to-reorder used.

**Microsoft does not document this interface.** A Windows update could change it. If that happens the tool should report an error and change nothing, but it can't be guaranteed to keep working.

Other limits:

- An app is found by its application ID. The tool looks in Windows' Apps list, in shortcuts, and in a few registry lists of apps you've used. An app that sets a private ID and appears in none of those needs **Add app...**, and a few may not be found at all.
- Only items you pinned are handled. Recent and Frequent items, and an app's own tasks, are left alone.
- English only.

## Privacy

Nothing is sent anywhere. The tool writes a log, `JumpListOrder.log`, next to itself (or in `%LOCALAPPDATA%\StarlitJumpListOrder` when its own folder can't be written to). The log holds the Windows build, app names, counts and error codes. It never holds the names of your pinned items.

## Troubleshooting

- **The program doesn't start:** a message box should say why. The same text is in `JumpListOrder.log`.
- **An app is missing:** check that it has something under "Pinned" in its jump list, then try **Add app...** with its taskbar or Start menu shortcut.
- **The order didn't stick:** the status line says what happened, and the log has the details. Please include the log's lines for that run when you report a problem.

## Build it yourself

The source is eight files plus a build script. Building needs nothing beyond Windows itself: `Build.cmd` uses the C# compiler that ships with the .NET Framework.

1. Download or clone the source.
2. Double-click **Build.cmd**.
3. `Starlit Jump List Order.exe` appears in the same folder. If the build fails, the compiler's messages are in `build.log`.

| File | Purpose |
|---|---|
| `Core.cs` | Reading, reordering and unpinning; backups; the log |
| `Finder.cs` | Finding the apps that have jump lists |
| `App.cs` | The window's behaviour |
| `Window.xaml` | The window's layout |
| `Themes.cs` | The colours of each theme, and following the Windows setting |
| `Starlight.cs` | The horizon, the faint stars and the line between the items |
| `App.ico` | The icon |
| `App.manifest` | Tells Windows the program needs no administrator rights and handles display scaling |
| `Build.cmd` | Compiles the above into one exe |

The code keeps to C# 5 because that is what the compiler included with Windows accepts.

## Credits

- Made by [Kronir](https://github.com/Kronir10).
- The layout of the undocumented jump list interface was learned from [Open-Shell](https://github.com/Open-Shell/Open-Shell-Menu) (MIT licence), which uses it for the jump lists in its Start menu.
- Nebula, Glass and Void use the Lato font if it is installed. Light and Dark use Segoe UI.

## Licence

MIT. See `LICENSE.txt`.
