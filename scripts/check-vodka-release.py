"""Review a VODKA stage; optionally verify the ZIP against those exact files.

Uses Python 3.10+ and Git. The reviewed path list is independent of staging:
never regenerate it blindly from the folder about to be published.
"""
import argparse
from hashlib import sha256
from pathlib import Path
import re
import stat
import subprocess
import sys
import zipfile


class Rejected(Exception):
    pass


def require(ok, reason):
    if not ok:
        raise Rejected(reason)


def policy():
    sections = {"[payload]": {}, "[patch]": {}}
    optional = set()
    for line in Path(__file__).with_name("vodka-release-files.txt").read_text("ascii").splitlines():
        if line.startswith("#") or not line:
            continue
        if line in sections:
            section = sections[line]
            continue
        if line.startswith("?"):
            require(section is sections["[patch]"], "optional payload forbidden")
            line = line[1:]
            optional.add(line)
        path, _, digest = line.partition(" ")
        if not re.fullmatch("[0-9a-f]{64}", digest):
            path, digest = line, ""
        require(path not in section, "duplicate allowlist entry")
        section[path] = digest
    return sections["[payload]"], sections["[patch]"], optional


FILES, PATCH, OPTIONAL = policy()
PATCH_NAME = "source/vodka-brokestar.patch"
PROGRAMS = {
    "Brokestar Launcher.exe": b"Brokestar Launcher",
    "online/brokestar-agent.exe": b"brokestar-agent",
    "vodka/vodka.exe": b"Brokestar could not initialize multiplayer",
}
FOLDERS = {p.as_posix() for name in FILES for p in Path(name).parents}
# Match high-confidence credentials, not option or language names. Never
# print a matched value or an unreviewed name supplied by the file itself.
CREDENTIAL = re.compile(
    rb"(?:server[_-]?key|client[_-]?secret|bot[_-]?token|api[_-]?key|"
    rb"access[_-]?token|refresh[_-]?token|private[_-]?key)"
    rb"""["']?\s*[:=]\s*["']?[A-Za-z0-9/+=_.:~-]{8,}"""
)
PRIVATE = re.compile(
    rb"(?i)resources[/\\]drift[/\\]|brokestar-(?:official-server|master)|"
    rb"crates[/\\]brokestar-(?:mp|script|accounts)[/\\]src[/\\]|"
    rb"(?m:^[+ ]*(?:pub(?:\(crate\))?\s+)?(?:fn (?:udp_loop|accounts_loop)\(|"
    rb"(?:mod|use) (?:replication|combat_events|netveh)\b|"
    rb"(?:local )?function [A-Za-z0-9_.:]*drift\w*\())"
)


def check_content(name, data, binary=False):
    for marker in (b"bk1.", b"-----BEGIN ", b"ghp_", b"github_pat_", b"ghs_",
                   b"discord.com/api/webhooks/", b"api.telegram.org/bot"):
        require(marker not in data, f"credential marker in {name}")
    require(not CREDENTIAL.search(data.lower()), f"possible secret assignment in {name}")
    if not binary:
        require(not re.search(rb"""(?i)\bpassword["']?\s*[:=]\s*["'][^"'\n]{8,}["']""", data),
                f"possible embedded password in {name}")
        require(b"\0" not in data, f"unexpected binary content in {name}")
        data.decode("utf-8-sig")
        require(not PRIVATE.search(data), f"unexpected private implementation in {name}")


def check_patch(data):
    check_content(PATCH_NAME, data)
    seen = set()
    blocks = re.split(rb"(?m)^diff --git ", data)
    require(not blocks[0], "unexpected patch preamble")
    for block in blocks[1:]:
        header, _, body = block.partition(b"\n")
        left, _, right = header.partition(b" ")
        name = left[2:].decode("ascii")
        require(left == b"a/" + right[2:] and right.startswith(b"b/") and
                name in PATCH and name not in seen, "unreviewed or duplicate patch path")
        seen.add(name)
        new = body.startswith(b"new file mode 100644\n")
        if new:
            body = body.split(b"\n", 1)[1]
        index, _, body = body.partition(b"\n")
        require(re.fullmatch(rb"index [0-9a-f]+\.\.[0-9a-f]+" + (b"" if new else b" 100644"), index),
                f"unexpected patch file mode in {name}")
        if PATCH[name]:
            marker = b"GIT binary patch\n"
            require(body.startswith(marker) and sha256(body[len(marker):]).hexdigest() == PATCH[name],
                    f"unreviewed binary patch in {name}")
        else:
            old = b"/dev/null" if new else left
            require(body.startswith(b"--- " + old + b"\n+++ " + right + b"\n@@ "),
                    f"unexpected patch header in {name}")
    require(PATCH.keys() - OPTIONAL <= seen, "incomplete VODKA patch")
    # Also have Git parse the hunks, rejecting alternate paths and malformed sections.
    parsed = subprocess.run(["git", "apply", "--numstat", "-z", "-"], input=data,
                            capture_output=True, cwd=Path(__file__).resolve().parents[1])
    paths = [line.split(b"\t", 2)[-1].decode("ascii") for line in parsed.stdout.split(b"\0") if line]
    require(parsed.returncode == 0 and len(paths) == len(seen) and set(paths) == seen,
            "Git did not parse exactly the reviewed patch paths")


def stage_files(root):
    def visit(path):
        info = path.lstat()
        name = path.relative_to(root).as_posix()
        require(not stat.S_ISLNK(info.st_mode) and not
                getattr(info, "st_file_attributes", 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT,
                "linked staging path")
        if stat.S_ISDIR(info.st_mode):
            require(name in FOLDERS, "extra directory in stage")
            for child in path.iterdir():
                yield from visit(child)
        else:
            require(stat.S_ISREG(info.st_mode) and name in FILES, "unexpected file in stage")
            yield name, path

    return dict(visit(root))


def check_role(name, data):
    # Detect accidental mixed-feature builds even when files have been renamed.
    roles = {"vodka/vodka.exe": b"RUNTIME", "online/brokestar-agent.exe": b"AGENT"}
    if name not in roles:
        return
    require(set(re.findall(rb"BROKESTAR_ROLE_([A-Z]+)_1", data)) == {roles[name]},
            f"missing or incompatible client build role: {name}")
    normalized = data.lower().replace(b"\\", b"/")
    require(b"brokestar_edition_" not in normalized and b"brokestar-mp/src/server.rs" not in normalized
            and b"brokestar-mp/src/master.rs" not in normalized, f"server component in {name}")
    require(not re.search(rb"[a-z]:/(?:users/[^/]+/\.cargo/|brokestar/src/)", normalized),
            f"unmapped local build path in {name}")


def check_stage(root, isolated=False):
    paths = stage_files(root)
    require(paths.keys() == FILES.keys(), "missing required payload file")
    expected = {}
    for name, path in paths.items():
        data = path.read_bytes()
        require(data, f"empty file: {name}")
        digest = sha256(data).hexdigest()
        if FILES[name]:
            require(FILES[name] == digest, f"unreviewed dependency or asset in {name}")
        elif name == PATCH_NAME:
            check_patch(data)
        elif name.endswith(".exe"):
            require(data.startswith(b"MZ") and PROGRAMS[name] in data, f"unexpected program: {name}")
            if isolated:
                check_role(name, data)
            check_content(name, data, binary=True)
            check_content(name, data.replace(b"\0", b""), binary=True)
        else:
            check_content(name, data)
        expected[name] = (len(data), digest)
    return expected


def check_zip(path, expected):
    with zipfile.ZipFile(path) as archive:
        require(not archive.comment, "unexpected archive comment")
        entries = archive.infolist()
        require(len(entries) == len(expected) and
                {e.orig_filename for e in entries} == expected.keys(),
                "unexpected, missing or duplicate ZIP entry")
        # CreateFromDirectory produces a seekable, classic ZIP with ASCII paths,
        # no descriptors and no extra fields. Account for all bytes, not just
        # records listed in the central directory.
        offset = 0
        for entry in sorted(entries, key=lambda e: e.header_offset):
            name = entry.orig_filename
            require(entry.header_offset == offset and not entry.flag_bits & 8,
                    "unexpected data between ZIP entries")
            offset += 30 + len(name) + entry.compress_size
            size, digest = expected[name]
            require(entry.filename == name and not entry.comment and not entry.extra
                    and stat.S_IFMT(entry.external_attr >> 16) in (0, stat.S_IFREG)
                    and not entry.external_attr & (0x10 | stat.FILE_ATTRIBUTE_REPARSE_POINT)
                    and not entry.flag_bits & 1 and entry.file_size == size,
                    f"invalid ZIP entry: {name}")
            require(sha256(archive.read(entry)).hexdigest() == digest,
                    f"ZIP file differs from stage: {name}")
        require(offset == archive.start_dir and
                offset + sum(46 + len(e.filename) for e in entries) + 22 == path.stat().st_size,
                "unexpected data outside the ZIP payload")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("stage", type=Path)
    parser.add_argument("--zip", type=Path)
    parser.add_argument("--isolated", action="store_true", help="require current build roles (mandatory for new packages)")
    args = parser.parse_args()
    try:
        expected = check_stage(args.stage, args.isolated)
        if args.zip:
            check_zip(args.zip, expected)
        print(f"Verified {len(expected)} release files, VODKA patch" +
              (" and packaged ZIP." if args.zip else "."))
    except Rejected as exc:
        sys.exit(f"Release rejected: {exc}")
    except (OSError, UnicodeError, zipfile.BadZipFile, RuntimeError) as exc:
        sys.exit(f"Release rejected: cannot validate input ({type(exc).__name__})")


if __name__ == "__main__":
    main()
