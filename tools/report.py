#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""生成汉化覆盖率报告 COVERAGE.md。"""
import json
import re
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parent))
from loc import scan_literals

ROOT = Path(__file__).resolve().parent.parent
RAW, STR, PATCHED = ROOT / "raw", ROOT / "strings", ROOT / "patched"

dictionary = json.loads((ROOT / "dictionary.json").read_text(encoding="utf-8"))

rendered = {}
for p in sorted(STR.rglob("*.json")):
    try:
        data = json.loads(p.read_text(encoding="utf-8-sig"))
    except Exception:
        continue
    n = len(data.get("entries", []))
    if n:
        rendered[str(p.relative_to(STR))] = n

# 每个 patched 文件里含中文的字面量个数
patched_cjk = {}
cjk = re.compile(r"[\u4e00-\u9fff]")
for p in sorted(PATCHED.rglob("*.cs")):
    t = p.read_text(encoding="utf-8-sig")
    n = sum(1 for _, _, c, _ in scan_literals(t) if cjk.search(c))
    if n:
        patched_cjk[str(p.relative_to(PATCHED)).replace("\\", "/")] = n

leftover = {}
lp = ROOT / "leftover.json"
if lp.exists():
    leftover = json.loads(lp.read_text(encoding="utf-8"))

raw_files = len(list(RAW.rglob("*.cs")))
hit_files = sum(1 for v in patched_cjk.values() if v)

lines = [
    "# 汉化覆盖率",
    "",
    f"- 已抓取上游文件：**{raw_files}** 个 `.cs`",
    f"- 有译文的文件：**{len(rendered)}** 个（其中 {hit_files} 个文件已实际写入中文）",
    f"- 词条总数（去重后）：**{len(dictionary)}**",
    f"- 源码中被替换的字面量：**{sum(patched_cjk.values())}** 处中文字面量",
    "",
    "## 按目录统计",
    "",
    "| 目录 | 已汉化文件 | 中文字面量 | 剩余英文候选 |",
    "|---|---|---|---|",
]
buckets = {}
for rel, n in patched_cjk.items():
    key = "/".join(rel.split("/")[:3])
    b = buckets.setdefault(key, [0, 0, 0])
    b[0] += 1
    b[1] += n
for rel, items in leftover.items():
    key = "/".join(rel.split("/")[:3])
    b = buckets.setdefault(key, [0, 0, 0])
    b[2] += len(items)
for k in sorted(buckets):
    b = buckets[k]
    lines.append(f"| `{k}` | {b[0]} | {b[1]} | {b[2]} |")

lines += [
    "",
    "> “剩余英文候选”是审计脚本扫出的、仍是英文的字面量，其中大量是 **不该翻译** 的东西",
    "> （IPC 键、配置字段、路径、插件名、addon 名、调试日志、比较用字符串），需要人工甄别而非机械翻译。",
    "",
]
(ROOT / "COVERAGE.md").write_text("\n".join(lines), encoding="utf-8")
print("\n".join(lines[:16]))
print(f"... 已写入 {ROOT/'COVERAGE.md'}")
