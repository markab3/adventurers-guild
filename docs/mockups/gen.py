import random, json
random.seed(11)
W,H=360,340
R=C=5
V={}
for r in range(R+1):
    for c in range(C+1):
        x=c*W/C; y=r*H/R
        if 0<c<C: x+=random.uniform(-17,17)
        if 0<r<R: y+=random.uniform(-17,17)
        V[(r,c)]=(round(x,1),round(y,1))
# district cell assignment (r,c)
G=["NOB NOB TEM TEM MUS","NOB GRA TEM MKT MUS","TAN GRA MKT MKT BAR","TAN SLU HQ WAR BAR","SLU SLU SLU DOC DOC"]
cells={}
for r,row in enumerate(G):
    for c,k in enumerate(row.split()): cells.setdefault(k,[]).append((r,c))
def outline(cs):
    cnt={}
    for r,c in cs:
        ids=[(r,c),(r,c+1),(r+1,c+1),(r+1,c)]
        for i in range(4):
            e=frozenset((ids[i],ids[(i+1)%4])); cnt[e]=cnt.get(e,0)+1
    edges=[tuple(e) for e,n in cnt.items() if n==1]
    adj={}
    for a,b in edges: adj.setdefault(a,[]).append(b); adj.setdefault(b,[]).append(a)
    start=edges[0][0]; path=[start]; prev=None; cur=start
    while True:
        nxt=[n for n in adj[cur] if n!=prev]
        n=nxt[0] if prev is not None or True else nxt[0]
        if prev is not None and len(nxt)>1: n=[x for x in adj[cur] if x!=prev][0]
        if n==start: break
        path.append(n); prev,cur=cur,n
    return path
names={"NOB":"Noble Quarter","TEM":"Temple District","MUS":"Museum Quarter","GRA":"Graveyard","MKT":"Market Square","TAN":"Tanneries","BAR":"Barracks","SLU":"Slums","HQ":"Thieves' Warren","WAR":"Warehouse Row","DOC":"Docks"}
short={"NOB":"Noble Qtr","TEM":"Temple","MUS":"Museum","GRA":"Graveyard","MKT":"Market","TAN":"Tanneries","BAR":"Barracks","SLU":"Slums","HQ":"Warren","WAR":"Warehouses","DOC":"Docks"}
# state: (kind, control, extra)
state={"HQ":("me",95,""),"SLU":("me",72,""),"WAR":("me",58,""),"TAN":("me",40,""),"MKT":("me",18,""),
 "DOC":("rival:crimson",0,"M2"),"TEM":("rival:serpent",0,"M3"),"MUS":("rival:syndic",0,"M1"),"NOB":("unknown",0,""),"GRA":("neutral",0,""),"BAR":("neutral",0,"")}
rivals={"crimson":"#c0392b","serpent":"#3f9a52","syndic":"#3d78b8"}
polys=[]
labels=[]
for k,cs in cells.items():
    pts=[V[i] for i in outline(cs)]
    pstr=" ".join(f"{x},{y}" for x,y in pts)
    cx=sum(V[(r,c)][0]+V[(r,c+1)][0]+V[(r+1,c)][0]+V[(r+1,c+1)][0] for r,c in cs)/(4*len(cs))
    cy=sum(V[(r,c)][1]+V[(r,c+1)][1]+V[(r+1,c)][1]+V[(r+1,c+1)][1] for r,c in cs)/(4*len(cs))
    kind,ctl,extra=state[k]
    s=f'<g class="dist" data-k="{k}" data-name="{names[k]}">'
    base="#7a7264" if kind!="unknown" else "#3f3b35"
    s+=f'<polygon class="base" points="{pstr}" fill="{base}"/>'
    if kind=="me":
        op=round(0.1+ctl/100*0.78,2)
        s+=f'<polygon points="{pstr}" fill="#8e44c9" fill-opacity="{op}" />'
        if ctl>=50: s+=f'<polygon points="{pstr}" fill="none" stroke="#d9b3ff" stroke-width="2.4" stroke-linejoin="round"/>'
        else: s+=f'<polygon points="{pstr}" fill="none" stroke="#d9b3ff" stroke-width="1.2" stroke-dasharray="4 3"/>'
    elif kind.startswith("rival"):
        col=rivals[kind.split(":")[1]]
        s+=f'<polygon points="{pstr}" fill="{col}" fill-opacity="0.42"/><polygon points="{pstr}" fill="url(#stale)"/>'
    elif kind=="unknown":
        s+=f'<polygon points="{pstr}" fill="url(#stale)" fill-opacity=".5"/>'
    s+=f'<polygon class="edge" points="{pstr}" fill="none" stroke="#1a1712" stroke-width="1.3" stroke-linejoin="round"/>'
    lab=short[k]
    labels.append(f'<text x="{cx:.0f}" y="{cy:.0f}" class="lbl" text-anchor="middle">{lab}</text>')
    if extra: labels.append(f'<text x="{cx:.0f}" y="{cy+11:.0f}" class="age" text-anchor="middle">last known: {extra}</text>')
    if kind=="unknown": labels.append(f'<text x="{cx:.0f}" y="{cy+12:.0f}" class="age" text-anchor="middle">no information</text>')
    if k=="HQ": labels.append(f'<text x="{cx:.0f}" y="{cy-11:.0f}" class="hq" text-anchor="middle">&#9733;</text>')
    s+='<polygon class="hit" points="'+pstr+'" fill="transparent"/></g>'
    polys.append(s)
svg=f'<svg id="mapsvg" viewBox="0 0 {W} {H}" preserveAspectRatio="none"><defs><pattern id="stale" width="6" height="6" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="6" height="6" fill="#000" fill-opacity=".18"/><line x1="0" y1="0" x2="0" y2="6" stroke="#000" stroke-opacity=".35" stroke-width="2"/></pattern></defs>'+"".join(polys)+'<polygon id="selring" points="" fill="none" stroke="#ffe08a" stroke-width="3.2" stroke-linejoin="round"/>'+"".join(labels)+'</svg>'
open("map.svg.html","w").write(svg)
print(len(svg))
