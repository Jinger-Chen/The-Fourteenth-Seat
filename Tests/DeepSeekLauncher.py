"""macOS launcher smoke test. No credentials, Unity player or network required."""
import os
import pathlib
import pty
import select
import shutil
import subprocess
import tempfile
import termios

with tempfile.TemporaryDirectory(prefix="seat test ") as folder:
    here = pathlib.Path(folder)
    launcher = here / "Play-DeepSeek.command"
    shutil.copy2(pathlib.Path(__file__).resolve().parents[1] / launcher.name, launcher)
    app = here / "The Fourteenth Seat.app/Contents/MacOS/The Fourteenth Seat"
    app.parent.mkdir(parents=True)
    app.write_text('''#!/bin/zsh -f
[[ "$SEAT_CHAT_PROVIDER" == deepseek && "$DEEPSEEK_API_KEY" == mock-only && $# == 0 ]] || exit 3
print "fixture started"
''')
    app.chmod(0o700)
    for key, code in [(b"mock-only", 0), (b"", 0), (b"mock only", 1)]:
        master, slave = pty.openpty()
        try:
            with subprocess.Popen([launcher], stdin=slave, stdout=slave, stderr=slave,
                                  env={"PATH": "/bin:/usr/bin"}) as proc:
                try:
                    out = b""
                    while b"API Key" not in out:
                        assert select.select([master], [], [], 3)[0], "input prompt missing"
                        out += os.read(master, 4096)
                    for i in range(100):
                        if not termios.tcgetattr(slave)[3] & termios.ECHO:
                            break
                        select.select([], [], [], .01)
                    assert not termios.tcgetattr(slave)[3] & termios.ECHO, "key would be visible"
                    os.write(master, key + b"\n")
                    assert proc.wait(timeout=5) == code
                    while select.select([master], [], [], .05)[0]:
                        out += os.read(master, 4096)
                    assert b"mock" not in out
                    assert (b"fixture started" in out) == (key == b"mock-only")
                finally:
                    if proc.poll() is None:
                        proc.kill()
        finally:
            os.close(master)
            os.close(slave)
print("PASS hidden input, single-process environment, no arguments, cancel and invalid input")
