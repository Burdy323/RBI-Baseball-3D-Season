"""Minimal reader for R .RData (RDX2/RDX3, XDR) data frames."""
import lzma,gzip,bz2,struct
NA_INT=-2147483648
def load(path):
    raw=open(path,'rb').read()
    if raw[:6]==b'\xfd7zXZ\0': raw=lzma.decompress(raw)
    elif raw[:2]==b'\x1f\x8b': raw=gzip.decompress(raw)
    elif raw[:3]==b'BZh': raw=bz2.decompress(raw)
    assert raw[:5] in (b'RDX2\n',b'RDX3\n'),raw[:10]
    p=[5]
    assert raw[5:7]==b'X\n'; p[0]=7
    def i32():
        v=struct.unpack_from('>i',raw,p[0])[0]; p[0]+=4; return v
    ver=i32(); i32(); i32()
    if ver==3:
        n=i32(); p[0]+=n
    refs=[]
    def item():
        f=i32(); t=f&255; obj=f&256; attr=f&512; tag=f&1024
        if t==254: return None
        if t in (253,242,241,251): return ('env',)
        if t==255:
            idx=f>>8
            if idx==0: idx=i32()
            return refs[idx-1]
        if t==1:
            s=item(); refs.append(s); return s
        if t in (2,6,5,3):
            out=[]
            while True:
                a=item() if attr else None
                k=item() if tag else None
                v=item(); out.append((k,v))
                f=i32(); t=f&255; attr=f&512; tag=f&1024
                if t==254: return ('list',out)
                if t!=2: raise Exception('pairlist tail %d'%t)
        if t==4:
            i32(); refs.append(('env',)); 
            for _ in range(4): item()
            return ('env',)
        if t==9:
            n=i32()
            if n==-1: return None
            s=raw[p[0]:p[0]+n]; p[0]+=n
            try: return s.decode('utf8')
            except: return s.decode('latin1')
        if t==238:
            info=item(); state=item(); at=item()
            # compact int seq
            st=state
            if isinstance(st,list) and len(st)==3 and isinstance(st[0],float):
                n,s,inc=st; return [int(s+k*inc) for k in range(int(n))]
            if isinstance(st,tuple) and st[0]=='list': return st[1][0][1]
            return st
        n=i32()
        if t in (10,13):
            v=list(struct.unpack_from('>%di'%n,raw,p[0])); p[0]+=4*n
            v=[None if x==NA_INT else x for x in v]
        elif t==14:
            b=raw[p[0]:p[0]+8*n]; v=list(struct.unpack('>%dd'%n,b)); p[0]+=8*n
            v=[None if x!=x else x for x in v]
        elif t==16: v=[item() for _ in range(n)]
        elif t in (19,20): v=[item() for _ in range(n)]
        else: raise Exception('type %d at %d'%(t,p[0]))
        if attr:
            a=item(); d={k:x for k,x in a[1]}
            if 'levels' in d: v=[None if x is None else d['levels'][x-1] for x in v]
            if t==19 and 'names' in d: return dict(zip(d['names'],v))
        return v
    top=item()
    return {k:v for k,v in top[1]}
