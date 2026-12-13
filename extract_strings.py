"""Report missing literal UI strings; never mutate translation catalogs."""

import json
import re
from pathlib import Path


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"Duplicate translation key: {key}")
        result[key] = value
    return result


def main():
    catalogs = [
        json.loads(Path(f"Assets/Resources/Translations/{locale}.json").read_text(encoding="utf-8"),
                   object_pairs_hook=unique_object)
        for locale in ("en-US", "pt-BR")
    ]
    if catalogs[0].keys() != catalogs[1].keys():
        raise ValueError("Translation catalogs have different keys")
    existing = set(catalogs[0].values())
    # Conservative literal-only discovery. Interpolated/composed strings need review.
    literal = r'("(?:\\.|[^"\\])*")'
    patterns = [
        re.compile(prefix + literal)
        for prefix in (
            r'\.text\s*=\s*',
            r'\b(?:SetText|SetTitle|Show|OpenFolder)\(\s*',
            r'\b(?:getMessage|getLabel)\s*=\s*\(\)\s*=>\s*',
            r'\bnew BuiltInTemplateInfo\(\s*',
        )
    ]
    found = {}
    for path in sorted(Path("Assets").rglob("*.cs")):
        content = path.read_text(encoding="utf-8-sig")
        for pattern in patterns:
            for match in pattern.finditer(content):
                try:
                    text = json.loads(match.group(1))
                except json.JSONDecodeError:
                    # C# escapes outside JSON's subset require manual review.
                    continue
                if len(text.strip()) < 3 or text in existing:
                    continue
                line = content.count("\n", 0, match.start()) + 1
                found.setdefault(text, []).append(f"{path.as_posix()}:{line}")
    proposed = {}
    report = []
    for text, sources in sorted(found.items()):
        key = re.sub(r"[^a-zA-Z0-9]+", "_", text.lower()).strip("_")[:50]
        collision = not key or key in catalogs[0] or key in proposed
        proposed[key] = text
        report.append({"key": key, "english": text, "sources": sources,
                       "key_collision": collision})
    print(json.dumps(report, indent=2, ensure_ascii=False))


if __name__ == "__main__":
    main()