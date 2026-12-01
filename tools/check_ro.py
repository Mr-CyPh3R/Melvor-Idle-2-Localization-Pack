"""Validate Romanian chunk translations in work/ro/<name>.json against work/chunks/<name>.json."""
import collections
import json
import re
import sys

BRACE = re.compile(r'\{[^{}]*\}')
TAG = re.compile(r'\[/?[A-Za-z_]+[^\]]*\]')
COND = re.compile(r'^\{([^:{}]+):(cond|plural|choose):')
CEDILLA = re.compile(r'[şţŞŢ]')


def signature(text):
    braces = []
    for b in BRACE.findall(text):
        m = COND.match(b)
        braces.append(f'{{{m.group(1)}:{m.group(2)}:…}}' if m else b)
    return (collections.Counter(braces), collections.Counter(TAG.findall(text)), text.count('\n'))


def check_pair(en, tr):
    if not isinstance(tr, str) or not tr.strip():
        return 'empty or non-string'
    if CEDILLA.search(tr):
        return 'contains cedilla ş/ţ instead of ș/ț'
    a, b = signature(en), signature(tr)
    if a[0] != b[0]:
        return f'placeholders mismatch: missing={dict(a[0] - b[0])} extra={dict(b[0] - a[0])}'
    if a[1] != b[1]:
        return f'tags mismatch: missing={dict(a[1] - b[1])} extra={dict(b[1] - a[1])}'
    if a[2] != b[2]:
        return f'newlines mismatch: {a[2]} -> {b[2]}'
    return None


def main():
    names = sys.argv[1:]
    if not names:
        print('Usage: python3 tools/check_ro.py ro_000 [ro_001 ...]')
        sys.exit(2)
    total_err = 0
    for name in names:
        src_path = f'work/chunks/{name}.json'
        dst_path = f'work/ro/{name}.json'
        items = json.load(open(src_path, encoding='utf-8'))
        tr = json.load(open(dst_path, encoding='utf-8'))
        expected_ids = [i['id'] for i in items]
        missing = [i for i in expected_ids if i not in tr]
        extra = [k for k in tr if k not in set(expected_ids)]
        if missing:
            print(f'ERROR {name}: missing {len(missing)} IDs: {missing[:5]}')
            total_err += len(missing)
        if extra:
            print(f'ERROR {name}: extra IDs: {extra[:5]}')
            total_err += len(extra)
        for it in items:
            iid = it['id']
            if iid not in tr:
                continue
            val = tr[iid]
            if it['en_plural']:
                if not isinstance(val, list) or len(val) != 3:
                    print(f'ERROR {name} {iid}: plural needs list of 3 forms, got {val!r}')
                    total_err += 1
                    continue
                for idx, (src, dst) in enumerate(zip([it['en'], it['en_plural'], it['en_plural']], val)):
                    err = check_pair(src, dst)
                    if err:
                        print(f'ERROR {name} {iid} form[{idx}]: {err}\n  EN: {src!r}\n  RO: {dst!r}')
                        total_err += 1
            else:
                err = check_pair(it['en'], val)
                if err:
                    print(f'ERROR {name} {iid}: {err}\n  EN: {it["en"]!r}\n  RO: {val!r}')
                    total_err += 1
        print(f'{name}: checked {len(items)} items')
    sys.exit(1 if total_err else 0)


if __name__ == '__main__':
    main()
