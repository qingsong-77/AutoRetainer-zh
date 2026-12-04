#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""扫描 raw/ 里形如 ImGuiEx.EnumCombo("##id", ref x) 的两参调用，
生成 tools/combo_patches.json，把它们改写成 EnumZh.Combo(...)（带中文名映射）。

只处理"恰好两个参数且第二个是 ref 表达式"的调用；带 filter/valuesList/nullName
的调用保持原样（那些已经显式传了名字字典，或需要人工判断）。
"""
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
RAW = ROOT / "raw"
OUT = ROOT / "tools" / "combo_patches.json"
NEEDLE = "ImGuiEx.EnumCombo("


def split_args(text, start):
    """text[start] == '('；返回 (args, end_index_after_paren)。"""
    depth = 0
    args = []
    cur = []
    i = start
    in_str = False
    verbatim = False
    while i < len(text):
        c = text[i]
        if in_str:
            if verbatim:
                if c == '"' and i + 1 < len(text) and text[i + 1] == '"':
                    cur.append('""')
                    i += 2
                    continue
                if c == '"':
                    in_str = False
            else:
                if c == "\\":
                    cur.append(text[i:i + 2])
                    i += 2
                    continue
                if c == '"':
                    in_str = False
            cur.append(c)
            i += 1
            continue
        if c == '"':
            in_str = True
            k = i - 1
            while k >= 0 and text[k] in "@$":
                verbatim = text[k] == "@"
                k -= 1
            cur.append(c)
            i += 1
            continue
        if c == "(":
            depth += 1
            if depth > 1:
                cur.append(c)
        elif c == ")":
            depth -= 1
            if depth == 0:
                args.append("".join(cur))
                return args, i + 1
            cur.append(c)
        elif c == "," and depth == 1:
            args.append("".join(cur))
            cur = []
        else:
            cur.append(c)
        i += 1
    return None, len(text)


def main():
    patches = []
    for src in sorted(RAW.rglob("*.cs")):
        text = src.read_text(encoding="utf-8-sig")
        rel = str(src.relative_to(RAW)).replace("\\", "/")
        idx = 0
        while True:
            j = text.find(NEEDLE, idx)
            if j < 0:
                break
            args, end = split_args(text, j + len(NEEDLE) - 1)
            idx = end
            if not args or len(args) < 2:
                continue
            # 只处理两种形态：
            #   1) (name, ref x)
            #   2) (name, ref x, nullName: "...")
            if len(args) == 3:
                if not args[2].strip().startswith("nullName:"):
                    continue
            elif len(args) != 2:
                continue
            if not args[1].strip().startswith("ref "):
                continue
            old = text[j:end]
            new = "EnumZh.Combo" + old[len(NEEDLE) - 1:]
            patches.append({"file": rel, "old": old, "new": new})
    OUT.write_text(json.dumps({"note": "ImGuiEx.EnumCombo 两参调用 -> EnumZh.Combo",
                               "patches": patches}, ensure_ascii=False, indent=1),
                   encoding="utf-8")
    files = len({p["file"] for p in patches})
    print(f"生成 {len(patches)} 条 combo 补丁，涉及 {files} 个文件 -> {OUT}")


if __name__ == "__main__":
    main()
