#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""结构校验：括号配平 + 每个文件的字符串字面量数量与上游原文一致。

tools/expected_deltas.json 里登记的差异（由人为补丁造成的字面量增减）视为预期。
用法：python tools/check.py
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from loc import PATCHED, RAW, brace_balance, scan_literals  # noqa: E402

# 这两个文件来自 overrides/，与 raw/ 天然不同
OVERRIDE = {"AutoRetainer/Lang.cs", "AutoRetainer/UI/EnumZh.cs"}


def main():
    deltas = {}
    dp = Path(__file__).resolve().parent / "expected_deltas.json"
    if dp.exists():
        deltas = json.loads(dp.read_text(encoding="utf-8"))

    bad = []
    for p in sorted(PATCHED.rglob("*.cs")):
        rel = str(p.relative_to(PATCHED)).replace("\\", "/")
        src = p.read_text(encoding="utf-8-sig")
        if brace_balance(src) != 0:
            bad.append(("brace", rel))
        rp = RAW / rel
        if rel in OVERRIDE or not rp.exists():
            continue
        delta = len(scan_literals(src)) - len(scan_literals(rp.read_text(encoding="utf-8-sig")))
        if delta != deltas.get(rel, 0):
            bad.append(("literals", rel, delta))

    print(f"结构校验：{len(list(PATCHED.rglob('*.cs')))} 个文件，异常 {len(bad)} 处")
    for b in bad:
        print("  ", b)
    return 0 if not bad else 1


if __name__ == "__main__":
    sys.exit(main())
