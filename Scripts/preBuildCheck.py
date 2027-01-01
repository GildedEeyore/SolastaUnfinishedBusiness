#!/usr/bin/env python3
#
# Static checks to run before every build. It needs no game files and takes a few seconds:
#
#   python3 Scripts/preBuildCheck.py            # fails (exit 1) on ERROR findings
#   python3 Scripts/preBuildCheck.py --warnings # also lists WARN findings
#   python3 Scripts/preBuildCheck.py --all      # localization check on every file, not just changed ones
#
# What it checks
#   1. Duplicate definition names. Two builders of the same kind creating the same name throw
#      "already registered" at load. Also flags Create(...) names built from constants only inside a
#      loop or lambda, and helpers that build a fixed name from a parameter (without first looking the
#      definition up) when they are called inside a loop with a loop-invariant argument or twice with
#      the same argument.
#   2. Lookups of base-game definitions that may not exist and have no fallback: GetDefinition<T>("...")
#      (not TryGetDefinition) on DLC content.
#   3. Names used in lookups that are not real: GetDefinition/TryGetDefinition literals, and the spell
#      name lists (Spells2024, Spells2014, PsionClass.ModSpellNames, ModUi.TabletopDefinitionNames), must
#      match a vanilla definition (from Api/DatabaseHelper.cs) or one the mod creates. A non-Try lookup
#      of a name the mod creates is order dependent and is reported as a warning.
#   4. Definitions given SetGuiPresentation(Category.X) that miss a Title or Description key in the English
#      translations, and translation lines that can't be parsed.
#
# Findings that already existed when this script was added are listed in Scripts/preBuildCheck-baseline.txt
# and don't fail the run. A new finding fails it, so fix it (or, if it is really intended, add its line).
#

import os
import re
import subprocess
import sys
from collections import defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "SolastaUnfinishedBusiness")
TRANS = os.path.join(SRC, "Translations", "en")
BASELINE = os.path.join(ROOT, "Scripts", "preBuildCheck-baseline.txt")

errors, warnings = [], []


def err(kind, where, msg):
    errors.append(f"[{kind}] {where}: {msg}")


def warn(kind, where, msg):
    warnings.append(f"[{kind}] {where}: {msg}")


# ---------------------------------------------------------------------------------------------
# source loading
# ---------------------------------------------------------------------------------------------

def strip_comments(s):
    """Blank out comments (keeping offsets) while leaving string literals alone."""
    out, i, n = [], 0, len(s)
    while i < n:
        c = s[i]
        if c == '"' or (c in "$@" and s[i:i + 2] in ('$"', '@"', '$@', '@$')):
            j = i
            while s[j] in "$@":
                j += 1
            verbatim = "@" in s[i:j]
            j += 1
            while j < n:
                if verbatim:
                    if s[j] == '"':
                        if s[j + 1:j + 2] == '"':
                            j += 2
                            continue
                        break
                elif s[j] == "\\":
                    j += 2
                    continue
                elif s[j] == '"':
                    break
                j += 1
            out.append(s[i:j + 1])
            i = j + 1
        elif c == "'" and i + 2 < n:
            j = i + 1
            if s[j] == "\\":
                j += 1
            j += 2 if s[j + 1] == "'" else 1
            out.append(s[i:j])
            i = j
        elif s[i:i + 2] == "//":
            j = s.find("\n", i)
            j = n if j < 0 else j
            out.append(" " * (j - i))
            i = j
        elif s[i:i + 2] == "/*":
            j = s.find("*/", i)
            j = n if j < 0 else j + 2
            out.append(re.sub(r"[^\n]", " ", s[i:j]))
            i = j
        else:
            out.append(c)
            i += 1
    return "".join(out)


def match_close(s, i, open_c, close_c):
    """index of the bracket closing the one at s[i] (string aware), or -1"""
    depth, n = 0, len(s)
    while i < n:
        c = s[i]
        if c == '"':
            i += 1
            while i < n and s[i] != '"':
                i += 2 if s[i] == "\\" else 1
        elif c == open_c:
            depth += 1
        elif c == close_c:
            depth -= 1
            if depth == 0:
                return i
        i += 1
    return -1


def split_args(s):
    args, depth, cur, i, n = [], 0, "", 0, len(s)
    while i < n:
        c = s[i]
        if c == '"':
            j = i + 1
            while j < n and s[j] != '"':
                j += 2 if s[j] == "\\" else 1
            cur += s[i:j + 1]
            i = j + 1
            continue
        if c in "([{<" and not (c == "<" and not re.match(r"<[\w., ]+>", s[i:])):
            depth += 1
        elif c in ")]}>" and not (c == ">" and depth == 0):
            depth -= 1
        if c == "," and depth == 0:
            args.append(cur.strip())
            cur = ""
        else:
            cur += c
        i += 1
    if cur.strip():
        args.append(cur.strip())
    return args


class Source:
    def __init__(self, path):
        self.path = path
        self.rel = os.path.relpath(path, SRC).replace("\\", "/")
        with open(path, encoding="utf-8-sig") as f:
            self.raw = f.read()
        self.text = strip_comments(self.raw)
        self.consts = {}
        for m in re.finditer(r'\bconst\s+string\s+(\w+)\s*=\s*([^;]+);', self.text):
            lit = re.fullmatch(r'\s*"([^"\n]*)"\s*', m.group(2))
            self.consts.setdefault(m.group(1), []).append(
                [m.start(), lit.group(1) if lit else None, m.group(2).strip()])
        # constants defined from other constants
        for _ in range(3):
            for decls in self.consts.values():
                for d in decls:
                    if d[1] is None and d[2] in self.consts:
                        vals = [x[1] for x in self.consts[d[2]] if x[1] is not None]
                        if len(vals) == 1:
                            d[1] = vals[0]

    def line(self, pos):
        return self.text.count("\n", 0, pos) + 1

    def where(self, pos):
        return f"{self.rel}:{self.line(pos)}"

    def const(self, name, pos):
        """nearest preceding declaration of a string constant"""
        decls = self.consts.get(name, [])
        before = [d for d in decls if d[0] < pos]
        if before:
            return before[-1][1]
        return decls[0][1] if decls else None


def load_sources():
    files = []
    for root, dirs, fs in os.walk(SRC):
        dirs[:] = [d for d in dirs if d not in ("obj", "bin", "Translations", "Resources")]
        for f in fs:
            if f.endswith(".cs") and not f.startswith("DatabaseHelper") and ".Designer." not in f:
                files.append(os.path.join(root, f))
    return [Source(p) for p in sorted(files)]


# ---------------------------------------------------------------------------------------------
# 1. definition names
# ---------------------------------------------------------------------------------------------

CREATE = re.compile(r"\b(\w+Builder)\s*(?:<[^<>]*>)?\s*\.\s*Create\s*\(")


def eval_name(src, expr, pos):
    """Return (resolved name with * for unknown parts, [identifiers used inside interpolations]) or None."""
    expr = expr.strip()
    if re.fullmatch(r"\w+", expr):
        v = src.const(expr, pos)
        return (v, []) if v is not None else None
    m = re.fullmatch(r'\$?@?"(.*)"', expr, re.S)
    if not m:
        return None
    body, idents = m.group(1), []

    def sub(mm):
        inner = mm.group(1)
        idents.extend(re.findall(r"[A-Za-z_]\w*", inner))
        v = src.const(inner.strip(), pos) if re.fullmatch(r"\s*\w+\s*", inner) else None
        return v if v is not None else "*"

    return (re.sub(r"\{([^{}]+)\}", sub, body) if expr.startswith("$") else body), idents


def loop_ranges(src):
    """[(start, end, set_of_loop_variables)] for loops and lambda-based iteration"""
    t, res = src.text, []
    for m in re.finditer(r"\b(for|foreach|while)\s*\(", t):
        op = m.end() - 1
        cl = match_close(t, op, "(", ")")
        if cl < 0:
            continue
        header = t[op + 1:cl]
        vs = set(re.findall(r"[A-Za-z_]\w*", header.split(" in ")[0] if " in " in header else header))
        k = cl + 1
        while t[k].isspace():
            k += 1
        end = match_close(t, k, "{", "}") if t[k] == "{" else t.find(";", k)
        if end > 0:
            # variables declared inside the body are derived from the iteration as well
            vs |= set(re.findall(r"\b(?:var|int|string|float|bool)\s+(\w+)\s*=", t[k:end]))
            vs |= set(re.findall(r"\bvar\s*\(([\w\s,]+)\)\s*=", t[k:end]))
            res.append((m.start(), end, vs))
    for m in re.finditer(r"\.(Select|SelectMany|ForEach|Where|Aggregate|Zip)\s*\(", t):
        op = m.end() - 1
        cl = match_close(t, op, "(", ")")
        if cl < 0:
            continue
        body = t[op:cl]
        vs = set()
        for lm in re.finditer(r"(?:\(([\w\s,]+)\)|\b(\w+))\s*=>", body):
            vs |= set(re.findall(r"\w+", lm.group(1) or lm.group(2)))
        res.append((m.start(), cl, vs))
    return res


def check_names(sources, vanilla):
    created = defaultdict(list)  # (builder, name) -> [where]
    created_names = set()
    helpers = {}  # method name -> list of parameter indexes used in a Create name
    for src in sources:
        loops = loop_ranges(src)
        t = src.text
        for m in CREATE.finditer(t):
            op = m.end() - 1
            cl = match_close(t, op, "(", ")")
            if cl < 0:
                continue
            args = split_args(t[op + 1:cl])
            if not args:
                continue
            ev = eval_name(src, args[-1], m.start())
            where = src.where(m.start())
            if ev is None:
                continue
            name, idents = ev
            builder = m.group(1)
            if "*" in name:
                created_names.add(name)
                continue
            created_names.add(name)
            created[(builder, name)].append(where)
            inside = [l for l in loops if l[0] < m.start() < l[1]]
            if inside:
                used = set(idents)
                lv = set().union(*[l[2] for l in inside])
                if not used & lv and not any(s for s in used if s in lv):
                    err("loop-name", where, f"{builder}.Create(\"{name}\") is inside a loop but its name doesn't "
                                            "use the loop variable")
        # helper methods that create a definition whose name comes from a parameter
        for mm in re.finditer(r"\bstatic\s+[\w<>\[\],.? ]+?\s+(\w+)\s*\(([^()]*)\)\s*\{", t):
            if mm.group(1) == "Build" or "/Builders/" in "/" + src.rel or os.path.basename(src.path).endswith("Builder.cs"):
                continue
            body_end = match_close(t, mm.end() - 1, "{", "}")
            if body_end < 0:
                continue
            body = t[mm.end():body_end]
            params = [p.strip().split()[-1] for p in split_args(mm.group(2)) if p.strip()]
            idx = set()
            for cm in CREATE.finditer(body):
                op = cm.end() - 1
                cl = match_close(body, op, "(", ")")
                a = split_args(body[op + 1:cl])
                if not a:
                    continue
                for i, p in enumerate(params):
                    if re.search(rf"\b{re.escape(p)}\b", a[-1]):
                        idx.add(i)
            if idx and not re.search(r"\bTryGet\w*\s*(?:<[^>]*>)?\s*\(|\.Contains\(|ContainsKey\(", body):
                helpers.setdefault(mm.group(1), []).append((src.rel, idx))
    for (builder, name), wh in created.items():
        if len(wh) > 1:
            err("duplicate-name", wh[0], f"{builder} creates \"{name}\" more than once ({', '.join(wh)})")
    helpers = {k: v for k, v in helpers.items() if len(v) == 1}
    # calls to those helpers
    seen = defaultdict(list)
    for src in sources:
        loops = loop_ranges(src)
        t = src.text
        for hname, defs in helpers.items():
            idx = set().union(*[d[1] for d in defs])
            for cm in re.finditer(rf"\b{re.escape(hname)}\s*\(", t):
                prev = t[max(0, cm.start() - 12):cm.start()]
                if re.search(r"static\s+\S+\s+$", prev) or re.search(r"\w\s+$", prev) and "new" not in prev:
                    if re.search(r"(FeatureDefinition\w*|\w+)\s+$", prev) and not prev.rstrip().endswith(("=", "(", ",", "return", "yield")):
                        continue
                cl = match_close(t, cm.end() - 1, "(", ")")
                a = split_args(t[cm.end():cl])
                key = []
                for i in sorted(idx):
                    if i < len(a):
                        ev = eval_name(src, a[i], cm.start())
                        key.append(ev[0] if ev else a[i])
                inside = [l for l in loops if l[0] < cm.start() < l[1]]
                where = src.where(cm.start())
                if inside:
                    lv = set().union(*[l[2] for l in inside])
                    args_used = set(re.findall(r"[A-Za-z_]\w*", " ".join(a[i] for i in sorted(idx) if i < len(a))))
                    if not args_used & lv:
                        err("loop-helper", where,
                            f"{hname}({', '.join(key)}) builds a fixed name and is called inside a loop")
                else:
                    seen[(hname, tuple(key))].append(where)
    for (hname, key), wh in seen.items():
        if len(wh) > 1 and all("*" not in k for k in key):
            err("duplicate-helper", wh[0],
                f"{hname}({', '.join(key)}) builds a fixed name and is called {len(wh)} times ({', '.join(wh)})")
    return created_names


# ---------------------------------------------------------------------------------------------
# 2 and 3. lookups
# ---------------------------------------------------------------------------------------------

def read_vanilla():
    vanilla = defaultdict(set)
    p = os.path.join(SRC, "Api", "DatabaseHelper.cs")
    with open(p, encoding="utf-8-sig") as f:
        for m in re.finditer(r'GetDefinition<(\w+)>\(\s*"([^"]+)"', f.read()):
            vanilla[m.group(1)].add(m.group(2))
    return vanilla


def check_lookups(sources, vanilla, created_names):
    all_vanilla = set().union(*vanilla.values())
    known = all_vanilla | {n for n in created_names}
    known_re = [re.compile("^" + re.escape(n).replace(r"\*", ".*") + "$") for n in created_names if "*" in n]

    def is_known(n):
        return n in known or any(r.match(n) for r in known_re)

    for src in sources:
        for m in re.finditer(r'\b(Try)?GetDefinition<(\w+)>\(\s*"([^"]+)"', src.text):
            is_try, typ, name = m.group(1), m.group(2), m.group(3)
            where = src.where(m.start())
            if not is_known(name):
                (warn if is_try else err)("unknown-name", where,
                                          f"{'Try' if is_try else ''}GetDefinition<{typ}>(\"{name}\") matches no "
                                          "base-game or mod definition")
                continue
            if not is_try and name in vanilla.get(typ, set()) and re.search(r"DLC|Dungeon", name):
                err("dlc-lookup", where, f"GetDefinition<{typ}>(\"{name}\") is DLC content looked up without a "
                                        "fallback; use TryGetDefinition")
            elif not is_try and name not in all_vanilla:
                warn("order", where, f"GetDefinition<{typ}>(\"{name}\") looks up a mod definition; it must already "
                                     "be created when this runs")

    # spell name lists
    spell_names = vanilla["SpellDefinition"] | {n for n in created_names}
    lists = [("SpellEditionContext.cs", r"(Spells2024|Spells2014)\s*=\s*\[?(.*?)\]?\s*;", None),
             ("PsionClass.cs", r"ModSpellNames\s*=\s*(?:new\[\]\s*)?[\[{](.*?)[\]}]\s*;", None)]
    for fname, pat, _ in lists:
        for src in sources:
            if os.path.basename(src.path) != fname:
                continue
            for m in re.finditer(pat, src.text, re.S):
                for sm in re.finditer(r'"(\w+)"', m.group(m.lastindex)):
                    if not is_known(sm.group(1)):
                        err("unknown-name", src.where(m.start()), f"spell name \"{sm.group(1)}\" in {fname} "
                                                                  "matches no definition")
    for src in sources:
        if os.path.basename(src.path) == "_ModUi.cs":
            m = re.search(r"TabletopDefinitionNames[^=]*=\s*(.*?);", src.text, re.S)
            if m:
                for sm in re.finditer(r'"(\w+)"', m.group(1)):
                    if not is_known(sm.group(1)) and not sm.group(1).startswith(("FeatGroup", "FeatureGroup")):
                        warn("unknown-name", src.where(m.start()), f"© marker name \"{sm.group(1)}\" matches no "
                                                                   "definition")


# ---------------------------------------------------------------------------------------------
# 4. localization
# ---------------------------------------------------------------------------------------------

def read_translations():
    keys, bad = {}, []
    for root, _, fs in os.walk(TRANS):
        for f in sorted(fs):
            if not f.endswith(".txt"):
                continue
            p = os.path.join(root, f)
            with open(p, encoding="utf-8-sig") as fh:
                for i, line in enumerate(fh, 1):
                    line = line.rstrip("\r\n")
                    if not line.strip() or line.startswith("#"):
                        continue
                    if not re.match(r"^[A-Za-z]+/&[^=]+=", line):
                        bad.append((f"Translations/en/{os.path.relpath(p, TRANS).replace(os.sep, '/')}:{i}", line))
                        continue
                    k = line.split("=", 1)[0]
                    keys[k] = keys.get(k, 0) + 1
    return keys, bad


GUI = re.compile(r"\.\s*Set(?:OrUpdate)?GuiPresentation\s*\(")


def check_localization(sources, keys, changed, all_vanilla):
    keyset = set(keys)
    for k, c in keys.items():
        if c > 1:
            warn("duplicate-key", "Translations/en", f"{k} is defined {c} times")
    for src in sources:
        t = src.text
        rel_changed = changed is None or ("SolastaUnfinishedBusiness/" + src.rel) in changed
        if not rel_changed:
            continue
        for m in CREATE.finditer(t):
            op = m.end() - 1
            cl = match_close(t, op, "(", ")")
            args = split_args(t[op + 1:cl])
            if not args:
                continue
            ev = eval_name(src, args[-1], m.start())
            if ev is None:
                continue
            name = ev[0]
            nxt = CREATE.search(t, cl)
            stop = t.find(".AddToDB()", cl)
            if stop < 0 or (nxt and nxt.start() < stop):
                continue
            chain = t[cl:stop]
            gm = GUI.search(chain)
            if not gm:
                continue
            gop = cl + gm.end() - 1
            gcl = match_close(t, gop, "(", ")")
            ga = split_args(t[gop + 1:gcl])
            if not ga or "NoLocalization" in t[gop:gcl]:
                continue
            gname, cat = name, None
            for a in ga:
                cm = re.fullmatch(r"Category\.(\w+)", a)
                if cm:
                    cat = cm.group(1)
            if cat is None:
                continue
            if len(ga) > 1 and ga[0] != f"Category.{cat}":
                gev = eval_name(src, ga[0], m.start())
                if gev is None:
                    continue
                gname = gev[0]
                # a literal name borrows the text of another definition (usually a vanilla one, whose keys aren't
                # available offline), so it can't be checked
                if re.fullmatch(r'"\w+"', ga[0]) and gname != name:
                    continue
            # keys, empty content or computed text given explicitly replace the generated Title or Description key
            skip = set()
            for a in ga:
                km = re.fullmatch(r'"\w+/&\w+(Title|Description)"', a)
                if km:
                    skip.add(km.group(1))
                nm = re.match(r"(title|description)\s*:", a)
                if nm:
                    skip.add(nm.group(1).capitalize())
                if re.search(r"\b(?:Gui\.EmptyContent|EmptyString)\b|\bGui\.Format\(", a):
                    skip.add("Description")
            target = re.search(r"(\w+)\s*=\s*$", t[max(0, m.start() - 80):m.start()])
            if target:
                after = t[stop:stop + 1500]
                if re.search(rf"\b{target.group(1)}\.GuiPresentation\.description\s*=", after):
                    skip.add("Description")
                if re.search(rf"\b{target.group(1)}\.GuiPresentation\.title\s*=", after):
                    skip.add("Title")
            for suffix in ("Title", "Description"):
                if suffix in skip:
                    continue
                key = f"{cat}/&{gname}{suffix}"
                if "*" in gname:
                    rx = re.compile("^" + re.escape(key).replace(r"\*", r"[\w.\-]*") + "$")
                    ok = any(rx.match(k) for k in keyset)
                else:
                    ok = key in keyset
                if not ok:
                    (warn if "*" in gname else err)("missing-key", src.where(m.start()),
                                                    f"{key} is not in the English translations")


# ---------------------------------------------------------------------------------------------

def changed_files():
    for ref in ("origin/release", "release"):
        r = subprocess.run(["git", "merge-base", "HEAD", ref], cwd=ROOT, capture_output=True, text=True)
        if r.returncode == 0:
            base = r.stdout.strip()
            break
    else:
        return None
    out = subprocess.run(["git", "diff", "--name-only", base], cwd=ROOT, capture_output=True, text=True).stdout
    out += subprocess.run(["git", "ls-files", "--others", "--exclude-standard"], cwd=ROOT, capture_output=True,
                          text=True).stdout
    return set(out.split())


def main():
    show_warnings = "--warnings" in sys.argv
    changed = None if "--all" in sys.argv else changed_files()
    sources = load_sources()
    vanilla = read_vanilla()
    created = check_names(sources, vanilla)
    check_lookups(sources, vanilla, created)
    keys, bad = read_translations()
    for where, line in bad:
        err("translation-line", where, f"can't be parsed: {line[:70]}")
    check_localization(sources, keys, changed, set().union(*vanilla.values()))

    baseline = set()
    if os.path.exists(BASELINE):
        with open(BASELINE, encoding="utf-8") as f:
            baseline = {l.rstrip("\n") for l in f if l.strip() and not l.startswith("#")}

    def ident(e):  # location-independent identity so a baseline survives line shifts
        e = re.sub(r"^(\[[\w-]+\]) [^ ]+: ", r"\1 ", e)
        return re.sub(r" \((?:[\w/.]+:\d+(?:, )?)+\)", "", e)

    new = [e for e in errors if ident(e) not in baseline]
    old = len(errors) - len(new)
    if "--write-baseline" in sys.argv:
        with open(BASELINE, "w", encoding="utf-8") as f:
            f.write("# findings that already existed when preBuildCheck.py was added\n")
            f.write("\n".join(sorted({ident(e) for e in errors})) + "\n")
        print(f"baseline written with {len({ident(e) for e in errors})} entries")
        return 0
    if show_warnings:
        for w in warnings:
            print("WARN ", w)
    for e in new:
        print("ERROR", e)
    print(f"preBuildCheck: {len(new)} new error(s), {old} known (baseline), {len(warnings)} warning(s)"
          + ("" if show_warnings else " (use --warnings to list)"))
    return 1 if new else 0


if __name__ == "__main__":
    sys.exit(main())
