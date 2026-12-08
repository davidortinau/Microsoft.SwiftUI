#!/usr/bin/env python3
"""G8b macOS tap/read steps (Parity42) driven only through the Ailoha CLI.

Usage: run-g8b.py <out-dir> [--port 9262] [--no-launch]
Launches the Debug Quiz Settings app (SWIFTUINEXT_G8_EXTERNAL=1, Ailoha agent injected
through libAilohaMacShim.dylib), runs the same checks as Steps42 in G8SelfCheck.cs, and
writes every command, exit code and output to <out-dir>/ailoha-g8b.log. Exit 0 = all PASS.
"""
import json, os, subprocess, sys, time

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SHIM = os.path.join(os.path.dirname(os.path.abspath(__file__)), ".build", "debug")
APP = os.path.join(ROOT, "samples/SwiftUINext.Settings/bin/Debug/net11.0-macos/osx-arm64/Quiz Settings.app/Contents/MacOS/SwiftUINext.Settings")
EXPECTED_REG = "abi=1 rating=Registered future=AbiMismatch missing=ProviderNotFound again=Registered colliding=KindRejected known=True futureKnown=False extraKnown=False"

out = os.path.abspath(sys.argv[1]); os.makedirs(out, exist_ok=True)
port = sys.argv[sys.argv.index("--port") + 1] if "--port" in sys.argv else "9262"
log = open(os.path.join(out, "ailoha-g8b.log"), "w")
results = []
CLI = os.environ.get("AILOHA_CLI", os.path.expanduser("~/.ailoha/bin/ailoha"))

def ail(*args):
    cmd = [CLI, "--agent-port", port, "--json", *args]
    p = subprocess.run(cmd, capture_output=True, text=True)
    log.write(f"$ {' '.join(cmd)}\nexit={p.returncode}\n{p.stdout}{p.stderr}\n"); log.flush()
    try: data = json.loads(p.stdout)
    except Exception: data = None
    return p.returncode, data

def check(name, ok, detail=""):
    results.append((name, ok)); line = f"NEXT_G8 p42 {'PASS' if ok else 'FAIL'} {name} {detail}".rstrip()
    print(line); log.write(line + "\n"); log.flush()

def find(aid):
    rc, data = ail("ui", "query", "--automationId", aid)
    return data[0] if rc == 0 and isinstance(data, list) and data else None

def read(aid):
    e = find(aid)
    return None if e is None else (e.get("text") or e.get("value"))

def stars():
    vals = []
    for i in range(1, 6):
        e = find(f"x.rating.star{i}")
        vals.append("missing" if e is None else (e.get("value") or e.get("text") or "?"))
    return ",".join(vals)

def tap(aid):
    rc, data = ail("ui", "tap", "--automationId", aid)
    return rc == 0 and not (isinstance(data, dict) and (data.get("error") or data.get("success") is False))

proc = None
if "--no-launch" not in sys.argv:
    env = dict(os.environ, SWIFTUINEXT_G8=out, SWIFTUINEXT_G8_SCREEN="p42", SWIFTUINEXT_G8_EXTERNAL="1", AILOHA_AGENT_PORT=port,
               DYLD_LIBRARY_PATH=SHIM, DYLD_INSERT_LIBRARIES=os.path.join(SHIM, "libAilohaMacShim.dylib"))
    proc = subprocess.Popen([APP], env=env, stdout=open(os.path.join(out, "app.log"), "w"), stderr=subprocess.STDOUT)
    log.write(f"launched pid={proc.pid} app={APP}\n")
try:
    for _ in range(60):
        rc, st = ail("agent", "status")
        if rc == 0: break
        time.sleep(1)
    check("agent status", rc == 0, json.dumps(st)[:200] if st else "")
    time.sleep(1)
    reg = read("x.registration")
    check("registration", reg == EXPECTED_REG, repr(reg))
    s = stars(); check("stars==2 filled", s == "filled,filled,empty,empty,empty", s)
    c = read("x.caption"); check("caption==Caption 2", c == "Caption 2", repr(c))
    u = read("x.unknown"); check("unknown label", u == "Unregistered extension kind: sample.unknown", repr(u))
    check("star4 tapped through Ailoha", tap("x.rating.star4")); time.sleep(0.5)
    m = read("x.message"); check("message==rate:4 value=4", m == "message=rate:4 value=4", repr(m))
    s = stars(); check("stars==4 filled", s == "filled,filled,filled,filled,empty", s)
    c = read("x.caption"); check("caption==Caption 4", c == "Caption 4", repr(c))
    check("reset tapped through Ailoha", tap("x.reset")); time.sleep(0.5)
    c = read("x.caption"); check("caption==Caption 0", c == "Caption 0", repr(c))
    s = stars(); check("stars==0 filled", s == "empty,empty,empty,empty,empty", s)
    ail("ui", "screenshot", "--output", os.path.join(out, "g8b-ailoha-final.png"), "--overwrite")
    ail("ui", "tree"); 
finally:
    if proc: proc.terminate(); proc.wait(10)
passed = sum(ok for _, ok in results)
summary = f"NEXT_G8 p42 SUMMARY {passed}/{len(results)} PASS"
print(summary); log.write(summary + "\n"); log.close()
sys.exit(0 if passed == len(results) else 1)
