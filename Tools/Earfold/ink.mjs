// Native, unfiltered RGBA. No conversion, resampling or image dependencies.
import { writeFileSync } from 'node:fs';
import { crc32, deflateSync } from 'node:zlib';

export class Sheet {
    constructor(width, height) {
        this.w = width;
        this.h = height;
        this.rgba = Buffer.alloc(width*height*4);
    }
    get(x,y) {
        if (x<0 || y<0 || x>=this.w || y>=this.h) return -1;
        const i = (y*this.w+x)*4;
        return this.rgba[i+3] ? this.rgba.readUIntBE(i,3) : -1;
    }
    dot(x,y,c,a=255) {
        x = Math.round(x); y = Math.round(y);
        if (x<0 || y<0 || x>=this.w || y>=this.h || c==null) return;
        const i = (y*this.w+x)*4;
        if (c<0) { this.rgba.writeUInt32BE(0,i); return; }
        this.rgba[i] = c>>16;
        this.rgba[i+1] = c>>8;
        this.rgba[i+2] = c;
        this.rgba[i+3] = a;
    }
    box(x,y,w,h,c,a) {
        for (let v=0;v<h;v++) for(let u=0;u<w;u++) this.dot(x+u,y+v,c,a);
    }
    line(x,y,u,v,c,a) {
        const n=Math.max(1,Math.round(Math.max(Math.abs(u-x),Math.abs(v-y))));
        for (let i=0;i<=n;i++) this.dot(x+(u-x)*i/n,y+(v-y)*i/n,c,a);
    }
    disc(x,y,w,h,c,a) {
        for(let j=-Math.floor(h);j<=h;j++) {
            let r=Math.floor(w*Math.sqrt(1-j*j/(h*h)));
            this.box(x-r,y+j,1+2*r,1,c,a);
        }
    }
    stamp(other,x,y,u=0,v=0,w=other.w,h=other.h) {
        for(let j=0;j<h;j++) for(let i=0;i<w;i++) {
            const color=other.get(u+i,v+j);
            if(color>=0)this.dot(x+i,y+j,color,other.rgba[((v+j)*other.w+u+i)*4+3]);
        }
    }
    save(path) { writeFileSync(path,this.png()); }
    png() {
        const num=n=>{ const b=Buffer.alloc(4); b.writeUInt32BE(n); return b; };
        const chunk=(id,data)=>{
            const content=Buffer.concat([Buffer.from(id),data]);
            return Buffer.concat([num(data.length),content,num(crc32(content))]);
        };
        const row=this.w*4;
        const pixels=Buffer.alloc((1+row)*this.h);
        for(let i=0;i<this.h;i++)this.rgba.copy(pixels,(1+row)*i+1,i*row,(i+1)*row);
        return Buffer.concat([
            Buffer.from('89504e470d0a1a0a','hex'),
            chunk('IHDR',Buffer.concat([num(this.w),num(this.h),Buffer.from([8,6,0,0,0])])),
            chunk('IDAT',deflateSync(pixels,{level:9})),
            chunk('IEND',Buffer.alloc(0))
        ]);
    }
}
