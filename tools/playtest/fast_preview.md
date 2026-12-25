# Skyport fast preview (Windows)

For ongoing art/animation iteration, use the actual Unity Editor in a transient native Win32 desktop. It does not switch the physical input desktop or require a WebGL build.

Run from the existing development checkout:
- python tools/playtest/fast_preview.py render --separate-desktop --mirror-window --scenes merchant-baked,crawler-detail,tide-skill
- python tools/playtest/fast_preview.py serve

The local viewer http://127.0.0.1:18785/ updates every two seconds when a successful new set is published. It is bound to loopback only. It displays genuine controlled game camera frames at 1280×720, without the HUD. It is not playable/live keyboard streaming, a phone performance test, or a production publish. In Windows only, the native desktop is created, the Unity GUI Editor process starts with explicit Win32 CreateProcessW lpDesktop, its own main thread verifies the expected desktop, the caller observes Unity-owned windows on the created desktop, and the physical input desktop before/after is checked. The process exits and the temporary desktop handle closes when the render completes. Standard virtual desktop switching is never used.

Use the batch-mode render without --separate-desktop only for an explicit background fallback; do not open an ordinary foreground Editor on the workstation. In either mode, runtime uses offline isolated controlled QA scene entry; no player saves are loaded/written. The viewer shows only verified frames and not local log files. Do not expose the port to other devices without permission.

Incremental C# editor compilation may be required, but no IL2CPP/WASM player build occurs. Actual production WebGL and mobile UI/interaction verification remain separate. When a milestone needs a mobile build, close any preview Editor before compiling and use the project's existing isolated BuildQA procedure.

The optional --mirror-window flag captures only real windows belonging to the isolated Unity PID, using PrintWindow and a worker bound to the hidden desktop, never the physical screen. The browser page http://127.0.0.1:18785/desktop.html auto-refreshes this read-only editor window mirror (not a full VM/shell or interactive KVM). Use --hold-seconds 90 temporarily if the owner wants to inspect the isolated GUI; otherwise exit promptly to preserve workstation resources. A hidden hardware-rendered Game View may appear cyan/black in this mirror even when verified RenderTexture camera images are correct; never misrepresent the mirror as identical to a playable preview. On close it displays the last actual window and marks itself closed. The owner's existing desktop shortcut points to the mirror. Do not switch input desktops or launch a foreground Unity editor.
