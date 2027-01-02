/**
 * Portable Showtime atlas build helpers for offline review.
 * Requires a modern JS runtime with Uint8Array base64 methods.
 * Input is trusted, noninterlaced 8-bit artwork. All coordinates are pixels.
 *
 *   const cells = [tools.trim(tools.dec(portraitPNG)), ...alignedDrawings]
 *   const {entry, files} = tools.pack(cells, {species, id, stage, fur, tricks})
 *   const {rects} = await tools.verify(entry, p => [files[p.file], files[p.map]], seatedHash)
 *
 * Each drawing is {w,h,d,l,t}, with straight RGBA bytes d and the top left
 * corner (l,t) in the 680 by 480 cell. The portrait must already be on the
 * full motion canvas. Use split(png, rows, columns) on isolated transparent
 * drawings, inspect each one and align them by the supporting feet.
 * pack returns base64 PNGs and plain JSON strings keyed by relative path.
 * preview returns an animated PNG as base64. No filesystem or network calls.
 */
const ShowtimeAtlas = (() =>  {

  // Decoding and checksums
  const input = (()=> {
    const U=Uint8Array, from=s=>U.fromBase64(s.replace(/\s/g,'')),asc=s=>U.from(s,c=>c.charCodeAt(0)),ok=(x,msg="check failed")=> {
      if(!x)throw Error(msg)
    },join=(...v)=> {
      let a=new U(v.reduce((n,r)=>n+r.length,0)),p=0;
      for(let r of v) {
        a.set(r,p);
        p+=r.length
      }
      return a
    },be=x=>U.of(x>>>24,x>>>16,x>>>8,x),get=(a,i)=>((a[i]<<24)+(a[i+1]<<16)+(a[i+2]<<8)+a[i+3])>>>0;
    function sha(a) {
      if(typeof a==='string')a=asc(a)
      let k=[],h=[],p=2;
      while(k.length<64) {
        let i=2;
        while(p%i)i++;
        if(p==i) {
          if(h.length<8)h.push(Math.sqrt(p)*4294967296|0);
          k.push(Math.cbrt(p)*4294967296|0)
        }
        p++
      }
      let v=join(a,U.of(128),new U((119-a.length%64)%64+4),be(a.length*8)),w=new Int32Array(64),r=(x,i)=>(x>>>i)|(x<<(32-i))
      for(let i=0;i<v.length;i+=64) {
        let [A,B,C,D,E,F,G,H]=h
        for(let j=0;j<64;j++) {
          let x=w[j-15],y=w[j-2];
          w[j]=j<16?get(v,i+4*j):(r(x,7)^r(x,18)^(x>>>3))+(r(y,17)^r(y,19)^(y>>>10))+w[j-16]+w[j-7]
          let t=H+(r(E,6)^r(E,11)^r(E,25))+((E&F)^(~E&G))+k[j]+w[j]|0,u=(r(A,2)^r(A,13)^r(A,22))+((A&B)^(B&C)^(C&A))|0
          H=G;
          G=F;
          F=E;
          E=D+t|0;
          D=C;
          C=B;
          B=A;
          A=t+u|0
        }
        h=[A,B,C,D,E,F,G,H].map((v,i)=>v+h[i]|0)
      }
      return h.map(x=>(x>>>0).toString(16).padStart(8,'0')).join('')
    }
    let ct=Uint32Array.from({length:256},(_,x)=> {
      for(let i=0;i<8;i++)x=x&1?(x>>>1)^0xedb88320:x>>>1;
      return x
    })
    function crc(a) {
      let c=-1;
      for(let i=0;i<a.length;i++)c=ct[(c^a[i])&255]^(c>>>8);
      return (~c)>>>0
    }
    function adler(a) {
      let x=1,y=0;
      for(let i=0;i<a.length;i++) {
        x=(x+a[i])%65521;
        y=(y+x)%65521
      }
      return ((y<<16)|x)>>>0
    }
    let len=[3,4,5,6,7,8,9,10,11,13,15,17,19,23,27,31,35,43,51,59,67,83,99,115,131,163,195,227,258],dist=Array.from({length:30},(_,i)=>i<4?i+1:1+((2+(i&1))<<((i>>1)-1))),le=i=>i===28?0:Math.max(0,(i>>2)-1),de=i=>Math.max(0,(i>>1)-1),rev=(v,n)=> {
      let r=0;
      while(n--) {
        r=r*2+(v&1);
        v>>>=1
      }
      return r
    }
    let fl=Array.from({length:288},(_,v)=>v<144?8:v<256?9:v<280?7:8),fd=Array(32).fill(5)
    function codes(lens,emit) {
      let c=0;
      for(let i=1;i<=15;i++) {
        c*=2;
        for(let j=0;j<lens.length;j++)if(lens[j]===i)emit(j,rev(c++,i),i)
      }
    }
    function inflate(z,n) {
      let a=new U(n),p=0,i=16,last=0,bits=n=> {
        let j=i>>3,v=(z[j]|z[j+1]<<8|z[j+2]<<16)>>>(i&7);
        i+=n;
        return v&((1<<n)-1)
      }
      function tbl(lens) {
        let m=Math.max(...lens),size=1<<m,map=new Uint16Array(size);
        codes(lens,(id,k,b)=> {
          for(let r=k;r<size;r+=1<<b)map[r]=(id<<4)|b
        });
        return ()=> {
          let v=map[bits(m)];
          ok(v,'bad deflate');
          i+= (v&15)-m;
          return v>>>4
        }
      }
      while(!last) {
        last=bits(1);
        let type=bits(2)
        if(type===0) {
          i=(i+7)&~7;
          let l=bits(16);
          ok(bits(16)===65535-l);
          a.set(z.subarray(i>>3,(i>>3)+l),p);
          p+=l;
          i+=l*8;
          continue
        }
        let L=fl,D=fd;
        ok(type<3)
        if(type===2) {
          let nl=bits(5)+257,nd=bits(5)+1,nc=bits(4)+4,t=Array(19).fill(0),order=[16,17,18,0,8,7,9,6,10,5,11,4,12,3,13,2,14,1,15];
          for(let j=0;j<nc;j++)t[order[j]]=bits(3)
          let read=tbl(t),l=[];
          while(l.length<nl+nd) {
            let v=read();
            if(v<=15)l.push(v);
            else {
              let r=v===16?bits(2)+3:v===17?bits(3)+3:bits(7)+11;
              while(r--)l.push(v===16?l.at(-1):0)
            }
          }
          L=l.slice(0,nl);
          D=l.slice(nl)
        }
        let lit=tbl(L),ds=tbl(D);
        for(;;) {
          let v=lit();
          if(v<256)a[p++]=v;
          else if(v===256)break;
          else {
            let j=v-257,l=len[j]+bits(le(j)),k=ds(),d=dist[k]+bits(de(k));
            ok(d<=p);
            while(l--) {
              a[p]=a[p-d];
              p++
            }
          }
        }
      }
      ok(p===n&&get(z,z.length-4)===adler(a),'adler');
      return a
    }
    function paeth(l,u,m) {
      let a=Math.abs(u-m),b=Math.abs(l-m),c=Math.abs(l+u-2*m);
      return a<=b&&a<=c?l:b<=c?u:m
    }
    function dec(data) {
      let a=typeof data==='string'?from(data):data,w=get(a,16),h=get(a,20),b=({6:4,2:3,3:1,0:1})[a[25]],parts=[],pal,al;
      ok(a[24]===8&&b&&a[28]===0,'png format '+a.slice(16,29))
      for(let i=8;i<a.length;) {
        let n=get(a,i),s=String.fromCharCode(...a.subarray(i+4,i+8)),p=a.subarray(i+8,i+8+n);
        ok(crc(a.subarray(i+4,i+8+n))===get(a,i+8+n),'crc');
        if(s==='IDAT')parts.push(p);
        if(s==='PLTE')pal=p;
        if(s==='tRNS')al=p;
        i+=12+n
      }
      let stride=w*b,z=inflate(join(...parts),h*(stride+1)),pix=new U(stride*h)
      for(let y=0,i=0,j=0;y<h;y++) {
        let f=z[i++];
        for(let x=0;x<stride;x++,j++) {
          let l=x<b?0:pix[j-b],u=y?pix[j-stride]:0,m=x<b||!y?0:pix[j-b-stride];
          pix[j]=z[i++]+(f===0?0:f===1?l:f===2?u:f===3?(l+u)>>1:paeth(l,u,m))
        }
      }
      if(b===4)return {w,h,d:pix};
      let d=new U(4*w*h);
      for(let i=0;i<w*h;i++) {
        let v=pix[i*b];
        for(let j=0;j<3;j++)d[4*i+j]=pal?pal[3*v+j]:b===1?v:pix[3*i+j];
        d[4*i+3]=al?.[v]??255
      }
      return {w,h,d}
    }
    return {U,asc,ok,sha,join,from,be,crc,adler,len,dist,le,de,codes,fl,fd,paeth,dec}
  })()

  // Pixel copies and lossless PNG encoding
  const pixels = (()=> {
    const core=input,{U,asc,ok,sha,join,from,be,crc,adler,len,dist,le,de,codes,fl,fd,paeth,dec}=core;
    function zlib(a) {
      let buf=new U(Math.ceil(a.length*1.25)+64),p=16,put=(x,n)=> {
        let i=p>>3,b=x<<(p&7);
        buf[i]|=b;
        buf[i+1]|=b>>>8;
        buf[i+2]|=b>>>16;
        p+=n
      };
      buf[0]=120;
      buf[1]=1;
      put(3,3);
      let lit=[],dst=[];
      codes(fl,(i,x)=>lit[i]=x);
      codes(fd,(i,x)=>dst[i]=x)
      let head=new Int32Array(65536).fill(-1),prev=new Int32Array(32768),add=i=> {
        let h=((a[i]*251+a[i+1])*251+a[i+2])&65535,j=head[h];
        prev[i&32767]=j;
        head[h]=i;
        return j
      }
      for(let i=0;i<a.length;) {
        let j=add(i),best=2,d=0,max=Math.min(258,a.length-i),stop=Math.max(-1,i-32768);
        for(let q=0;j>stop&&q<18&&best<max;q++,j=prev[j&32767]) {
          if(a[j+best]!==a[i+best])continue;
          let k=0;
          while(k<max&&a[j+k]===a[i+k])k++;
          if(k>best) {
            best=k;
            d=i-j
          }
        }
        if(best>=4||best===3&&d<=4096) {
          let l=0,m=0;
          while(len[l+1]<=best)l++;
          while(dist[m+1]<=d)m++;
          put(lit[257+l],fl[257+l]);
          put(best-len[l],le(l));
          put(dst[m],5);
          put(d-dist[m],de(m));
          for(let k=1;k<best;k++)add(i+k);
          i+=best
        }
        else  {
          let v=a[i++];
          put(lit[v],fl[v])
        }
      }
      put(lit[256],fl[256]);
      return join(buf.subarray(0,(p+7)>>3),be(adler(a)))
    }
    let chunk=(name,...args)=> {
      let v=join(asc(name),...args);
      return join(be(v.length-4),v,be(crc(v)))
    },header=(w,h)=>join(U.of(137,80,78,71,13,10,26,10),chunk('IHDR',be(w),be(h),U.of(8,6,0,0,0)))
    function idat({w,h,d}) {
      let a=new U((4*w+1)*h);
      for(let y=0,i=0,j=0;y<h;y++) {
        a[i++]=4;
        for(let x=0;x<4*w;x++,j++) {
          let l=x>=4?d[j-4]:0,u=y?d[j-w*4]:0,m=y&&x>=4?d[j-w*4-4]:0;
          a[i++]=d[j]-paeth(l,u,m)
        }
      }
      return zlib(a)
    }
    function enc(im) {
      return join(header(im.w,im.h),chunk("IDAT",idat(im)),chunk("IEND"))
    }
    function blank(w,h) {
      return {w,h,d:new U(w*h*4)}
    }
    function copy(im,out,x=0,y=0,sx=0,sy=0,w=im.w,h=im.h) {
      ok(x>=0&&y>=0&&sx>=0&&sy>=0&&x+w<=out.w&&y+h<=out.h&&sx+w<=im.w&&sy+h<=im.h,'bounds');
      for(let i=0;i<h;i++) {
        let o=((sy+i)*im.w+sx)*4;
        out.d.set(im.d.subarray(o,o+w*4),4*((y+i)*out.w+x))
      }
      return out
    }
    function crop(im,x,y,w,h) {
      return copy(im,blank(w,h),0,0,x,y,w,h)
    }
    function bounds({w,h,d},alpha=0) {
      let x=w,y=h,r=-1,b=-1;
      for(let i=0;i<w*h;i++)if(d[4*i+3]>alpha) {
        x=Math.min(x,i%w);
        r=Math.max(r,i%w);
        y=Math.min(y,i/w|0);
        b=i/w|0
      }
      return [x,y,r+1-x,b+1-y]
    }
    function trim(im) {
      let [l,t,w,h]=bounds(im);
      return {...crop(im,l,t,w,h),l,t}
    }
    return {...core,blank,crop,copy,enc,chunk,header,idat,bounds,trim}
  })()

  // Uniform export scaling and proof sheets
  const art = (()=> {
    let core=pixels,{blank,copy,ok,trim}=core
    function size(im,scale) {
      if(scale===1)return im
      let w=Math.round(im.w*scale),h=Math.round(im.h*scale),out=blank(w,h),sx=im.w/w,sy=im.h/h
      for(let y=0;y<h;y++)for(let x=0;x<w;x++) {
        let x0=x*sx,x1=(x+1)*sx,y0=y*sy,y1=(y+1)*sy,r=0,g=0,b=0,a=0;
        for(let j=y0|0;j<Math.min(y1,im.h);j++)for(let i=x0|0;i<Math.min(x1,im.w);i++) {
          let k=4*(j*im.w+i),z=(Math.min(j+1,y1)-Math.max(j,y0))*(Math.min(i+1,x1)-Math.max(i,x0))*im.d[k+3];
          a+=z;
          r+=z*im.d[k];
          g+=z*im.d[k+1];
          b+=z*im.d[k+2]
        }
        let k=(y*w+x)*4;
        out.d[k+3]=Math.round(a/(sx*sy));
        if(out.d[k+3]) {
          out.d[k]=Math.round(r/a);
          out.d[k+1]=Math.round(g/a);
          out.d[k+2]=Math.round(b/a)
        }
      }
      return out
    }
    function sheet(cells,n,tw,th,max=1) {
      let im=blank(n*tw,Math.ceil(cells.length/n)*th)
      for(let [i,c] of cells.entries()) {
        let s=size(c,Math.min(max,(tw-16)/c.w,(th-16)/c.h));
        copy(s,im,i%n*tw+Math.floor((tw-s.w)/2),(i/n|0)*th+th-s.h-8)
      }
      return im
    }
    return {...core,size,sheet}
  })()

  // Separate connected figures and retain their antialiased edges.
  const split = (png,rows,columns=3)=> {
    let {ok,dec,crop,trim,blank}=art,im=dec(png),{w,h,d}=im
    let seen=new Int32Array(w*h),pool=new Int32Array(w*h),n=0,parts=[]
    for(let i=0;i<w*h;i++)if(!seen[i]&&d[4*i+3]>=80) {
      let id=++n,p=0,m=1,x=w,y=h,r=0,b=0;
      seen[i]=id;
      pool[0]=i
      while(p<m) {
        let k=pool[p++],u=k%w,v=k/w|0;
        x=Math.min(x,u);
        r=Math.max(r,u);
        y=Math.min(y,v);
        b=Math.max(b,v)
        for(let j of [k+1,k-1,k+w,k-w])if(!seen[j]&&d[4*j+3]>=80) {
          pool[m++]=j;
          seen[j]=id
        }
      }
      if(m>2500)parts.push({x,y,w:r-x+1,h:b-y+1,id,m})
    }
    parts.sort((a,b)=>a.y+a.h/2-b.y-b.h/2)
    ok(parts.length===columns*rows,'check spacing')
    let cells=[]
    for(let j=0;j<rows;j++) {
      let row=parts.slice(columns*j,columns*(j+1)).sort((a,b)=>a.x-b.x)
      for(let {x,y,w:tw,h:th,id} of row) {
        ok(x>0&&y>0&&x+tw<w&&y+th<h,'clipped')
        let cell=blank(tw+6,th+6)
        for(let v=0;v<cell.h;v++)for(let u=0;u<cell.w;u++) {
          let k=(v+y-3)*w+x+u-3
          if(!d[k*4+3])continue
          if(seen[k]!==id) {
            if(seen[k])continue;
            let near=false;
            for(let t=-2;t<=2&&!near;t++)for(let a=-2;a<=2;a++)if(seen[k+t*w+a]===id) {
              near=true;
              break
            }
            if(!near)continue
          }
          cell.d.set(d.subarray(4*k,4*k+4),4*(v*cell.w+u))
        }
        cells.push(trim(cell))
      }
    }
    return cells
  }

  // Choose the smallest of several deterministic, unrotated rectangle layouts.

  // Medium pages keep binary transfers manageable. Increase page size if necessary.
  const pack = (cells,template)=> {
    const {sha,blank,copy,enc,ok}=pixels
    let {id,stage,fur,species,tricks}=template
    let base=species==='Dog'?'Dog/'+id+'/'+stage+'_'+fur:'Cat/'+id+'/'+fur+'/'+stage
    let hashes=cells.map(im=>sha(copy(im,blank(680,480),im.l,im.t).d))
    ok(hashes.length===43&&new Set(hashes).size===43,'unique')
    let sizes=cells.map(({w,h},i)=>({w:w+4,h:h+4,i}))
    let best,score=Infinity
    for(let sort of [(a,b)=>b.h-a.h,(a,b)=>b.w*b.h-a.w*a.h,(a,b)=>Math.max(b.h,b.w)-Math.max(a.h,a.w),(a,b)=>b.w-a.w]) {
      for(let width of [1550,1460,1420,1410,1380,1350,1320,1650,1800,1930,2048]) {
        let pages=[]
        for(let item of sizes.sort(sort)) {
          let {w,h,i}=item,pg,pos
          for(let p of pages) {
            let a=p.free.filter(r=>r.w>=w&&r.h>=h).sort((a,b)=>a.y-b.y||a.x-b.x);
            if(a.length) {
              pos=a[0];
              pg=p;
              break
            }
          }
          if(!pg) {
            pos={x:0,y:0,w:width,h:width<1600?1490:2048};
            pg={free:[pos],w:0,h:0,rect:[]};
            pages.push(pg)
          }
          let {x,y}=pos;
          pg.rect.push({i,x:x+2,y:y+2});
          pg.w=Math.max(pg.w,x+w);
          pg.h=Math.max(pg.h,y+h)
          let r=pg.free.flatMap(b=> {
            if(x>=b.x+b.w||y>=b.y+b.h||x+w<=b.x||y+h<=b.y)return [b]
            let c=[];
            if(x>b.x)c.push({...b,w:x-b.x});
            if(y>b.y)c.push({...b,h:y-b.y});
            if(x+w<b.x+b.w)c.push({...b,x:x+w,w:b.x+b.w-x-w});
            if(y+h<b.y+b.h)c.push({...b,y:y+h,h:b.y+b.h-y-h});
            return c
          })
          pg.free=r.filter((a,i)=>!r.some((b,j)=>i!==j&&a.x>=b.x&&a.y>=b.y&&a.x+a.w<=b.x+b.w&&a.y+a.h<=b.y+b.h&&(a.w*a.h<b.w*b.h||i>j)))
        }
        let s=pages.reduce((n,p)=>n+p.w*p.h,0)+pages.length*100000+(pages.some(p=>p.w*p.h>2300000)?4000000:0);
        if(s<score&&pages.length<=2) {
          best=pages;
          score=s
        }
      }
    }
    ok(best,'no pack fits');
    let files={},decodedBytes=0
    let pages=best.map(({w:width,h:height,rect},page)=> {
      let im=blank(width,height),file=base+'.p'+page+'.png',map=file.replace('.png','.json');
      decodedBytes+=im.d.length
      let frames=rect.sort((a,b)=>a.i-b.i).map(({i:frame,x,y})=> {
        let cell=cells[frame],{w,h,l:offsetX,t:offsetY}=cell;
        copy(cell,im,x,y);
        return {atlas:'Tricks',frame,part:0,x,y,w,h,offsetX,offsetY}
      })
      let raw=enc(im),json=JSON.stringify({page,file,width,height,frames},null,2)+'\n';
      files[file]=raw.toBase64();
      files[map]=json
      return {file,map,width,height,sha256:sha(raw),mapSha256:sha(json)}
    })
    let entry={species,id,stage,fur,reviewStatus:'illustrated',seatedRgbaSha256:hashes[0],file:pages[0].file,sha256:pages[0].sha256,atlasPages:{Tricks:pages.map((p,i)=>i)},pages,decodedBytes,frameCount:43,frameRgbaSha256:{Tricks:hashes},tricks}
    return {entry,files}
  }

  // Decode the output and reconstruct every full canvas independently.
  const verify = async (entry,read,ref)=> {
    const {dec,sha,ok,from,copy,blank,trim}=pixels
    let cells=Array(43),rects=[],bytes=0;
    ok(entry.pages.length<=2)
    for(let [i,p] of entry.pages.entries()) {
      let [raw,json]=await read(p);
      if(typeof raw==='string')raw=from(raw)
      ok(sha(raw)===p.sha256&&sha(json)===p.mapSha256,'page or map hash')
      let im=dec(raw),m=JSON.parse(json),{w,h}=im;
      ok(m.page===i&&m.file===p.file&&p.width===w&&m.width===w&&m.height===h&&p.height===h&&w<=2048&&h<=2048,'map')
      let mark=new Uint8Array(w*h);
      bytes+=w*h*4
      for(let {frame:f,atlas,part,x,y,w:tw,h:th,offsetX:l,offsetY:t} of m.frames) {
        ok(atlas==='Tricks'&&part===0&&!cells[f]&&f>=0&&f<43&&x>=2&&y>=2&&x+tw+2<=w&&y+th+2<=h&&(!f||Math.abs(t+th-426)<=3),'map '+f)
        for(let j=-2;j<th+2;j++)for(let k=-2;k<tw+2;k++) {
          let q=(y+j)*w+x+k;
          if(mark[q]++)throw Error('overlap');
          if((k<0||k>=tw||j<0||j>=th)&&im.d[4*q+3])throw Error('gutter')
        }
        let cell=copy(im,blank(680,480),l,t,x,y,tw,th),hash=sha(cell.d)
        ok(hash===entry.frameRgbaSha256.Tricks[f],'rgba '+f)
        ok(f||hash===ref&&hash===entry.seatedRgbaSha256,'reference')
        cells[f]=trim(cell);
        rects[f]=[i,x,y,tw,th,l,t]
      }
    }
    ok(entry.decodedBytes===bytes&&entry.frameCount===43&&new Set(entry.frameRgbaSha256.Tricks).size===43&&rects.filter(Boolean).length===43,'counts')
    let used=new Set;
    for(let tr of Object.values(entry.tricks)) {
      let u=new Set,t=0;
      for(let [i,d] of tr) {
        ok(cells[i]&&d>0);
        used.add(i);
        u.add(i);
        t+=d
      }
      ok(tr[0][0]===0&&tr.at(-1)[0]===0&&u.size>=6&&u.size<=10&&t>=2&&t<=4)
    }
    ok(used.size===43&&Object.keys(entry.tricks).length===6)
    return {cells,rects}
  }

  // Encode the actual timing sequence, including held and repeated drawings.
  const preview = (cells,tricks,scale=.67)=> {
    let {blank,copy,header,chunk,idat,join,be,U,size,ok}=art
    let w=Math.ceil(680*scale),h=Math.ceil(480*scale)
    let assets=cells.map(im=> {
      let s=size(im,scale),l=Math.round(im.l*scale),t=Math.round(im.t*scale);
      return {w:s.w,h:s.h,x:l,y:t,z:idat(s)}
    })
    let seq=Object.values(tricks).flat(),arr=[header(w,h),chunk('acTL',be(seq.length),be(0))],n=0
    for(let [i,[f,d]] of seq.entries()) {
      let {w:tw,h:th,x,y,z}=assets[f]
      if(!i) {
        let im=blank(w,h);
        copy(size(cells[f],scale),im,x,y);
        tw=w;
        th=h;
        x=y=0;
        z=idat(im)
      }
      ok(x+tw<=w&&y+th<=h)
      arr.push(chunk("fcTL",be(n++),be(tw),be(th),be(x),be(y),U.of(0,Math.round(d*100),0,100,1,0)))
      arr.push(i?chunk("fdAT",be(n++),z):chunk("IDAT",z))
    }
    return join(...arr,chunk('IEND')).toBase64()
  }
  return {...art,split,pack,verify,preview}
})()
if (typeof module !== 'undefined') module.exports = ShowtimeAtlas
