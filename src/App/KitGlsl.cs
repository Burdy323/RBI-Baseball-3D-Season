namespace RbiSeason.App
{
    /// <summary>
    /// What the surfaces of the parks built with ParkModel look like. Called from parkSurf for materials from 80 on. A park's own colours and choices come in park[], filled by ParkModel (see ParkModel.Pack):
    /// 0 turf?, cutouts?, mowing pattern, its width | 1 dark stripe, painted arc? | 2 light stripe, track without grains? | 3 dirt, width of the track in the outfield | 4 track, its width beside the foul lines | 5 the two poles (x z x z) | 6 haze, how thick |
    /// 7 sky overhead, clouds | 8 sky half way, light of the lamps under a roof | 9 sky at the horizon, ridges | 10 far ridge | 11 near ridge | 12-19 extra spots on the ground: x, z, radius, kind (1 dirt, 2 painted disc in the light stripe's colour, 3 white ring) | 20 colour of the seams, distance of the seams
    /// Materials: 80 ground, 81 land, 82 car park, 83 wire fence, 84 glass, 85 brick, 86 ivy, 87 boards, 88 hanging canvas, 89 lamp text, 91 ribbed ceiling, 92 girders and skylights, 93 cloth roof, 94 water, 95 falling water, 96 sky, 97 hills,
    /// 98 clock, 99 seats in mixed colours, 100 flag with a leaf, 101 cloth with a word, 102 bullpen ground, 103 cast concrete, 104 corrugated metal, 105 lattice steel (see-through), 106 wooden house, 107 brick house with whole windows, 108 the underside of a roof or deck.
    /// </summary>
    static class KitGlsl
    {
        public const string Text = @"
uniform vec4 park[21];
// One of two lying shades: 1 light, 0 dark. The pattern of the mower.
float ktMow(vec2 p,float px,bool inside,float u,float v){ float kind=park[0].z,wd=max(park[0].w,4.),e=.035+px*.6/wd; if(kind<.5) return .5; vec2 q=p/wd;
 if(kind<1.5) q=inside?vec2(u-3.,v-3.)/12.:vec2(p.x+p.y,p.y-p.x)*.70711/wd; else if(kind<2.5) q=vec2(p.x,p.y-3.)/wd+vec2(.5,0.); else if(kind<3.5){ return pkWave(p.x/wd+.5,e); } else if(kind<4.5){ return pkWave(length(p-vec2(0,60.5))/wd,e); } else return pkWave((p.x+p.y)*.70711/wd,e);
 float a=pkWave(q.x,e),b=pkWave(q.y,e); return a+b-2.*a*b; }
void ktGround(inout Surf s){
 vec2 p=s.p.xz,f=vec2(abs(p.x),p.y); float px=max(length(dFdx(p)),length(dFdy(p))),u=(f.x+f.y)*.70711,v=(f.y-f.x)*.70711; vec4 plan=texture(parkA,(p+vec2(256,128))/512.); float wd=plan.r*48.; bool turf=park[0].x>.5,cut=park[0].y>.5;
 vec4 big=texture(noiseT,p*.0043+.13),mid=texture(noiseT,p*.0171),small=texture(noiseT,p*.083);
 // the plan: distance to the edge of the dirt, below zero inside it
 float home=length(p-vec2(0,-.4))-12.9,rm=length(p-vec2(0,63.)),mound=rm-9.5,deck=length(f-vec2(43.6,-42.4))-3.3,track=wd-mix(park[4].w,park[3].w,plan.a),infield=max(max(max(3.-v,u-87.),13.-length(f-vec2(63.64))),13.-length(f-vec2(0,127.28))),skin;
 if(cut) skin=min(max(length(f-vec2(63.64))-13.,max(-v-4.5,u-95.5)),max(length(f-vec2(0,127.28))-13.,max(u,(p.x+p.y)*.70711)-95.5)); else skin=max(max(length(p-vec2(0,60.5))-94.,-v-3.6),-infield);
 float dirt=min(min(skin,home),min(mound,deck)),paint=1e3,ring=1e3; for(int i=12;i<20;i++){ if(park[i].w<.5) continue; float d=length(p-park[i].xy)-park[i].z; if(park[i].w<1.5) dirt=min(dirt,d); else if(park[i].w<2.5) paint=min(paint,d); else ring=min(ring,abs(d)); }
 bool smoothTrack=park[2].w>.5; float edge=smoothTrack?dirt:min(dirt,track),w=max(fwidth(edge)*.7,.03),rag=turf?0.:(small.g-.5)*.75+(texture(noiseT,p*.31).r-.5)*.45*smoothstep(.35,.06,px),d=edge+rag*.7,green=smoothstep(-w,w,d); vec3 n=vec3(0,1,0),g; float bl=.5,close=0.;
 vec3 lo=lin(park[1].rgb),hi=lin(park[2].rgb);
 if(turf){ // a carpet: even, short, with its seams; a little lighter where many feet have pressed it down
  float fib=texture(noiseT,p*vec2(.21,.33)).r,near0=smoothstep(.20,.05,px); g=mix(lo,hi,.35+.5*(mid.b*.5+big.b*.5)); g*=mix(1.,.86+.28*fib,near0); g*=.95+.10*small.g; g=mix(g,g*1.13,clamp(plan.g*.8,0.,.6)); float wide=max(park[20].w,4.),sx=(.5-abs(fract(p.x/wide+.5)-.5))*wide,sw=max(fwidth(p.x),.02); g=mix(g,lin(park[20].rgb),pkLine(sx,.12,sw)*.55*step(.5,park[20].w));
  g*=mix(.86,1.,smoothstep(0.,.35,d)); }
 else { // grass, mown; the blades lie in the direction of the mower
  float mow=ktMow(p,px,infield<0.,u,v); mow=mix(mow,.62,smoothstep(3.9,3.4,edge)); mow=mix(mow,.35,smoothstep(1.,.6,abs(edge-3.6))*.35);
  bl=texture(noiseT,p*vec2(.071,.0125)).r*.6+texture(noiseT,p*vec2(.117,.021)+.37).r*.4; float tuft=texture(noiseT,p*vec2(.045,.02)+.71).g; bl=mix(bl,tuft,.3);
  g=mix(lo,hi,mow); close=smoothstep(.125,.045,px); g*=mix(.66+.68*bl,1.,close*.75); g*=.86+.28*mix(mid.g,big.b,.5); g=mix(g,g*vec3(1.22,1.04,.72),smoothstep(.52,.80,big.g*.6+mid.b*.4)*.55); g*=1.+(texture(noiseT,p*.006+vec2(time*.012,time*.005)).b-.5)*.10;
  float worn=clamp(plan.g*1.2-mid.g*.55-small.g*.45+.02,0.,.55); g=mix(g,g*vec3(1.75,1.08,1.05),worn*.8); g*=mix(.80,1.,smoothstep(0.,.55,d)); }
 vec3 gn=turf?normalize(vec3((small.r-.5)*.03,1.,(small.g-.5)*.03)):normalize(vec3((mid.r-.5)*.05,1.,(small.g-.5)*.16));
 if(close>0.&&d>-.7){ vec2 ax=dFdx(p),ay=dFdy(p); float ex=dFdx(edge),ey=dFdy(edge),det=ax.x*ay.y-ax.y*ay.x; vec2 gd=abs(det)>1e-9?vec2(ex*ay.y-ey*ax.y,ey*ax.x-ex*ay.x)/det:vec2(0); gd=clamp(gd,-1.5,1.5); float lod=max(0.,log2(px*.131*256.)-.8); vec2 k=pkBlades(p,s.v.xz/max(s.v.y,.3),lod,d,gd); float mean=mix(.80,.55,clamp(lod/2.5,0.,1.)); if(k.x>0.){ g*=mix(1.,(1.06+(k.x-mean)*1.15)*(.88+.30*k.y),close); g=mix(g,g*vec3(1.20,1.04,.75),close*smoothstep(.55,1.,k.y)*.5); green=max(green,close*smoothstep(-.6,-.45,d)); } else { g*=mix(1.,.60,close); if(d<.05) green*=1.-close; } }
 if(paint<1e2) g=mix(g,hi*1.5,smoothstep(w,-w,paint)*.8); if(ring<1e2) g=mix(g,lin(vec3(.95,.94,.90)),pkLine(ring,.22,max(fwidth(ring),.02))*.95);
 // dirt: grains, damp patches, traces of the rake, footprints
 bool onTrack=track<dirt; vec3 base=lin(onTrack?park[4].rgb:park[3].rgb); float e=max(.05,px*.8),h0=pkEarth(p); vec2 slope=vec2(pkEarth(p+vec2(e,0))-h0,pkEarth(p+vec2(0,e))-h0)/e; float grain=texture(noiseT,p*.19).r*.5+texture(noiseT,p*.067+.2).r*.5; vec3 c=mix(base,base*vec3(.55,.48,.48),smoothstep(.34,.76,mid.b*.45+big.g*.25+mid.g*.2+small.g*.1)*.50);
 c*=.82+.36*grain; c*=1.+.16*smoothstep(.22,.08,texture(noiseT,p*.23+.61).a)*step(.55,small.b)*smoothstep(.08,.03,px); c*=.93+.14*small.b; float ray=track<0.?wd:!cut&&abs(v)<3.6&&u>16.&&u<77.?v+3.6:length(p-vec2(0,60.5)),comb=sin(ray*11.+(mid.g-.5)*7.); float rk=smoothstep(.22,.05,px)*(1.-plan.b); c*=1.+comb*.06*rk; slope+=(track<0.?vec2(0,1):normalize(p-vec2(0,60.5)))*cos(ray*11.+(mid.g-.5)*7.)*.10*rk;
 vec2 fp=p*vec2(.062,.046)+vec2(.11,.37); float hole=smoothstep(.36,.16,texture(noiseT,fp).a)*step(.42,texture(noiseT,p*.021+.55).g+plan.b*.35)*smoothstep(.15,.7,plan.b)*smoothstep(.17,.05,px); c*=1.-.20*hole; float hole2=smoothstep(.36,.16,texture(noiseT,fp+vec2(.0025,.0035)).a); slope+=vec2(1,1)*(hole2-hole)*.35*step(.01,hole);
 c=mix(c,c*vec3(.90,.88,.92),smoothstep(0.,-2.,track)*.7); c*=mix(.62,1.,smoothstep(.02,-.38,d+.05)); vec3 dn=normalize(vec3(-slope.x*.10,1.,-slope.y*.10));
 if(smoothTrack){ float tw=max(fwidth(track),.03),k=smoothstep(tw,-tw,track); vec3 t=lin(park[4].rgb)*(.88+.16*mid.b+.10*small.g); float fib=texture(noiseT,p*vec2(.21,.33)).r; t*=mix(1.,.88+.24*fib,smoothstep(.20,.05,px)); g=mix(g,t,k); }
 s.c=mix(c,g,green); n=normalize(mix(dn,gn,green)); s.rough=1.; s.spec=0.; s.wrap=mix(.10,turf?.12:.30,green); s.sheen=(turf?.03:.12)*green;
 // mound: the rise is only light and shade
 float rise=smoothstep(2.2,4.2,rm)*smoothstep(10.7,7.7,rm); n=normalize(n+vec3((p.x)/max(rm,.1),0.,(p.y-63.)/max(rm,.1))*rise*.32);
 // chalk
 float cw=max(fwidth(v),.02),dust=.80+.20*small.r,ch=0.; vec2 far0=p.x<0.?vec2(-park[5].x,park[5].y):park[5].zw; float fl=pkSeg(f,vec2(3.75,3.67),far0); ch=max(ch,pkLine(fl,.19,cw)); if(abs(p.x)<30.&&p.y>-14.&&p.y<6.){ float bw=max(length(vec2(px*.5)),.02); float bx=abs(pkBox(f,vec2(3.45,-.72),vec2(1.95,4.27))); ch=max(ch,pkLine(bx,.16,bw)); float ca=min(pkSeg(f,vec2(1.8,-5.2),vec2(1.8,-8.6)),pkSeg(f,vec2(0,-8.6),vec2(1.8,-8.6))); ch=max(ch,pkLine(ca,.14,bw)); }
 ch=max(ch,pkLine(abs(deck+.75),.17,max(fwidth(deck),.02))*.9); float co=min(pkSeg(vec2(u,v),vec2(68,-15),vec2(88,-15)),min(pkSeg(vec2(u,v),vec2(68,-15),vec2(68,-19)),pkSeg(vec2(u,v),vec2(88,-15),vec2(88,-19)))); ch=max(ch,pkLine(co,.17,cw)*.9); if(p.x>0.) ch=max(ch,pkLine(min(pkSeg(vec2(u,v),vec2(45,-3.1),vec2(86,-4.0)),pkSeg(vec2(u,v),vec2(45,-.7),vec2(45,-3.1))),.13,cw)*.8);
 if(park[1].w>.5&&v>0.) ch=max(ch,pkLine(abs(length(p-vec2(0,60.5))-95.),.17,max(fwidth(rm),.02))*.9);
 ch*=smoothstep(.02,.42,dust-.30+small.g*.9-plan.b*.45*small.b)*mix(.93,turf?1.:.86+.14*bl,green); s.c=mix(s.c,lin(vec3(.95,.94,.90))*(.88+.12*grain),clamp(ch,0.,1.)); n=normalize(mix(n,vec3(0,1,0),ch*.6));
 s.n=n; s.occ=mix(.55,1.,smoothstep(0.,5.,wd)); }

void ktSky(inout Surf s){
 if(night>.5){ vec3 d0=normalize(s.p-eye); float z=atan(d0.x,d0.z),k0=park[9].w; s.c=nightSky(d0,park[7].w,(.030+.030*texture(noiseT,vec2(z*.16,.31)).b+.008*texture(noiseT,vec2(z*.9,.7)).b)*k0,(.014+.026*texture(noiseT,vec2(z*.23+.4,.77)).b+.004*texture(noiseT,vec2(z*2.3,.2)).g)*k0); s.glow=1.; return; }
 vec3 d=normalize(s.p-eye); float h=max(d.y,0.),az=atan(d.x,d.z),cloudy=park[7].w; vec3 c=mix(lin(park[9].rgb),lin(park[8].rgb),smoothstep(0.,.42,h)); c=mix(c,lin(park[7].rgb),smoothstep(.35,1.,h));
 vec2 q=d.xz/(h+.16)*.055+vec2(time*.0006,.2); float f=texture(noiseT,q).b*.62+texture(noiseT,q*2.7+.3).b*.26+texture(noiseT,q*7.).g*.12,lim=.74-.48*cloudy,cl=smoothstep(lim,lim+.20,f)*smoothstep(.015,.10,h)*step(.01,cloudy); float sh=texture(noiseT,q+vec2(.010,.016)).b*.62+texture(noiseT,(q+vec2(.010,.016))*2.7+.3).b*.26+.06;
 vec3 lit0=mix(vec3(.99,.985,.97),park[9].rgb*1.12,.35),cc=mix(lin(min(lit0,vec3(1.))),lin(mix(vec3(.78,.84,.92),park[8].rgb,.35)),smoothstep(-.02,.10,sh-f+.06)); c=mix(c,cc,cl*.92);
 float k=park[9].w,r1=(.030+.030*texture(noiseT,vec2(az*.16,.31)).b+.008*texture(noiseT,vec2(az*.9,.7)).b)*k,r2=(.014+.026*texture(noiseT,vec2(az*.23+.4,.77)).b+.004*texture(noiseT,vec2(az*2.3,.2)).g)*k,w=fwidth(d.y)+.0006; if(k>0.){ c=mix(c,lin(park[10].rgb),smoothstep(w,-w,d.y-r1)); c=mix(c,lin(park[11].rgb),smoothstep(w,-w,d.y-r2)); } s.c=c; s.glow=1.; }

// Lamps in rows: how much of a dot is lit here, and how far the dots can be told apart.
float ktDots(vec2 q,out float near0){ vec2 w=fwidth(q),a=fract(q)-.5; near0=smoothstep(.60,.18,max(w.x,w.y)); return smoothstep(.60,.28,length(a)); }

void kitSurf(int m,inout Surf s){
 s.spec=0.; s.rough=.95; vec2 u=s.uv; vec2 e=max(fwidth(u),vec2(1e-4)); float em=max(e.x,e.y);
 if(m==80) ktGround(s);
 else if(m==81){ vec2 p=s.p.xz; s.c*=.66+.40*texture(noiseT,p*.011).b+.26*texture(noiseT,p*.05).g; }
 else if(m==82){ vec2 p=s.p.xz; s.c*=.80+.22*texture(noiseT,p*.013).b+.14*texture(noiseT,p*.07).g; float row=mod(u.y,62.),in0=step(3.,row)*step(row,21.)+step(41.,row)*step(row,59.); float bay=(.5-abs(fract(u.x/9.)-.5))*9.; s.c=mix(s.c,lin(vec3(.86,.85,.80)),pkLine(bay,.22,e.x)*in0*.8); }
 else if(m==83){ vec2 q=u/1.05,z=vec2(q.x+q.y,q.x-q.y)*.5,v=max(fwidth(z),vec2(1e-4)),d=.5-abs(fract(z)-.5); float a=max(pkLine(d.x,.050,v.x),pkLine(d.y,.050,v.y)); cover=mix(a*.92,.24,smoothstep(.22,.60,max(v.x,v.y))); s.wrap=1.; s.occ=1.; }
 else if(m==84){ float j=pkLine((.5-abs(fract(u.x/6.)-.5))*6.,.10,e.x),gl=smoothstep(.62,.66,fract((u.x+u.y*.8)*.045))*smoothstep(.86,.82,fract((u.x+u.y*.8)*.045)); cover=max(.20+.20*gl,j*.75); s.c=mix(s.c,vec3(1.),gl*.5); s.wrap=1.; s.occ=1.; }
 else if(m==85||m==86){ float row=floor(u.y/.86); vec2 q=vec2(u.x/2.3+.5*mod(row,2.),u.y/.86),a=.5-abs(fract(q)-.5); float near0=smoothstep(.60,.12,em),mor=max(smoothstep(.10,.04,a.x*2.3),smoothstep(.10,.04,a.y*.86))*near0,h=hash(floor(q)+3.); vec3 br=m==85?s.c:lin(vec3(.60,.30,.23)); br*=mix(1.,.80+.38*h,near0)*(.84+.26*texture(noiseT,u*.013).b); br=mix(br,lin(vec3(.74,.67,.58)),mor*.55);
  if(m==85) s.c=br; else { vec2 t=u*vec2(.030,.046); float a0=texture(noiseT,t).b*.55+texture(noiseT,t*3.1+.4).g*.45,leaf=texture(noiseT,u*.115).g,l2=texture(noiseT,u*.21+.3).r,hang=smoothstep(.0,.05,a0-.22-.16*smoothstep(8.,14.,u.y)); vec3 g=s.c*(.42+.85*leaf+.35*l2); g=mix(g,g*vec3(1.45,1.22,.6),smoothstep(.52,.74,a0)*.6); s.n=normalize(s.n+vec3(leaf-.5,l2-.2,leaf-.5)*.95*hang); s.c=mix(br,g,hang); s.wrap=.35; s.sheen=.15*hang; } }
 else if(m==87){ float t=u.x/3.1,j=pkLine((.5-abs(fract(t)-.5))*3.1,.07,e.x),k=hash(vec2(floor(t),4.)),g=texture(noiseT,vec2(u.x*.11,u.y*.012)).r; s.c*=(.86+.14*k)*(.88+.22*g); s.c*=1.-.45*j; s.c*=mix(.78,1.,smoothstep(0.,2.,s.p.y)); s.wrap=.2; }
 else if(m==88){ vec3 side=normalize(vec3(-s.n.z,0.,s.n.x)); float a=u.x*.95+texture(noiseT,vec2(u.x*.02,u.y*.006)).b*5.,f=sin(a)*.6+sin(a*2.3+1.)*.3,soft=smoothstep(3.,.6,em); s.n=normalize(s.n+side*(cos(a)*.6+cos(a*2.3+1.)*.6)*.42*soft); s.c*=.92+.12*f*soft; s.wrap=.35; s.sheen=.18; }
 else if(m==89){ float a=texture(crowdT,u).r,near0; vec2 q=u*256.; float d=ktDots(q,near0); s.c=s.c*mix(a,smoothstep(.35,.6,a)*d*1.5,near0*.7)+vec3(.006,.005,.004)*(1.+2.*d*near0); s.glow=1.; }
 else if(m==91){ float r=(.5-abs(fract(u.x)-.5)),w=max(fwidth(u.x),1e-4),rib=smoothstep(.10+w,.07,r),ring=smoothstep(.06+fwidth(u.y*9.),.03,.5-abs(fract(u.y*9.)-.5)); s.c*=.80+.25*texture(noiseT,s.p.xz*.012).b+.10*texture(noiseT,s.p.xz*.05).g; s.c*=1.-.10*ring; s.c*=mix(1.,1.34,rib)*mix(1.,.62,smoothstep(.10,.13,r)*smoothstep(.22,.13,r)); s.glow=park[8].w; s.wrap=1.; }
 else if(m==92){ vec2 q=u*vec2(1.,14.),a=abs(fract(q)-.5),w=max(fwidth(q),vec2(1e-4)); float pane=smoothstep(.36+w.x,.36-w.x,a.x)*smoothstep(.34+w.y,.34-w.y,a.y),cross0=min(abs(a.x-a.y),1.),st=smoothstep(.05+w.x,.02,cross0)*.0; vec3 steel=s.c*(.75+.3*texture(noiseT,s.p.xz*.02).g),sky0=vec3(.93,.95,.96)*(.80+.25*hash(floor(q))); s.c=mix(steel,sky0,pane*(1.-st)); s.glow=mix(park[8].w*.8,1.,pane); s.wrap=1.; }
 else if(m==93){ vec2 q=s.p.xz/27.,a=abs(fract(q)-.5),w=max(fwidth(q),vec2(1e-4)); float seam=max(smoothstep(.50-.035-w.x,.50,a.x),smoothstep(.50-.035-w.y,.50,a.y)),pil=(.25-a.x*a.x)*(.25-a.y*a.y)*16.; s.c*=.80+.24*pil; s.c*=1.-.30*seam; s.c*=.96+.06*texture(noiseT,s.p.xz*.02).b; s.glow=park[8].w; s.wrap=1.; }
 else if(m==94){ vec2 p=s.p.xz; float a=texture(noiseT,p*vec2(.010,.030)+vec2(time*.004,time*.006)).b,b=texture(noiseT,p*vec2(.05,.13)+vec2(-time*.012,time*.01)).g; s.c*=.78+.30*a+.22*b; s.c=mix(s.c,vec3(.85,.92,.95),smoothstep(.64,.74,b*.75+a*.35)*.5); s.wrap=.3; s.sheen=.5; }
 else if(m==95){ float a=texture(noiseT,vec2(u.x*.16,u.y*.035-time*.38)).g,b=texture(noiseT,vec2(u.x*.41,u.y*.07-time*.62)).r,l=a*.65+b*.45; cover=smoothstep(.62-.34*wc.r,.80-.2*wc.r,l+.12)*smoothstep(0.,.25,wc.r); s.c=mix(lin(vec3(.70,.84,.92)),vec3(.96,.98,1.),smoothstep(.45,.75,l)); s.wrap=1.; s.glow=.35; s.occ=1.; }
 else if(m==96) ktSky(s);
 else if(m==97){ vec3 q=s.p; float a=texture(noiseT,q.xz*.009+q.y*.006).b,b=texture(noiseT,vec2(q.x+q.z*.4,q.y*1.6)*.030).g,k=texture(noiseT,vec2(q.x-q.z*.3,q.y*2.)*.075).g; s.c*=.52+.42*a+.32*b+.24*k; s.n=normalize(s.n+vec3(b-.5,k-.4,a-.5)*.55); s.wrap=.4; }
 else if(m==98){ float r=length(u),an=atan(u.x,u.y),w=max(em,.01),t=time/3600.+1.1; float tick=(.5-abs(fract(an*12./6.2831853+.5)-.5))*6.2831853/12.*r; vec3 c=s.c; float ink=smoothstep(.045+w,.03,tick)*step(.74,r)*step(r,.90); float a=t*6.2831853/12.,b=t*6.2831853; ink=max(ink,smoothstep(w,-w,pkSeg(u,vec2(0),vec2(sin(a),cos(a))*.50)-.055)); ink=max(ink,smoothstep(w,-w,pkSeg(u,vec2(0),vec2(sin(b),cos(b))*.76)-.038)); s.c=mix(c,vec3(.02),ink); if(r>1.) discard; }
 else if(m==99){ float t=u.x/1.75,w=e.x/1.75,q=abs(fract(t)-.5),gap=smoothstep(.44-w,.47+w*.5,q)*smoothstep(1.2,.3,w); s.c*=mix(mix(1.05,.42,gap),.93,smoothstep(.3,1.2,w)); s.wrap=.2; }
 else if(m==100){ float a=max(abs(u.x-.5)-.25,0.),w=max(fwidth(u.x),.004); vec3 c=mix(lin(vec3(.95,.94,.90)),lin(vec3(.80,.14,.16)),smoothstep(-w,w,abs(u.x-.5)-.25)); vec2 q=vec2(abs(u.x-.5)*2.,.5-u.y)*vec2(1.,1.)*2.2; float an=atan(q.x,q.y),r=length(q),lf=.36+.30*pow(abs(cos(an*2.5)),2.5)*smoothstep(3.14,1.,an); float k=max(r-lf,-(q.y+.42)); k=min(k,max(abs(q.x)-.05,abs(q.y+.55)-.25)); float kw=max(fwidth(r),.02); s.c=mix(c,lin(vec3(.80,.14,.16)),smoothstep(kw,-kw,k)); s.wrap=.7; s.sheen=.25; }
 else if(m==101){ float a=texture(parkB,u).r,w=max(fwidth(a),.08); s.c=mix(s.c,dot(s.c,vec3(.3,.6,.1))>.16?vec3(.015):vec3(.93),smoothstep(.5-w,.5+w,a)); s.wrap=.7; s.sheen=.25; }
 else if(m==102){ // bullpens: uv = feet along the fence and back from it; red = length / 256, green = depth / 64, blue 1 = carpet instead of grass; a pen shorter than 46 feet is all earth
  float l=wc.r*256.,dp=wc.g*64.,n=texture(noiseT,s.p.xz*.083).g,b=texture(noiseT,s.p.xz*.0171).b,y0=dp*.42; float k=min(min(length((u-vec2(l*.12,y0))*vec2(1.,.9))-5.,length((u-vec2(l*.88,y0))*vec2(1.,.9))-5.),min(length(u-vec2(l*.12+min(l*.3,34.),y0))-4.2,length(u-vec2(l*.88-min(l*.3,34.),y0))-4.2)); k=min(k,dp-1.4-u.y); float w=max(fwidth(k),.05),f=smoothstep(-w,w,k+(n-.5)*.8*(1.-wc.b))*step(46.,l); float st=pkWave(u.x/7.,.05+fwidth(u.x)*.1);
  vec3 g=mix(lin(park[1].rgb),lin(park[2].rgb),wc.b>.5?.5:st)*(.86+.26*b),d=lin(park[3].rgb)*mix(1.,.72,b)*(.85+.3*n); s.c=mix(d,g,f); s.wrap=.3; }
 else if(m==103){ float j=max(pkLine((.5-abs(fract(u.x/12.)-.5))*12.,.09,e.x),pkLine((.5-abs(fract(u.y/8.)-.5))*8.,.07,e.y)),k=texture(noiseT,vec2(u.x*.03,u.y*.008)).g,g=texture(noiseT,u*.09).r; s.c*=.78+.24*k+.12*g; s.c*=1.-.28*j; }
 else if(m==104){ float a=u.x*2.6,soft=smoothstep(.45,.14,e.x*2.6); vec3 side=normalize(vec3(-s.n.z,0.,s.n.x)+vec3(1e-4,0,0)); s.n=normalize(s.n+side*sin(a*6.2831853)*.35*soft); s.c*=.86+.16*texture(noiseT,u*.03).g; s.c*=1.-.16*smoothstep(.3,.0,abs(fract(a)-.5))*soft; s.wrap=.2; }
 else if(m==106){ // a wooden house: overlapping boards, white window frames
  float b=fract(u.y/.8),q=u.y-floor(u.y/10.2)*10.2,x=(fract(u.x/8.4)-.5)*8.4; s.c*=(.90+.12*b)*(.90+.14*texture(noiseT,u*.03).b); vec2 d=abs(vec2(x,q-6.2))-vec2(1.45,2.1); float k=max(d.x,d.y),w=max(em,.03); s.c=mix(s.c,lin(vec3(.94,.93,.88)),smoothstep(.42+w,.42-w,k)); float bar=min(abs(x),abs(q-6.2)); float gl=smoothstep(w,-w,k)*smoothstep(.10-w,.10+w,bar); s.c=mix(s.c,lin(vec3(.17,.23,.30)),gl); lamplit(s,vec2(floor(u.x/8.4),floor(u.y/10.2)),gl); }
 else if(m==107){ // a brick house: uv = windows, storeys; bricks as in 85
  vec2 f=u*vec2(8.6,10.),ew=max(fwidth(f),vec2(1e-4)); float e1=max(ew.x,ew.y),row=floor(f.y/.86); vec2 q=vec2(f.x/2.3+.5*mod(row,2.),f.y/.86),a=.5-abs(fract(q)-.5); float near0=smoothstep(.60,.12,e1),mor=max(smoothstep(.10,.04,a.x*2.3),smoothstep(.10,.04,a.y*.86))*near0,h=hash(floor(q)+3.); s.c*=mix(1.,.80+.38*h,near0)*(.84+.26*texture(noiseT,f*.013).b); s.c=mix(s.c,lin(vec3(.74,.67,.58)),mor*.55);
  vec2 z=vec2((fract(u.x)-.5)*8.6,fract(u.y)*10.-5.3),d=abs(z)-vec2(1.55,2.5); float k=max(d.x,d.y),w=max(e1,.03),up=step(0.,u.y); float sill=max(max(abs(z.x)-2.2,z.y-3.2),-z.y-3.1); s.c=mix(s.c,lin(vec3(.80,.75,.66)),smoothstep(w,-w,max(sill,-(abs(z.y)-2.5)))*up); s.c=mix(s.c,lin(vec3(.90,.88,.82)),smoothstep(.36+w,.36-w,k)*up);
  float bar=min(abs(z.x),abs(z.y)); vec3 glass=mix(lin(vec3(.15,.21,.28)),lin(vec3(.40,.53,.63)),smoothstep(-2.5,3.,z.y+z.x*.4)*.8); s.c=mix(s.c,mix(glass,lin(vec3(.90,.88,.82)),smoothstep(.13+w,.13-w,bar)),smoothstep(w,-w,k)*up); lamplit(s,floor(u),smoothstep(w,-w,k)*up*smoothstep(.13-w,.13+w,bar)); }
 else if(m==108){ s.c*=.88+.14*texture(noiseT,s.p.xz*.021).g+.05*texture(noiseT,s.p.xz*.11).r; s.glow=night>.5?.06:.30; s.wrap=.2; }       // a ceiling in the open air: some of the light that stands and field throw back, in its own colour
 " + Emblems.FlagGlsl + @" else if(m==105){ vec2 q=u/5.,a=abs(fract(q)-.5),w=max(fwidth(q),vec2(1e-4)); float bar=max(max(smoothstep(.055+w.x,.03,.5-a.x),smoothstep(.055+w.y,.03,.5-a.y)),smoothstep(.05+w.x,.02,abs(fract(q.x+q.y)-.5)*.7)); cover=mix(bar,.35,smoothstep(.3,.8,max(w.x,w.y))); s.wrap=.6; }
}
";
    }
}
