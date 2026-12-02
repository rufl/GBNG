import json
import re
import os

# Load existing translation files
with open('Assets/Translations/en-US.json', 'r', encoding='utf-8') as f:
    en_us = json.load(f)

with open('Assets/Translations/pt-BR.json', 'r', encoding='utf-8') as f:
    pt_br = json.load(f)

# Pattern to find UI strings in C# files
patterns = [
    r'\.text\s*=\s*"([^"]{3,})"',
    r'SetText\("([^")]{3,})"\)',
    r'popups\.Show\("([^")]{3,})"',
    r'Show\("([^")]{3,})"',
]

found_strings = set()

# Walk through C# files in Assets
for root, dirs, files in os.walk('Assets'):
    for file in files:
        if file.endswith('.cs'):
            filepath = os.path.join(root, file)
            try:
                with open(filepath, 'r', encoding='utf-8', errors='ignore') as f:
                    content = f.read()
                for pattern in patterns:
                    matches = re.findall(pattern, content)
                    for match in matches:
                        clean = match.strip()
                        if len(clean) >= 3 and not clean.startswith('{') and not clean.startswith('$'):
                            found_strings.add(clean)
            except Exception as e:
                pass

print(f"Found {len(found_strings)} unique UI strings")

# Add new strings to both translation files
added = 0
for s in sorted(found_strings):
    key = re.sub(r'[^a-zA-Z0-9]+', '_', s.strip().lower()).strip('_')
    if len(key) > 50:
        key = key[:50]
    if key not in en_us:
        en_us[key] = s
        pt_br[key] = s  # placeholder, will be translated later
        added += 1

print(f"Adding {added} new strings to both files")

with open('Assets/Translations/en-US.json', 'w', encoding='utf-8') as f:
    json.dump(en_us, f, indent=2, ensure_ascii=False)

with open('Assets/Translations/pt-BR.json', 'w', encoding='utf-8') as f:
    json.dump(pt_br, f, indent=2, ensure_ascii=False)

print(f"Total keys in en-US: {len(en_us)}")
print(f"Total keys in pt-BR: {len(pt_br)}")