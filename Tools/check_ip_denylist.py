#!/usr/bin/env python3
"""Fail if denylisted cricket IP strings appear in identity data or other text."""

from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

TEXT_SUFFIXES = {
    ".json",
    ".md",
    ".txt",
    ".csv",
    ".yml",
    ".yaml",
    ".xml",
    ".cs",
    ".shader",
    ".uss",
    ".uxml",
    ".html",
    ".htm",
    ".asmdef",
    ".inputactions",
    ".gitignore",
    ".gitattributes",
    ".py",
}

SKIP_DIR_NAMES = {
    ".git",
    "Library",
    "Temp",
    "Logs",
    "Obj",
    "obj",
    "Build",
    "Builds",
    "UserSettings",
    "__pycache__",
    ".vs",
    ".idea",
}

DENYLIST_CATEGORIES = (
    "boards",
    "leagues",
    "franchises",
    "stadiums",
    "players",
    "nationalSides",
    "sponsors",
)


def repo_root_from_script() -> Path:
    return Path(__file__).resolve().parent.parent


def load_terms(denylist_path: Path) -> list[str]:
    data = json.loads(denylist_path.read_text(encoding="utf-8"))
    terms: list[str] = []
    seen: set[str] = set()
    for category in DENYLIST_CATEGORIES:
        for raw in data.get(category, []):
            term = str(raw).strip()
            if not term:
                continue
            key = term.casefold()
            if key in seen:
                continue
            seen.add(key)
            terms.append(term)
    terms.sort(key=lambda value: len(value), reverse=True)
    return terms


def compile_patterns(terms: list[str]) -> list[tuple[str, re.Pattern[str]]]:
    compiled: list[tuple[str, re.Pattern[str]]] = []
    for term in terms:
        escaped = re.escape(term)
        escaped = escaped.replace(r"\ ", r"\s+")
        pattern = re.compile(rf"(?<!\w){escaped}(?!\w)", re.IGNORECASE)
        compiled.append((term, pattern))
    return compiled


def is_text_file(path: Path) -> bool:
    if path.name in {".gitignore", ".gitattributes"}:
        return True
    return path.suffix.lower() in TEXT_SUFFIXES


def should_skip_dir(path: Path) -> bool:
    return path.name in SKIP_DIR_NAMES


def iter_scan_files(root: Path, identity_only: bool, denylist_path: Path) -> list[Path]:
    if identity_only:
        start = root / "Assets" / "Content" / "Identities"
        if not start.is_dir():
            raise FileNotFoundError(f"Identity catalog not found: {start}")
        candidates = [p for p in start.rglob("*") if p.is_file()]
    else:
        candidates = [p for p in root.rglob("*") if p.is_file()]

    files: list[Path] = []
    denylist_resolved = denylist_path.resolve()
    for path in candidates:
        if any(should_skip_dir(parent) for parent in path.parents):
            continue
        if path.resolve() == denylist_resolved:
            continue
        if not is_text_file(path):
            continue
        files.append(path)
    files.sort()
    return files


def scan_file(path: Path, patterns: list[tuple[str, re.Pattern[str]]]) -> list[tuple[int, str, str]]:
    hits: list[tuple[int, str, str]] = []
    try:
        text = path.read_text(encoding="utf-8")
    except UnicodeDecodeError:
        return hits
    for line_number, line in enumerate(text.splitlines(), start=1):
        for term, pattern in patterns:
            if pattern.search(line):
                hits.append((line_number, term, line.strip()))
    return hits


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Fail if denylisted cricket IP strings appear in repo text."
    )
    parser.add_argument(
        "--root",
        type=Path,
        default=repo_root_from_script(),
        help="Repository root to scan (default: parent of Tools/).",
    )
    parser.add_argument(
        "--denylist",
        type=Path,
        default=None,
        help="Path to ip-denylist.json (default: Tools/ip-denylist.json under root).",
    )
    parser.add_argument(
        "--identity-only",
        action="store_true",
        help="Scan Assets/Content/Identities/ only.",
    )
    return parser.parse_args()


def main() -> int:
    args = parse_args()
    root = args.root.resolve()
    denylist_path = (
        args.denylist.resolve()
        if args.denylist
        else (root / "Tools" / "ip-denylist.json")
    )
    if not denylist_path.is_file():
        print(f"Denylist not found: {denylist_path}", file=sys.stderr)
        return 2

    terms = load_terms(denylist_path)
    if not terms:
        print(f"Denylist is empty: {denylist_path}", file=sys.stderr)
        return 2

    patterns = compile_patterns(terms)
    try:
        files = iter_scan_files(root, args.identity_only, denylist_path)
    except FileNotFoundError as error:
        print(str(error), file=sys.stderr)
        return 2

    hit_count = 0
    for path in files:
        relative = path.relative_to(root).as_posix()
        for line_number, term, line in scan_file(path, patterns):
            hit_count += 1
            print(f"{relative}:{line_number}: denylisted term '{term}'")
            print(f"  {line}")

    scanned = "identity catalog" if args.identity_only else "repository text"
    if hit_count:
        print(f"FAIL: {hit_count} denylist hit(s) in {scanned} ({len(files)} files scanned).")
        return 1

    print(f"PASS: no denylist hits in {scanned} ({len(files)} files scanned, {len(terms)} terms).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
