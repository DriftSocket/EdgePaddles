![Edge Paddles — one paddle, both stick clicks. The highlighted right rear paddle maps to L3 and R3.](docs/images/cover.png)

<p align="center">
  <a href="https://github.com/alsaibaih/EdgePaddles/releases/download/v0.1.0/EdgePaddles-Windows-x64.zip"><strong>↓ Download for Windows x64</strong></a> &nbsp; · &nbsp;
  <a href="#first-run">Setup</a> &nbsp; · &nbsp;
  <a href="#one-controller-check">Double inputs</a> &nbsp; · &nbsp;
  <a href="#troubleshooting">Troubleshooting</a>
</p>

# Edge Paddles

**Keep steering while you click both sticks.** Edge Paddles lets you assign a combination of controller buttons to either rear paddle of a DualSense Edge on Windows.

The idea came from a single awkward moment in **EA Sports FC 27**. You want to trigger Player Lock while moving, so you have to push both analog sticks down without nudging either one off course. With the default mapping, your thumbs keep steering and your right middle finger handles both clicks.

![Simulated press and release. The right paddle lights up as L3 and R3 go down together, then both return to rest.](docs/images/paddle.gif)

> [!IMPORTANT]
> **Experimental preview · v0.1.0**  
> The animations illustrate the mapping logic. The Windows build and simulated tests passed. A physical Edge, live driver behavior and FC 27 gameplay still need verification. Try the controller test below before opening a game.

## A tour of the mapper

![Edge Paddles in preview mode with an example left paddle assigned to Cross and L1 and the right paddle assigned to L3 and R3.](docs/images/mapper.png)

*The screenshot shows an example left-hand combination. On a fresh install the left paddle is empty.*

| Control | What happens |
| --- | --- |
| **Live Input** | Shows physical button presses, including the rear paddles. Quick taps linger briefly so you can read them. |
| **Left paddle** | Starts empty. Try selecting Cross and L1 to reproduce the example above. |
| **Right paddle** | Starts with **L3 + R3** selected. The two clicks go into the same virtual controller report. |
| **Green buttons** | These are your selections. Click again to remove one, or use Clear to reset just that paddle. |
| **ViGEmBus + HidHide** | Starts direct output through a virtual DualShock 4 and temporarily hides the physical Edge from other apps. |
| **Export Steam layout** | Saves an optional layout file based on a local Steam template. Exporting leaves Steam settings alone. |

The app saves each change in `paddles.txt` next to the executable. You can copy that file to another writable folder with the app to carry your layout over. Direct output starts **off** each time.

## What if you already have L3 held down?

Imagine holding the left stick click, then squeezing the right paddle. The virtual controller now sees both L3 and R3. Release the paddle and only R3 comes up. L3 stays down until you release the physical stick.

![Simulated overlapping input. Holding L3, adding the paddle, and releasing it leaves L3 down until the stick is released.](docs/images/overlap.gif)

The same rule applies if both paddles share a button. Each report combines the physical controls with the currently held paddle assignments. There are no recorded sequences, timers between presses, or automatic repeats.

## First run

### 1. Pick your setup

| What you want to do | What you need |
| --- | --- |
| See live input and edit mappings | Windows x64, a DualSense Edge and the .NET 8 Desktop Runtime for the compact build |
| Play through the EA app without Steam Input | The above, plus ViGEmBus and HidHide |
| Export an optional Steam layout | Steam with its PS5 gamepad template installed. Steam handles activation separately. |

Download the **[Windows ZIP](https://github.com/alsaibaih/EdgePaddles/releases/download/v0.1.0/EdgePaddles-Windows-x64.zip)** and extract it to a writable folder. The executable is unsigned. If Windows asks for .NET, install the **[.NET 8 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)**.

### 2. Get the drivers for direct output

The app never installs drivers. Use the official release pages below and install only what you need. Restart Windows after installation.

| Official download | Role |
| --- | --- |
| [ViGEmBus — latest release](https://github.com/nefarius/ViGEmBus/releases/latest) | Creates the virtual controller that receives the combined input. ViGEmBus is retired and no longer actively maintained. |
| [HidHide — latest release](https://github.com/nefarius/HidHide/releases/latest) | Lets Edge Paddles read the physical device while hiding it from other applications to prevent duplicate input. |

### 3. Connect before launching the game

1. Close FC 27 and any other controller mappers. For the direct route, leave Steam Input off.
2. Connect **one DualSense Edge by USB**. Start with the default onboard profile so the paddles have no extra assignments.
3. Open `EdgePaddles.exe`. Press the rear paddle and look for **Right paddle** in Live Input. If HidHide already hides your controller, enabling direct mode may be necessary for the mapper to see it.
4. Confirm that **L3** and **R3** are green under Right paddle. Check **ViGEmBus + HidHide**.
5. Wait for **DualShock 4 + HidHide active**. Keep Edge Paddles open or minimized.

## One controller check

Before you launch FC 27, take a moment to check what Windows sees.

1. Press **Win + R**, type `joy.cpl`, and press Enter.
2. With no other controllers connected, look for **one** visible gamepad. Two entries can mean the game will see the same movement twice.
3. Select the pad and open **Properties → Test**. Physically click each stick once to identify its indicator.
4. Press the right paddle. Both indicators should light up together. Release it and check that both turn off.
5. Open FC 27 through the EA app. Enable Player Lock in the game and try the mapping in offline practice first.

When you finish, close the game before turning off direct output. Keep the helper process running until the app finishes cleanup.

## Troubleshooting

<details>
<summary><strong>One D-pad tap moves two menu items</strong></summary>

Close the game and the controller test window. Check that only one mapper is running. With direct output enabled, reconnect the Edge and wait for active status again. Reopen `joy.cpl`. If both controllers still appear, turn off direct output and review the [official HidHide guide](https://docs.nefarius.at/projects/HidHide/Simple-Setup-Guide/). Never hide the virtual controller.

</details>

<details>
<summary><strong>Live Input works but the game ignores the mapping</strong></summary>

Check the top-right status. Preview mode only reads input. For EA app direct play, both drivers must be active before the game opens. If the stick indicators work in Windows but fail in-game, check the game’s controller selection and Player Lock setting. Game compatibility can vary.

</details>

<details>
<summary><strong>HidHide refuses to start, or the controller stays hidden</strong></summary>

The app checks for inverted application rules, disabled hiding with pre-existing device entries, and FC 27 on the allow list. It stops rather than silently rewriting those settings. Close other tools that may be editing HidHide.

Direct output runs a second Edge Paddles process to undo temporary rules if the main process exits. If both processes stop unexpectedly or Windows loses power, open HidHide Configuration Client. Restore only the Edge entry, the EdgePaddles.exe application entry and the device-hiding switch to their previous states. Leave unrelated entries alone, then reconnect the controller.

</details>

<details>
<summary><strong>Bluetooth connects but the paddles do not appear</strong></summary>

The mapper expects enhanced Bluetooth input reports for the extra buttons. Use USB if the controller remains in basic reporting mode. Windows can identify the wired and wireless connections separately.

</details>

## Scope and testing

Direct output forwards the sticks, triggers, standard gamepad buttons and mapped combinations. Motion, touch coordinates, adaptive trigger effects and vibration are outside this version. Use controller remapping only where the game or competition allows it.

The simulated tests cover USB and Bluetooth report parsing, overlapping inputs, opposite D-pad directions, settings persistence, Steam layout generation and HidHide cleanup with a mock driver. They cannot establish game compatibility.

### Build or report a problem

- **Build** with the [Windows build instructions](docs/BUILD.md). The project uses C#, WPF and .NET 8.
- **Report a bug** in [Issues](https://github.com/alsaibaih/EdgePaddles/issues). Include USB or Bluetooth, the exact status message, how many pads appear in `joy.cpl`, and whether both stick indicators light up. Please leave serial numbers and personal paths out of screenshots.
- **Dependencies** include HidSharp, Nefarius.ViGEm.Client and Nefarius.Drivers.HidHide. See [third-party notices](docs/Third-party-notices.txt).

---

Made by [@Alsaibaih](https://github.com/Alsaibaih). An independent project for DualSense Edge owners. No affiliation with Sony, EA or the driver authors.
