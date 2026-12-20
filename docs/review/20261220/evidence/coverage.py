"""Aggregate Cobertura by repository path + line number. Ignore tests and generated classes outside product."""
import xml.etree.ElementTree as ET
from pathlib import Path
import json
summary={}
modules={}
for test in ["StateTests","TextEffectTests","LayoutTests"]:
    root=ET.parse(".ci/coverage/"+test+".xml").getroot()
    summary[test]={k:int(root.attrib[k]) for k in ["lines-valid","lines-covered","branches-valid","branches-covered"]}
    for c in root.findall(".//class"):
        file=Path(c.attrib['filename'])
        if "YMMTextJustification" not in file.parts: continue
        rel='/'.join(file.parts[len(file.parts)-file.parts[::-1].index("YMMTextJustification"):])
        for line in c.findall("./lines/line"):
            modules.setdefault(rel, {}).setdefault(int(line.attrib['number']),set())
            if int(line.attrib['hits'])>0:
                modules[rel][int(line.attrib['number'])].add(test)
rows={}
for path,lines in sorted(modules.items()):
    rows[path]={"uniqueLines":len(lines),"hit":sum(bool(h) for h in lines.values()),"missed":[n for n,h in sorted(lines.items()) if not h]}
print(json.dumps(dict(tool=summary,repo=rows,unique=sum(r["uniqueLines"] for r in rows.values()),covered=sum(r["hit"] for r in rows.values())),indent=2))
