#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""把 leftover.json 拆成"待甄别"任务单，供后续代理逐个处理。

用法：python tools/gen_leftover_groups.py [--per 45] [--files 4]

默认排除：Censor.cs（姓名词表）、DebugSection/（调试面板）、VentureOverrideTest.cs。
每个任务单最多 4 个文件、45 条字面量。
"""
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "tools" / "leftover"

EXCLUDE = ("Helpers/Censor.cs", "DebugSection/", "VentureOverrideTest.cs",
           "Helpers/Utils.cs")


def main():
    per = 45
    maxfiles = 4
    if "--per" in sys.argv:
        per = int(sys.argv[sys.argv.index("--per") + 1])
    if "--files" in sys.argv:
        maxfiles = int(sys.argv[sys.argv.index("--files") + 1])

    data = json.loads((ROOT / "leftover.json").read_text(encoding="utf-8"))
    OUT.mkdir(parents=True, exist_ok=True)
    for old in OUT.glob("*.txt"):
        old.unlink()

    tasks, cur, cur_n = [], [], 0
    for rel, items in sorted(data.items()):
        if any(x in rel for x in EXCLUDE):
            continue
        if not items:
            continue
        if cur and (cur_n + len(items) > per or len(cur) >= maxfiles):
            tasks.append(cur)
            cur, cur_n = [], 0
        cur.append((rel, items))
        cur_n += len(items)
    if cur:
        tasks.append(cur)

    for n, task in enumerate(tasks):
        body = []
        for rel, items in task:
            body.append(f"### 文件: {rel}")
            body.append(f"原始源码: F:/DSH 空间/AutoRetainer-zh/raw/{rel}")
            body.append(f"译文写到: F:/DSH 空间/AutoRetainer-zh/strings/_fill/{n:02d}_{Path(rel).stem}.json")
            body.append("仍是英文的字面量：")
            for it in items:
                body.append(f'- en: {json.dumps(it["en"], ensure_ascii=False)}')
                body.append(f'  调用: {it.get("callee")}  比较语境: {it.get("cmp")}')
            body.append("")
        (OUT / f"lo_{n:02d}.txt").write_text("\n".join(body), encoding="utf-8")

    total = sum(sum(len(i) for _, i in t) for t in tasks)
    print(f"生成 {len(tasks)} 份任务单，共 {total} 条待甄别 -> {OUT}")


if __name__ == "__main__":
    main()
