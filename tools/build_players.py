"""Builds data/players.dat, the seasons of everybody from 1901 on, by which the program recognises the players of custom ROMs.
usage: py build_players.py <lahman dir> <out file>     (Lahman Baseball Database, CC BY-SA 3.0; the same six tables as build_data.py)
A gzipped text: P id|first|last|bats|throws|born|career games at c 1b 2b 3b ss lf cf rf dh; then his seasons, B year|batting|games at the nine places, and A year|pitching."""
import sys,os,gzip,io,unicodedata,collections; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import rdata
L,OUT=sys.argv[1:3]; T={k:rdata.load(os.path.join(L,k+'.RData'))[k] for k in ['People','Batting','Pitching','Appearances']}
def I(x):
    try: return max(0,int(x))
    except (TypeError,ValueError): return 0
def plain(s): return ''.join(c for c in unicodedata.normalize('NFD',s or '') if ' '<=c<='~' and c!='|')
def add(t,cols):
    d=T[t]; o={}; y=d['yearID']; who=d['playerID']; cs=[d[c] for c in cols]
    for i in range(len(y)):
        if y[i]>=1901:
            r=o.setdefault((who[i],y[i]),[0]*len(cols))
            for k,c in enumerate(cs): r[k]+=I(c[i])
    return o
BC=['G','AB','R','H','X2B','X3B','HR','RBI','SB','CS','BB','SO','HBP','SH','SF','GIDP']; PC=['G','GS','CG','SHO','W','L','SV','IPouts','H','R','ER','HR','BB','SO','HBP','BFP']; GC=['G_c','G_1b','G_2b','G_3b','G_ss','G_lf','G_cf','G_rf','G_dh','G_p','G_all']
if 'X2B' not in T['Batting']: BC[4:6]=['2B','3B']
B=add('Batting',BC); A=add('Pitching',PC); F=add('Appearances',GC); by=collections.defaultdict(list); career=collections.defaultdict(lambda:[0]*9)
for (p,y),g in F.items():
    for k in range(9): career[p][k]+=g[k]
for (p,y),r in B.items():
    g=F.get((p,y),[0]*11)
    if r[1]>=20 and g[9]*2<=g[10]: by[p].append((y,'B%d|%s|%s'%(y,','.join(map(str,r)),','.join(map(str,g[:9])))))
for (p,y),r in A.items():
    if r[7]>=30: by[p].append((y,'A%d|%s'%(y,','.join(map(str,r)))))
P=T['People']; o=[]; n=0
for i in range(len(P['playerID'])):
    p=P['playerID'][i]
    if p in by:
        n+=1; o.append('P'+'|'.join([p,plain(P['nameFirst'][i]),plain(P['nameLast'][i]),(P['bats'][i] or 'R')[0],(P['throws'][i] or 'R')[0],str(I(P['birthYear'][i])),','.join(map(str,career[p]))])); o+=[l for _,l in sorted(by[p])]
raw=('\n'.join(o)+'\n').encode('ascii'); f=io.BytesIO()
with gzip.GzipFile(fileobj=f,mode='wb',compresslevel=9,mtime=0) as z: z.write(raw)
open(OUT,'wb').write(f.getvalue()); print(n,'men',len(o),'lines',len(raw),'bytes, packed',len(f.getvalue()))
