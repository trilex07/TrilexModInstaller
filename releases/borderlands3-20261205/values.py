import configparser, json, sys
ini, cat, out = sys.argv[1:4]
cfg = configparser.ConfigParser(interpolation=None, strict=False); cfg.optionxform = str
cfg.read(ini, encoding='utf-8-sig')
vals = {f"Experimental/{k}": v.strip() for k, v in cfg['Experimental'].items()}
vals.pop('Experimental/HandAimPitchDegPsvr2', None)
vals['Experimental/FoveatedRadius'] = '40'
vals['Experimental/XrHsfgDiagnostics'] = '0'
c = json.load(open(cat, encoding='utf-8'))
g = [g for g in c['games'] if g['id'] == 'borderlands3'][0]
t2 = [f for f in g['modules'][0]['files'] if f['kind'] == 'ini'][0]['iniValues']
print('t2 sections', sorted({k.split('/')[0] for k in t2}))
missing = [k for k in t2 if k not in vals]
print('in T2 not in new:', missing)
for k in t2:
    if k in vals and vals[k] != t2[k]: print('diff', k, t2[k], '->', vals[k])
print('new count', len(vals), 't2 count', len(t2))
for k in missing: vals[k] = t2[k]
json.dump(vals, open(out, 'w'), indent=1)
