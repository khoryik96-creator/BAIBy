// Cat motion v9. Work on straight RGBA at native sprite resolution.
// Compile with g++ -O3 -std=c++17 light.cpp -o light
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <vector>
using namespace std;
using U=uint8_t;
struct P{U r,g,b,a;};
struct C{float r,g,b;};
float sat(float x){return min(1.f,max(0.f,x));}
float smooth(float a,float b,float x){x=sat((x-a)/(b-a));return x*x*(3-2*x);}
float luma(C a){return (.25f*a.r+.625f*a.g+.125f*a.b);}
C hex(const char*s){int v=strtol(s,nullptr,16);return {float(v>>16),float(v>>8&255),float(v&255)};}
C mix(C a,C b,float t){return {a.r+(b.r-a.r)*t,a.g+(b.g-a.g)*t,a.b+(b.b-a.b)*t};}
U byteval(float a){return (U)clamp(int(a+.5f),0,255);}
constexpr int W=340,H=240,N=W*H;
float lightness[N],dist[N];
P row[N];
int main(int argc,char** argv){
 if(argc!=9)return 1;
 int cols=atoi(argv[1]),rows=atoi(argv[2]),frames=atoi(argv[3]),start=atoi(argv[4]),id=atoi(argv[5]),kit=atoi(argv[6]);
 C base=hex(argv[7]),mark=hex(argv[8]);
 bool fluffy=(id>=13&&id<=15)||(id>=24&&id<=26)||id==22||id==17;
 bool solid=(id>=3&&id<=5)||(id>=8&&id<=12)||id==27||(id>=31&&id<=33);
 bool warm=base.r-base.b>45;
 bool snow=id==12||id==38||id==20||id==16;
 bool tabby=(id<=2)||(id>=35&&id<=37)||(id>=39&&id<=41)||id==19||id==23;
 bool points=id>=24&&id<=30&&id!=27;
 bool dark=luma(base)<100;
 C shadow=warm?C{73,27,22}:dark?C{28,15,27}:C{73,45,55};
 C key=warm?C{255,238,190}:C{255,247,235};
 float depth=(fluffy?1.04f:solid?1.08f:tabby?.91f:.86f);
 float scale=kit?.79f:1.f;
 int stride=cols*W;
 vector<P> im(cols*rows*N);
 if(fread(im.data(),4,im.size(),stdin)!=im.size())return 2;
 for(int f=0;f<frames;f++){
  int pose=start+f;
  if(pose==34)continue; // Preserve the exact original seated portrait.
  int offset=f/cols*stride*H+f%cols*W;
  int x0=W,x1=0,y0=H,y1=0;
  for(int y=0;y<H;y++){
   P* p=&im[offset+y*stride];
   for(int x=0;x<W;x++){
    int i=y*W+x;row[i]=p[x];
    auto q=p[x];float l=(2*q.r+5*q.g+q.b)*.125f;
    lightness[i]=l;
    dist[i]=q.a<125?0.f:64.f;
    if(q.a>120){x0=min(x,x0);x1=max(x,x1);y0=min(y,y0);y1=max(y,y1);}
   }
  }
  if(x1-x0<30||y1-y0<35||x0<2||x1>337||y0<2||y1>237){fprintf(stderr,"bounds %d %d %d %d %d\n",pose,x0,x1,y0,y1);return 3;}
  // Chamfer distance follows the changing paw, tail and ear outlines. Keep narrow ink strokes sharp.
  for(int y=y0;y<=y1;y++)for(int i=y*W+x0;i<=y*W+x1;i++){
    if(!dist[i])continue;
    float l=lightness[i];
    float crease=max(lightness[i-2]+lightness[i+2],lightness[i-680]+lightness[i+680])*.5f-l;
    if(crease>42&&l<88)dist[i]=4;
    dist[i]=min(dist[i],min(1+min(dist[i-1],dist[i-W]),1.414f+min(dist[i-W-1],dist[i-W+1])));
  }
  for(int y=y1;y>=y0;y--)for(int i=y*W+x1;i>=y*W+x0;i--){
    if(dist[i])dist[i]=min(dist[i],min(1+min(dist[i+1],dist[i+W]),1.414f+min(dist[i+W+1],dist[i+W-1])));
  }
  auto D=[&](int x,int y){return x<0||x>=W||y<0||y>=H?0.f:dist[y*W+x];};
  bool rest=pose==37||pose==68||pose==52;
  float warmth=rest?1.045f:1.f;
  for(int y=y0;y<=y1;y++){
   float down=float(y-y0)/(y1-y0);
   for(int x=x0;x<=x1;x++){
    int i=y*W+x;P p=row[i];if(p.a<32)continue;
    float l=lightness[i];
    // Only average very close neighbours within the same fur tone. Never bleed into clear pixels.
    float w=1,r=p.r,g=p.g,b=p.b;
    for(int k:{i-1,i+1,i-W,i+W}){
     float m=.24f*sat(1-abs(lightness[k]-l)/17)*(row[k].a/255.f);
     w+=m;r+=row[k].r*m;g+=row[k].g*m;b+=row[k].b*m;
    }
    C c{r/w,g/w,b/w};
    float d=dist[i]/scale;
    float nx=(D(x+5,y)-D(x-5,y))*.10f,ny=(D(x,y+5)-D(x,y-5))*.10f;
    float facing=(nx*.46f+ny*.88f);
    float edge=1-smooth(3,solid?32:24,d);
    float illum=sat(facing)*edge;
    float occlusion=sat(-facing)*edge;
    float protect=smooth(8,29,max(c.g-c.r,c.b-c.r));
    float pink=smooth(17,42,c.r-c.g)*smooth(-22,-4,c.b-c.g);
    protect=max(pink,protect);
    float ink=smooth(dark?65:109,dark?24:36,l);
    float body=(1-protect)*smooth(1.2,4.5,d)*(1-ink);
    float match=(1-smooth(8,solid?88:65,abs(c.r-base.r)+abs(c.g-base.g)+abs(c.b-base.b)));
    c=mix(c,base,body*match*(solid?.23f:.15f));
    if(tabby||fluffy||points){
     float m=1-smooth(12,96,abs(c.r-mark.r)+abs(c.g-mark.g)+abs(c.b-mark.b));
     c=mix(c,mark,body*m*.22f);
    }
    float chroma=(warm?.082f:.053f)*(1-ink);
    if(snow)chroma=.02f;
    C rich{l+(c.r-l)*(1+chroma),l+(c.g-l)*(1+chroma),l+(c.b-l)*(1+chroma)};
    c=mix(c,rich,1-.75f*protect);
    float bounce=1-smooth(.08,.83,down);
    float contact=smooth(.76,1.f,down);
    float shade=(1-.49f*smooth(201,244,l)*smooth(.68,.93,down))*depth*body*(.217f*occlusion+.095f*contact+.044f*down+.042f*edge);
    float sheen=depth*body*(.202f*illum+.049f*bounce+.090f*illum*smooth(11,4,d));
    c=mix(c,shadow,shade);
    c=mix(c,key,sheen*warmth*(dark?.75f:1.f));
    // A fine warm reflected edge on the coat above its dark outline.
    if(snow||solid||points)c=mix(c,key,.054f*body*edge*sat(-nx)*smooth(11,4,d));
    // Keep the existing closed lids, eyes, iris, nose, pink pads and catchlights legible.
    if(protect>.2f)c=mix(c,{float(p.r),float(p.g),float(p.b)},.85f*protect);
    if((pose>=47&&pose<=49)||(pose>=53&&pose<=56)||pose==66||pose==67){
     float focus=smooth(0.5f,0.68f,x/340.f)*smooth(.7f,.4f,down);
     c=mix(c,C{min(255.f,c.r*1.045f),min(255.f,c.g*1.045f),min(255.f,c.b*1.05f)},focus*(1-ink));
    }
    if(l>245)c=mix(c,{float(p.r),float(p.g),float(p.b)},smooth(245,254,l));
    if(ink>.03f)c=mix(c,shadow,.12f*ink*(1-protect));
    im[offset+y*stride+x]={byteval(c.r),byteval(c.g),byteval(c.b),p.a};
   }
  }
 }
 return fwrite(im.data(),4,im.size(),stdout)!=im.size();
}
