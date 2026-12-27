using System;
using System.Collections.Generic;

namespace RbiSeason.App
{
    /// <summary>
    /// The player model of the modern view: the cartridge's round men (one ball of a body, thick arms and legs, big cap, big shoes), modelled from smooth lofted profiles.
    /// Cloth sheets that meet (shirt and sleeve, trousers and leg) are pulled onto one common blended surface, so that no crease shows where they join.
    /// Skinning uses extra half-way bones at shoulders, elbows, hips, knees and in the back; they are worked out here from the 16 bones of the Rig.
    /// </summary>
    sealed class Body
    {
        public const string Glsl = Emblems.Glsl + Jersey.Glsl + @"uniform vec3 look[12];
// Player materials. 20 shirt, 21 arm and fist, 22 seat, 23 trouser leg, 24 head, 25 cap, 26 helmet, 27 brim, 28 shoe, 29 glove, 30 shin guard, 31 ball, 32 chest protector, 33 metal, 34 sole, 35 belt, 36 plain band, 37 sock, 38 catcher's cap, 39 bat.
// uv: angle round the part (0 = front) and height in feet of the modelling pose. face: mouth, eyes, umpire, piece of the picture with name and number (Jersey).
float ln(float d,float w){ float f=max(fwidth(d),1e-5); return clamp((w-abs(d))/f+.5,0.,1.)*min(1.,2.*w/f); }
float st(float d){ return clamp(d/max(fwidth(d),1e-5)+.5,0.,1.); }
float gs(float x,float w){ return exp(-x*x/(w*w)); }
vec3 ink(int i){ return lin(look[i]); }
vec3 tame(vec3 c){ return c*(1.-.33*max(c.r,max(c.g,c.b)))+.010; }
float fo(vec2 q){ return .5*sin(q.x+1.7*sin(q.y*.9))+.35*sin(q.x*2.+q.y*1.3+1.4*sin(q.y*1.7+1.)); }
void cloth(inout Surf s,vec2 q,float h){ float g=texture(noiseT,q*2.6).r-.5,w=texture(noiseT,q*.31).g-.5; s.c*=1.+.13*g+.07*w; s.n=bump(s.n,s.p,h,1.); s.occ*=clamp(1.+h*9.,.72,1.04); s.rough=.9; s.spec=.012; s.sheen=.28; s.wrap=.28; s.glow=0.; }
void leather(inout Surf s,vec2 q,float h){ vec2 qx=dFdx(q),qy=dFdy(q); float am=smoothstep(.10,.35,abs(qx.x*qy.y-qx.y*qy.x)/max(dot(qx,qx)+dot(qy,qy),1e-12))*smoothstep(3.6,1.5,length(fwidth(s.p))/max(length(fwidth(q)),1e-5)),g=mix(.45,texture(noiseT,q*1.1).a,am),w=(texture(noiseT,q*.23).g-.5)*am; s.c*=mix(.985,.90+.16*g+.22*w,1.-.75*smoothstep(.15,.55,dot(s.c,vec3(.33)))); s.n=bump(s.n,s.p,h+.004*g,1.); s.rough=.85; s.spec=.025; s.sheen=.10; s.wrap=.2; }
void skinny(inout Surf s){ s.rough=.7; s.spec=.02; s.sheen=.12; s.wrap=.40; s.glow=.32; }
void hard(inout Surf s){ s.rough=.92; s.spec=.022; s.sheen=.16; s.wrap=.30; }
float trunkR(float y){ float k=abs(y-2.64)/(y>2.64?1.60:1.18); return 1.53*pow(max(1.-pow(k,2.02),0.),.495); }

void playerSurf(int m,inout Surf s){ { vec3 o=normalize(wn); float nv=dot(o,s.v); if(nv<0.&&nv>-.5) s.n=normalize(o-(nv-.03)*s.v); }
 float a=s.uv.x,y=s.uv.y; vec3 trim=tame(ink(0)),shirt=tame(ink(3)),pants=tame(ink(4)),skin=ink(2)*.82; bool ump=face.z>.5;
 if(m==20){ float R=trunkR(y),x=sin(a)*R,fr=cos(a); s.c=shirt; float low=smoothstep(3.3,2.2,y),h=.015*low*fo(vec2(a*8.,y*2.2+a*2.))+.006*fo(vec2(a*5.+2.,y*2.6)); vec2 d=vec2((abs(a)-1.57)*R,y-3.15); float r=length(d),t=atan(d.y,d.x); h+=.013*exp(-r*r*1.6)*smoothstep(.2,.55,r)*sin(t*8.+r*5.);
  if(fr>0.){ if(!ump){ h*=mix(.45,1.,smoothstep(.1,.35,abs(x))); float lap=st(.105-abs(x)); h+=.010*lap; s.c*=1.-.30*ln(abs(x)-.105,.008)-.10*ln(abs(x)-.085,.004); for(int i=0;i<4;i++){ float b=length(vec2(x,y-2.52-.37*float(i))),e=st(.058-b); s.c=mix(s.c,trim*(b>.043?.75:1.12),e); s.c*=1.-.45*ln(b-.062,.007)-.5*e*st(.012-length(abs(vec2(x,y-2.52-.37*float(i)))-.016)); } }
   else { float v=(y-3.05)*.42; float in0=st(v-abs(x)); s.c=mix(s.c,tame(lin(vec3(.80,.86,.94))),in0); s.c=mix(s.c,vec3(.012,.013,.02),in0*st(.075+.03*(3.9-y)-abs(x))); s.c*=1.-.5*ln(abs(x)-v,.012); float lp=ln(abs(x)-v-.16-.10*sin((y-3.0)*2.2),.010)*step(3.08,y); s.c*=1.-.45*lp; h+=.012*st(v+.16+.10*sin((y-3.0)*2.2)-abs(x))*step(3.08,y); for(int i=0;i<2;i++){ float b=length(vec2(x,y-2.45-.30*float(i))); s.c=mix(s.c,vec3(.10,.10,.11),st(.05-b)); } } }
  else if(!ump) s.c*=1.-.13*ln(y-3.62-.05*x*x,.007); s.c*=1.-.14*ln(abs(a)-1.57,.005)*step(y,3.0); sewn(a,y,R,s,h); cloth(s,vec2(a*1.35,y),h); float up=st(y-4.06+.11*gs(a,.42)); if(up>0.){ s.c=mix(s.c,skin,up); if(up>.5){ skinny(s); s.n=normalize(wn); s.occ*=.8; } } }
 else if(m==21){ if(y>8.){ s.c=skin; skinny(s); return; } if(y<4.){ float cap=.60+.24*cos(a),hem=ump?0.:st(y-cap),h=0.; vec3 up=mix(shirt,trim,hem); up*=1.-.22*ln(y-cap,.009)-.12*ln(y-cap+.05,.004)*hem; h=.012*(1.-hem)+.017*gs(y-.88,.24)*fo(vec2(a*2.,(y-.88)*14.))+.007*fo(vec2(a*3.,y*5.))-.010*ln(y-1.105,.012); up*=1.-.25*ln(y-1.105,.008); s.c=up; cloth(s,vec2(a*.5,y),h); }
  else { y-=5.; float slv=ump?st(1.45-y):0.; float al=y-1.76,rr=sqrt(max(.281-al*al,0.)),pm=cos(a)*rr,th=sin(a)*rr,ph=atan(pm,al),k=smoothstep(-.45,.05,ph)*smoothstep(2.2,1.6,ph)*step(1.45,y),g=0.; for(int i=0;i<3;i++) g+=gs(th-.13+.17*float(i),.030); g*=k; s.c=skin*(1.-.30*g); s.c*=mix(vec3(1),vec3(1.03,.92,.88),.7*gs(ph+.55,.30)*step(.05,al)*(1.-g)); s.n=bump(s.n,s.p,-.034*g,1.); skinny(s); s.occ*=mix(.62,1.,smoothstep(1.19,1.30,y)); if(ump){ Surf t=s; t.c=shirt*(1.-.4*ln(y-1.40,.008)); t.occ=1.; t.n=normalize(wn); cloth(t,vec2(a*.5,y),.010*fo(vec2(a*2.,y*13.))); if(slv>.5){ vec3 k2=mix(s.c,t.c,slv); s=t; s.c=k2; } else s.c=mix(s.c,t.c,slv); } } }
 else if(m==22||m==23){ s.c=pants; float R=m==22?trunkR(y):.68,h; if(m==22){ h=.013*smoothstep(1.6,2.1,y)*fo(vec2(a*9.,y*2.+1.))+.012*gs(y-1.60,.25)*fo(vec2(a*3.,y*8.)); float bx=(abs(a)-2.55)*R; if(cos(a)<0.) s.c*=1.-.22*ln(y-1.80-.05*cos(bx*6.),.008)*step(abs(bx),.26); else { float f=sin(a)*R; s.c*=1.-.2*ln(f-.02-.10*smoothstep(1.5,1.7,y),.006)*step(1.5,y); } }
  else { h=.015*gs(y-1.05,.20)*fo(vec2(a*2.,y*15.))+.012*gs(y-1.60,.2)*fo(vec2(a*2.+1.,y*9.)); h-=.008*ln(y-.70,.010); s.c*=1.-.22*ln(y-.70,.007); }
  float du=smoothstep(.45,.75,texture(noiseT,vec2(a*.16,y*.35)).b+.25*texture(noiseT,vec2(a*.6,y)).g)*smoothstep(1.35,.70,y); s.c=mix(s.c,vec3(.30,.17,.09)*(.35+dot(s.c,vec3(.9))),.22*du); cloth(s,vec2(a*R,y),h); }
 else if(m==24){ if(y>5.){ float r=length(vec2(a*.9+.12,(y-10.)*.85)); s.c=skin*mix(vec3(.62,.46,.42),vec3(1),smoothstep(.18,.62,r)); skinny(s); return; } vec3 q=vec3(sin(a)*cos(y)*1.03,sin(y),cos(a)*cos(y)); float x=abs(q.x); s.c=skin; skinny(s); s.glow=.86;
  if(cos(a)>0.){ s.c=mix(s.c,s.c*vec3(1.08,.72,.66),.55*exp(-(pow((x-.56)/.20,2.)+pow((q.y+.42)/.15,2.)))); s.c*=mix(vec3(1),vec3(1.05,.90,.87),gs(length(vec2(q.x,q.y+.35)),.13));
   float wl=clamp(-face.x-1.,0.,1.3); vec3 dry=s.c,ink0=vec3(.018,.012,.011)*smoothstep(0.,.20,s.c.r); float op=clamp(face.y,0.,1.),ey=(q.y+.20)/max(.205*op,.03),ex=(x-.27)/.108,e=length(vec2(ex,ey)),ed=st((1.-e)*.1); vec3 ec=ink0; float hl=st(.030-length(vec2(q.x-(q.x>0.?.27:-.27)+.034,q.y+.20-.085*op)))*step(.5,op); ec=mix(ec,vec3(.80),hl); s.c=mix(s.c,s.c*.80,st((1.22-e)*.1)*.35); s.c=mix(s.c,ec,ed); if(ed>.5){ s.spec=.05; s.rough=.4; }
   float by=q.y-.075+.9*(x-.26)*(x-.26)+face.x*-.03*step(face.x,0.)*(1.-x*3.); s.c=mix(s.c,ink(7)*1.3,.85*ln(by,.024)*st(.125-abs(x-.27)));
   float mo=face.x,cv=mix(.95,1.2,max(mo,0.))-max(-mo,0.)*1.7,mw=.17+.05*max(mo,0.),my=-.60+cv*q.x*q.x,o=.17*max(mo-.25,0.)*(1.-pow(min(x/mw,1.),2.)); float li=ln(q.y-my,.013)*st(mw-x); s.c=mix(s.c,min(vec3(.20,.045,.035),s.c*.42),.85*li); if(mo>.25){ float in0=st(my-q.y)*st(q.y-my+o)*st(mw-x); s.c=mix(s.c,q.y<my-o*.6?vec3(.55,.12,.10):vec3(.16,.02,.02),in0); }
   if(wl>0.){ // wailing: eyes squeezed shut, tears running down the cheeks, a big round mouth
    vec3 c=dry*mix(vec3(1),vec3(1.06,.70,.62),.75*exp(-(pow((x-.50)/.26,2.)+pow((q.y+.34)/.22,2.)))); c*=mix(vec3(1),vec3(1.05,.72,.66),gs(length(vec2(q.x,q.y+.33)),.15));
    float xs=.31+.15*smoothstep(-.12,-.52,q.y)-.05*smoothstep(-.6,-.95,q.y),ws=.060+.030*smoothstep(-.12,-.5,q.y),dw=abs(x-xs),on=st(-.10-q.y)*st(ws+.022-dw); vec3 wet=mix(vec3(.10,.33,.72),mix(vec3(.50,.80,1.),vec3(1),.85*smoothstep(.32,.10,abs(fract(q.y*2.3+time*3.75)-.5))),st(ws-.008-dw)); c=mix(c,wet,on);
    float u=clamp((x-.16)/.25,0.,1.),dl=abs(abs(q.y+.09)-.125*u)*.89; c=mix(c,ink0,st(.040-dl)*st(x-.13)*st(.42-x)); c=mix(c,ink(7)*1.3,.9*ln(q.y-.215+.42*(x-.14),.030)*st(.15-abs(x-.29)));
    float mw2=.29*min(wl,1.)*(.8+.2*wl),mh=.27*wl,dy=q.y+.575,mm=pow(x/max(mw2,.01),2.3)+pow(abs(dy)/max(dy>0.?mh*.80:mh,.01),2.3),ins=st((1.-mm)*.12); c=mix(c,vec3(.13,.012,.016),ins); float tg=length(vec2(x/(mw2*.66),(dy+mh*.62)/(mh*.44))); c=mix(c,vec3(.60,.12,.13),ins*st((1.-tg)*.08));
    s.c=mix(s.c,c,min(1.,wl*2.5)); } }
  float aa=abs(a),hr=st(q.y-mix(-.12,-.55,smoothstep(1.55,2.15,aa))-.018*sin(aa*17.))*st(aa-1.24); vec3 hc=ink(7)*(.75+.7*texture(noiseT,vec2(a*2.5,y*.18)).r); s.c=mix(s.c,hc,hr); if(hr>.5){ s.sheen=.25; } s.occ*=smoothstep(-1.15,-.78,q.y)*.45+.55; }
 else if(m==25){ s.c=trim; float R=sqrt(max(1.-pow(max(y-5.28,0.)/.97,2.25),0.))*1.095,k=(fract(a/1.0472+.5)-.5)*1.0472*R,h=-.010*gs(k,.016); s.c*=1.-.32*ln(k,.007)-.13*ln(abs(k)-.045,.004)*step(y,6.15); float ed=ln(y-5.33,.006); s.c*=1.-.25*ed; float ka=(fract(a/1.0472)-.5)*1.0472*R; s.c*=1.-.6*st(.026-length(vec2(ka,y-5.94))); h+=.006*st(.045-length(vec2(ka,y-5.94))); cloth(s,vec2(a*1.1,y),h); s.sheen=.35; }
 else if(m==27){ s.c=trim; float d=0.; for(int i=1;i<6;i++) d+=ln(y-float(i)*.165,.012); s.c*=1.-.14*d; cloth(s,vec2(a*1.1,y*.6),-.004*d); if(s.n.y<-.1) s.c*=.72; }
 else if(m==26){ s.c=trim; hard(s); float aa=abs(a),e=length(vec2((aa-1.50)*1.08,y-4.82)); s.c*=1.-.86*st(.13-e); s.n=bump(s.n,s.p,.02*st(.17-e),1.); s.c*=1.-.3*ln(e-.17,.008); s.c*=.97+.06*texture(noiseT,vec2(a*.9,y)).r; }
 else if(m==38){ s.c=trim; float x=sin(a)*1.13*sqrt(max(1.-pow((y-5.1)/1.13,2.),0.)),h=0.; cloth(s,vec2(a*1.1,y),0.); float v=st(.085-abs(x))*step(cos(a),0.)*step(5.05,y),z=st(.060-abs(y-5.10-.06*cos(a)))*step(cos(a),.55),j=st(.20-length(vec2(x,(y-5.07)*1.25)))*step(cos(a),0.); float b=max(max(v,z),j); s.c=mix(s.c,shirt*.95,b); s.n=bump(s.n,s.p,.02*b,1.); s.c*=1.-.3*max(ln(abs(x)-.085,.008)*step(5.12,y)*step(cos(a),0.),ln(abs(y-5.10-.06*cos(a))-.060,.007)*(1.-v)*(1.-j)*step(cos(a),.55)); }
 else if(m==28){ s.c=trim; float x=cos(a),up=sin(a),h=0.; float tc=y-1.02+.30*x*x; s.c*=1.-.35*ln(tc,.010)-.15*ln(tc+.05,.005); h+=.012*st(tc); float hc=y+.42-.18*up; s.c*=1.-.30*ln(hc,.010); h+=.010*st(-hc);
  float lz=st(y-.40)*st(.93-y)*step(0.,up); float w=.44-.20*(y-.40); s.c*=1.-.32*ln(abs(x)-w-.10,.012)*lz; s.c*=1.-.22*st(w-abs(x))*lz; float n=(y-.545)/.125,f=abs(fract(n)-.5),l=st(.27-f)*st(w+.02-abs(x))*st(y-.545)*st(.92-y)*step(0.,up); s.c=mix(s.c,tame(vec3(.86,.85,.80)),l); h+=.02*l*(1.-f*f*6.); float en=sqrt(max(1.-pow((y-.4)/1.12,2.),0.)); leather(s,vec2(x*.5*en,y-.4*up*en),h); s.occ*=mix(.7,1.,smoothstep(.10,.45,up+.6)); }
 else if(m==29){ float k=floor((y+3.)/10.); y-=k*10.; vec3 lea=tame(ink(5)),lace=tame(lin(vec3(.87,.67,.41))),inn=mix(lea,lace,.17); s.c=lea; float h=0.; vec2 q=vec2(a*.15,y);
  if(k<2.5){ float d=k<.5?abs(sin(a)):k<1.5?sin(a):-sin(a); float fr=smoothstep(-.1,.6,-cos(a)); s.c=mix(lea,inn,fr)*mix(1.,mix(.30,.52,fr),smoothstep(mix(.70,.80,fr),.97,d)*smoothstep(1.,.86,y)); }
  else if(k<3.5){ q=vec2(a,y); vec2 z=vec2((a-.10)/.36,(y-.36)/.30); float r=length(z); s.c=mix(inn,lea,smoothstep(.52,.85,abs(a)))*mix(.50,1.,smoothstep(.1,1.15,r)); float c=length(vec2(a-.05,(y-.42)*.90))-.46,f=smoothstep(.46,.16,y); s.c*=1.-.42*f*max(gs(c,.022),ln(c,.012)); h=-.035*f*gs(c,.035); float u=a/.115,e=length(vec2(max(abs(fract(u)-.5)*.115-.024,0.),y+.140-.04*a*a))+.1*step(.345,abs(a)); s.c=mix(s.c,lace,st(.016-e)); h+=.012*gs(e,.018); }
  else if(k<4.5){ q=vec2(a,y); float e=pow(abs(a+.05)/.33,2.4)+pow(abs(y-.13)/.145,2.4); if(e<1.){ s.c=skin; skinny(s); s.occ*=mix(1.,.62,smoothstep(.45,1.,e)); return; } }
  else if(k<5.5){ s.c=lace; q=vec2(a*.03,y*.3); } else if(k<6.5){ s.c*=.86; q=vec2(a*.05,y*.35); } else if(k<7.5) s.c*=.42;
  else if(k<8.5){ q=vec2(a*.17,y); float e=length(vec2(max(abs(a-1.9)-.34,0.)*.17,abs(fract(y/.17)-.5)*.17)); s.c*=1.-.38*st(.011-e); h=-.008*gs(e,.016); } else if(k<9.5){ q=vec2(a,y); float r=length(vec2((a-.04)/.5,(y-.42)/.5)); s.c=inn*mix(.50,.95,smoothstep(.1,1.1,r)); }
  else if(k<10.5){ q=vec2(a*.25,y); float d=abs(fract(a)-.5); d=a<0.||a>3.?1.:d; s.c=inn*(1.-.45*gs(d,.09))*mix(.78,1.,smoothstep(.05,.45,y)); } else { q=vec2(a*.06,y*.4); s.c*=.92*(1.-.35*smoothstep(.72,1.,abs(a))); }
  leather(s,q*1.2,h); }
 else if(m==30){ s.c=trim; hard(s); float g=ln(y-.92,.012)+ln(y-.78,.012); s.c*=1.-.35*g*st(.75-abs(a)); s.c*=1.-.3*ln(length(vec2(a*.9,(y-1.22)*1.15))-.19,.010); s.c*=1.-.35*ln(abs(a)-.86,.010); s.n=bump(s.n,s.p,-.012*g,1.); }
 else if(m==31){ s.c=tame(ink(9)); vec3 q=vec3(sin(a)*sin(y*3.1416),cos(y*3.1416),cos(a)*sin(y*3.1416)); float f=q.x*q.x-q.y*q.y-.85*q.z; s.c=mix(s.c,vec3(.55,.03,.03),ln(f,.075)*(.55+.45*step(.4,fract(atan(q.y,q.x)*5.)))); s.rough=.7; s.spec=.03; s.wrap=.45; s.glow=.34; }
 else if(m==32){ float u=abs(a),top=3.52+.33*smoothstep(.05,.52,u)-.12*smoothstep(.6,1.,u),h=2.02+(top-2.02)*y,e=min((1.-u)*1.5,min(h-2.02,top-h)); s.c=mix(shirt*.93,trim,st(.12-e)); float qx=(h-2.02)/.263; qx=abs(fract(qx+.5)-.5)*.263; s.c*=1.-.35*ln(qx,.009)*st(e-.125); s.c*=1.-.30*ln(e-.125,.010); s.occ*=mix(.75,1.,smoothstep(0.,.05,qx)); cloth(s,vec2(a*1.5,h),.005*fo(vec2(a*9.,h*5.))); }
 else if(m==33){ s.c=tame(ink(10)); s.rough=.4; s.spec=.22; s.wrap=.1; }
 else if(m==34){ s.c=mix(tame(ink(8)),vec3(.05,.045,.045),st(.052-y)); s.c*=1.-.25*ln(y-.135,.006); s.c=mix(s.c,vec3(.24,.13,.07),.30*smoothstep(.35,.75,texture(noiseT,s.p.xz*.21).g)); s.rough=.8; s.spec=.02; s.wrap=.2; }
 else if(m==35){ s.c=trim; float R=1.34; s.c*=1.-.18*ln(abs(y-2.10)-.055,.006); leather(s,vec2(a*R,y),0.); float lp=(fract((a+.35)/.6981)-.5)*.6981*R,l=st(.060-abs(lp))*step(.30,abs(a)); s.c=mix(s.c,pants,l); s.c*=1.-.35*ln(abs(lp)-.062,.008)*step(.30,abs(a)); if(cos(a)>0.){ float x=sin(a)*R; vec2 b=abs(vec2(x,y-2.095))-vec2(.17,.072); float d=max(b.x,b.y); vec3 g=lin(vec3(.80,.70,.42)); if(ump) g=lin(vec3(.62,.63,.66)); s.c=mix(s.c,g,st(-d)*st(d+.036)); s.c=mix(s.c,g,ln(y-2.095,.014)*st(.12-abs(x-.04))); if(d<0.&&d>-.036){ s.spec=.18; s.rough=.45; } s.c*=1.-.4*ln(d,.007); } }
 else if(m==36){ s.c=tame(lin(wc)); cloth(s,vec2(a*.6,y*.5),0.); }
 else if(m==37){ s.c=trim; s.c*=.94; cloth(s,vec2(a*.6,y),.004*sin(a*48.)); }
 else if(m==39){ float g=texture(noiseT,vec2(a*.10+.02*sin(y*2.),y*.045)).g,f=texture(noiseT,vec2(a*.45,y*.03)).r; s.c=lin(look[6])*(.70+.42*g+.16*f); s.c*=.86; s.rough=.55; s.spec=.05; s.wrap=.2; float t=st(.98-y)*st(y-.075); float sp=abs(fract(y*7.+a/6.28319)-.5); s.c=mix(s.c,trim*mix(.72,1.05,smoothstep(.0,.16,sp)),t); if(t>.5){ s.n=bump(s.n,s.p,.010*smoothstep(0.,.16,sp),1.); s.spec=.02; s.sheen=.2; s.rough=.85; } s.c*=1.-.35*ln(y-.98,.012); s.c*=1.-.28*ln(y-2.05,.010)-.28*ln(y-2.10,.006); }
 emblem(m,a,y,s);
}
";

        // Colour slots: 0 trim, 1 dark trim, 2 skin, 3 shirt, 4 trousers, 5 leather, 6 wood, 7 hair, 8 sole, 9 white, 10 metal, 11 straps
        // Upper bones: 0 hip 1 back 2 chest 3 head, left 4 shoulder 5 upper arm 6 elbow 7 forearm, right 8-11, 12 glove fingers 13 glove thumb 14 neck 15 hand of the glove. Lower: 0-2 the same, left 3 hip joint 4 thigh 5 knee 6 shin 7 ankle 8 foot, right 9-14, 15 bat or ball.
        const int Upper = 0, Lower = 1; const double BeltY = 2.10;

        sealed class Kit { public Skin Trunk, Head, Ears, Cap, Helmet, CatcherHat, Mask, Vest, ArmL, ArmR, StumpL, StumpR, Glove, Mitt, Ball, Legs, Shins, Bat; public int Count; }
        readonly Kit fine, light;
        public Body(Render r) { fine = Make(1); light = Make(.5); }

        // ------------------------------------------------------------------ shapes that the parts share

        static double Sm(double a, double b, double x) { double t = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }
        static double Gs(double x, double w) { return Math.Exp(-x * x / (w * w)); }
        const double RX = 1.53, RZ = 1.46, Mid = 2.64, Up = 1.60, Lo = 1.18, Egg = 2.02;
        /// <summary>Half width of the trunk at a height.</summary>
        static double TrunkR(double y) { double k = Math.Abs(y - Mid) / (y > Mid ? Up : Lo); return k >= 1 ? 0 : RX * Math.Pow(1 - Math.Pow(k, Egg), 1 / Egg); }
        static double Belly(double y) { return .07 * Gs(y - 2.35, .7) - .05 * Gs(y - 3.7, .7); }
        static Vec TrunkAt(double a, double y, double r) { return new Vec(Math.Sin(a) * r, y, Math.Cos(a) * r * RZ / RX + Belly(y)); }
        static double TrunkF(Vec p) { double z = (p.Z - Belly(p.Y)) * RX / RZ, q = Math.Sqrt(p.X * p.X + z * z) / RX, h = Math.Abs(p.Y - Mid) / (p.Y > Mid ? Up : Lo); return Math.Pow(Math.Pow(q, Egg) + Math.Pow(h, Egg), 1 / Egg) - 1; }
        static double Trunk(Vec p) { const double e = .01; double f = TrunkF(p), x = TrunkF(p + new Vec(e, 0, 0)) - f, y = TrunkF(p + new Vec(0, e, 0)) - f, z = TrunkF(p + new Vec(0, 0, e)) - f; return f / Math.Max(.2, Math.Sqrt(x * x + y * y + z * z) / e); }
        static double Rod(Vec p, Vec a, Vec b, double r) { Vec d = b - a; double t = Math.Max(0, Math.Min(1, Vec.Dot(p - a, d) / Vec.Dot(d, d))); return (p - (a + d * t)).Length - r; }
        const double ArmR0 = .44, ArmT0 = .17, LegR0 = .69, LegT0 = .32;
        /// <summary>Only the shoulder end of the arm: below it arm and trunk are free of each other.</summary>
        static double Arm(Vec p, bool r) { Vec s = r ? Rig.ShoulderR : Rig.ShoulderL; Vec d = (Rig.ElbowAt(r) - s).Unit; return Rod(p, s + d * ArmT0, s + d * (ArmT0 + .16), ArmR0); }
        static double Leg(Vec p, bool r) { Vec h = r ? Rig.HipR : Rig.HipL; return Rod(p, h + new Vec(0, -LegT0, 0), h + new Vec(0, -1.1, 0), LegR0) + 2 * Sm(1.80, 2.06, p.Y); }

        // ------------------------------------------------------------------ skin weights: a function of the place only, so that sheets lying on each other move together

        static void Spine(Vec p, float[] w, double k) { double s = Sm(1.55, 3.65, p.Y); w[0] += (float)(k * Math.Max(0, 1 - 2 * s)); w[1] += (float)(k * (1 - Math.Abs(2 * s - 1))); w[2] += (float)(k * Math.Max(0, 2 * s - 1)); }
        static void Three(float[] w, int a, int b, int c, double s, double k) { if (a >= 0) w[a] += (float)(k * Math.Max(0, 1 - 2 * s)); w[b] += (float)(k * (1 - Math.Abs(2 * s - 1))); w[c] += (float)(k * Math.Max(0, 2 * s - 1)); }
        /// <summary>The same for the elbow, with a rounder course: no corner where the bend is sharpest.</summary>
        static void Elbow(float[] w, int a, double t, double k) { double s = Sm(.42, 1.30, t), m = 1 - Math.Abs(2 * s - 1); m = m * (2 - m); w[a + 1] += (float)(k * m); w[s < .5 ? a : a + 2] += (float)(k * (1 - m)); }
        static double AlongArm(Vec p, bool r) { Vec d = (r ? Rig.ElbowAt(true) - Rig.ShoulderR : Rig.ElbowAt(false) - Rig.ShoulderL).Unit; return Vec.Dot(p - (r ? Rig.ShoulderR : Rig.ShoulderL), d); }
        static void ShirtW(Vec p, float[] w)
        {
            bool r = p.X >= 0; double t = Trunk(p), s = Sm(-.27, .55, t - Arm(p, r)), chest = Math.Max(0, 1 - 2 * s); int b = r ? 8 : 4; if (chest > 0) Spine(p, w, chest); w[b] += (float)(1 - Math.Abs(2 * s - 1)); if (s > .5) Elbow(w, b + 1, AlongArm(p, r), 2 * s - 1);
        }
        /// <summary>Thigh, knee, shin; towards the hem half of the ankle's turn, so that the trousers stay clear of the shoe.</summary>
        static void LegChain(Vec p, float[] w, int b, double k) { double e = Sm(1.0, .60, p.Y); if (e < 1) Three(w, b + 1, b + 2, b + 3, Sm(1.42, .70, p.Y), k * (1 - e)); w[b + 4] += (float)(k * e); }
        static void TrouserW(Vec p, float[] w)
        {
            double t = Trunk(p), l = Sm(-.32, .32, t - Leg(p, false)), r = Sm(-.32, .32, t - Leg(p, true)); if (p.X > .15) l = 0; if (p.X < -.15) r = 0; double sum = l + r; if (sum > 1) { l /= sum; r /= sum; } double hip = 1;
            for (int i = 0; i < 2; i++) { double s = i == 0 ? l : r; int b = i == 0 ? 3 : 9; if (s <= 0) continue; double half = s < .5 ? 2 * s : 2 - 2 * s, full = Math.Max(0, 2 * s - 1); half *= sum > 1 ? .5 + .5 / sum : 1; hip -= half + full; w[b] += (float)half; LegChain(p, w, b, full); } if (hip > 0) Spine(p, w, hip);
        }
        static Loft.Weigh One(int b) { return delegate(Vec p, float[] w) { w[b] = 1; }; }

        // ------------------------------------------------------------------ the parts

        static Kit Make(double q)
        {
            Kit k = new Kit(); k.Trunk = Part(k, q, Shirt); k.Head = Part(k, q, HeadPart); k.Ears = Part(k, q, EarPart); k.Cap = Part(k, q, CapPart); k.Helmet = Part(k, q, HelmetPart); k.CatcherHat = Part(k, q, CatcherHatPart); k.Mask = Part(k, q, MaskPart); k.Vest = Part(k, q, VestPart);
            k.ArmL = Part(k, q, delegate(Loft l) { ArmPart(l, false, true); }); k.ArmR = Part(k, q, delegate(Loft l) { ArmPart(l, true, true); }); k.StumpL = Part(k, q, delegate(Loft l) { ArmPart(l, false, false); }); k.StumpR = Part(k, q, delegate(Loft l) { ArmPart(l, true, false); });
            k.Glove = Part(k, q, delegate(Loft l) { GlovePart(l, false); }); k.Mitt = Part(k, q, delegate(Loft l) { GlovePart(l, true); }); k.Ball = Part(k, q, delegate(Loft l) { l.Ellipsoid(new Vec(), .2, .2, .2, 28, 16, One(15), 9, 31); }); k.Legs = Part(k, q, LegsPart); k.Shins = Part(k, q, ShinsPart); k.Bat = Part(k, q, BatPart); return k;
        }
        static Skin Part(Kit k, double q, Action<Loft> make) { Loft l = new Loft(); l.Fine = q; make(l); k.Count += l.V.Count / 54; if (Report != null) Report.Add(make.Method.Name + " " + l.V.Count / 54); return new Skin(l.V.ToArray(), l.V.Count); }
        public static List<string> Report = new List<string>();

        /// <summary>Shirt with the belt line, belt, collar and neck.</summary>
        static void Shirt(Loft l)
        {
            double br = TrunkR(BeltY); List<double> d = new List<double>(); d.AddRange(new double[] { BeltY - .03, br - .12, BeltY - .02, br - .05, BeltY + .005, br + .015, BeltY + .06, br + .055 }); for (int i = 0; i <= 32; i++) { double y = 2.24 + (4.12 - 2.24) * Math.Sin(i / 32.0 * Math.PI / 2); d.Add(y); d.Add(TrunkR(y) + .035 * Gs(y - 2.24, .3)); } d.AddRange(new double[] { 4.14, .53, 4.13, .46, 4.0, .42 });
            Prof f = new Prof(d); l.Sheet(delegate(double a, double s) { double y, r; f.At(s, out y, out r); return TrunkAt(a, Dip(a, y), r); }, l.Ring(60), f.Rings(l.Many(22)), delegate(double a, double s) { double y, r; f.At(s, out y, out r); return new Vec(a, y, 0); }, ShirtW, 3, 20, Trunk, delegate(Vec p) { return Arm(p, p.X >= 0); }, .20, new Vec(0, 2.6, 0), .3, true);
            Prof b = new Prof(new double[] { BeltY - .10, br - .10, BeltY - .10, br, BeltY - .085, br + .030, BeltY - .05, br + .045, BeltY + .03, br + .062, BeltY + .055, br + .055, BeltY + .07, br - .04 });
            l.Sheet(delegate(double a, double s) { double y, r; b.At(s, out y, out r); double e = 1 - Math.Min(1, Math.Abs(a) / .17); r += .03 * Sm(0, .12, e) * Sm(br, br + .04, r); return TrunkAt(a, Dip(a, y), r); }, l.RingAt(56, 0, .2), b.Rings(l.Many(6)), delegate(double a, double s) { double y, r; b.At(s, out y, out r); return new Vec(a, y, 0); }, delegate(Vec p, float[] w) { Spine(p, w, 1); }, 0, 35, null, null, 0, new Vec(0, 2.1, 0));
            // collar: a round band lying on the shoulders, open to a small V in front
            l.Sheet(delegate(double a, double s) { double w = s * 2 * Math.PI, v = Gs(a, .42), y = 4.07 - .11 * v, r = TrunkR(y) + .015; return TrunkAt(a, y + Math.Sin(w) * .085 - Math.Cos(w) * .035, r + Math.Cos(w) * .05 - Math.Sin(w) * .055); }, l.Ring(44), l.Even(8), delegate(double a, double s) { return new Vec(a, s, 0); }, ShirtW, 0, 36, null, null, 0, null);
            Prof n = new Prof(new double[] { 3.8, .50, 4.4, .50 }); l.Sheet(delegate(double a, double s) { double y, r; n.At(s, out y, out r); return new Vec(Math.Sin(a) * r, y, Math.Cos(a) * r - .02); }, l.Ring(24), l.Even(3), delegate(double a, double s) { return new Vec(a, -1.2, 0); }, delegate(Vec p, float[] w) { double s = Sm(3.8, 4.35, p.Y); w[2] = (float)(1 - s); w[14] = (float)s; }, 2, 24, null, null, 0, new Vec(0, 4.1, 0));
        }
        /// <summary>The belt line sinks a little under the belly.</summary>
        static double Dip(double a, double y) { return y - .07 * Math.Cos(a) * Gs(y - BeltY, .5); }

        const double HeadY = 5.08;
        static void HeadPart(Loft l)
        {
            Vec c = new Vec(0, HeadY, 0); l.Sheet(delegate(double a, double s) { double e = -Math.PI / 2 + s * 2.15; double k = 1 + .06 * Gs(e + 1.0, .55) + .085 * Gs(Math.Sqrt(a * a * 1.1 + (e + .36) * (e + .36)), .125) + .022 * (Gs(a - .62, .38) + Gs(a + .62, .38)) * Gs(e + .5, .3); return c + new Vec(Math.Sin(a) * Math.Cos(e) * 1.03, Math.Sin(e), Math.Cos(a) * Math.Cos(e) * 1.01) * k; },
                l.RingAt(50, 0, .35), l.Even(26), delegate(double a, double s) { return new Vec(a, -Math.PI / 2 + s * 2.15, 0); }, One(3), 2, 24, null, null, 0, c);
        }
        static void EarPart(Loft l)
        {
            for (int i = -1; i <= 1; i += 2) { int q = i; Vec o = new Vec(q * 1.015, HeadY - .24, -.05); l.Sheet(delegate(double a, double s) { double e = s * Math.PI, x = Math.Cos(e), r = Math.Sin(e); Vec d = new Vec(x * .10 - .06 * Gs(r, .5) * Math.Max(0, x), Math.Sin(a) * r * .235, Math.Cos(a) * r * .175); return o + new Vec(q * (d.X * .9 - d.Z * .45), d.Y, d.X * .45 + d.Z * .9); }, l.Ring(16), l.Even(9), delegate(double a, double s) { return new Vec(Math.Cos(a) * Math.Sin(s * Math.PI), 10 + Math.Sin(a) * Math.Sin(s * Math.PI), 0); }, One(3), 2, 24, null, null, 0, o); }
        }

        const double CapR = 1.095;
        static void CapPart(Loft l)
        {
            List<double> d = new List<double>(); d.AddRange(new double[] { 5.29, 1.0, 5.245, 1.05, 5.245, CapR - .012, 5.28, CapR }); for (int i = 1; i <= 26; i++) { double t = i / 26.0 * Math.PI / 2, n = 2.0 / 2.25; d.Add(5.28 + .97 * Math.Pow(Math.Sin(t), n)); d.Add(CapR * Math.Pow(Math.Cos(t), n)); }
            Prof f = new Prof(d); l.Sheet(delegate(double a, double s) { double y, r; f.At(s, out y, out r); double up = Sm(5.23, 5.48, y) * Sm(6.27, 5.85, y); r += .035 * up * Gs(a, .75); return new Vec(Math.Sin(a) * r, CapTilt(a, y), Math.Cos(a) * r * .985); }, l.Ring(54), f.Rings(l.Many(16)), delegate(double a, double s) { double y, r; f.At(s, out y, out r); return new Vec(a, y, 0); }, One(3), 0, 25, null, null, 0, new Vec(0, 5.4, 0));
            l.Ellipsoid(new Vec(0, 6.25, 0), .085, .045, .085, 14, 7, One(3), 0, 36); Brim(l, 5.275, 1.055, 1.20, .52, .06);
        }
        /// <summary>The cap sits a little lower at the back.</summary>
        static double CapTilt(double a, double y) { return y + .05 * Math.Cos(a) * Sm(6.2, 5.24, y); }
        static void Brim(Loft l, double y0, double r, double wide, double len, double lift)
        {
            l.Sheet(delegate(double u, double s) { double w = s * 2 * Math.PI, v = .5 - .5 * Math.Cos(w), al = u * wide, L = len * Math.Pow(Math.Max(0, 1 - u * u), .55), th = .035 * Math.Sign(Math.Sin(w)) * Math.Pow(Math.Abs(Math.Sin(w)), .55) * (.35 + .65 * Math.Pow(Math.Max(0, 1 - u * u), .3)), x = Math.Sin(al) * (r + .10 * v * (1 - u * u)), z = Math.Cos(al) * r * .985 - .06 + (L + .06) * v; return new Vec(x, y0 - .035 + .05 * Math.Cos(al) + th + v * (lift + .05 - .27 * x * x / (r * r) * (.35 + .65 * L / len)), z); },
                l.Span(26, -.9999, .9999), l.Even(14), delegate(double u, double s) { return new Vec(u, .5 - .5 * Math.Cos(s * 2 * Math.PI), 0); }, One(3), 0, 27, null, null, 0, null);
        }

        /// <summary>Edge of the batting helmet: high at the brow, down over both ears, a little higher at the neck.</summary>
        static double HelmetEdge(double a) { a = Math.Abs(a); return 5.36 - .96 * Sm(.62, 1.12, a) + .30 * Sm(1.75, 2.5, a); }
        static void HelmetPart(Loft l) { Shell(l, HelmetEdge, 1.16, 26, 0); Brim(l, 5.38, 1.12, .98, .46, .07); }
        static void Shell(Loft l, Loft.Fn edge, double R, int mat, double top)
        {
            Vec c = new Vec(0, 5.10, -.02); l.Sheet(delegate(double a, double s)
            {
                double ph = Math.Acos(Math.Max(-1, Math.Min(1, (edge(a) - c.Y) / R))), t = Math.Min(1, s / .86), k = R, u = 0; if (s > .86) { u = (s - .86) / .14; double w = Math.PI * Math.Min(1, u * 1.6); k = R - .045 + .045 * Math.Cos(w); ph += .04 * Math.Sin(w) - .25 * Math.Max(0, u - .625); } else ph *= t;
                return c + new Vec(Math.Sin(ph) * Math.Sin(a) * k, Math.Cos(ph) * (k + .02 + top), Math.Sin(ph) * Math.Cos(a) * k * 1.0);
            }, l.Ring(60), l.Join(l.Span(17, 0, .86), l.Span(7, .875, 1)), delegate(double a, double s) { double ph = Math.Acos(Math.Max(-1, Math.Min(1, (edge(a) - c.Y) / R))); return new Vec(a, c.Y + Math.Cos(ph * Math.Min(1, s / .86)) * R, 0); }, One(3), 0, mat, null, null, 0, null);
        }
        /// <summary>The catcher's cap turned back to front, with the harness of the mask over it.</summary>
        static void CatcherHatPart(Loft l) { Shell(l, delegate(double a) { a = Math.Abs(a); return 5.46 - .52 * Sm(.5, 1.2, a) + .02 * Sm(1.8, 2.6, a); }, 1.13, 38, 0); }

        static void MaskPart(Loft l)
        {
            Vec c = new Vec(0, HeadY - .08, -.02); const double R = 1.31; Func<double, double, double, Vec> on = delegate(double x, double y, double k) { double z = Math.Sqrt(Math.Max(.05, 1 - x * x * .62 - y * y * .55)); return c + new Vec(x * 1.0, y, z * k); };
            Vec[] rim = new Vec[41]; for (int i = 0; i <= 40; i++) { double w = i / 40.0 * 2 * Math.PI, x = .80 * Math.Sign(Math.Cos(w)) * Math.Pow(Math.Abs(Math.Cos(w)), .72), y = -.10 + .70 * Math.Sign(Math.Sin(w)) * Math.Pow(Math.Abs(Math.Sin(w)), .72); rim[i] = on(x, y, R - .04); } l.Tube(rim, .085, l.Many(9), One(3), 11, 36);
            foreach (double y in new double[] { .28, .02, -.24, -.50 }) { Vec[] p = new Vec[13]; for (int i = 0; i <= 12; i++) p[i] = on(-.80 + 1.6 * i / 12, y, R); l.Tube(p, .034, l.Many(7), One(3), 10, 33); }
            foreach (double x in new double[] { -.36, .36 }) { Vec[] p = new Vec[13]; for (int i = 0; i <= 12; i++) p[i] = on(x, -.80 + 1.4 * i / 12, R + .02); l.Tube(p, .034, l.Many(7), One(3), 10, 33); }
        }

        static double VestTop(double u) { return 3.52 + .33 * Sm(.05, .52, Math.Abs(u)) - .12 * Sm(.6, 1, Math.Abs(u)); }
        /// <summary>Chest protector of the catcher with its straps crossing on the back.</summary>
        static void VestPart(Loft l)
        {
            Loft.Fn wide = delegate(double y) { return 1.18 - .1 * Sm(2.7, 2.1, y) + .1 * Sm(3.3, 3.8, y); };
            l.Sheet(delegate(double u, double s) { double y = 2.02 + (VestTop(u) - 2.02) * s, e = Math.Min(1 - Math.Abs(u), Math.Min(s, 1 - s) * 1.9), o = -.05 + .19 * Math.Pow(Sm(-.02, .17, e), .6), q = .018 * Math.Pow(Math.Abs(Math.Sin(Math.PI * (y - 2.02) / .263)), .6) * Sm(.1, .2, e); return TrunkAt(u * wide(y), Dip(u, y), TrunkR(y) + .04 + o + q); }, l.Span(28, -1, 1), l.Even(42), delegate(double u, double s) { return new Vec(u, s, 0); }, ShirtW, 3, 32, null, null, 0, new Vec(0, 2.6, 0));
            for (int i = -1; i <= 1; i += 2) { int q = i; Vec[] p = new Vec[33]; for (int j = 0; j <= 32; j++) { double t = j / 32.0, a = q * (.85 + t * (Math.PI + 1.05)), y = 3.74 - 1.35 * Sm(.30, 1, t); if (t < .30) y = 3.74 + .10 * Math.Sin(t / .30 * Math.PI); p[j] = TrunkAt(a, y, TrunkR(y) + .02); } l.Strap(p, .10, .03, new Vec(0, 2.6, 0), ShirtW, 0, 36); }
        }

        static void ArmPart(Loft l, bool right, bool fist)
        {
            double m = right ? 1 : -1; Vec o = right ? Rig.ShoulderR : Rig.ShoulderL, y = (Rig.WristAt(right) - o).Unit, palm = new Vec(-m, -1, 0).Unit, fore = new Vec(0, 0, 1); double L = Rig.UpArm + Rig.ForeArm; const double F = .53;
            List<double> d = new List<double>(); for (int i = 0; i <= 10; i++) { double t = i / 10.0 * Math.PI / 2; d.Add(ArmT0 - ArmR0 * Math.Cos(t)); d.Add(ArmR0 * Math.Sin(t)); } double up = fist ? 0 : .13, end = L - WristIn; d.AddRange(new double[] { .30, .446, .46, .478, .64, .514, .88 - up * .5, .522, 1.08 - up, .515, 1.15 - up, .520, 1.19 - up, .512, 1.21 - up, .487, 1.20 - up, .462, 1.15 - up, .448, 1.07 - up, .44 });
            for (int n = 0; n < 2; n++)
            {
                if (n == 1) { d.Clear(); if (fist) { d.AddRange(new double[] { .98, .30, 1.08, .37, 1.17, .422, 1.24, .435, 1.31, .435, 1.36, .432, 1.45, .447 }); for (int i = 0; i <= 14; i++) { double t = (1.17 + (Math.PI - 1.17) * i / 14); d.Add(L - F * Math.Cos(t)); d.Add(F * Math.Sin(t)); } } else { d.AddRange(new double[] { .84, .30, .94, .355, 1.04, .395, 1.14, .405, 1.26, .385, 1.38, .335, 1.51, WristR }); for (int i = 0; i <= 5; i++) { double t = i / 5.0 * Math.PI / 2; d.Add(end + WristR * .55 * Math.Sin(t)); d.Add(WristR * Math.Cos(t)); } } }
                Prof f = new Prof(d); double off = n * 5; l.Sheet(delegate(double a, double s) { double t, r; f.At(s, out t, out r); double z = Math.Sin(a), x = Math.Cos(a), k = fist ? Sm(1.4, 1.9, t) : 0; return o + y * t + palm * (x * r * (1 - .03 * k)) + fore * (z * r * (1 + .02 * k)); }, l.Ring(34), n == 0 ? l.Mix(f.Rings(l.Many(16)), l.Span(13, .28, .74)) : f.Rings(l.Many(fist ? 15 : 13)), delegate(double a, double s) { double t, r; f.At(s, out t, out r); if (!fist) t = Math.Min(n == 0 ? 9 : 1.4, t + up * (n == 0 ? Sm(.75, .95, t) : 1)); return new Vec(a, t + off, 0); }, ArmW(right), 0, 21, null, null, 0, n == 0 ? (Vec?)(o + y * .3) : null);
            }
            if (!fist) return; Vec c = Rig.WristAt(right), t0 = c + y * -.12 + palm * .10 + fore * .40, t1 = c + y * .20 + palm * .40 + fore * .26; Vec ty = (t1 - t0).Unit, tx = Vec.Cross(ty, fore).Unit, tz = Vec.Cross(tx, ty); double tl = (t1 - t0).Length; const double tr = .165;
            List<double> e = new List<double>(); for (int i = 0; i <= 8; i++) { double t = i / 8.0 * Math.PI / 2; e.Add(-tr * Math.Cos(t)); e.Add(tr * Math.Sin(t)); } for (int i = 0; i <= 8; i++) { double t = i / 8.0 * Math.PI / 2; e.Add(tl + tr * 1.05 * Math.Sin(t)); e.Add(tr * 1.05 * Math.Cos(t)); }
            Prof g = new Prof(e); l.Sheet(delegate(double a, double s) { double t, r; g.At(s, out t, out r); return t0 + ty * t + tx * (Math.Cos(a) * r) + tz * (Math.Sin(a) * r); }, l.Ring(14), g.Rings(l.Many(9)), delegate(double a, double s) { return new Vec(a, 9 + s, 0); }, ArmW(right), 2, 21, delegate(Vec p) { return Rod(p, t0, t1, tr); }, delegate(Vec p) { return (p - c).Length - F; }, .07, null);
        }
        static Loft.Weigh ArmW(bool right) { return delegate(Vec p, float[] w) { double t = AlongArm(p, right), h = .7 * Sm(.38, -.05, t); int b = right ? 8 : 4; w[b] = (float)h; Elbow(w, b + 1, t, 1 - h); }; }

        // ------------------------------------------------------------------ the glove
        // Glove space: origin = middle of the hand, x to the thumb, y along the fingers, z out of the palm. The hand turns about the wrist (0, WristY, 0); the leather ends there, so that the wrist and the forearm stay bare.
        // uv of material 29: y + 10 * part. Parts: 0 finger stall, 1 little finger, 2 thumb (x = angle round it, 0 = back, y = 0..1 along it), 3 palm, 4 back (x, y = place in the glove), 5 lace, 6 strap or web (x = angle, y = length), 7 dark edging, 8 rim of the mitt, 9 its pocket, 10 the four fingers from the palm side (x = number of the finger 0..3, y = 0..1 along it), 11 a strip of the woven web (x = -1..1 across, y = 0..1 along).
        public const double PocketX = .13, PocketY = .42, PocketZ = .02; const double WristY = -.20, WristR = .285, HoleX = -.05, HoleY = .118, HoleW = .325, HoleH = .145;

        /// <summary>One stall of the glove: a fat padded tube, w wide (half), round on the back (b), flatter towards the palm (f), with a broad soft end, along a line that bends sideways (fan) and towards the palm (curl). Angles in degrees.</summary>
        sealed class Stall
        {
            const int K = 40; readonly Vec[] p = new Vec[K + 1]; readonly double f0, f1, c0, c1, tw, back, front; public readonly double Long, W; readonly Prof prof;
            public Stall(double x, double y, double z, double lng, double w, double b, double f, double fan0, double fan1, double curl0, double curl1, double twist)
            {
                Long = lng; W = w; back = b; front = f; f0 = fan0; f1 = fan1; c0 = curl0; c1 = curl1; tw = twist * Math.PI / 180; p[0] = new Vec(x, y, z); for (int i = 0; i < K; i++) { Vec d, u, n; Axes((i + .5) / K, out d, out u, out n); p[i + 1] = p[i] + d * (lng / K); }
                List<double> e = new List<double>(); e.AddRange(new double[] { 0, .20, .02, .56, .07, .84, .16, .97, Math.Min(.32, lng * .5), 1, Math.Max(lng * .5 + .02, lng - .30), 1 }); for (int i = 0; i <= 8; i++) { double q = i / 8.0 * Math.PI / 2; e.Add(lng - .12 + .12 * Math.Pow(Math.Sin(q), .80)); e.Add(Math.Pow(Math.Cos(q), .70)); } prof = new Prof(e);
            }
            void Axes(double t, out Vec d, out Vec u, out Vec n)
            {
                double f = (f0 + (f1 - f0) * t) * Math.PI / 180, c = (c0 + (c1 - c0) * t) * Math.PI / 180, sf = Math.Sin(f), cf = Math.Cos(f), sc = Math.Sin(c), cc = Math.Cos(c); d = new Vec(sf * cc, cf * cc, sc); u = new Vec(cf, -sf, 0); n = new Vec(-sf * sc, -cf * sc, cc); Vec v = u; u = v * Math.Cos(tw) + n * Math.Sin(tw); n = n * Math.Cos(tw) - v * Math.Sin(tw);
            }
            /// <summary>A place at the length t (0..1): side feet to the thumb, out feet towards the palm.</summary>
            public Vec Place(double t, double side, double front) { Vec d, u, n; Axes(t, out d, out u, out n); double q = Math.Max(0, Math.Min(1, t)) * K; int i = Math.Min(K - 1, (int)q); return Vec.Mix(p[i], p[i + 1], q - i) + u * side + n * front; }
            public Vec Skin(double a, double s) { double t, r; prof.At(s, out t, out r); double c = Math.Cos(a), e = 1 - .30 * Sm(Long - .45, Long, t); if (c < 0 && W < .14) e *= .10 + .90 * Sm(.08, .42, t); return Place(t / Long, Pw(Math.Sin(a), .80) * r * W, (c >= 0 ? -Pw(c, .90) * back : -Pw(c, .78) * front) * r * e); }
            public void Add(Loft l, int part, Loft.Weigh w, int na, int ns) { l.Sheet(Skin, l.Ring(na), prof.Rings(l.Many(ns)), delegate(double a, double s) { double t, r; prof.At(s, out t, out r); return new Vec(a, t / Long + part * 10, 0); }, w, 5, 29, null, null, 0, Place(.5, 0, 0)); }
        }

        static double Pw(double x, double e) { return Math.Sign(x) * Math.Pow(Math.Abs(x), e); }
        /// <summary>Smooth curve through (place, value) pairs.</summary>
        static double Curve(double x, params double[] p) { int n = p.Length / 2; if (x <= p[0]) return p[1]; if (x >= p[n * 2 - 2]) return p[n * 2 - 1]; int i = 0; while (x > p[i * 2 + 2]) i++; double h = p[i * 2 + 2] - p[i * 2], d = (p[i * 2 + 3] - p[i * 2 + 1]) / h, a = i == 0 ? d : (p[i * 2 + 3] - p[i * 2 - 1]) / (p[i * 2 + 2] - p[i * 2 - 2]), b = i + 2 >= n ? d : (p[i * 2 + 5] - p[i * 2 + 1]) / (p[i * 2 + 4] - p[i * 2]), t = (x - p[i * 2]) / h, t2 = t * t, t3 = t2 * t; return p[i * 2 + 1] * (2 * t3 - 3 * t2 + 1) + a * h * (t3 - 2 * t2 + t) + p[i * 2 + 3] * (3 * t2 - 2 * t3) + b * h * (t3 - t2); }

        // the hand of the glove: outline and thickness by height
        static readonly double[] EdgeL = { -.22, -.345, -.1, -.42, 0, -.47, .2, -.54, .4, -.55, .65, -.50 }, EdgeR = { -.22, .345, -.1, .40, 0, .43, .15, .43, .3, .39, .45, .34, .65, .28 }, ThickB = { -.22, -.32, -.05, -.32, .1, -.295, .3, -.235, .65, -.17 }, ThickF = { -.22, .335, -.1, .385, .05, .39, .2, .33, .35, .20, .5, .0, .65, -.10 }, ThickM = { -.22, .335, -.08, .33, .02, .20, .08, .05, .14, -.09, .2, -.16, .65, -.17 };
        static Vec HandAt(double a, double y, double k, bool mitt = false)
        {
            double x0 = Math.Max(Curve(y, EdgeL), mitt ? -.46 : -1), x1 = Curve(y, EdgeR), c = Math.Cos(a), s = Math.Sin(a), x = (x0 + x1) / 2 + (x1 - x0) / 2 * k * Pw(c, .82), z = (s >= 0 ? Curve(y, mitt ? ThickM : ThickF) : Curve(y, ThickB)) * k * Math.Pow(Math.Abs(s), .72);
            if (mitt) z -= .14 * Sm(-.02, .14, y) * (1 - Math.Abs(s) * k); if (s > 0 && !mitt) z += Math.Min(1, s * 2) * (.10 * Gs(x - .30, .15) * Gs(y - .04, .2) + .10 * Gs(x + .40, .14) * Gs(y - .16, .26) - .33 * Gs(x - .07, .30) * Gs(y - .32, .24)); else if (s <= 0) { double e = Math.Pow(Math.Abs(x - HoleX) / HoleW, 2.4) + Math.Pow(Math.Abs(y - HoleY) / HoleH, 2.4); z += .06 * Sm(1.15, .7, e); } if (!mitt && y > .25) z += (-.13 - z) * Math.Max(y > .38 ? 1 - k * k : 0, Math.Max(s > 0 ? Sm(.38, .58, y) : 0, Sm(.25, .42, y) * (1 - Sm(0, .5, Math.Abs(s))))); return new Vec(x, y, z);
        }
        /// <summary>Height of the back of the hand above a place.</summary>
        static double BackZ(double x, double y) { double x0 = Curve(y, EdgeL), x1 = Curve(y, EdgeR), c = Math.Min(1, Math.Pow(Math.Abs(x - (x0 + x1) / 2) / ((x1 - x0) / 2), 1 / .82)); return Curve(y, ThickB) * Math.Pow(Math.Max(0, 1 - c * c), .36); }

        /// <summary>Which bone moves a place of the glove: 15 the hand (the forearm turns freely against it at the wrist), 12 the fingers, 13 the thumb; the web between them follows both.</summary>
        static void GloveW(Vec p, float[] w) { double h = Sm(-.12, .12, p.X - .37 - .18 * p.Y), th = h * Sm(.0, .42, p.X * .5 + p.Y), fi = (1 - h) * Sm(.14, .52, p.Y); w[13] = (float)th; w[12] = (float)fi; w[15] = (float)Math.Max(0, 1 - th - fi); }
        /// <summary>Fingers and thumb of the glove for an opening (0 closed, 1 wide open), in glove space. The mitt is stiffer.</summary>
        static void Fold(double open, bool gear, out float[] fingers, out float[] thumb) { double shut = (.85 - Math.Max(0, Math.Min(1, open))) * (gear ? .5 : .85); fingers = About(new Vec(0, .30, -.10), Mat.Turn(-10 * shut, 44 * shut, 0)); thumb = About(new Vec(.20, 0, -.04), Mat.Turn(-38 * shut, 26 * shut, -4 * shut)); }

        static void GlovePart(Loft l, bool mitt)
        {
            Loft.Weigh w = GloveW; const double fw = .135, fb = .155, ff = .115; Stall[] f = { new Stall(-.415, .16, -.10, .96, fw, fb, ff, -7, -4, -8, 50, 0), new Stall(-.185, .27, -.12, 1.03, fw, fb, ff, -3, -1.5, -12, 52, 0), new Stall(.047, .28, -.12, 1.10, fw, fb, ff, .5, .5, -12, 52, 0), new Stall(.278, .24, -.115, 1.07, fw, fb, ff, 3, 2, -12, 52, 0) }; Stall th = new Stall(.22, -.05, -.04, 1.24, .145, .16, .13, 73, -8, 0, 36, -20);
            Vec[] p; if (!mitt) { for (int i = 0; i < 4; i++) f[i].Add(l, i == 0 ? 1 : 0, w, Few(l, 20, 18), 15); th.Add(l, 2, w, 20, 16); }
            // hand: palm with the pocket, back with the opening
            Prof e = new Prof(new double[] { -.05, .78, -.15, .80, -.21, .86, -.225, .93, -.19, .985, -.10, 1, .10, 1, .30, 1, .45, 1, .56, .96, .63, .84, .66, .60, .665, 0 }); double[] S = e.Rings(l.Many(24));
            for (int q = 0; q < 2; q++) { double add = q == 1 ? 40 : mitt ? 90 : 30; l.Sheet(delegate(double a, double s) { double y, k; e.At(s, out y, out k); return HandAt(a, y, k, mitt); }, l.Span(20, q == 0 ? 0 : -Math.PI, q == 0 ? Math.PI : 0), S, delegate(double a, double s) { double y, k; e.At(s, out y, out k); Vec v = HandAt(a, y, k, mitt); double c = Math.Cos(a); return new Vec(v.X + .50 * Math.Sign(c) * Sm(.62, 1, Math.Abs(c)), v.Y + add, 0); }, w, 5, 29, null, null, 0, new Vec(0, .25, -.14)); }
            p = new Vec[29]; for (int i = 0; i <= 28; i++) { double g = (i / 28.0 - .25) * 2 * Math.PI, x = HoleX + HoleW * Pw(Math.Cos(g), .83), y = HoleY + HoleH * Pw(Math.Sin(g), .83); p[i] = new Vec(x, y, BackZ(x, y)); } l.Tube(p, .034, Few(l, 7, 4), w, 5, 29, 70);
            // strap over the wrist, edging round the opening for the hand
            Loft.Weigh hand = delegate(Vec v, float[] b) { b[15] = 1; }; p = new Vec[15]; for (int i = 0; i <= 14; i++) { double a = -Math.PI + .02 + (Math.PI - .04) * i / 14.0; p[i] = HandAt(a, -.120, 1.0 - .08 * Math.Pow(Math.Abs(i / 7.0 - 1), 6)); } l.Strap(p, .070, .030, new Vec(0, -.12, .0), hand, 5, 29, 60);
            p = new Vec[33]; for (int i = 0; i <= 32; i++) p[i] = HandAt(-Math.PI + i / 16.0 * Math.PI, -.212, .955); l.Tube(p, .024, Few(l, 6, 4), hand, 5, 29, 50);
            Vec from = new Vec(.30, .5, 1.6); if (mitt) { MittPart(l, w, from); return; }
            // towards the palm the four fingers are one wall of leather with soft ridges; only the tips stand free
            Loft.At wall = delegate(double g, double v)
            {
                int i = Math.Max(0, Math.Min(2, (int)Math.Floor(g))); double c = g - i, lift = 1 - .75 * Math.Pow(Sm(.80, 1, v), 1.5) - 1.5 * Sm(.22, 0, v); if (g < 0 || g > 3) { int k = g < 0 ? 0 : 3; double o = Math.Min(1, Math.Abs(g - k) / .56); return f[k].Place(.03 + (.97 - .20 / f[k].Long) * v, Math.Sign(g - k) * o * fw * (1.03 - .5 * Sm(.2, 0, v)), ff * 1.03 * lift * Math.Sqrt(Math.Max(0, 1 - Math.Pow(o, 2.6)))); }
                double h = ff * (.93 + .10 * Math.Cos(2 * Math.PI * c)) * lift; return Vec.Mix(f[i].Place(.03 + (.97 - .20 / f[i].Long) * v, 0, h), f[i + 1].Place(.03 + (.97 - .20 / f[i + 1].Long) * v, 0, h), c);
            };
            l.Sheet(wall, l.Span(22, -.56, 3.56), l.Even(12), delegate(double g, double v) { return new Vec(g, v + 100, 0); }, w, 5, 29, null, null, 0, new Vec(0, .6, -2));
            // one lace through all four fingers, in front and behind: it dives into the fingers and shows between them
            for (int q = 0; q < 2; q++) { p = new Vec[13]; for (int i = 0; i < 13; i++) { double g = -.30 + 3.6 * i / 12, z = q == 0 ? -.105 : ff * .77; int k = Math.Max(0, Math.Min(2, (int)Math.Floor(g))); Vec p0 = f[k].Place(1 - (.32 + .08 * q) / f[k].Long, 0, z), p1 = f[k + 1].Place(1 - (.32 + .08 * q) / f[k + 1].Long, 0, z); p[i] = Vec.Mix(p0, p1, g - k); } Lace(l, p, .026, 6, w); }
            // web: wide straps woven into a panel between the whole length of index finger and thumb, and a rounded top edge that runs into both tips
            Loft.At web = delegate(double u, double v) { Vec a = f[3].Place(.12 + .78 * v, .09, 0), b = th.Place(.44 + .47 * v, -.10, 0), c = Vec.Mix(a, b, u); double m = Math.Max(0, 4 * u * (1 - u)); return c + new Vec(0, .05 * m * v, -.09 * m); };
            p = new Vec[13]; for (int i = 0; i <= 12; i++) { double u = (i - 2) / 8.0; p[i] = i < 2 ? f[3].Place(.86 + .03 * i, -.02 + .05 * i, .02) : i > 10 ? th.Place(.95 - .03 * (i - 10), .02 - .05 * (12 - i), .01 - .02 * (i - 10)) : web(u, 1); } l.Strap(p, .066, .050, from, w, 5, 29, 60);
            Weave(l, web, 5, -.03, .205, .084, w, from);
        }
        /// <summary>Middle line of the fat rim of the mitt (angle from the thumb side, 1 = on the rim): round, flat at the heel, a little cupped.</summary>
        static Vec Rim(double w, double k) { double s = Math.Sin(w), c = Math.Cos(w); return new Vec(.02 + .60 * c * k, .42 + (s > 0 ? .66 : .47) * s * k, -.02 + (.10 + .10 * Math.Max(0, -s) + .07 * c * c) * k * k); }
        /// <summary>What makes the hand of the glove a catcher's mitt: a fat rim in two pads (fingers, thumb) round a deep pocket, the web in the gap between them, short finger stalls on the back.</summary>
        static void MittPart(Loft l, Loft.Weigh w, Vec from)
        {
            double[] ends = { 1.38, 4.55, -1.80, .16 };
            for (int q = 0; q < 2; q++)
            {
                double w0 = ends[q * 2], w1 = ends[q * 2 + 1], r0 = q == 0 ? .172 : .180, len = (w1 - w0) * .62; l.Sheet(delegate(double a, double s)
                {
                    double g = w0 + (w1 - w0) * s, e = Math.Min(s, 1 - s) * len / r0, r = r0 * (e >= 1 ? 1 : Math.Sqrt(Math.Max(0, 1 - (1 - e) * (1 - e)))); Vec o = Rim(g, 1), d = (Rim(g + .01, 1) - Rim(g - .01, 1)).Unit, z = new Vec(0, 0, 1), n = (z - d * Vec.Dot(z, d)).Unit, x = Vec.Cross(d, n); return o + x * (Math.Cos(a) * r) + n * (Math.Sin(a) * r);
                }, l.Ring(16), l.Join(l.Span(5, 0, r0 / len), l.Span(q == 0 ? 26 : 16, r0 / len, 1 - r0 / len), l.Span(5, 1 - r0 / len, 1)), delegate(double a, double s) { return new Vec(a, len * s + 80, 0); }, w, 5, 29, null, null, 0, Rim((w0 + w1) / 2, 1));
            }
            // pocket and back
            l.Sheet(delegate(double a, double s) { Vec v = Rim(a, s); return new Vec(v.X, v.Y - .02 * (1 - s), -.04 + (v.Z + .04) * s * s); }, l.Ring(36), l.Even(7), delegate(double a, double s) { Vec v = Rim(a, s); return new Vec(v.X, v.Y + 90, 0); }, w, 5, 29, null, null, 0, new Vec(0, .4, -3));
            l.Sheet(delegate(double a, double s) { Vec v = Rim(a, s); return new Vec(v.X, v.Y, -.20 + (v.Z + .20) * s * s * s); }, l.Ring(36), l.Even(6), delegate(double a, double s) { Vec v = Rim(a, s); return new Vec(v.X, v.Y + 40, 0); }, w, 5, 29, null, null, 0, new Vec(0, .4, 3));
            Stall[] f = { new Stall(-.385, .18, -.13, .54, .122, .13, .02, -10, -6, -10, 20, 0), new Stall(-.185, .27, -.150, .64, .125, .13, .02, -5, -4, -16, 22, 0), new Stall(.040, .28, -.155, .67, .125, .13, .02, 1, 0, -16, 22, 0), new Stall(.262, .24, -.145, .62, .125, .13, .02, 7, 6, -16, 22, 0), new Stall(.30, -.02, -.12, .46, .125, .13, .02, 52, 34, -8, 10, 0) }; for (int i = 0; i < 5; i++) f[i].Add(l, i == 0 ? 1 : i == 4 ? 2 : 0, w, Few(l, 14, 11), 9);
            // web
            Loft.At web = delegate(double u, double v) { double k = .69 + .37 * v; Vec q = Rim(1.50 - 1.46 * u, k); return new Vec(q.X, q.Y, .00 + (q.Z + .04) * k * k + .05 * v); };
            Vec[] p = new Vec[11]; for (int i = 0; i <= 10; i++) p[i] = web(-.15 + .13 * i, 1.0) + new Vec(0, 0, -.035); l.Strap(p, .085, .070, from, w, 5, 29, 60); Weave(l, web, 3, .14, .31, .145, w, from, false);
            for (int i = 0; i <= 10; i++) p[i] = web(-.05 + .11 * i, .0); Lace(l, p, .024, 6, w); for (int j = 0; j < 3; j++) { p = new Vec[7]; for (int i = 0; i < 7; i++) p[i] = web(.28 + .22 * j, -.04 + .80 * i / 6.0) + new Vec(0, 0, .034); Lace(l, p, .026, 6, w); }
        }
        /// <summary>A panel of wide straps woven into each other: 'rows' of them across (first one at v0, 'step' apart, 'half' as wide on each side) and two along. web: place on the panel, u across 0..1, v along 0..1; the ends run on into the leather on both sides.</summary>
        static void Weave(Loft l, Loft.At web, int rows, double v0, double step, double half, Loft.Weigh w, Vec from, bool both = true)
        {
            for (int j = 0; j < rows + (both ? 2 : 0); j++)
            {
                bool up = j >= rows; double m0 = up ? .28 + .44 * (j - rows) : v0 + step * j, wide = up ? .135 : half, e0 = up ? v0 - .11 : -.12, e1 = up ? 1 : 1.12; l.Sheet(delegate(double a, double s)
                {
                    double b = m0 + a * wide, g = e0 + (e1 - e0) * s; Vec q = up ? web(b, g) : web(g, b), d = web(up ? b : g, (up ? g : b) + .01) - web(up ? b : g, (up ? g : b) - .01), x = web((up ? b : g) + .01, up ? g : b) - web((up ? b : g) - .01, up ? g : b); double z = .016 * (1 - a * a) + (up ? .013 * Math.Cos((g - v0) / step * Math.PI) * (j == rows ? 1 : -1) : 0); return q + Vec.Cross(x, d).Unit * z;
                }, l.Span(4, -1, 1), l.Even(up ? 14 : 8), delegate(double a, double s) { return new Vec(a, s + 110, 0); }, w, 5, 29, null, null, 0, from);
            }
        }
        static void Lace(Loft l, Vec[] p, double r, int seg, Loft.Weigh w) { l.Tube(p, r, Few(l, seg, 4), w, 5, 29, 50); }
        /// <summary>A number for the fine meshes and one for the light ones.</summary>
        static int Few(Loft l, int fine, int light) { return l.Fine < 1 ? light : fine; }

        static void LegsPart(Loft l)
        {
            // seat
            double br = TrunkR(BeltY); List<double> d = new List<double>(); d.AddRange(new double[] { BeltY + .03, br - .14, BeltY + .01, br - .06, BeltY - .03, br - .01 }); for (int i = 1; i <= 28; i++) { double t = i / 28.0 * Math.PI / 2, y = 2.04 - (2.04 - (Mid - Lo)) * Math.Sin(t); d.Add(y); d.Add(i == 28 ? 0 : TrunkR(y)); }
            Loft.Field both = delegate(Vec p) { return Math.Min(Leg(p, false), Leg(p, true)); }; Prof f = new Prof(d);
            l.Sheet(delegate(double a, double s) { double y, r; f.At(s, out y, out r); double seat = .07 * (Gs(Math.Abs(a) - 2.62, .42)) * Gs(y - 1.8, .38); return TrunkAt(a, Dip(a, y), r + seat); }, l.Ring(48), f.Rings(l.Many(11)), delegate(double a, double s) { double y, r; f.At(s, out y, out r); return new Vec(a, y, 0); }, TrouserW, 4, 22, Trunk, both, .26, new Vec(0, 1.8, 0));
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 1; double m = right ? 1 : -1; Vec h = right ? Rig.HipR : Rig.HipL; int b = right ? 9 : 3; List<double> e = new List<double>(); for (int j = 0; j <= 8; j++) { double t = j / 8.0 * Math.PI / 2; e.Add(LegT0 - LegR0 * Math.Cos(t)); e.Add(LegR0 * Math.Sin(t)); } e.AddRange(new double[] { .50, .685, .80, .675, 1.05, .668, 1.16, .672, 1.205, .660, 1.225, .625, 1.215, .58, 1.15, .54 });
                Prof g = new Prof(e); Loft.Weigh w = delegate(Vec p, float[] q) { double t = Trunk(p), s = p.Y < 1.05 ? 1 : Sm(-.32, .32, t - Leg(p, right)); double hip = Math.Max(0, 1 - 2 * s); if (hip > 0) Spine(p, q, hip); q[b] += (float)(1 - Math.Abs(2 * s - 1)); LegChain(p, q, b, Math.Max(0, 2 * s - 1)); };
                l.Sheet(delegate(double a, double s) { double t, r; g.At(s, out t, out r); return h + new Vec(Math.Sin(a) * r, -t, Math.Cos(a) * r); }, l.Ring(34), g.Rings(l.Many(15)), delegate(double a, double s) { double t, r; g.At(s, out t, out r); return new Vec(a * m, h.Y - t, 1); }, w, 4, 23, delegate(Vec p) { return Leg(p, right); }, Trunk, .26, h + new Vec(0, -.5, 0));
                Prof k = new Prof(new double[] { .85, .50, .70, .525, .58, .52, .46, .50, .34, .47, .25, .44 }); l.Sheet(delegate(double a, double s) { double y, r; k.At(s, out y, out r); return new Vec(h.X + Math.Sin(a) * r, y, Math.Cos(a) * r); }, l.Ring(24), k.Rings(l.Many(4)), delegate(double a, double s) { double y, r; k.At(s, out y, out r); return new Vec(a * m, y, 0); }, delegate(Vec p, float[] q) { double fo = Sm(.66, .36, p.Y); q[b + 4] = (float)(1 - fo); q[b + 5] = (float)fo; }, 0, 37, null, null, 0, new Vec(h.X, .6, 0)); Shoe(l, h.X, m, b + 5);
            }
        }

        static double ShoeEnd(double z) { double k = Math.Abs(z - .40) / 1.12; return k >= 1 ? 0 : Math.Pow(1 - Math.Pow(k, z > .4 ? 2.5 : 2.9), 1 / (z > .4 ? 2.5 : 2.9)); }
        static double ShoeW(double z, double side) { return .475 + .085 * Sm(.1, .95, z) + .02 * Sm(0, -.5, z) - .02 * Gs(z - .25, .3) * side; }
        static double ShoeH(double z) { return .47 + .03 * Gs(z + .55, .3) + .41 * Sm(.40, .90, z); }
        /// <summary>Big round shoe: upper, sole and padded collar.</summary>
        static void Shoe(Loft l, double x0, double m, int bone)
        {
            List<double> d = new List<double>(); for (int i = 0; i <= 60; i++) { double w = i / 60.0 * Math.PI, z = .40 - 1.12 * Math.Cos(w); d.Add(z); d.Add(ShoeEnd(z) * .52); } Prof f = new Prof(d); Vec at = new Vec(x0, 0, 0);
            l.Sheet(delegate(double a, double s) { double z, r; f.At(s, out z, out r); double e = r / .52, c = Math.Cos(a), q = Math.Sin(a), x, y; const double B = .20; double W = ShoeW(z, 1) * e; if (q >= 0) { x = W * Math.Sign(c) * Math.Pow(Math.Abs(c), .9); y = B + (ShoeH(z) - B) * e * Math.Pow(q, .92); } else { x = W * Math.Sign(c) * Math.Pow(Math.Abs(c), .5); y = B - (B - .05) * Math.Pow(-q, .6) * Math.Min(1, e * 1.5); } return at + new Vec(x * m, y, z); }, l.Ring(28), f.Rings(l.Many(20)), delegate(double a, double s) { double z, r; f.At(s, out z, out r); return new Vec(a, z, 0); }, One(bone), 0, 28, null, null, 0, new Vec(x0, .35, .4));
            Prof p = new Prof(new double[] { 0, .0, .6, 0, .95, 0, 1.02, .02, 1.055, .07, 1.055, .13, 1.03, .165, .96, .175, .85, .17 }); l.Sheet(delegate(double a, double s) { double k, y; p.At(s, out k, out y); double z = .40 + 1.12 * Math.Sin(a), W = ShoeW(z, 1) * ShoeEndA(a); return at + new Vec(W * k * Math.Sign(Math.Cos(a)) * m, y, .40 + 1.12 * Math.Sin(a) * (k <= 1 ? k : 1 + (k - 1) * .55)); }, l.Ring(36), p.Rings(l.Many(8)), delegate(double a, double s) { double k, y; p.At(s, out k, out y); return new Vec(k, y, 0); }, One(bone), 8, 34, null, null, 0, new Vec(x0, .1, .4));
            Vec[] c0 = new Vec[25]; for (int i = 0; i <= 24; i++) { double w = i / 24.0 * 2 * Math.PI, z = -.02 + Math.Sin(w) * .50; c0[i] = at + new Vec(Math.Cos(w) * .455, .455 + .02 * Sm(0, .5, z), z); } l.Tube(c0, .065, l.Many(7), One(bone), 1, 36);
        }
        static double ShoeEndA(double a) { return ShoeEnd(.40 + 1.12 * Math.Sin(a)); }

        /// <summary>Hard guards over knees and shins, straps behind.</summary>
        static void ShinsPart(Loft l)
        {
            for (int i = 0; i < 2; i++)
            {
                bool right = i == 1; Vec h = right ? Rig.HipR : Rig.HipL; int b = right ? 9 : 3; Loft.Weigh w = delegate(Vec p, float[] q) { LegChain(p, q, b, 1); };
                l.Sheet(delegate(double u, double s) { double y = .66 + .98 * s, e = Math.Min(1 - Math.Abs(u), Math.Min(s, 1 - s) * 2), o = -.06 + .17 * Math.Pow(Sm(-.02, .2, e), .6) + .09 * Gs(y - 1.20, .2) * Gs(u, .6); double a = u * (1.12 + .1 * Gs(y - 1.20, .2)); double r = .67 + .02 * Sm(.8, 1.2, y) + o; return new Vec(h.X + Math.Sin(a) * r, y, Math.Cos(a) * r); }, l.Span(20, -1, 1), l.Even(18), delegate(double u, double s) { return new Vec(u, .66 + .98 * s, 0); }, w, 0, 30, null, null, 0, new Vec(h.X, 1.1, 0));
                foreach (double y0 in new double[] { .84, 1.36 }) { Vec[] p = new Vec[17]; for (int j = 0; j <= 16; j++) { double a = 1.05 + j / 16.0 * (2 * Math.PI - 2.1); p[j] = new Vec(h.X + Math.Sin(a) * .685, y0, Math.Cos(a) * .685); } l.Strap(p, .06, .025, new Vec(h.X, y0, 0), w, 1, 36); }
            }
        }

        static void BatPart(Loft l)
        {
            Prof f = new Prof(new double[] { -.12, 0, -.12, .12, -.08, .19, 0, .205, .06, .18, .10, .13, .17, .115, .5, .108, 1.02, .112, 1.40, .140, 1.72, .235, 2.05, .320, 2.40, .350, 2.80, .355, 3.10, .350, 3.27, .31, 3.35, .20, 3.34, .08, 3.325, 0 });
            l.Sheet(delegate(double a, double s) { double y, r; f.At(s, out y, out r); return new Vec(Math.Sin(a) * r, y, Math.Cos(a) * r); }, l.Ring(24), f.Rings(l.Many(27)), delegate(double a, double s) { double y, r; f.At(s, out y, out r); return new Vec(a, y, 0); }, One(15), 6, 39, null, null, 0, null);
        }

        // ------------------------------------------------------------------ bones

        static Vec Turned(float[] m, Vec v) { return Mat.Dir(m, v); }
        /// <summary>Turns the frame about an axis (radians) and puts the point 'bind' of the modelling pose at 'now'.</summary>
        static float[] Put(float[] frame, Vec axis, double ang, Vec bind, Vec now)
        {
            double c = Math.Cos(ang), s = Math.Sin(ang), k = 1 - c, x = axis.X, y = axis.Y, z = axis.Z; float[] r = { (float)(c + x * x * k), (float)(x * y * k - z * s), (float)(x * z * k + y * s), 0, (float)(y * x * k + z * s), (float)(c + y * y * k), (float)(y * z * k - x * s), 0, (float)(z * x * k - y * s), (float)(z * y * k + x * s), (float)(c + z * z * k), 0, 0, 0, 0, 1 };
            float[] f = (float[])frame.Clone(); f[3] = f[7] = f[11] = 0; float[] m = Mat.Mul(r, f); Vec o = now - Mat.Point(m, bind); m[3] = o.X; m[7] = o.Y; m[11] = o.Z; return m;
        }
        /// <summary>The frame carried along a limb without twist: its direction 'along' (modelling pose) is brought to 'to'; part 1 all the way, .5 half way.</summary>
        static float[] Swing(float[] frame, Vec along, Vec to, Vec bind, Vec now, double part)
        {
            Vec a = Mat.Dir(frame, along).Unit, b = to.Unit, x = Vec.Cross(a, b); double s = x.Length, c = Vec.Dot(a, b); if (s < 1e-5) { x = Vec.Cross(a, new Vec(0, 0, 1)); if (x.Length < .01f) x = new Vec(1, 0, 0); } return Put(frame, x.Unit, Math.Atan2(s, c) * part, bind, now);
        }
        /// <summary>Half way between two frames about a joint.</summary>
        static float[] Between(float[] a, float[] b, Vec bind)
        {
            double[] r = new double[9]; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) for (int k = 0; k < 3; k++) r[i * 3 + j] += b[i * 4 + k] * a[j * 4 + k]; Vec x = new Vec(r[7] - r[5], r[2] - r[6], r[3] - r[1]); double c = (r[0] + r[4] + r[8] - 1) / 2, s = x.Length / 2; return Put(a, s < 1e-5 ? new Vec(0, 1, 0) : x.Unit, Math.Atan2(s, c) * .5, bind, (Mat.Point(a, bind) + Mat.Point(b, bind)) * .5);
        }

        /// <summary>Places in body space that other parts of the picture may need.</summary>
        struct Joints { public float[][] M; public float[] Glove; public Vec ShL, ElL, WrL, ShR, ElR, WrR; }
        static Joints Read(Man a)
        {
            Joints j = new Joints(); j.M = Rig.Solve(a.Pose); j.ShL = Mat.Point(j.M[Rig.UpArmL], Rig.ShoulderL); j.ShR = Mat.Point(j.M[Rig.UpArmR], Rig.ShoulderR); j.ElL = Mat.Point(j.M[Rig.ForeArmL], Rig.ElbowAt(false)); j.ElR = Mat.Point(j.M[Rig.ForeArmR], Rig.ElbowAt(true)); j.WrL = Mat.Point(j.M[Rig.HandL], Rig.WristAt(false)); j.WrR = Mat.Point(j.M[Rig.HandR], Rig.WristAt(true));
            float[] back = Between(j.M[Rig.Hip], j.M[Rig.Chest], Rig.ChestAt); if (a.Pose.Bat.Length < .01f) { j.WrL = Clear(j.WrL, back, .46); j.WrR = Clear(j.WrR, back, .46); } j.ElL = Clear(j.ElL, back, Near0(a)); j.ElR = Clear(j.ElR, back, Near0(a)); if (a.Glove && a.Pose.Bat.Length < .01f) Wear(a, ref j, back); return j;
        }
        /// <summary>How far elbows stay away from the trunk: an arm that hangs down lies softly against the round side instead of being spread by it.</summary>
        static double Near0(Man a) { return .34 - .12 * Hang(a); }
        static double Hang(Man a) { return Math.Max(0, Math.Min(1, (a.Pose.Arms - 1) / .15)) * (1 - a.Pose.Held); }
        /// <summary>Moves a point of the arm (body space) out of the trunk until it is 'need' feet clear of it.</summary>
        static Vec Clear(Vec p, float[] back, double need)
        {
            Vec q = Mat.Point(Mat.Inverse(back), p); double d = Trunk(q); if (d >= need || q.Y > 4.1) return p; const double e = .02; Vec g = new Vec(Trunk(q + new Vec(e, 0, 0)) - Trunk(q - new Vec(e, 0, 0)), Trunk(q + new Vec(0, e, 0)) - Trunk(q - new Vec(0, e, 0)), Trunk(q + new Vec(0, 0, e)) - Trunk(q - new Vec(0, 0, e))); g = new Vec(g.X, Math.Min(0, g.Y), g.Z); return p + Mat.Dir(back, g.Unit) * (Math.Min(.9, need - d) * Sm(4.1, 3.7, q.Y) * 1.1);
        }
        /// <summary>Stretches a part of the modelling pose about one of its points.</summary>
        static float[] Along(Vec about, double x, double y, double z) { return Mat.Mul(Mat.Move(about), Mat.Mul(Mat.Scale(x, y, z), Mat.Move(-about))); }
        static float[] About(Vec p, float[] turn) { return Mat.Mul(Mat.Move(p), Mat.Mul(turn, Mat.Move(-p))); }
        static float[] World(Man a) { return Mat.Mul(Mat.Move(a.At), Mat.Mul(Mat.Yaw(a.Yaw), Mat.Scale(a.Scale * Rig.Wide, a.Scale * Rig.Size, a.Scale * Rig.Wide))); }
        /// <summary>How far before the middle of the fist the wrist of a gloved hand lies.</summary>
        const double WristIn = .12;
        /// <summary>How much the forearm of the gloved hand is drawn out, so that it always ends in the wrist of the glove.</summary>
        static double Reach(Joints j, bool right) { return Math.Max(.6, Math.Min(1.5, (right ? j.WrR - j.ElR : j.WrL - j.ElL).Length / (Rig.ForeArm - WristIn))); }
        /// <summary>Stretches a limb of the modelling pose along its own direction.</summary>
        static float[] Drawn(Vec about, Vec d, double k) { k -= 1; return About(about, new float[] { (float)(1 + d.X * d.X * k), (float)(d.X * d.Y * k), (float)(d.X * d.Z * k), 0, (float)(d.Y * d.X * k), (float)(1 + d.Y * d.Y * k), (float)(d.Y * d.Z * k), 0, (float)(d.Z * d.X * k), (float)(d.Z * d.Y * k), (float)(1 + d.Z * d.Z * k), 0, 0, 0, 0, 1 }); }
        // Balls that stand for the glove (x, y, z, radius in glove space) and for the mitt when they must keep clear of body, head, other hand and ground.
        static readonly double[] GloveBalls = { 0, .02, 0, .36, -.36, .35, 0, .25, .02, .35, -.02, .28, .30, .35, 0, .22, -.43, .80, .08, .20, -.20, 1.00, .15, .20, .04, 1.09, .16, .20, .28, 1.04, .14, .20, .56, .30, .05, .20, .78, .65, .14, .20, .66, .95, .18, .18 };
        static readonly double[] MittBalls = { 0, .02, 0, .36, 0, .45, -.08, .30, .62, .42, .12, .22, .45, .85, .08, .22, .02, 1.06, .04, .22, -.42, .86, .08, .22, -.58, .42, .12, .22, -.42, .08, .10, .24, .42, .08, .10, .24 };
        /// <summary>Which way the pocket looks (degrees from straight ahead, 90 = to his other hand) for the place of the camera, which is always behind home (0 = he faces it, 90 = it is on the side of his other hand): he shows the pocket or the back of the glove, never its edge.</summary>
        static readonly double[] Turns = { -180, 0, -135, 40, -100, 78, -78, 82, -52, -30, -30, -22, 0, 4, 45, 42, 90, 85, 112, 70, 135, -20, 180, 0 };
        /// <summary>A hand turns over, it does not flip: at most so many degrees in a console frame from the way he held the glove before.</summary>
        static void Ease(Worn h, int tick, ref Vec y, ref Vec n)
        {
            if (h.Tick != tick) { h.Y0 = h.Y; h.N0 = h.N; h.Step = tick - h.Tick; h.Tick = tick; } double most = 28 * Math.PI / 180 * h.Step; if (h.Step > 0 && h.Step < 60)
            {
                float[] r = Mat.Mul(Mat.Frame(Vec.Cross(y, n), y, n, new Vec()), Mat.Inverse(Mat.Frame(Vec.Cross(h.Y0, h.N0), h.Y0, h.N0, new Vec()))); Vec t = new Vec(r[9] - r[6], r[2] - r[8], r[4] - r[1]); double turn = Math.Atan2(t.Length, r[0] + r[5] + r[10] - 1);
                if (turn > most) { float[] p = Put(Mat.One(), t.Length < 1e-4f ? h.N0 : t.Unit, most, new Vec(), new Vec()); y = Mat.Dir(p, h.Y0).Unit; n = Mat.Dir(p, h.N0); n = (n - y * Vec.Dot(n, y)).Unit; }
            }
            h.Y = y; h.N = n;
        }
        static Vec Side(Vec v, bool mirror) { return mirror ? new Vec(-v.X, v.Y, v.Z) : v; }
        /// <summary>
        /// Carries the glove: turns the hand (fingers up when it is high, down when it is low; pocket ahead, or towards the other hand when both are together), keeps the leather clear of the body, the head, the other hand and the ground, and leads elbow and forearm to its wrist.
        /// Worked out as if the glove were on the left hand; for the right hand everything is mirrored.
        /// </summary>
        static void Wear(Man a, ref Joints j, float[] back)
        {
            bool r = a.GloveRight; Vec sh = Side(r ? j.ShR : j.ShL, r), el = Side(r ? j.ElR : j.ElL, r), w = Side(r ? j.WrR : j.WrL, r), o = Side(r ? j.WrL : j.WrR, r), oe = Side(r ? j.ElL : j.ElR, r), ahead = Side(Mat.Dir(j.M[Rig.Chest], new Vec(0, 0, 1)), r), f = (w - el).Unit; double loose = a.Pose.Loose, behind = (1 - loose) * Math.Max(0, .75 - Vec.Dot(w - sh, new Vec(ahead.X, 0, ahead.Z).Unit)); w = w + ahead * (Math.Max(0, behind - .3) * .55) + new Vec(0, behind * .45, 0); double raise = Sm(.7, 1.3, w.Y - sh.Y) * Sm(1.2, 2.2, (o - w).Length) * (1 - loose); w = w + new Vec((a.Mask ? -.64 : -.54) * raise, .45 * raise, 0);
            double high = w.Y - sh.Y, lying = Sm(.65, .3, Mat.Dir(j.M[Rig.Chest], new Vec(0, 1, 0)).Y), open = Math.Max(0, Math.Min(1, a.Pose.GloveOpen)), yaw = a.Yaw * Math.PI / 180; Vec d = o - w; double apart = Math.Max(.01, d.Length), both = (1 - Sm(1.1, 1.8, apart)) * Sm(-1.15, -.75, high) * (1 - lying);
            double turn = Curve(Math.Atan2(Math.Sin(yaw) * (r ? -1 : 1), -Math.Cos(yaw)) * 180 / Math.PI, Turns) * (1 - .4 * Sm(.75, 1, open)) * (1 - lying), other = Math.Max(-30, Math.Min(60, turn)) + 12; other += (145 - other) * (1 - Sm(.65, .95, apart)); other += (145 - other) * Sm(0, -.5, d.Z / apart); turn = (turn + (other - turn) * both) * Math.PI / 180;
            double up = Math.Max(a.Pose.Held, Math.Max(Sm(-1.0, -.72, high), both)) * (1 - lying), look = (14 + 14 * Sm(.3, 1.2, high) + (62 - 14) * lying) * (1 - both) * Math.PI / 180, roll = Math.PI * (1 - up); Vec n = new Vec(Math.Sin(turn) * Math.Cos(look), Math.Sin(look), Math.Cos(turn) * Math.Cos(look)), y = (new Vec(0, 1, 0) - n * n.Y).Unit, x = Vec.Cross(y, n);
            if (a.Pose.Palm.Length > .01f) { n = Vec.Mix(n, Side(a.Pose.Palm, r).Unit, Math.Min(1, a.Pose.Palm.Length)).Unit; y = (new Vec(0, 1, 0) - n * n.Y).Unit; x = Vec.Cross(y, n); }       // the pose says it
            y = (y * Math.Cos(roll) + x * (Math.Sin(roll) + .45 * Vec.Dot((w - sh).Unit, x) + (a.Gear ? .35 : 0) * up + (a.Gear ? .2 : .45) * both * Vec.Dot(f, x))).Unit; if (loose > 0) { Vec side = Side(Mat.Dir(j.M[Rig.Chest], new Vec(r ? -1 : 1, 0, 0)), r); y = Vec.Mix(y, new Vec(f.X, f.Y > 0 ? f.Y * .2 : f.Y, f.Z), loose).Unit; n = Vec.Mix(n, side, loose); n = (n - y * Vec.Dot(n, y)).Unit; } Pitching.Tilt(a.Pose, r, ref y, ref n); if (a.Worn != null) Ease(a.Worn, a.Tick, ref y, ref n); x = Vec.Cross(y, n); w = w - f * WristIn - (y - f * Vec.Dot(y, f)) * .30;
            float[] inv = Mat.Inverse(back); Vec head = Side(Mat.Point(j.M[Rig.Head], new Vec(0, HeadY, 0)), r), brim = Side(Mat.Point(j.M[Rig.Head], new Vec(0, 5.42, 1.05)), r); double ground = -a.At.Y / (a.Scale * Rig.Size) + .03; double[] q = a.Gear ? MittBalls : GloveBalls;
            for (int it = 0; it < 7; it++)
            {
                Vec m0 = new Vec(), m1 = new Vec(), m2 = new Vec(); double d0 = 0, d1 = 0, d2 = 0, d3 = 0; for (int i = 0; i < q.Length; i += 4)
                {
                    Vec c = w + x * q[i] + y * (q[i + 1] - WristY) + n * q[i + 2]; double k = q[i + 3], t; Vec p = Mat.Point(inv, Side(c, r)); t = p.Y > 4.2 ? 0 : k + (a.Gear ? .16 : .05) - Trunk(p); if (t > d0) { const double e = .02; d0 = t; m0 = Side(Mat.Dir(back, new Vec(Trunk(p + new Vec(e, 0, 0)) - Trunk(p - new Vec(e, 0, 0)), 0, Trunk(p + new Vec(0, 0, e)) - Trunk(p - new Vec(0, 0, e)))), r).Unit; }
                    Vec g = c - head; t = k + (a.Mask ? 1.84 : 1.14) - g.Length; if (t > d1) { d1 = t; m1 = g.Unit; } g = c - brim; t = k + .42 - g.Length; if (t > d1) { d1 = t; m1 = g.Unit; }
                    g = c - o; t = k + .56 - g.Length; if (t > d2) { d2 = t; m2 = g.Unit; } Vec fa = oe - o; g = c - (o + fa * Math.Max(0, Math.Min(1, Vec.Dot(c - o, fa) / Math.Max(1e-3, Vec.Dot(fa, fa))))); t = k + .42 - g.Length; if (t > d2) { d2 = t; m2 = g.Unit; } d3 = Math.Max(d3, ground + k * .9 - c.Y);
                }
                if (d0 + d1 + d2 + d3 < .004) break; w = w + m0 * (d0 * .8) + m1 * (d1 * .8) + m2 * (d2 * .7) + new Vec(0, d3, 0);
            }
            // elbow: as near as it can to the straight line from the fingers through the wrist
            Vec u = w - sh; double l = Math.Max(.2, u.Length), A = Rig.UpArm * a.Pose.Arms, B = Rig.ForeArm * a.Pose.Arms - WristIn, s = l / ((A + B) * .97); if (s > 1) { A *= s; B *= s; } u = u.Unit; double z = (A * A - B * B + l * l) / (2 * l), out0 = Math.Sqrt(Math.Max(0, A * A - z * z)); Vec mid = sh + u * z, h = w - y * B - mid, pe = a.Pose.Held > 0 ? Side(r ? a.Pose.ElbowR : a.Pose.ElbowL, r) : el - mid; h = h - u * Vec.Dot(h, u); pe = pe - u * Vec.Dot(pe, u); h = h * (1 - a.Pose.Held * .85) + pe.Unit * (.3 + 1.2 * Hang(a)); h = h - u * Vec.Dot(h, u); el = Side(Clear(Side(mid + h.Unit * out0, r), back, Near0(a)), r);
            j.Glove = Mat.Frame(Side(x, r), Side(y, r), Side(n, r), Side(w - y * WristY, r)); // where the hand is bent back, the forearm comes a little lower into the glove, so that its skin does not rise over the strap
            if (a.Pose.Palm.Length > .01f) w = w - (w - el).Unit * (.30 * Sm(.5, -.3, Vec.Dot((w - el).Unit, y)) + .16 * Sm(-.5, -.72, Vec.Dot((w - el).Unit, y)));       // while the glove turns over in front of him the forearm ends before the palm and does not come through it
            w = w + (n * .10 - y * .10) * Math.Max(0, Vec.Dot((w - el).Unit, n)); if (r) { j.ElR = Side(el, r); j.WrR = Side(w, r); } else { j.ElL = el; j.WrL = w; }
        }
        /// <summary>Middle of a ball in the pocket (glove space): the more the glove closes, the more its fingers push the ball out of the depth.</summary>
        static Vec Pocket(double open, bool gear) { double c = Math.Max(0, Math.Min(1, 1 - open / .7)); return gear ? new Vec(.05, .40 - .03 * c, .17 + .02 * c) : new Vec(PocketX, PocketY - .10 * c, PocketZ + .17 + .07 * c); }
        /// <summary>World place of the pocket of the glove (of the bare left hand when he wears none).</summary>
        public static Vec GloveAt(Man a) { Joints j = Read(a); return Mat.Point(World(a), j.Glove != null ? Mat.Point(j.Glove, Pocket(a.Pose.GloveOpen, a.Gear)) : j.WrL); }
        /// <summary>World place of the edge of the face beside an eye, where tears fly off.</summary>
        public static Vec EyeAt(Man a, bool right) { return Mat.Point(World(a), Mat.Point(Rig.Solve(a.Pose)[Rig.Head], new Vec(right ? .64 : -.64, HeadY - .16, .86))); }
        /// <summary>World place of the middle of a fist; HeldAt: of a ball held in the throwing hand.</summary>
        public static Vec HandAt(Man a, bool right) { Joints j = Read(a); return Mat.Point(World(a), right ? j.WrR : j.WrL); }
        public static Vec HeldAt(Man a) { Joints j = Read(a); return Mat.Point(World(a), Held(j, a)); }
        static Vec Held(Joints j, Man a) { bool r = !a.GloveRight; Vec w = r ? j.WrR : j.WrL, f = (w - (r ? j.ElR : j.ElL)).Unit; return w + f * .52; }
        /// <summary>World place of the tip of the bat (the hands when he holds none).</summary>
        public static Vec BatTip(Man a) { Joints j = Read(a); return Mat.Point(World(a), a.Pose.Bat.Length < .01f ? j.WrR : Mat.Point(j.M[Rig.Bat], new Vec(0, 3.32, 0))); }

        /// <summary>Adds one person to a picture. shirt and trim: the two colours of the uniform (0xRRGGBB) as the cartridge shows them; skin: the cartridge's skin colour; a player's own tone comes from Tones.</summary>
        public void Add(Shot s, Man a, int trim, int skinRgb, int shirt)
        {
            Joints j = Read(a); float[][] m = j.M; float[] world = World(a); double x0, y0, x1, y1, px = 1000; if (s.Lens != null && s.Lens.Clip != null && Sight.ToScreen(s.Lens, a.At, s.W, s.H, out x0, out y0) && Sight.ToScreen(s.Lens, a.At + new Vec(0, 6.2 * a.Scale, 0), s.W, s.H, out x1, out y1)) px = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            Kit k = px < Near ? light : fine; bool ump = a.Team == 2; float[][] u = new float[16][], d = new float[16][]; float[] hip = m[Rig.Hip], chest = m[Rig.Chest], back = Between(hip, chest, Rig.ChestAt); u[0] = d[0] = hip; u[1] = d[1] = back; u[2] = d[2] = chest; u[3] = m[Rig.Head]; u[14] = Between(chest, u[3], Rig.HeadAt);
            for (int i = 0; i < 2; i++)
            {
                bool r = i == 1; int b = r ? 8 : 4; Vec p = r ? Rig.ShoulderR : Rig.ShoulderL, along = Rig.ElbowAt(r) - p, sh = r ? j.ShR : j.ShL, el = r ? j.ElR : j.ElL, wr = r ? j.WrR : j.WrL; u[b] = Swing(chest, along, el - sh, p, sh, .5); u[b + 1] = Swing(chest, along, el - sh, p, sh, 1); u[b + 2] = Swing(u[b + 1], along, wr - el, Rig.ElbowAt(r), el, .5); u[b + 3] = Swing(u[b + 1], along, wr - el, Rig.ElbowAt(r), el, 1);
                b = r ? 9 : 3; Vec down = new Vec(0, -1, 0), h = r ? Rig.HipR : Rig.HipL, hj = Mat.Point(m[r ? Rig.ThighR : Rig.ThighL], h), kn = Mat.Point(m[r ? Rig.ShinR : Rig.ShinL], Rig.KneeAt(r)); float[] foot = m[r ? Rig.FootR : Rig.FootL]; Vec an = Mat.Point(foot, Rig.AnkleAt(r)); d[b] = Swing(hip, down, kn - hj, h, hj, .5); d[b + 1] = Swing(hip, down, kn - hj, h, hj, 1); d[b + 2] = Swing(d[b + 1], down, an - kn, Rig.KneeAt(r), kn, .5); d[b + 3] = Swing(d[b + 1], down, an - kn, Rig.KneeAt(r), kn, 1); d[b + 4] = Mat.Mul(Between(d[b + 3], foot, Rig.AnkleAt(r)), Along(Rig.AnkleAt(r), 1, 1.15, 1)); d[b + 5] = Mat.Mul(foot, Along(new Vec(h.X, 0, 0), 1 / Rig.Wide, 1 / Rig.Size, 1 / Rig.Wide)); float[] th = Along(h, 1, Rig.Longer, 1), sn = Along(Rig.KneeAt(r), 1, Rig.Longer, 1); d[b] = Mat.Mul(d[b], Along(h, 1, .6, 1)); d[b + 1] = Mat.Mul(d[b + 1], th); d[b + 2] = Mat.Mul(d[b + 2], sn); d[b + 3] = Mat.Mul(d[b + 3], sn);
            }
            d[15] = m[Rig.Bat]; u[12] = u[13] = u[15] = hip; bool glove = a.Glove && a.Pose.Bat.Length < .01f; if (glove) { bool gr = a.GloveRight; int fa = gr ? 11 : 7; Vec eb = Rig.ElbowAt(gr); u[fa] = Mat.Mul(u[fa], Drawn(eb, (Rig.WristAt(gr) - eb).Unit, Reach(j, gr))); float[] g = j.Glove, fi, th; Fold(a.Pose.GloveOpen, a.Gear, out fi, out th); u[15] = g; u[12] = Mat.Mul(g, fi); u[13] = Mat.Mul(g, th); }
            bool ball = false; if (glove && a.BallInGlove) { ball = true; d[15] = Mat.Mul(j.Glove, Mat.Move(Pocket(a.Pose.GloveOpen, a.Gear))); } else if (a.Ball && a.Pose.Bat.Length < .01f) { ball = true; d[15] = Mat.Move(Held(j, a)); }
            List<Skin> up = new List<Skin>(), lo = new List<Skin>(); up.Add(k.Trunk); up.Add(k.Head); if (!a.Helmet) up.Add(k.Ears); up.Add(glove && !a.GloveRight ? k.StumpL : k.ArmL); up.Add(glove && a.GloveRight ? k.StumpR : k.ArmR); if (glove) up.Add(a.Gear ? k.Mitt : k.Glove); up.Add(a.Helmet ? k.Helmet : a.Gear ? k.CatcherHat : k.Cap); if (a.Mask) up.Add(k.Mask); if (a.Gear) up.Add(k.Vest); lo.Add(k.Legs); if (ball) lo.Add(k.Ball); if (a.Gear) lo.Add(k.Shins); if (a.Pose.Bat.Length >= .01f) lo.Add(k.Bat);
            if (ump) { trim = 0x171A24; shirt = 0x242A3C; } int tone = ump ? Tones.Fair : Jersey.Tone(a), skin = Tones.Skin(Blend(skinRgb, 0xFFCDA6, .82), tone), pants = ump ? 0x7A7D86 : shirt;
            for (int i = 0; i < 2; i++) { Actor c = new Actor(); c.Parts = (i == 0 ? up : lo).ToArray(); c.Colour(0, trim); c.Colour(1, Blend(trim, 0x202020, .4)); c.Colour(2, skin); c.Colour(3, shirt); c.Colour(4, pants); c.Colour(5, 0x7E3E24); c.Colour(6, 0xE0B070); c.Colour(7, Tones.Hair(tone)); c.Colour(8, 0xE4DFD4); c.Colour(9, 0xF6F3EA); c.Colour(10, 0x5C6068); c.Colour(11, Blend(trim, 0x303030, .25)); c.Face[0] = (float)a.Pose.Mouth; c.Face[1] = (float)a.Pose.Eyes; c.Face[2] = ump ? 1 : 0; c.Face[3] = Jersey.Back(a); c.Pose(i == 0 ? u : d, world); s.Actors.Add(c); }
        }
        /// <summary>Figures lower than this many pixels are drawn from the lighter mesh.</summary>
        const double Near = 170;
        public static int Blend(int a, int b, double t) { int r = 0; for (int i = 0; i < 24; i += 8) r |= (int)Math.Round((a >> i & 255) * (1 - t) + (b >> i & 255) * t) << i; return r; }
        /// <summary>Triangles of a complete set of parts: near and far version.</summary>
        public string Size { get { return fine.Count + " / " + light.Count; } }
    }

    /// <summary>A smooth line through points in a plane, measured by its length (0..1). Used as the outline that is turned or drawn out into a surface.</summary>
    sealed class Prof
    {
        readonly double[] x, y, s;
        public Prof(IList<double> p)
        {
            int n = p.Count / 2; const int K = 20; x = new double[(n - 1) * K + 1]; y = new double[x.Length]; s = new double[x.Length]; double[] kn = new double[n]; for (int i = 1; i < n; i++) kn[i] = kn[i - 1] + Math.Max(1e-4, Math.Pow((p[i * 2] - p[i * 2 - 2]) * (p[i * 2] - p[i * 2 - 2]) + (p[i * 2 + 1] - p[i * 2 - 1]) * (p[i * 2 + 1] - p[i * 2 - 1]), .25));
            for (int i = 0; i + 1 < n; i++) for (int k = 0; k <= K; k++) { double t = k / (double)K; x[i * K + k] = Cr(p, kn, i, t, 0, n); y[i * K + k] = Cr(p, kn, i, t, 1, n); }
            for (int i = 1; i < x.Length; i++) s[i] = s[i - 1] + Math.Sqrt((x[i] - x[i - 1]) * (x[i] - x[i - 1]) + (y[i] - y[i - 1]) * (y[i] - y[i - 1])); double all = s[s.Length - 1]; for (int i = 0; i < s.Length; i++) s[i] /= all;
        }
        /// <summary>Cubic through the points with centripetal spacing: no overshoot at tight corners.</summary>
        static double Cr(IList<double> p, double[] t, int i, double u, int c, int n)
        {
            double b = p[i * 2 + c], e = p[i * 2 + 2 + c], h = t[i + 1] - t[i], d = (e - b) / h, m0 = d, m1 = d; if (i > 0) { double g = t[i] - t[i - 1], q = (b - p[i * 2 - 2 + c]) / g; m0 = (q * h + d * g) / (g + h); } if (i + 2 < n) { double g = t[i + 2] - t[i + 1], q = (p[i * 2 + 4 + c] - e) / g; m1 = (d * g + q * h) / (g + h); }
            double u2 = u * u, u3 = u2 * u; return b * (2 * u3 - 3 * u2 + 1) + m0 * h * (u3 - 2 * u2 + u) + e * (3 * u2 - 2 * u3) + m1 * h * (u3 - u2);
        }
        public void At(double q, out double a, out double b) { int lo = 0, hi = s.Length - 1; q = Math.Max(0, Math.Min(1, q)); while (hi - lo > 1) { int m = (lo + hi) / 2; if (s[m] <= q) lo = m; else hi = m; } double d = s[hi] - s[lo], t = d < 1e-12 ? 0 : (q - s[lo]) / d; a = x[lo] + (x[hi] - x[lo]) * t; b = y[lo] + (y[hi] - y[lo]) * t; }
        /// <summary>Places for n + 1 rings: half of them shared out by length, half by how much the line bends.</summary>
        public double[] Rings(int n)
        {
            double[] c = new double[s.Length]; double turn = 0; for (int i = 1; i + 1 < s.Length; i++) turn += Bend(i); if (turn < 1e-6) turn = 1; for (int i = 1; i < c.Length; i++) c[i] = c[i - 1] + (s[i] - s[i - 1]) * .55 + (i + 1 < s.Length ? Bend(i) / turn * .45 : 0); double all = c[c.Length - 1]; double[] r = new double[n + 1]; int k = 0;
            for (int i = 0; i <= n; i++) { double w = all * i / n; while (k + 2 < c.Length && c[k + 1] < w) k++; double d = c[k + 1] - c[k]; r[i] = i == 0 ? 0 : i == n ? 1 : s[k] + (s[k + 1] - s[k]) * (d < 1e-12 ? 0 : (w - c[k]) / d); } return r;
        }
        double Bend(int i) { double ax = x[i] - x[i - 1], ay = y[i] - y[i - 1], bx = x[i + 1] - x[i], by = y[i + 1] - y[i]; return Math.Abs(Math.Atan2(ax * by - ay * bx, ax * bx + ay * by)); }
    }

    /// <summary>Makes skinned surfaces from functions of an angle and a length, with exact normals.</summary>
    sealed class Loft
    {
        public delegate Vec At(double a, double s); public delegate void Weigh(Vec p, float[] w); public delegate double Field(Vec p); public delegate double Fn(double x);
        public readonly List<float> V = new List<float>(); public double Fine = 1;
        public int Many(int n) { return Math.Max(4, (int)Math.Round(n * (Fine + (1 - Fine) * Math.Max(0, 1 - n / 24.0) * .5))); }
        public double[] Span(int n, double a, double b) { n = Many(n); double[] r = new double[n + 1]; for (int i = 0; i <= n; i++) r[i] = a + (b - a) * i / n; return r; }
        public double[] Even(int n) { return Span(n, 0, 1); }
        public double[] Ring(int n) { return Span(n, -Math.PI, Math.PI); }
        /// <summary>Full circle with closer steps near one angle.</summary>
        public double[] RingAt(int n, double centre, double width) { n = Many(n); double[] c = new double[721], r = new double[n + 1]; for (int i = 1; i < c.Length; i++) { double a = -Math.PI + Math.PI * (i - .5) / 360 - centre; c[i] = c[i - 1] + 1 + 1.6 * Math.Exp(-a * a / (width * width)); } int k = 0; for (int i = 0; i <= n; i++) { double w = c[720] * i / n; while (k < 719 && c[k + 1] < w) k++; r[i] = -Math.PI + Math.PI / 360 * (k + (w - c[k]) / (c[k + 1] - c[k])); } r[0] = -Math.PI; r[n] = Math.PI; return r; }
        public double[] Join(params double[][] p) { List<double> r = new List<double>(); foreach (double[] q in p) foreach (double v in q) if (r.Count == 0 || v > r[r.Count - 1] + 1e-6) r.Add(v); return r.ToArray(); }

        /// <summary>Two rows of steps in one, in order.</summary>
        public double[] Mix(double[] a, double[] b) { List<double> r = new List<double>(a); foreach (double v in b) { bool near = false; foreach (double q in a) if (Math.Abs(q - v) < .008) near = true; if (!near) r.Add(v); } r.Sort(); return r.ToArray(); }

        static Vec Slope(Field f, Vec p) { const double e = .004; return new Vec((f(p + new Vec(e, 0, 0)) - f(p - new Vec(e, 0, 0))) / (2 * e), (f(p + new Vec(0, e, 0)) - f(p - new Vec(0, e, 0))) / (2 * e), (f(p + new Vec(0, 0, e)) - f(p - new Vec(0, 0, e))) / (2 * e)); }

        /// <summary>
        /// One sheet f(a, s) over the grid A x S. uv: texture place. own, other, k: distance to this part and to the one it joins; within k the sheet is moved out onto the common rounded surface of both, and a little
        /// under it where the other part lies outside; free: deeper in the other part it keeps its own shape, so that the parts cross cleanly when one of them turns. inside: a point the normals must look away from (null: the sheet is closed and finds out by itself).
        /// </summary>
        public void Sheet(At f, double[] A, double[] S, At uv, Weigh weigh, int slot, int mat, Field own, Field other, double k, Vec? inside, double under = .22, bool free = false)
        {
            int na = A.Length, ns = S.Length; Vec[] P = new Vec[na * ns], N = new Vec[na * ns], T = new Vec[na * ns]; int[][] bi = new int[na * ns][]; float[][] bw = new float[na * ns][]; double ea = (A[na - 1] - A[0]) * 4e-4, es = (S[ns - 1] - S[0]) * 1.5e-3, s0 = S[0], s1 = S[ns - 1]; Vec sum = new Vec();
            for (int j = 0; j < ns; j++) for (int i = 0; i < na; i++) { P[j * na + i] = f(A[i], S[j]); T[j * na + i] = uv(A[i], S[j]); N[j * na + i] = Vec.Cross(f(A[i] + ea, S[j]) - f(A[i] - ea, S[j]), f(A[i], Math.Min(s1, S[j] + es)) - f(A[i], Math.Max(s0, S[j] - es))) * 1e4; sum = sum + P[j * na + i]; }
            foreach (int j in new int[] { 0, ns - 1 }) { if ((P[j * na] - P[j * na + na / 3]).Length + (P[j * na] - P[j * na + na * 2 / 3]).Length > 1e-3) continue; Vec n = new Vec(); double q = j == 0 ? s0 + es * 4 : s1 - es * 4; for (int i = 0; i + 1 < na; i++) n = n + Vec.Cross(f(A[i] + ea, q) - f(A[i] - ea, q), f(A[i], Math.Min(s1, q + es)) - f(A[i], Math.Max(s0, q - es))) * 1e4; for (int i = 0; i < na; i++) N[j * na + i] = n; }
            Vec c = inside.HasValue ? inside.Value : sum * (1.0 / P.Length); double vol = 0; for (int j = 0; j + 1 < ns; j++) for (int i = 0; i + 1 < na; i++) { Vec p = P[j * na + i], x = P[j * na + i + 1] - p, y = P[(j + 1) * na + i] - p; vol += Vec.Dot(Vec.Cross(x, y), p - c); } double sign = vol >= 0 ? 1 : -1;
            float[] w = new float[16]; for (int i = 0; i < P.Length; i++)
            {
                Vec n = N[i].Unit * sign, p = P[i]; if (other != null) { double d = other(p), dd = d < 0 ? Math.Min(under * .4, -d * under) : 0; if (d < k && d > -.38) { Field both = delegate(Vec q) { double a = own(q), b = other(q), h = Math.Max(k - Math.Abs(a - b), 0) / k; return Math.Min(a, b) - h * h * k * .25; }; Vec g = new Vec(); for (int it = 0; it < 7; it++) { g = Slope(both, p); double l = Math.Max(.25, Vec.Dot(g, g)); p = p - g * ((both(p) + dd) / l); } g = Slope(both, p); double t = Math.Min(1, (k - d) / (k * .4)); n = Vec.Mix(n, g.Unit, t * t * (3 - 2 * t)).Unit; if (free && d < .02) { t = Math.Min(1, (.02 - d) / .22); t = t * t * (3 - 2 * t); p = Vec.Mix(p, P[i], t); n = Vec.Mix(n, N[i].Unit * sign, t).Unit; } P[i] = p; } }
                N[i] = n; Array.Clear(w, 0, 16); weigh(p, w); int[] b4 = new int[4]; float[] w4 = new float[4]; float all = 0; for (int q = 0; q < 4; q++) { int m = 0; for (int z = 1; z < 16; z++) if (w[z] > w[m]) m = z; b4[q] = m; w4[q] = w[m]; all += w[m]; w[m] = 0; } for (int q = 0; q < 4; q++) w4[q] /= all; bi[i] = b4; bw[i] = w4;
            }
            for (int j = 0; j + 1 < ns; j++) for (int i = 0; i + 1 < na; i++) { int a = j * na + i, b = a + 1, d = a + na, e = d + 1; if ((P[a] - P[b]).Length > 1e-5f) { Put(P, N, T, bi, bw, a, slot, mat); Put(P, N, T, bi, bw, b, slot, mat); Put(P, N, T, bi, bw, e, slot, mat); } if ((P[d] - P[e]).Length > 1e-5f) { Put(P, N, T, bi, bw, a, slot, mat); Put(P, N, T, bi, bw, e, slot, mat); Put(P, N, T, bi, bw, d, slot, mat); } }
        }
        void Put(Vec[] P, Vec[] N, Vec[] T, int[][] bi, float[][] bw, int i, int slot, int mat) { V.Add(P[i].X); V.Add(P[i].Y); V.Add(P[i].Z); V.Add(N[i].X); V.Add(N[i].Y); V.Add(N[i].Z); V.Add(T[i].X); V.Add(T[i].Y); V.Add(slot); V.Add(mat); for (int q = 0; q < 4; q++) V.Add(bi[i][q]); for (int q = 0; q < 4; q++) V.Add(bw[i][q]); }

        public void Ellipsoid(Vec c, double rx, double ry, double rz, int na, int ns, Weigh w, int slot, int mat) { Sheet(delegate(double a, double s) { double e = s * Math.PI; return c + new Vec(Math.Sin(a) * Math.Sin(e) * rx, Math.Cos(e) * ry, Math.Cos(a) * Math.Sin(e) * rz); }, Ring(na), Even(ns), delegate(double a, double s) { return new Vec(a, s, 0); }, w, slot, mat, null, null, 0, c); }
        static Vec Along(Vec[] p, double s) { double q = Math.Max(0, Math.Min(1, s)) * (p.Length - 1); int i = Math.Min(p.Length - 2, (int)q); double t = q - i; Vec a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)]; if (i == 0) a = b * 2 - c; if (i == p.Length - 2) d = c * 2 - b; return (b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * (t * t) + (b * 3 - a - c * 3 + d) * (t * t * t)) * .5; }
        /// <summary>Round tube, or a flat band with rounded edges, along a line of points on something round about the point 'from'.</summary>
        public void Tube(Vec[] p, double r, int seg, Weigh w, int slot, int mat, double add = 0) { Vec c = new Vec(); foreach (Vec q in p) c = c + q * (1.0 / p.Length); Band(p, r, r, 1, seg, c - new Vec(0, .3, .5), w, slot, mat, add); }
        public void Strap(Vec[] p, double wide, double thick, Vec from, Weigh w, int slot, int mat, double add = 0) { Band(p, wide, thick, .6, Many(10), from, w, slot, mat, add); }
        void Band(Vec[] p, double wide, double thick, double sq, int seg, Vec from, Weigh w, int slot, int mat, double add)
        {
            double[] A = new double[seg + 1], S = new double[Many(p.Length - 1) + 1]; for (int i = 0; i <= seg; i++) A[i] = -Math.PI + 2 * Math.PI * i / seg; for (int i = 0; i < S.Length; i++) S[i] = i / (double)(S.Length - 1);
            Sheet(delegate(double a, double s) { Vec o = Along(p, s), d = (Along(p, s + .003) - Along(p, s - .003)).Unit, n = o - from; n = (n - d * Vec.Dot(n, d)).Unit; Vec x = Vec.Cross(d, n); double ca = Math.Cos(a), sa = Math.Sin(a); return o + x * (wide * Math.Sign(ca) * Math.Pow(Math.Abs(ca), sq)) + n * (thick * Math.Sign(sa) * Math.Pow(Math.Abs(sa), sq)); }, A, S, delegate(double a, double s) { return new Vec(a, s * 3 + add, 0); }, w, slot, mat, null, null, 0, null);
        }
    }
}
