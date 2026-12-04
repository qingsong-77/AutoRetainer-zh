#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
AutoRetainer 汉化工具链。

子命令：
  merge    合并 strings/**/*.json 为一张总词典，并报告同一英文串的不同译法
  apply    把总词典确定性地替换进 raw/**/*.cs，输出到 patched/
  verify   校验 raw/ 与 GitHub 原始字节数一致、patched/ 括号平衡
  status   显示进度（哪些文件已抓取/已翻译/已打补丁）

设计原则：只做"整串相等"替换，绝不改动部分匹配，避免破坏 ImGui ID、
资源路径、配置键等。替换在字符串字面量内部进行，不碰注释。
"""
import json
import os
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
RAW = ROOT / "raw"
STRINGS = ROOT / "strings"
PATCHED = ROOT / "patched"
DICT_FILE = ROOT / "dictionary.json"
MANIFEST = ROOT / "tools" / "manifest.csv"


# ---------------------------------------------------------------- 词法扫描
def scan_literals(src):
    """返回 [(start, end, content, kind)]，content 为引号之间的原始文本（未反转义）。

    kind: 'normal' | 'verbatim' | 'interp' | 'interp_verbatim'
    """
    out = []
    i = 0
    n = len(src)
    while i < n:
        c = src[i]
        if c == "/" and i + 1 < n and src[i + 1] == "/":
            j = src.find("\n", i)
            i = n if j < 0 else j + 1
            continue
        if c == "/" and i + 1 < n and src[i + 1] == "*":
            j = src.find("*/", i + 2)
            i = n if j < 0 else j + 2
            continue
        if c == "'":
            # 字符字面量
            j = i + 1
            while j < n:
                if src[j] == "\\":
                    j += 2
                    continue
                if src[j] == "'":
                    break
                j += 1
            i = j + 1
            continue
        # 字符串前缀
        if c == '"' or c == "@" or c == "$":
            start = i
            interp = False
            verbatim = False
            ok = False
            while i < n and src[i] in "@$":
                if src[i] == "$":
                    interp = True
                else:
                    verbatim = True
                i += 1
            if i < n and src[i] == '"':
                ok = True
            if not ok:
                i = start + 1
                continue
            # 跳过开头引号（支持三引号 raw string：整体跳过不处理）
            if src.startswith('"""', i):
                j = src.find('"""', i + 3)
                i = n if j < 0 else j + 3
                continue
            i += 1  # 进入内容
            cstart = i
            while i < n:
                if verbatim:
                    if src[i] == '"':
                        if i + 1 < n and src[i + 1] == '"':
                            i += 2
                            continue
                        break
                    i += 1
                else:
                    if src[i] == "\\":
                        i += 2
                        continue
                    if src[i] == '"':
                        break
                    i += 1
            cend = i
            if i < n:
                i += 1  # 结束引号
            kind = "normal"
            if interp and verbatim:
                kind = "interp_verbatim"
            elif interp:
                kind = "interp"
            elif verbatim:
                kind = "verbatim"
            out.append((start, i, src[cstart:cend], kind))
            continue
        i += 1
    return out


def escape_like(text, kind):
    """把译文按字面量种类转义。

    普通/插值字符串里不能出现真实换行与未转义引号，否则会破坏 C# 语法。
    """
    if kind in ("verbatim", "interp_verbatim"):
        return text.replace('"', '""')
    text = text.replace("\\", "\\\\").replace('"', '\\"')
    text = text.replace("\r\n", "\\n").replace("\n", "\\n").replace("\r", "\\n")
    text = text.replace("\t", "\\t")
    return text


def rewrite(src, mapping):
    lits = scan_literals(src)
    pieces = []
    last = 0
    hits = 0
    for start, end, content, kind in lits:
        target = mapping.get(content)
        if target is None or target == content:
            continue
        pieces.append(src[last:start])
        # 保留原有的前缀（$ / @）
        prefix_end = start
        while prefix_end < end and src[prefix_end] != '"':
            prefix_end += 1
        prefix = src[start:prefix_end]
        pieces.append(prefix + '"' + escape_like(target, kind) + '"')
        last = end
        hits += 1
    pieces.append(src[last:])
    return "".join(pieces), hits


def brace_balance(src):
    lits = scan_literals(src)
    spans = [(s, e) for s, e, _, _ in lits]
    depth = 0
    i = 0
    n = len(src)
    spans_i = 0
    while i < n:
        if spans_i < len(spans) and i == spans[spans_i][0]:
            i = spans[spans_i][1]
            spans_i += 1
            continue
        c = src[i]
        if c == "/" and i + 1 < n and src[i + 1] == "/":
            j = src.find("\n", i)
            i = n if j < 0 else j + 1
            continue
        if c == "/" and i + 1 < n and src[i + 1] == "*":
            j = src.find("*/", i + 2)
            i = n if j < 0 else j + 2
            continue
        if c == "{":
            depth += 1
        elif c == "}":
            depth -= 1
        i += 1
    return depth


# ---------------------------------------------------------------- 调用点判定
# 只有这些"UI 展示类"函数的字符串参数才允许替换；其余一律跳过并上报，
# 避免把用于比较 / 命令 / IPC / 路径 / 配置键的字面量翻坏。
ALLOW_CALLEES = {
    "Widget", "Section", "Header", "CollapsingHeader", "Text",
    "TextV", "TextWrapped", "TextWrappedV", "TextColored", "TextDisabled",
    "TextWrap", "TextTooltip", "Checkbox", "Button", "SmallButton",
    "IconButton", "IconButtonWithText", "RadioButton", "Selectable",
    "MenuItem", "BeginCombo", "SetTooltip", "Tooltip", "HelpMarker",
    "InputText", "InputTextWithHint", "InputInt", "InputFloat",
    "SliderInt", "SliderFloat", "SliderIntAsFloat", "DragInt", "DragFloat",
    "CollectionCheckbox", "CollectionButton", "ToggleButton",
    "Success", "Info", "Error", "Warning", "Debug",
    "PrintChat", "ChatMessage", "Chat", "PrintMessage", "Echo",
    "Begin", "BeginChild", "BeginTable", "TableSetupColumn", "TabItem",
    "ProgressBar", "ImageButton", "TreeNode",
    "CheckExpertSetting", "HoveredAndClicked", "ButtonCtrl",
    "TreeNodeCollapsingHeader", "EnumComboFullWidth", "EnumCombo",
    "FilteringInputInt", "FilteringCheckbox", "RadioButtonBool",
    "TextCentered", "TextCopy", "InputUint", "SelectFile",
    "<arrow>", "base", "new", "Add", "Information",
    "DrawLifestreamWarning", "Success", "Warning", "AddUiForeground", "AddUiGlow", "AddText", "Append", "EnumCombo", "EnumComboFullWidth", "Combo",
}


def callee_of(src, lit_start):
    """取字面量所在"最近一次调用"的函数名（取最后一段）。

    需要跳过 lambda 体（{...}）和嵌套括号，因此同时跟踪 ()/[] 与 {} 的
    未闭合数量；跨出语句块或遇到顶层分号即判定为"无调用点"。
    """
    i = lit_start - 1
    par = 0      # 已经反向经过、尚未配对的 ) 或 ]
    brace = 0    # 已经反向经过、尚未配对的 }
    while i >= 0:
        c = src[i]
        if c in ")]":
            par += 1
        elif c == "}":
            brace += 1
        elif c in "([":
            if par > 0:
                par -= 1
            elif c == "(" and brace == 0:
                j = i - 1
                while j >= 0 and src[j] in " \t\r\n":
                    j -= 1
                end = j + 1
                while j >= 0 and (src[j].isalnum() or src[j] in "_."):
                    j -= 1
                name = src[j + 1:end]
                return name.rsplit(".", 1)[-1].rsplit("?", 1)[-1]
            else:
                return None
        elif c == "{":
            if brace == 0:
                return None
            brace -= 1
        elif c == ">" and brace == 0 and par == 0 and i > 0 and src[i - 1] == "=":
            return "<arrow>"
        elif c == ";" and brace == 0 and par == 0:
            return None
        i -= 1
    return None


def comparison_context(src, lit_start):
    """字面量是否出现在"比较/分支"语境里（== / != / case / Equals / Contains / StartsWith）。

    这类字符串用于判定逻辑，绝不能翻译，例如 `if(line == "Character")`。
    """
    i = lit_start - 1
    window = src[max(0, i - 200):i]
    for stop in (";", "{", "}", "\n"):
        cut = window.rfind(stop)
        if cut > 0:
            window = window[cut:]
    for token in ("==", "!=", "case ", ".Equals(", ".Contains(", ".StartsWith(",
                  ".EndsWith(", "switch", "nameof("):
        if token in window:
            return True
    return False


def apply_line_patches(path=None, label="整行补丁"):
    """应用补丁文件里的子串替换（用于含嵌套引号、或需要改调用点的场合）。

    格式：{"patches":[{"file":"<相对路径>","old":"<原文>","new":"<新文>","count":<期望出现次数，默认 1>}]}
    命中次数不符就跳过并报错，绝不静默改坏。
    """
    lp = Path(path) if path else (ROOT / "tools" / "line_patches.json")
    if not lp.exists():
        return
    patches = json.loads(lp.read_text(encoding="utf-8")).get("patches", [])
    ok = bad = 0
    for item in patches:
        target = PATCHED / item["file"]
        if not target.exists():
            print(f"[{label}] 目标不存在: {item['file']}")
            bad += 1
            continue
        text = target.read_text(encoding="utf-8")
        n = text.count(item["old"])
        want = item.get("count", 1)
        if n != want:
            print(f"[{label}] {item['file']}: old 命中 {n} 次（应为 {want}），跳过")
            bad += 1
            continue
        target.write_text(text.replace(item["old"], item["new"]), encoding="utf-8")
        ok += n
    print(f"{label}：成功 {ok} 处，跳过 {bad} 条")


def audit(min_words=2):
    """扫描 patched/，列出仍是英文的候选玩家可见字面量（用于补齐"全量"）。"""
    import re as _re
    cjk = _re.compile(r"[\u4e00-\u9fff]")
    word = _re.compile(r"[A-Za-z]{3,}")
    out = {}
    for src_path in sorted(PATCHED.rglob("*.cs")):
        rel = str(src_path.relative_to(PATCHED)).replace("\\", "/")
        src = src_path.read_text(encoding="utf-8-sig")
        for start, end, content, kind in scan_literals(src):
            if cjk.search(content):
                continue
            if content.startswith("##") or content.startswith("#"):
                continue
            if "/" in content or "\\" in content or "://" in content:
                if not content.startswith("\\n"):
                    continue
            letters = word.findall(content)
            if len(letters) < min_words:
                continue
            if content.strip() in ("true", "false", "null"):
                continue
            callee = callee_of(src, start)
            out.setdefault(rel, []).append({"en": content, "callee": callee,
                                            "cmp": comparison_context(src, start)})
    (ROOT / "leftover.json").write_text(
        json.dumps(out, ensure_ascii=False, indent=1), encoding="utf-8")
    total = sum(len(v) for v in out.values())
    print(f"仍为英文的候选串：{total} 条，涉及 {len(out)} 个文件 -> leftover.json")
    return out


# ---------------------------------------------------------------- 子命令
def iter_jsons():
    if not STRINGS.exists():
        return
    for p in sorted(STRINGS.rglob("*.json")):
        yield p


def merge():
    mapping, conflicts, files = {}, [], []
    for p in iter_jsons():
        try:
            data = json.loads(p.read_text(encoding="utf-8-sig"))
        except Exception as exc:
            print(f"[ERR] {p}: {exc}")
            continue
        files.append(p)
        for e in data.get("entries", []):
            en, zh = e.get("en"), e.get("zh")
            if not en or not zh:
                continue
            if en in mapping and mapping[en] != zh:
                conflicts.append((en, mapping[en], zh, str(p.relative_to(ROOT))))
                continue
            mapping[en] = zh
    DICT_FILE.write_text(
        json.dumps(mapping, ensure_ascii=False, indent=1, sort_keys=True),
        encoding="utf-8",
    )
    print(f"合并 {len(files)} 个 json，得到 {len(mapping)} 条词条 -> {DICT_FILE}")
    if conflicts:
        print(f"发现 {len(conflicts)} 处同一英文串的不同译法（已保留先出现的）：")
        for en, a, b, f in conflicts[:40]:
            print(f"  - {en!r}: {a!r} vs {b!r}  ({f})")
    return mapping


def apply(strict=True, dump_skipped=True):
    """把词典应用到 raw/ 下的源码，输出到 patched/。

    strict=True 时仅替换 UI 展示类调用点上的字面量，其余记为"跳过"，
    这样游戏文本比较 / IPC 名称 / 路径 / 配置键不会被误翻。
    """
    if not DICT_FILE.exists():
        print("先运行 merge")
        return 1
    mapping = json.loads(DICT_FILE.read_text(encoding="utf-8"))
    force = set()
    fpath = ROOT / "tools" / "force_allow.json"
    if fpath.exists():
        for name, en in json.loads(fpath.read_text(encoding="utf-8")).get("allow", []):
            force.add((name, en))
    total = changed = 0
    skipped = {}
    patch_ok, patch_bad = [], []

    def _load(p):
        if not Path(p).exists():
            return []
        return json.loads(Path(p).read_text(encoding="utf-8")).get("patches", [])

    LINE_PATCHES = _load(ROOT / "tools" / "line_patches.json")
    COMBO_PATCHES = _load(ROOT / "tools" / "combo_patches.json")
    for src_path in sorted(RAW.rglob("*.cs")):
        rel = src_path.relative_to(RAW)
        src = src_path.read_text(encoding="utf-8-sig")
        # 调用点补丁在"翻译之前"作用于原文，因此补丁里的 old 必须与上游原文一致；
        # 补丁改动只是换被调函数名，字符串字面量随后照常翻译。
        for patches in (LINE_PATCHES, COMBO_PATCHES):
            for item in patches:
                if item["file"] != str(rel).replace("\\", "/"):
                    continue
                n = src.count(item["old"])
                want = item.get("count", 1)
                if n != want:
                    print(f"[PATCH] {item['file']}: old 命中 {n} 次（应为 {want}），跳过")
                    patch_bad.append(item["file"])
                    continue
                src = src.replace(item["old"], item["new"])
                patch_ok.append(item["file"])
        pieces, last, hits = [], 0, 0
        for start, end, content, kind in scan_literals(src):
            target = mapping.get(content)
            if target is None or target == content:
                continue
            if strict and (src_path.name, content) not in force:
                callee = callee_of(src, start)
                if callee not in ALLOW_CALLEES:
                    if callee is not None or comparison_context(src, start):
                        skipped.setdefault(callee or "<other>", []).append((str(rel), content))
                        continue
            prefix_end = start
            while prefix_end < end and src[prefix_end] != '"':
                prefix_end += 1
            pieces.append(src[last:start])
            pieces.append(src[start:prefix_end] + '"' + escape_like(target, kind) + '"')
            last = end
            hits += 1
        pieces.append(src[last:])
        new = "".join(pieces)
        # 词法完整性：替换前后字面量数量必须一致，否则说明有译文破坏了字符串边界
        if len(scan_literals(new)) != len(scan_literals(src)):
            print(f"[ERR] 字面量数量变化，拒绝写入: {rel}")
            continue
        out = PATCHED / rel
        out.parent.mkdir(parents=True, exist_ok=True)
        out.write_text(new, encoding="utf-8")
        total += hits
        if hits:
            changed += 1
        bal = brace_balance(new)
        if bal != 0:
            print(f"[WARN] 括号不平衡 depth={bal}: {rel}")

    print(f"调用点补丁：成功 {len(patch_ok)} 处，跳过 {len(patch_bad)} 处")
    # 把手工覆盖文件（Lang.cs / AutoRetainer.json / EnumZh.cs 等）并入 patched/，
    # 使 patched/ 成为可直接覆盖到上游仓库的完整产物。
    ov = ROOT / "overrides"
    if ov.exists():
        n = 0
        for f in ov.rglob("*"):
            if not f.is_file():
                continue
            rel = f.relative_to(ov)
            dst = PATCHED / rel
            dst.parent.mkdir(parents=True, exist_ok=True)
            dst.write_bytes(f.read_bytes())
            n += 1
        print(f"并入 overrides {n} 个文件")
    print(f"替换 {total} 处字面量，涉及 {changed} 个文件 -> {PATCHED}")
    if skipped:
        n = sum(len(v) for v in skipped.values())
        print(f"跳过 {n} 处（不在白名单调用点上）")
        for callee, items in sorted(skipped.items(), key=lambda kv: -len(kv[1])):
            print(f"  {callee}: {len(items)} 例，如 {items[0][1]!r} @ {items[0][0]}")
        if dump_skipped:
            (ROOT / "skipped.json").write_text(
                json.dumps({k: v for k, v in skipped.items()}, ensure_ascii=False, indent=1),
                encoding="utf-8")
            print("明细 -> skipped.json")
    return 0


def verify():
    """按 manifest.json 校验 raw/ 抓取是否与上游一致（容忍 BOM 3 字节差异）。"""
    man = {}
    mpath = ROOT / "tools" / "manifest.json"
    if mpath.exists():
        man = json.loads(mpath.read_text(encoding="utf-8"))
    problems = ok = 0
    for src_path in sorted(RAW.rglob("*")):
        if not src_path.is_file():
            continue
        rel = str(src_path.relative_to(RAW)).replace("\\", "/")
        exp = man.get(rel)
        if exp is None:
            continue
        got = src_path.stat().st_size
        if abs(got - exp["size"]) <= 3:
            ok += 1
            continue
        print(f"[SIZE] {rel}: 本地 {got} != 上游 {exp['size']}")
        problems += 1
    print(f"字节校验：{ok} 个一致，{problems} 个异常")
    return 0


def status():
    raws = {str(p.relative_to(RAW)).replace("\\", "/") for p in RAW.rglob("*.cs")}
    jsons = {
        str(p.relative_to(STRINGS)).replace("\\", "/")[:-5] + ".cs"
        for p in iter_jsons()
    }
    print(f"已抓取 {len(raws)} 个 .cs，已翻译 {len(jsons)} 个")
    print("缺翻译：", len(raws - jsons))
    for p in sorted(raws - jsons)[:30]:
        print("  ", p)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else "status"
    if cmd == "merge":
        merge()
    elif cmd == "apply":
        sys.exit(apply())
    elif cmd == "verify":
        sys.exit(verify())
    else:
        status()
