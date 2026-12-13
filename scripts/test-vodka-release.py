"""Run with: python -I -B scripts/test-vodka-release.py STAGE [--zip RELEASE.zip]."""
from hashlib import sha256
from pathlib import Path
import argparse
import runpy
import tempfile
import warnings
import zipfile


audit = runpy.run_path(str(Path(__file__).with_name("check-vodka-release.py")))


def rejected(case, func, *args):
    try:
        audit[func](*args)
    except audit["Rejected"]:
        print("Rejected:", case)
    else:
        raise AssertionError(f"release checker accepted: {case}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("stage", type=Path)
    parser.add_argument("--zip", type=Path)
    args = parser.parse_args()
    expected = audit["check_stage"](args.stage)
    if args.zip:
        audit["check_zip"](args.zip, expected)
    print(f"Verified {len(expected)} approved files and patch")

    agent = "online/brokestar-agent.exe"
    audit["check_role"](agent, b"BROKESTAR_ROLE_AGENT_1")
    rejected("combined build", "check_role", agent, b"BROKESTAR_ROLE_MIXED_1")
    rejected("renamed program", "check_role", agent, b"BROKESTAR_ROLE_RUNTIME_1")
    rejected("old unmarked agent", "check_role", agent, b"MZ")
    rejected("server implementation", "check_role", agent, b"BROKESTAR_ROLE_AGENT_1 brokestar-mp/src/master.rs")
    patch = (args.stage / audit["PATCH_NAME"]).read_bytes()
    for path in (b"client/mp/health.rs", b"crates/brokestar-mp/src/lib.rs", b"resources/drift/server/main.lua",
                 b"apps/brokestar-master/src/main.rs", b"crates/larp-brokestar/src/new.rs"):
        rejected("extra patch file", "check_patch", patch + b"diff --git a/" + path + b" b/" + path + b"\n")
    rejected("divergent target", "check_patch", patch.replace(b"+++ b/Cargo.lock", b"+++ b/leak.rs"))
    rejected("altered binary section", "check_patch", patch.replace(b"literal ", b"literal 9", 1))
    rejected("truncated changes", "check_patch", patch[:patch.rfind(b"diff --git ")])
    rejected("credential in patch", "check_patch", patch.replace(b"@@ ", b"@@ client_secret = test_only_fake ", 1))
    rejected("server key in web content", "check_content", "library/library.js", b"server_key = test_only_fake")
    rejected("private key in executable", "check_content", "vodka/vodka.exe",
             b"MZ" + b"-----BEGIN PRIVATE KEY-----", True)

    with tempfile.TemporaryDirectory(prefix="vodka-check-") as work:
        root = Path(work)
        for path in ("library/.env", "vodka/private.pdb", "online/account.json", "library/server.lua"):
            extra = root / path
            extra.parent.mkdir(exist_ok=True)
            extra.write_bytes(b"test")
            rejected(path, "stage_files", root)
            extra.unlink()
        item = "library/index.html"
        tiny = {item: (2, sha256(b"ok").hexdigest())}
        archive = root / "test.zip"
        for case, entries in (("substitution", [(item, b"no")]),
                              ("duplicate entry", [(item, b"ok"), (item, b"ok")]),
                              ("traversal", [("../" + item, b"ok")]),
                              ("case alias", [(item.upper(), b"ok")])):
            with warnings.catch_warnings(), zipfile.ZipFile(archive, "w") as z:
                warnings.simplefilter("ignore", UserWarning)
                for name, data in entries:
                    z.writestr(name, data)
            rejected(case, "check_zip", archive, tiny)
        with zipfile.ZipFile(archive, "w") as z:
            z.writestr(item, b"ok")
        audit["check_zip"](archive, tiny)
        with archive.open("ab") as out:
            out.write(b"unexpected confidential data")
        rejected("trailing data", "check_zip", archive, tiny)


if __name__ == "__main__":
    main()
