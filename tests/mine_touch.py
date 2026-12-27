"""Windows Chrome touch baseline. Review HUD labels and action frames manually."""

import pathlib
import shutil
import subprocess
import time
import json
import urllib.request
import uuid
import socket
from playwright.sync_api import sync_playwright
import sys

root = pathlib.Path(__file__).resolve().parents[1]
build = root / ("MobilePreviewQA-" + sys.argv[1]) / "MioWeb"
assert (build / "Build/MioWeb.data").stat().st_size > 500000
route = sys.argv[2]
assert route in ("city", "mine")
out = (
    root / "LocalPreviewQA" / ("touch-" + route + "-" + time.strftime("%Y%m%d-%H%M%S"))
)
out.mkdir(parents=True)
print(out, flush=True)
srv = out / "server"
srv.mkdir()
for f in (root / "server").iterdir():
    if f.is_file() and f.suffix in (
        ".mjs",
        ".js",
        ".html",
        ".png",
        ".jpg",
        ".txt",
        ".json",
    ):
        shutil.copy2(f, srv / f.name)
shutil.copytree(build, srv / "MioWeb")
port = 18994
url = f"http://127.0.0.1:{port}/"
for name, old, new in [
    (
        "mobile.mjs",
        "(process.argv.includes('--preview')||process.argv.includes('--bundle-preview'))?18780:18779",
        str(port),
    ),
    ("harbor.mjs", "http://127.0.0.1:18780", url.rstrip("/")),
]:
    f = srv / name
    s = f.read_text(encoding="utf8")
    assert old in s
    f.write_text(s.replace(old, new), encoding="utf8")
with socket.socket() as s:
    s.bind(("127.0.0.1", port))
logfile = (out / "server.log").open("w", encoding="utf8")
proc = subprocess.Popen(
    ["node", "mobile.mjs", "--bundle-preview"],
    cwd=srv,
    stdout=logfile,
    stderr=subprocess.STDOUT,
    creationflags=subprocess.CREATE_NO_WINDOW,
)
logs = []
errors = []
journal = []
page = None
try:
    for _ in range(100):
        try:
            with urllib.request.urlopen(url, timeout=2) as r:
                revision = r.headers["X-Skyport"]
            break
        except Exception:
            if proc.poll() is not None:
                raise RuntimeError("isolated server failed")
            time.sleep(0.5)
    else:
        raise RuntimeError("isolated server timeout")
    print("REVIEW REVISION", revision, flush=True)
    with sync_playwright() as pw:
        browser = pw.chromium.launch(
            executable_path=r"C:\Program Files\Google\Chrome\Application\chrome.exe",
            headless=True,
            args=["--use-angle=d3d11", "--enable-webgl"],
        )
        ctx = browser.new_context(
            viewport={"width": 844, "height": 390},
            device_scale_factor=1,
            has_touch=True,
            is_mobile=True,
        )
        ctx.route(
            "**/*",
            lambda req: (
                req.continue_() if req.request.url.startswith(url) else req.abort()
            ),
        )
        page = ctx.new_page()
        page.on("console", lambda m: logs.append(m.text))
        page.on("pageerror", lambda e: errors.append(str(e)))
        assert (
            page.goto(url, wait_until="domcontentloaded", timeout=60000).headers[
                "x-skyport"
            ]
            == revision
        )
        name = "review_" + uuid.uuid4().hex[:8]
        password = "test-" + uuid.uuid4().hex

        def login(register=False):
            page.locator("#accountEntry").click(timeout=30000)
            if register:
                page.locator("button[data-mode=register]").click()
            page.locator("#handle").fill(name)
            page.locator("#secret").fill(password)
            page.locator("#go").click()
            if register:
                page.wait_for_function(
                    "!document.getElementById('backup').hidden || document.getElementById('notice').classList.contains('err')",
                    timeout=30000,
                )
                assert page.locator("#backup").is_visible(), page.locator(
                    "#notice"
                ).inner_text()
                page.locator("#go").click()
            page.wait_for_function(
                "!!window.instance && window.port.online", timeout=240000
            )
            page.wait_for_timeout(4500)

        def screenshot(name):
            page.screenshot(path=str(out / (name + ".png")))

        def refresh_layout():
            global left, r, t, b, scale, W, H
            f = page.evaluate("window.skyInsets")
            left, r, t, b = [f[i] * (844 if i < 2 else 390) for i in range(4)]
            scale = min((844 - left - r) / 1180, (390 - t - b) / 720)
            W = (844 - left - r) / scale
            H = (390 - t - b) / scale

        def tap(x, y):
            page.touchscreen.tap(round(left + x * scale), round(t + y * scale))

        def saved():
            return page.evaluate(
                "api('load').then(r=>({version:r.version,save:JSON.parse(r.save||'{}')}))"
            )

        def wait_save(check, label, seconds=55):
            end = time.monotonic() + seconds
            last = None
            while time.monotonic() < end:
                try:
                    last = saved()
                    s = last["save"]
                    if check(s):
                        return last
                except Exception:
                    pass
                page.wait_for_timeout(400)
            screenshot("failure-" + label)
            raise AssertionError(
                label
                + " not persisted; "
                + str(
                    last
                    and {
                        k: last["save"].get(k)
                        for k in ["cash", "count", "parcel", "checkpoint"]
                    }
                )
            )

        login(True)
        refresh_layout()
        assert not any("SKYPORT_LOCAL_QA_READY" in x for x in logs)
        assert any("PROLOGUE_STAGE shop" in x for x in logs), logs[-15:]
        tap(W - 61, 32)
        page.wait_for_timeout(1200)
        screenshot("01-start-dock")
        assert saved()["save"]["cash"] == 5
        cdp = ctx.new_cdp_session(page)

        def touch(kind, pts):
            cdp.send("Input.dispatchTouchEvent", {"type": kind, "touchPoints": pts})

        def spot(x, y):
            return {"x": round(left + x * scale), "y": round(t + y * scale), "id": 7}

        import re

        def pos():
            for line in reversed(logs):
                m = re.search(r"CAUSEWAY ([a-z-]+) x=(-?[\d.]+) z=(-?[\d.]+)", line)
                if m:
                    return (m[1], float(m[2]), float(m[3]))
            raise AssertionError("no position observer")

        def move(dx, dy, until, shot, seconds=32):
            touch("touchStart", [spot(128, H - 117)])
            page.wait_for_timeout(55)
            touch("touchMove", [spot(128 + dx * 82, H - 117 - dy * 82)])
            try:
                end = time.monotonic() + seconds
                while time.monotonic() < end:
                    page.wait_for_timeout(90)
                    if until(*pos()):
                        break
                else:
                    raise AssertionError((shot, pos()))
            finally:
                touch("touchEnd", [])
            page.wait_for_timeout(550)
            screenshot(shot)
            print(shot, pos(), flush=True)

        def shot(name, ms=650):
            page.wait_for_timeout(ms)
            screenshot(name)
            print(name, flush=True)

        def enter(prefix):
            tap(W / 2, H - 196)
            page.wait_for_timeout(550)
            screenshot(prefix + "03-dock-services")
            tap(W / 2 - 175, H / 2 + 22)
            page.wait_for_timeout(850)
            screenshot(prefix + "03-bridge-guide")
            assert pos()[0] == "in-town", pos()
            move(1, 0, lambda a, x, z: x > 46, prefix + "04-bridge-turn", 22)
            move(0, 1, lambda a, x, z: z > 9, prefix + "04-bridge-span")
            move(0, 1, lambda a, x, z: z > 43, prefix + "04-bridge-south")
            move(
                0,
                1,
                lambda a, x, z: a == "in-city" and z > 68,
                prefix + "04-city-before",
                10,
            )
            wait_save(
                lambda s: s.get("checkpoint", {}).get("scene") == 2, "capital-entry"
            )
            assert page.evaluate("window.port.latest?.relief?.round===1")

        if route == "city":
            enter("five-")
            before = pos()
            tap(160, 332)
            shot("05-earn-board")
            tap(W / 2, H / 2 + 110)
            shot("06-guide")
            shot("07-idle", 4000)
            assert pos() == before and saved()["save"]["cash"] == 5
            journal.append(dict(before=before, after=pos(), cash=5))
            move(0, -1, lambda a, x, z: z < -30, "08-south")
            move(-1, 0, lambda a, x, z: x < 10.8, "09-return")
            # Normal earn-capital route: existing ordinary touch buttons, actual server saves.
            tap(W / 2, H - 196)
            page.wait_for_timeout(550)
            screenshot("01-dock-services")
            tap(W / 2, H / 2 - 117)
            wait_save(lambda s: s.get("parcel") is True, "delivery-accepted")
            page.wait_for_timeout(9000)
            screenshot("02-bread")
            tap(W / 2, H - 180)
            earn = wait_save(
                lambda s: s.get("count", 0) >= 1 and s.get("parcel") is False,
                "first-wage",
            )
            start_cash = earn["save"]["cash"]
            assert start_cash >= 12
            journal.append(
                {
                    "step": "delivery-earned",
                    "cash": start_cash,
                    "version": earn["version"],
                }
            )
            print("NORMAL EARNED", start_cash, flush=True)
            page.wait_for_timeout(800)
            screenshot("02-after-wage")
            tap(181, 107)
            page.wait_for_timeout(650)
            screenshot("02-location-guide")
            assert page.locator("#town-search").is_visible()
            tap(W / 2, H / 2 - 62)
            page.wait_for_timeout(11000)
            screenshot("03-dock-return")
            assert start_cash == 17
            enter("paid-")
            shot("10-paid-hud", 1900)
            tap(160, 332)
            shot("11-buy-board")
            assert saved()["save"]["cash"] == 17
            ctx.clear_cookies()
            page.goto(url, wait_until="domcontentloaded")
            login()
            refresh_layout()
            restored = wait_save(
                lambda s: (
                    s.get("cash") == 17 and s.get("checkpoint", {}).get("scene") == 2
                ),
                "reload",
            )
            shot("12-restored")
            journal.append(
                dict(
                    restored=restored["version"],
                    cash=17,
                    checkpoint=restored["save"]["checkpoint"],
                )
            )
        else:
            tap(W / 2, H - 196)
            shot("02-services")
            tap(W / 2 - 175, H / 2 + 106)
            shot("03-route")
            shot("04-arrival", 24500)
            tap(W / 2, H - 180)
            shot("05-mine-menu")
            tap(W / 2, H / 2 - 85)
            shot("06-trial")
            tap(W / 2 - 172, H / 2 - 142)
            shot("07-entry", 1800)
            tap(W - 111, H - 315)
            shot("08-jump", 255)
            page.wait_for_timeout(1100)
            tap(W - 295, H - 109)
            shot("09-roll", 150)
            page.wait_for_timeout(900)
            touch("touchStart", [spot(128, H - 117)])
            page.wait_for_timeout(70)
            touch("touchMove", [spot(128, H - 205)])
            shot("10-walk", 1450)
            touch("touchEnd", [])
            for i in range(7):
                tap(W - 114, H - 132)
                shot("11-strike-" + str(i), 220)
            shot("12-after", 1100)
        assert not errors, errors
        browser.close()
finally:
    if proc.poll() is None:
        proc.terminate()
        proc.wait(timeout=10)
    logfile.close()
    (out / "observations.json").write_text(
        json.dumps(
            dict(
                revision=locals().get("revision"),
                journal=journal,
                logs=logs,
                errors=errors,
            ),
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf8",
    )
