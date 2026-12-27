"""Builds data/1986.txt and data/1987.txt from the Lahman tables and Retrosheet schedules.
usage: py build_data.py <lahman dir> <retrosheet dir> <rom.nes> <out dir>
No ROM bytes are written: players who are on the cartridge only get the offset of their record."""
import sys,os,re,csv,io,zipfile; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import rdata
L,R,ROM,OUT=sys.argv[1:5]
rom=open(ROM,'rb').read()[16:]
T={k:rdata.load(os.path.join(L,k+'.RData'))[k] for k in ['People','Batting','Pitching','Fielding','Appearances','Teams']}
def rows(df,yr):
    ks=list(df); return [{k:df[k][i] for k in ks} for i in range(len(df[ks[0]])) if df['yearID'][i]==yr]
PEOPLE={T['People']['playerID'][i]:{k:T['People'][k][i] for k in ('nameFirst','nameLast','bats','throws','birthYear','birthMonth')} for i in range(len(T['People']['playerID']))}
# code: city, nick, abbr3, turf, uniform trim, uniform shirt (NES colours; the menus use the same two).
# Clubs that are on the cartridge (Angels, Red Sox, Tigers, Twins, Astros, Mets, Cardinals, Giants) wear its own colours, the table at $9EA8.
TI={
'BAL':('Baltimore','Orioles','BAL',0,0x0F,0x27),
'BOS':('Boston','Red Sox','BOS',0,0x16,0x10),
'CLE':('Cleveland','Indians','CLE',0,0x0C,0x16),
'DET':('Detroit','Tigers','DET',0,0x0F,0x20),
'MIL':('Milwaukee','Brewers','MIL',0,0x01,0x27),
'NYA':('New York','Yankees','NYY',0,0x0C,0x20),
'TOR':('Toronto','Blue Jays','TOR',1,0x11,0x21),
'CAL':('California','Angels','CAL',0,0x15,0x12),
'CHA':('Chicago','White Sox','CHW',0,0x0C,0x10),
'KCA':('Kansas City','Royals','KC',1,0x01,0x21),
'MIN':('Minnesota','Twins','MIN',1,0x02,0x11),
'OAK':('Oakland','Athletics','OAK',0,0x0B,0x27),
'SEA':('Seattle','Mariners','SEA',1,0x11,0x27),
'TEX':('Texas','Rangers','TEX',0,0x11,0x16),
'CHN':('Chicago','Cubs','CHC',0,0x01,0x20),
'MON':('Montreal','Expos','MON',1,0x16,0x21),
'NYN':('New York','Mets','NYM',0,0x01,0x10),
'PHI':('Philadelphia','Phillies','PHI',1,0x06,0x21),
'PIT':('Pittsburgh','Pirates','PIT',1,0x0F,0x38),
'SLN':('St. Louis','Cardinals','STL',1,0x16,0x20),
'ATL':('Atlanta','Braves','ATL',0,0x01,0x16),
'CIN':('Cincinnati','Reds','CIN',1,0x16,0x20),
'HOU':('Houston','Astros','HOU',1,0x02,0x27),
'LAN':('Los Angeles','Dodgers','LAD',0,0x11,0x20),
'SDN':('San Diego','Padres','SD',0,0x07,0x27),
'SFN':('San Francisco','Giants','SF',0,0x0F,0x16)}
MAP={'ML4':'MIL'}
SLOT=[('CAL',1986),('BOS',1986),('DET',1987),('MIN',1987),('HOU',1986),('NYN',1986),('SLN',1987),('SFN',1987),('AL',1987),('NL',1987)]
FIX={0x190:'burksel01',0x670:'penato01',0x960:'galaran01',0x7D0:'reuscri01',0x7F0:'robinje01'}
FIXYEAR={0x190:1987}
# Players the cartridge lists with a club they joined mid-season stay with that club.
CLUB={1986:{'owensp01':'BOS','hendeda01':'BOS','lopesda01':'HOU','mazzile01':'NYN'},1987:{'alexado01':'DET'}}
def ch(b): return chr(65+b-10) if 10<=b<=0x23 else chr(97+b-0x28) if 0x28<=b<=0x41 else '.' if b==0x25 else ' ' if b==0x24 else '_'
def subseq(a,b):
    it=iter(b.lower()); return all(c in it for c in a.lower())
def v(r,k): return r.get(k) or 0
def build(yr):
    B,P={},{}
    share={}
    for kind,D,keys in (('B',B,['G','AB','R','H','X2B','X3B','HR','RBI','SB','CS','BB','SO','HBP','SH','SF','GIDP']),('P',P,['W','L','G','GS','CG','SHO','SV','IPouts','H','ER','R','HR','BB','SO','HBP','BFP'])):
        for r in rows(T['Batting' if kind=='B' else 'Pitching'],yr):
            d=D.setdefault(r['playerID'],dict.fromkeys(keys,0))
            for k in keys: d[k]+=v(r,k)
            tm=MAP.get(r['teamID'],r['teamID']); s=share.setdefault(r['playerID'],{})
            s[tm]=s.get(tm,0)+(v(r,'AB')+v(r,'BB')+.1*v(r,'G') if kind=='B' else v(r,'IPouts')*2+.1*v(r,'G'))
    for pid,tm in CLUB[yr].items(): share[pid]={tm:1}
    A={}
    for r in rows(T['Appearances'],yr):
        a=A.setdefault(r['playerID'],[0]*10)
        for i,k in enumerate(['G_c','G_1b','G_2b','G_3b','G_ss','G_lf','G_cf','G_rf','G_dh','GS']): a[i]+=v(r,k)
    F={}
    for r in rows(T['Fielding'],yr):
        if r['POS']=='P': continue
        f=F.setdefault(r['playerID'],[0,0,0,0,0])
        f[0]+=v(r,'PO');f[1]+=v(r,'A');f[2]+=v(r,'E');f[3]+=v(r,'DP')
    # cartridge records
    cart={}
    for t,(tm,cy) in enumerate(SLOT):
        for i in range(16):
            o=t*256+i*16; r=rom[o:o+16]
            if FIXYEAR.get(o,cy)!=yr: continue
            if o in FIX: cart.setdefault(FIX[o],o); continue
            nm=''.join(ch(x) for x in r[1:7]).strip(); nz=re.sub('[^A-Za-z]','',nm); lz=re.sub('[^A-Za-z]','',re.sub(r'^[A-Z]\.','',nm)); best=None
            for pid in (B if i<12 else P):
                if tm not in ('AL','NL') and max(share[pid],key=share[pid].get)!=tm: continue
                p=PEOPLE[pid]; ln=re.sub('[^A-Za-z]','',p['nameLast'])
                if not ((lz[0].lower()==ln[0].lower() and subseq(lz,ln)) or (nz[0].lower()==p['nameFirst'][0].lower() and nz[1:2].lower()==ln[0].lower() and subseq(nz[1:],ln)) or subseq(nz,p['nameFirst'][:2]+ln)): continue
                if i<12:
                    s=B[pid]; d=abs(1000*s['H']/max(1,s['AB'])-150-r[8])+3*abs(s['HR']-r[9])-min(s['AB'],300)/100
                else:
                    if P[pid]['IPouts']==0: continue
                    e=2700*P[pid]['ER']/P[pid]['IPouts']; d=min(abs(e-100-r[8]),abs(e-356-r[8]),abs(e-612-r[8]))
                if best is None or d<best[0]: best=(d,pid)
            if best and (best[0]<60 or (i<12 and B[best[1]]['AB']<130) or best[0]<115): cart.setdefault(best[1],o)
            else: print(yr,'no cart match',tm,nm)
    out=[]; teams={}
    for r in rows(T['Teams'],yr):
        tm=MAP.get(r['teamID'],r['teamID']); teams[tm]=r
    out.append('#RBI-SEASON-DATA 1\t%d'%yr)
    for tm in sorted(teams):
        r=teams[tm]; i=TI[tm]
        out.append('T\t'+'\t'.join(str(x) for x in [tm,i[0],i[1],i[2],r['lgID'],r['divID'],r['park'],r['BPF'],r['W'],r['L'],i[3],i[4],i[5]]))
    n=0
    for pid in sorted(share):
        b=B.get(pid,{}); p=P.get(pid); tm=max(share[pid],key=share[pid].get)
        isP=p is not None and p['IPouts']>=15 and p['G']>=max(3,sum(A.get(pid,[0]*10)[:9]))
        a=A.get(pid,[0]*10)
        if not isP:
            if pid not in cart and v(b,'AB')+v(b,'BB')<20 : continue
            p=None
        elif p['IPouts']<30 and pid not in cart: continue
        q=PEOPLE[pid]; f=F.get(pid,[0]*5)
        by=q['birthYear'] or 1957; age=yr-by-(1 if (q['birthMonth'] or 1)>6 else 0)
        row=['P',pid,q['nameFirst'],q['nameLast'],tm,'P' if isP else 'B',{'R':'R','L':'L','B':'S'}.get(q['bats'],'R'),q['throws'] or 'R',age,cart.get(pid,-1)]
        row+=[v(b,k) for k in ['G','AB','R','H','X2B','X3B','HR','RBI','SB','CS','BB','SO','HBP','SH','SF','GIDP']]
        row+=a+f[:3]
        row+=[v(p or {},k) for k in ['W','L','G','GS','CG','SHO','SV','IPouts','H','ER','R','HR','BB','SO','HBP','BFP']]
        out.append('\t'.join(str(x) for x in row)); n+=1
    z=zipfile.ZipFile(os.path.join(R,'%dSKED.zip'%yr)); g=0
    for r in csv.reader(io.StringIO(z.read(z.namelist()[0]).decode('latin1'))):
        if not r or r[0]=='Date': continue
        vis,hom=(MAP.get(x,x) for x in (r[3],r[6])); assert vis in TI and hom in TI,(vis,hom)
        out.append('G\t%s\t%s\t%s\t%s'%(r[0],r[1],vis,hom)); g+=1
    open(os.path.join(OUT,'%d.txt'%yr),'w',encoding='utf8',newline='\n').write('\n'.join(out)+'\n')
    print(yr,'teams',len(teams),'players',n,'games',g,'cart',len(cart))
    from collections import Counter
    c=Counter((x.split('\t')[4],x.split('\t')[5]) for x in out if x.startswith('P\t'))
    print(' '.join('%s:%d+%d'%(t,c[(t,'B')],c[(t,'P')]) for t in sorted(teams)))
for y in (1986,1987): build(y)
