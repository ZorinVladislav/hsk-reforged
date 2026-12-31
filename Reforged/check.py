"""Read-only comparison of tracked branches with sources.yaml. Requires PyYAML."""
import urllib.request
import re
import subprocess
import sys
from pathlib import Path

import yaml


def check(source):
    if source["method"] in {"local", "manual"}:
        print(f"{source['path']}: {source['method']}")
        return
    repo, branch = source["repository"], source["branch"]
    if not re.fullmatch(r"[\w.-]+/[\w.-]+", repo):
        raise ValueError(f"Invalid GitHub repository: {repo}")
    if source["method"] == "release":
        prefix = f"https://github.com/{repo}/releases/tag/"
        with urllib.request.urlopen(f"https://github.com/{repo}/releases/latest", timeout=60) as response:
            url = response.geturl()
        if not url.startswith(prefix):
            raise ValueError(f"No latest release for {repo}")
        print(f"{repo} (release):", "unchanged" if url == prefix + source["tag"] else url)
        return
    ref = f"refs/heads/{branch}"
    subprocess.run(["git", "check-ref-format", ref], check=True)
    remote = f"https://github.com/{repo}.git"
    result = subprocess.check_output(
        ["git", "ls-remote", "--exit-code", "--heads", remote, ref],
        text=True, timeout=60, stdin=subprocess.DEVNULL,
    )
    head = next(line.split()[0] for line in result.splitlines() if line.endswith("\t" + ref))
    pinned = source["observed" if source["method"] == "watch" else "commit"]
    status = "unchanged" if pinned == head else f"https://github.com/{repo}/compare/{pinned}...{head}"
    print(f"{repo} ({branch}, {source['method']}): {status}", flush=True)


if __name__ == "__main__":
    sources = yaml.safe_load((Path(__file__).resolve().parents[1] / "sources.yaml").read_text(encoding="utf-8"))
    failed = False
    for item in [sources["base"], *sources["mods"]]:
        try:
            check(item)
        except (OSError, ValueError, KeyError, StopIteration, subprocess.SubprocessError) as error:
            print(f"{item.get('repository', item.get('path'))}: check failed: {error}", file=sys.stderr)
            failed = True
    sys.exit(int(failed))
