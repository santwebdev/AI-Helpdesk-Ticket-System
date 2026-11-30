#!/usr/bin/env python3
"""Reproducible BANKING77 subset. Python standard library only; no synthetic examples."""
import csv, hashlib, json, pathlib, urllib.request, argparse

ROOT = pathlib.Path(__file__).resolve().parents[1]
REVISION = '57ec275d8078af65b7731c2a98be812d844a6d6b'
EXPECTED_SHA256 = {'train': 'b06e26ac675513959a63135f11b94ea7786ed02da65db93a5650d8838cbc664b',
                   'test': 'd12d6e3bc4c3103966ae786dc435913c0c563dfa328f5a3646d0e62cfeeb474d'}
CATEGORIES = ['card_arrival', 'card_not_working', 'pending_card_payment',
              'declined_card_payment', 'pending_transfer', 'cancel_transfer',
              'cash_withdrawal_charge', 'passcode_forgotten']

def key(text):
    return ' '.join(text.casefold().split())

def prepare(download=True):
    raw, out = ROOT / 'data/raw', ROOT / 'data/prepared'
    raw.mkdir(parents=True, exist_ok=True)
    out.mkdir(parents=True, exist_ok=True)
    source, hashes, stats = {}, {}, {}
    for name in ['train', 'test']:
        path = raw / (name + '.csv')
        if download:
            urllib.request.urlretrieve('https://raw.githubusercontent.com/PolyAI-LDN/task-specific-datasets/' + REVISION + '/banking_data/' + name + '.csv', path)
        hashes[name] = hashlib.sha256(path.read_bytes()).hexdigest()
        if hashes[name] != EXPECTED_SHA256[name]:
            raise ValueError('Source checksum mismatch for ' + str(path) + '; use the pinned original BANKING77 file')
        with path.open(newline='', encoding='utf-8-sig') as f:
            rows = list(csv.DictReader(f))
        if not rows or set(rows[0]) != {'text', 'category'}:
            raise ValueError('Expected BANKING77 text,category CSV header')
        selected = [r for r in rows if r['category'] in CATEGORIES]
        source[name] = [r for r in selected if key(r['text'])]
        stats[name] = {'original': len(rows), 'selected': len(selected), 'emptyRemoved': len(selected) - len(source[name])}
    labels = {}
    for rows in source.values():
        for row in rows:
            labels.setdefault(key(row['text']), set()).add(row['category'])
    conflicts = {k for k, v in labels.items() if len(v) > 1}
    for name, rows in source.items():
        unique = {}
        for row in rows:
            if key(row['text']) not in conflicts:
                unique.setdefault(key(row['text']), row)
        stats[name]['conflictingRowsRemoved'] = sum(key(r['text']) in conflicts for r in rows)
        stats[name]['duplicatesRemoved'] = len(rows) - stats[name]['conflictingRowsRemoved'] - len(unique)
        source[name] = list(unique.values())
    test_keys = {key(r['text']) for r in source['test']}
    clean_train = [r for r in source['train'] if key(r['text']) not in test_keys]
    stats['train']['testOverlapRemoved'] = len(source['train']) - len(clean_train)
    splits = {'train': [], 'validation': [], 'test': source['test']}
    for category in CATEGORIES:
        rows = [r for r in clean_train if r['category'] == category]
        rows.sort(key=lambda r: hashlib.sha256(('42:' + key(r['text'])).encode()).hexdigest())
        n = max(1, round(len(rows) * .2))
        splits['validation'].extend(rows[:n])
        splits['train'].extend(rows[n:])
    split_keys = [{key(r['text']) for r in rows} for rows in splits.values()]
    assert all(not a.intersection(b) for i, a in enumerate(split_keys) for b in split_keys[i+1:])
    for name, rows in splits.items():
        with (out / (name + '.csv')).open('w', newline='', encoding='utf-8') as f:
            writer = csv.DictWriter(f, fieldnames=['text', 'category'], lineterminator='\n')
            writer.writeheader()
            writer.writerows(rows)
    manifest = {'source': 'PolyAI-LDN/task-specific-datasets / BANKING77', 'revision': REVISION,
                'attribution': 'Casanueva et al. (2020), Efficient Intent Detection with Dual Sentence Encoders. CC BY 4.0.',
                'sourceSha256': hashes, 'seed': 42, 'validationFraction': .2, 'audit': stats,
                'conflictingMessageCount': len(conflicts),
                'duplicatePolicy': 'Casefold and collapse whitespace for audit only. Drop all conflicting labels; keep first within each source. Test wins cross-source overlaps; remove from train before split.',
                'splitPolicy': 'Per class: SHA256(42:normalized text) order; first round(20%) validation, rest training. Original test reserved. Original text unchanged for ML input.',
                'counts': {n: {c: sum(r['category'] == c for r in rows) for c in CATEGORIES} for n, rows in splits.items()},
                'preparedSha256': {n: hashlib.sha256((out / (n + '.csv')).read_bytes()).hexdigest() for n in splits}}
    (out / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
    dest = ROOT / 'artifacts/reports'
    dest.mkdir(parents=True, exist_ok=True)
    (dest / 'dataset-manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
    print(json.dumps(manifest, indent=2))

if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--manual', action='store_true', help='Read manually downloaded files in data/raw, without network')
    prepare(not parser.parse_args().manual)
