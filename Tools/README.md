# Tools

## IP denylist check

```bash
python3 Tools/check_ip_denylist.py
```

`ip-denylist.json` lists real cricket boards, leagues, franchises, stadiums, well-known player names, national sides, and kit sponsors. The checker scans identity JSON and other text content in the repository. It skips the denylist file itself, Git metadata, and generated Unity folders.

Exit code `0` means no denylisted string was found. Any hit prints the file, line, and term, then exits `1`.

Optional flags:

```bash
python3 Tools/check_ip_denylist.py --root /path/to/repo
python3 Tools/check_ip_denylist.py --identity-only
```

`--identity-only` scans `Assets/Content/Identities/` only. The default scan covers the rest of the repo text as well, so a README or later UI string cannot slip a real mark through.
