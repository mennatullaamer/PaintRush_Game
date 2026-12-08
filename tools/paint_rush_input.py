"""Send real Windows input to Unity for PaintRush testing.

Interactive JSON-line commands:
  {"action":"focus","title":"PaintRush_Game"}
  {"action":"play"}
  {"action":"hold","keys":["w"],"seconds":1}
  {"action":"tap","key":"space"}
  {"action":"move_mouse","dx":120,"dy":-20,"seconds":0.2}
  {"action":"click","button":"left"}
  {"action":"screenshot","path":"tools/captures/current.png"}
  {"action":"status"}
  {"action":"stop"}

F12 or PyAutoGUI's top-left failsafe stops automation. No Escape input is sent.
Every command releases keys and mouse buttons in a finally block.
"""

from __future__ import annotations

import ctypes
import json
import os
import queue
import sys
import threading
import time
from pathlib import Path
from ctypes import wintypes

try:
    import pyautogui
except ImportError:
    print(
        "PyAutoGUI is required. Install it with: python -m pip install --user pyautogui",
        file=sys.stderr,
    )
    raise SystemExit(2)


pyautogui.FAILSAFE = True
pyautogui.PAUSE = 0

VK_F12 = 0x7B
SW_RESTORE = 9
MAX_HOLD_SECONDS = 15.0
ALLOWED_KEYS = {
    "w", "a", "s", "d", "e", "q", "p", "space", "shift", "ctrl", "alt",
    "up", "down", "left", "right", "enter", "tab",
}
ALLOWED_BUTTONS = {"left", "right", "middle"}

held_keys: list[str] = []
held_buttons: set[str] = set()
emergency_stop = threading.Event()
shutdown = threading.Event()


class EmergencyStop(Exception):
    pass


def release_all() -> None:
    """Release every input this process may still have held."""
    for key in reversed(held_keys):
        try:
            pyautogui.keyUp(key)
        except Exception:
            pass
    held_keys.clear()
    for button in tuple(held_buttons):
        try:
            pyautogui.mouseUp(button=button)
        except Exception:
            pass
        finally:
            held_buttons.discard(button)


def check_stop() -> None:
    if emergency_stop.is_set():
        raise EmergencyStop("F12 emergency stop was pressed")
    point = pyautogui.position()
    if point.x <= 0 and point.y <= 0:
        raise EmergencyStop("PyAutoGUI top-left failsafe was triggered")


def wait_seconds(seconds: float) -> None:
    if seconds < 0 or seconds > MAX_HOLD_SECONDS:
        raise ValueError(f"duration must be between 0 and {MAX_HOLD_SECONDS:g} seconds")
    end = time.monotonic() + seconds
    while time.monotonic() < end:
        check_stop()
        time.sleep(min(0.01, end - time.monotonic()))


def validate_key(key: str) -> str:
    key = key.strip().lower()
    if key in {"escape", "esc"}:
        raise ValueError("Escape is intentionally not an automation command")
    if key not in ALLOWED_KEYS:
        raise ValueError(f"unsupported key: {key}")
    return key


def hold_keys(keys: list[str], seconds: float) -> None:
    normalized = [validate_key(key) for key in keys]
    try:
        for key in normalized:
            if key not in held_keys:
                held_keys.append(key)
            pyautogui.keyDown(key)
        wait_seconds(seconds)
    finally:
        release_all()


def tap_key(key: str) -> None:
    hold_keys([key], 0.06)


def click(button: str, seconds: float = 0.06) -> None:
    button = button.strip().lower()
    if button not in ALLOWED_BUTTONS:
        raise ValueError(f"unsupported mouse button: {button}")
    try:
        held_buttons.add(button)
        pyautogui.mouseDown(button=button)
        wait_seconds(seconds)
    finally:
        release_all()


def move_mouse(dx: int, dy: int, seconds: float = 0.15) -> None:
    if seconds < 0 or seconds > MAX_HOLD_SECONDS:
        raise ValueError(f"duration must be between 0 and {MAX_HOLD_SECONDS:g} seconds")
    start = pyautogui.position()
    steps = max(1, int(seconds * 60))
    try:
        for step in range(1, steps + 1):
            check_stop()
            x = round(start.x + dx * step / steps)
            y = round(start.y + dy * step / steps)
            pyautogui.moveTo(x, y, duration=0)
            if seconds:
                time.sleep(seconds / steps)
    finally:
        release_all()


def _window_title(hwnd: int) -> str:
    length = ctypes.windll.user32.GetWindowTextLengthW(hwnd)
    buffer = ctypes.create_unicode_buffer(length + 1)
    ctypes.windll.user32.GetWindowTextW(hwnd, buffer, length + 1)
    return buffer.value


def find_windows(title_part: str) -> list[tuple[int, str, tuple[int, int, int, int]]]:
    if os.name != "nt":
        raise RuntimeError("This input controller is intended for Windows")

    matches: list[tuple[int, str, tuple[int, int, int, int]]] = []
    callback_type = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)

    def visit(hwnd: int, _lparam: int) -> bool:
        if not ctypes.windll.user32.IsWindowVisible(hwnd):
            return True
        title = _window_title(hwnd)
        if title_part.casefold() in title.casefold():
            rect = wintypes.RECT()
            ctypes.windll.user32.GetWindowRect(hwnd, ctypes.byref(rect))
            matches.append((hwnd, title, (rect.left, rect.top, rect.right, rect.bottom)))
        return True

    ctypes.windll.user32.EnumWindows(callback_type(visit), 0)
    return matches


def focus_window(title_part: str) -> dict[str, object]:
    matches = find_windows(title_part)
    if len(matches) != 1:
        titles = [title for _, title, _ in matches]
        raise RuntimeError(f"Expected one matching window; found {len(matches)}: {titles}")
    hwnd, title, rect = matches[0]
    user32 = ctypes.windll.user32
    foreground = user32.GetForegroundWindow()
    current_thread = ctypes.windll.kernel32.GetCurrentThreadId()
    foreground_thread = user32.GetWindowThreadProcessId(foreground, None)
    target_thread = user32.GetWindowThreadProcessId(hwnd, None)

    # Temporarily join the input queues so Windows permits a foreground switch.
    attached_foreground = bool(user32.AttachThreadInput(current_thread, foreground_thread, True))
    attached_target = bool(user32.AttachThreadInput(current_thread, target_thread, True))
    try:
        user32.ShowWindow(hwnd, SW_RESTORE)
        user32.BringWindowToTop(hwnd)
        user32.SetForegroundWindow(hwnd)
        user32.SetActiveWindow(hwnd)
        user32.SetFocus(hwnd)
        time.sleep(0.25)
    finally:
        if attached_target:
            user32.AttachThreadInput(current_thread, target_thread, False)
        if attached_foreground:
            user32.AttachThreadInput(current_thread, foreground_thread, False)

    rect_now = wintypes.RECT()
    user32.GetWindowRect(hwnd, ctypes.byref(rect_now))
    return {"title": title, "rect": (rect_now.left, rect_now.top, rect_now.right, rect_now.bottom), "foreground": user32.GetForegroundWindow() == hwnd}


def active_window_title() -> str:
    hwnd = ctypes.windll.user32.GetForegroundWindow()
    return _window_title(hwnd)


def take_screenshot(path_text: str) -> dict[str, object]:
    path = Path(path_text).expanduser().resolve()
    path.parent.mkdir(parents=True, exist_ok=True)
    pyautogui.screenshot().save(path)
    return {"path": str(path), "screen": tuple(pyautogui.size())}


def execute(command: dict[str, object]) -> dict[str, object]:
    action = str(command.get("action", "")).lower()
    try:
        if action == "focus":
            return focus_window(str(command.get("title", "PaintRush_Game")))
        if action == "play":
            hold_keys(["ctrl", "p"], 0.12)
            return {"sent": "Ctrl+P to Unity Editor"}
        if action == "hold":
            keys = command.get("keys", [])
            if not isinstance(keys, list) or not keys:
                raise ValueError("hold requires a non-empty keys list")
            hold_keys([str(key) for key in keys], float(command.get("seconds", 0.5)))
            return {"held_and_released": keys}
        if action == "tap":
            key = validate_key(str(command.get("key", "")))
            tap_key(key)
            return {"tapped_and_released": key}
        if action == "move_mouse":
            dx = int(command.get("dx", 0))
            dy = int(command.get("dy", 0))
            seconds = float(command.get("seconds", 0.15))
            move_mouse(dx, dy, seconds)
            return {"mouse_delta": [dx, dy], "seconds": seconds}
        if action == "click":
            button = str(command.get("button", "left"))
            click(button, float(command.get("seconds", 0.06)))
            return {"clicked_and_released": button}
        if action == "click_at":
            x = int(command["x"])
            y = int(command["y"])
            pyautogui.moveTo(x, y, duration=0)
            click(str(command.get("button", "left")), float(command.get("seconds", 0.06)))
            return {"clicked_at": [x, y], "button": command.get("button", "left")}
        if action == "screenshot":
            return take_screenshot(str(command.get("path", "tools/captures/screen.png")))
        if action == "status":
            point = pyautogui.position()
            return {"active_window": active_window_title(), "mouse": [point.x, point.y], "screen": tuple(pyautogui.size())}
        if action == "stop":
            shutdown.set()
            return {"stopping": True}
        raise ValueError(f"unknown action: {action}")
    finally:
        release_all()


def _watch_f12() -> None:
    while not shutdown.is_set():
        if ctypes.windll.user32.GetAsyncKeyState(VK_F12) & 0x8000:
            emergency_stop.set()
            return
        time.sleep(0.02)


def _read_commands(commands: queue.Queue[str], eof: threading.Event) -> None:
    for line in sys.stdin:
        commands.put(line)
    eof.set()


def main() -> int:
    if os.name != "nt":
        print("This controller requires Windows.", file=sys.stderr)
        return 2

    commands: queue.Queue[str] = queue.Queue()
    eof = threading.Event()
    threading.Thread(target=_read_commands, args=(commands, eof), daemon=True).start()
    threading.Thread(target=_watch_f12, daemon=True).start()
    print(json.dumps({"ready": True, "emergency_stop": "F12 or move pointer to top-left", "escape_sent": False}), flush=True)

    try:
        while not shutdown.is_set() and not eof.is_set():
            if emergency_stop.is_set():
                print(json.dumps({"stopped": "F12 emergency stop"}), flush=True)
                break
            try:
                line = commands.get(timeout=0.05)
            except queue.Empty:
                continue
            try:
                result = execute(json.loads(line))
                print(json.dumps({"ok": True, "result": result}), flush=True)
            except (EmergencyStop, pyautogui.FailSafeException) as exc:
                print(json.dumps({"stopped": str(exc)}), flush=True)
                break
            except Exception as exc:
                print(json.dumps({"ok": False, "error": f"{type(exc).__name__}: {exc}"}), flush=True)
            finally:
                release_all()
            if shutdown.is_set():
                break
    except KeyboardInterrupt:
        print(json.dumps({"stopped": "Ctrl+C"}), flush=True)
    finally:
        shutdown.set()
        release_all()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
